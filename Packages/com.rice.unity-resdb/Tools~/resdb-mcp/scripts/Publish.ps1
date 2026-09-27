[CmdletBinding()]
param(
    [switch] $Offline,
    [string] $ProjectRoot
)

. (Join-Path $PSScriptRoot 'Toolchain.Common.ps1')
Assert-ResDBCompatibleHost
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ResDBUnityProject -ProjectRoot $ProjectRoot
}

$flavor = if ($Offline) { 'offline' } else { 'online' }
& (Join-Path $PSScriptRoot 'Restore.ps1') -Offline:$Offline -ProjectRoot $ProjectRoot
if ($LASTEXITCODE -ne 0) {
    throw "Restore.ps1 failed with exit code $LASTEXITCODE."
}

$state = Initialize-ResDBToolchain -Flavor $flavor
$publishId = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ') + '-' +
    ([Guid]::NewGuid().ToString('N').Substring(0, 12))
$runtimeRelative = if ($Offline) {
    "runtime\releases\$publishId\offline-validation\win-x64"
} else {
    "runtime\releases\$publishId\win-x64"
}
$runtimeRoot = Assert-ResDBGeneratedPath -Path (
    (Join-Path $script:ResDBGeneratedRoot $runtimeRelative))
$releasesRoot = Assert-ResDBGeneratedPath -Path (
    (Join-Path $script:ResDBGeneratedRoot 'runtime\releases'))
$attemptRoot = Assert-ResDBGeneratedPath -Path (Join-Path $releasesRoot $publishId)
$runtimeBase = Assert-ResDBGeneratedPath -Path (
    (Join-Path $script:ResDBGeneratedRoot 'runtime'))
if (Test-Path -LiteralPath $runtimeRoot) {
    throw "Generated runtime release path already exists: $runtimeRoot"
}
$attemptCreated = $false

try {
    New-Item -ItemType Directory -Force -Path $runtimeRoot | Out-Null
    $attemptCreated = $true

    Invoke-ResDBDotNet -Arguments @(
    'publish',
    $script:ResDBSidecarProject,
    '--configuration', 'Release',
    '--runtime', 'win-x64',
    '--self-contained', 'true',
    '--no-restore',
    '--output', $runtimeRoot,
    '-p:PublishSingleFile=false',
    '-p:PublishTrimmed=false',
    '-p:PublishAot=false',
    '-p:PublishReadyToRun=false',
    '-p:ResDBProductionRuntime=true',
    "-p:ResDBArtifactsRoot=$($state.ArtifactsRoot)"
) -ToolchainState $state

    Invoke-ResDBIsolatedScript `
        -ScriptPath (Join-Path $PSScriptRoot 'Verify-Distribution.ps1') `
        -Arguments @('-RuntimeRoot', $runtimeRoot, '-ProjectRoot', $ProjectRoot)

    Invoke-ResDBIsolatedScript `
        -ScriptPath (Join-Path $PSScriptRoot 'Install-ClientRuntime.ps1') `
        -Arguments @('-RuntimeRoot', $runtimeRoot, '-ProjectRoot', $ProjectRoot, '-Activate')
} catch {
    $originalError = $_
    $cleanupError = $null
    try {
        Remove-ResDBOwnedReleaseAttempt `
            -RuntimeRoot $runtimeRoot `
            -RuntimeBase $runtimeBase `
            -DidCreate $attemptCreated
    } catch {
        $cleanupError = $_.Exception
    }
    if ($null -ne $cleanupError) {
        Write-Error -ErrorAction Continue (
            "Publish attempt cleanup failed after the original error: " +
            $cleanupError.GetType().FullName + ': ' + $cleanupError.Message)
    }
    throw $originalError
}

Write-Host "Published sidecar: $runtimeRoot"
