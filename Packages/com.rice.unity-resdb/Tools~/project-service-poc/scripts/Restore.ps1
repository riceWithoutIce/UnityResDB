[CmdletBinding()]
param(
    [switch] $Initial,
    [string] $ProjectRoot,
    [string] $ValidationRoot,
    [string] $RunId
)

. (Join-Path $PSScriptRoot 'ProjectService.Common.ps1')
if ($Initial) {
    throw 'Bounded validation restore requires the existing locked dependency graph.'
}
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ProjectServiceProject -ProjectRoot $ProjectRoot
}
if ([string]::IsNullOrWhiteSpace($RunId)) {
    $RunId = [DateTime]::UtcNow.ToString(
        'yyyyMMddTHHmmssfffZ',
        [Globalization.CultureInfo]::InvariantCulture)
}

$stateArguments = @{ RunId = $RunId }
if ($PSBoundParameters.ContainsKey('ValidationRoot')) {
    $stateArguments.ValidationRoot = $ValidationRoot
}
$sourceDigest = Get-ProjectServiceValidationSourceDigest
$lockDigests = Get-ProjectServiceValidationLockDigests
$state = New-ProjectServiceValidationToolchain @stateArguments
$stopwatch = [Diagnostics.Stopwatch]::StartNew()
$status = 'success'
$originalError = $null
$pendingError = $null
$completion = $null
try {
    Invoke-ProjectServiceLockedRestore `
        -ToolchainState $state `
        -ExpectedLockDigests $lockDigests
} catch [System.Management.Automation.PipelineStoppedException] {
    $status = 'cancelled'
    $originalError = $_.Exception.Message
    $pendingError = $_
} catch [System.OperationCanceledException] {
    $status = 'cancelled'
    $originalError = $_.Exception.Message
    $pendingError = $_
} catch {
    $status = 'failure'
    $originalError = $_.Exception.Message
    $pendingError = $_
} finally {
    $stopwatch.Stop()
    $completion = Complete-ValidationWorkspaceRun `
        -Context $state.Context `
        -Status $status `
        -CommandIdentity 'project-service-locked-restore' `
        -SourceSnapshotDigest $sourceDigest `
        -ElapsedMilliseconds $stopwatch.ElapsedMilliseconds `
        -OriginalError $originalError `
        -RetainedLogTail 'none'
}

if ($null -ne $pendingError) {
    if ($completion.CleanupOutcome -cne 'removed' -or
        -not [string]::IsNullOrWhiteSpace($completion.EvidenceError)) {
        Write-Warning 'Validation cleanup or evidence publication also failed; the original error remains authoritative.'
    }
    throw $pendingError
}
if ($completion.CleanupOutcome -cne 'removed') {
    throw "Validation workspace cleanup failed: $($completion.CleanupError)"
}
if (-not [string]::IsNullOrWhiteSpace($completion.EvidenceError)) {
    throw "Validation evidence publication failed: $($completion.EvidenceError)"
}
Write-Host 'Project Service locked restore completed; the owned run was removed.'
