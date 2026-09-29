[CmdletBinding()]
param(
    [string] $ProjectRoot,
    [string] $ValidationRoot,
    [string] $RunId,
    [ValidateSet(
        'all',
        'focused-validation-storage-lifecycle',
        'focused-source-epoch-worker-gate',
        'focused-fast-route-integration',
        'focused-fast-full-rebuild-integration',
        'focused-full-rebuild-v1',
        'focused-fast-production-activation',
        'focused-fast-production-progress-repair',
        'focused-fast-terminal-repair',
        'focused-coverage-timing-closure',
        'focused-representative-v1-advisory',
        'focused-rebuild-projection-input',
        'focused-rebuild-projection-gate',
        'focused-rebuild-projection-execution',
        'focused-projection-route-evidence',
        'focused-integrated-dataset-route-capture',
        'focused-global-capacity-governor',
        'focused-worker-terminal-convergence')]
    [string] $Selector = 'all',
    [ValidateRange(30, 1800)]
    [int] $HardTimeoutSeconds = 300
)

. (Join-Path $PSScriptRoot 'ProjectService.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    throw 'External ProjectRoot is not accepted by the bounded validation runner.'
}
if ([string]::IsNullOrWhiteSpace($RunId)) {
    $RunId = [DateTime]::UtcNow.ToString(
        'yyyyMMddTHHmmssfffZ',
        [Globalization.CultureInfo]::InvariantCulture)
}
if ($RunId -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,79}$') {
    throw 'RunId contains unsupported characters.'
}

$stateArguments = @{ RunId = $RunId }
if ($PSBoundParameters.ContainsKey('ValidationRoot')) {
    $stateArguments.ValidationRoot = $ValidationRoot
}
$sourceDigest = Get-ProjectServiceValidationSourceDigest
$lockDigests = Get-ProjectServiceValidationLockDigests
$state = New-ProjectServiceValidationToolchain @stateArguments
$state.Environment['PROJECT_SERVICE_VALIDATION_SOURCE_SHA256'] = $sourceDigest
$stopwatch = [Diagnostics.Stopwatch]::StartNew()
$status = 'success'
$originalError = $null
$pendingError = $null
$completion = $null
$logTail = 'none'
$process = $null
$preserveRun = $false

try {
    Invoke-ProjectServiceLockedRestore `
        -ToolchainState $state `
        -ExpectedLockDigests $lockDigests
    Assert-ProjectServiceValidationDigestsEqual `
        -Expected $lockDigests `
        -Actual (Get-ProjectServiceValidationLockDigests) `
        -FailureCode 'validation_workspace_lock_drift'
    if ((Get-ProjectServiceValidationSourceDigest) -cne $sourceDigest) {
        throw 'validation_workspace_source_drift'
    }

    Invoke-ProjectServiceDotNet -Arguments @(
        'build',
        $script:ProjectServiceProject,
        '--configuration', 'Release',
        '--runtime', 'win-x64',
        '--no-restore',
        '--no-incremental',
        '--disable-build-servers',
        '-maxcpucount:1',
        '-p:BuildInParallel=false',
        '-p:UseSharedCompilation=false',
        '-p:ResDBValidationHarness=true',
        "-p:ProjectServiceArtifactsRoot=$($state.Layout.ArtifactsRoot)"
    ) -ToolchainState $state
    Assert-ProjectServiceValidationDigestsEqual `
        -Expected $lockDigests `
        -Actual (Get-ProjectServiceValidationLockDigests) `
        -FailureCode 'validation_workspace_lock_drift'
    if ((Get-ProjectServiceValidationSourceDigest) -cne $sourceDigest) {
        throw 'validation_workspace_source_drift'
    }

    $assembly = Join-Path $state.Layout.ArtifactsRoot (
        'bin\UnityResDB.ProjectService.Poc\Release\net10.0\win-x64\' +
        'UnityResDB.ProjectService.Poc.dll')
    if (-not (Test-Path -LiteralPath $assembly -PathType Leaf)) {
        throw 'Project Service validation assembly is missing.'
    }
    if ($Selector -ceq 'focused-validation-storage-lifecycle') {
        $focusedRoot = Join-Path $state.Context.WorkRoot 'focused-validation-root'
        $currentProcess = Get-ValidationCurrentProcessIdentity
        $filePath = 'pwsh'
        $arguments = @(
            '-NoLogo',
            '-NoProfile',
            '-NonInteractive',
            '-File', ('"' + (Join-Path $script:ProjectServiceToolRoot (
                '..\common\Test-ValidationWorkspace.ps1')) + '"'),
            '-ValidationRoot', ('"' + $focusedRoot + '"'),
            '-RepositoryRoot', ('"' + $script:ProjectServiceRepositoryRoot + '"'),
            '-LiveProcessId', $currentProcess.ProcessId,
            '-LiveProcessStartUtcTicks', $currentProcess.ProcessStartUtcTicks
        )
    } else {
        $syntheticProject = Join-Path $state.Context.WorkRoot 'synthetic-project'
        $null = New-Item -ItemType Directory -Force -Path $syntheticProject
        foreach ($directoryName in @('Assets', 'Packages', 'ProjectSettings')) {
            $null = New-Item -ItemType Directory -Force -Path (
                Join-Path $syntheticProject $directoryName)
        }
        $script:ProjectServiceProjectRoot = $syntheticProject
        $filePath = 'dotnet'
        $arguments = @(('"' + $assembly + '"'))
        if ($Selector -cne 'all') {
            $arguments += $Selector
        }
        $arguments += @(
            '--project-root', ('"' + $syntheticProject + '"'),
            '--run-id', $RunId)
    }

    $stdoutPath = Join-Path $state.Layout.LogsRoot "$RunId.stdout.log"
    $stderrPath = Join-Path $state.Layout.LogsRoot "$RunId.stderr.log"
    $previousEnvironment = @{}
    try {
        foreach ($name in $state.Environment.Keys) {
            $previousEnvironment[$name] = [Environment]::GetEnvironmentVariable(
                $name,
                [EnvironmentVariableTarget]::Process)
            [Environment]::SetEnvironmentVariable(
                $name,
                [string]$state.Environment[$name],
                [EnvironmentVariableTarget]::Process)
        }
        $process = Start-Process `
            -FilePath $filePath `
            -ArgumentList $arguments `
            -RedirectStandardOutput $stdoutPath `
            -RedirectStandardError $stderrPath `
            -WindowStyle Hidden `
            -PassThru
        $null = $process.Handle
    } finally {
        foreach ($name in $previousEnvironment.Keys) {
            [Environment]::SetEnvironmentVariable(
                $name,
                $previousEnvironment[$name],
                [EnvironmentVariableTarget]::Process)
        }
    }

    $exited = $process.WaitForExit($HardTimeoutSeconds * 1000)
    if (-not $exited) {
        $status = 'timeout'
        $process.Kill($true)
        $process.WaitForExit()
        throw "Project Service validation exceeded the $HardTimeoutSeconds-second limit."
    }
    $process.WaitForExit()
    $process.Refresh()
    if (Test-Path -LiteralPath $stdoutPath -PathType Leaf) {
        Get-Content -LiteralPath $stdoutPath -Encoding UTF8 | Write-Host
    }
    $logParts = @()
    foreach ($path in @($stdoutPath, $stderrPath)) {
        if (Test-Path -LiteralPath $path -PathType Leaf) {
            $logParts += Get-Content -LiteralPath $path -Encoding UTF8 -Tail 80
        }
    }
    $logTail = $logParts -join [Environment]::NewLine
    if ($process.ExitCode -ne 0) {
        if (Test-Path -LiteralPath $stderrPath -PathType Leaf) {
            Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Write-Error
        }
        throw "Project Service validation failed with exit code $($process.ExitCode)."
    }
    Assert-ProjectServiceValidationDigestsEqual `
        -Expected $lockDigests `
        -Actual (Get-ProjectServiceValidationLockDigests) `
        -FailureCode 'validation_workspace_lock_drift'
    if ((Get-ProjectServiceValidationSourceDigest) -cne $sourceDigest) {
        throw 'validation_workspace_source_drift'
    }
} catch [System.Management.Automation.PipelineStoppedException] {
    $status = 'cancelled'
    $originalError = $_.Exception.Message
    $pendingError = $_
} catch [System.OperationCanceledException] {
    $status = 'cancelled'
    $originalError = $_.Exception.Message
    $pendingError = $_
} catch {
    if ($status -ceq 'success') {
        $status = 'failure'
    }
    $originalError = $_.Exception.Message
    $pendingError = $_
} finally {
    if ($null -ne $process) {
        try {
            $process.Refresh()
            if (-not $process.HasExited) {
                $process.Kill($true)
                if (-not $process.WaitForExit(5000)) {
                    $preserveRun = $true
                }
            }
        } catch {
            $preserveRun = $true
            if ([string]::IsNullOrWhiteSpace($originalError)) {
                $status = 'failure'
                $originalError = $_.Exception.Message
                $pendingError = $_
            }
        }
    }
    if ($preserveRun -and [string]::IsNullOrWhiteSpace($originalError)) {
        $status = 'failure'
        $originalError = 'validation_workspace_child_process_still_live'
    }
    $stopwatch.Stop()
    $completion = Complete-ValidationWorkspaceRun `
        -Context $state.Context `
        -Status $status `
        -CommandIdentity ('project-service-' + $Selector) `
        -SourceSnapshotDigest $sourceDigest `
        -ElapsedMilliseconds $stopwatch.ElapsedMilliseconds `
        -OriginalError $originalError `
        -RetainedLogTail $logTail `
        -PreserveRun:$preserveRun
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
Write-Host "Project Service validation complete: $Selector"
