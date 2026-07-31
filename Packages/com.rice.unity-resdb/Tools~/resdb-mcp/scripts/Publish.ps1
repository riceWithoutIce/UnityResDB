[CmdletBinding()]
param(
    [switch] $Offline,
    [string] $ProjectRoot
)

. (Join-Path $PSScriptRoot 'Toolchain.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ResDBUnityProject -ProjectRoot $ProjectRoot
}

$flavor = if ($Offline) { 'offline' } else { 'online' }
& (Join-Path $PSScriptRoot 'Restore.ps1') -Offline:$Offline -ProjectRoot $ProjectRoot
if ($LASTEXITCODE -ne 0) {
    throw "Restore.ps1 failed with exit code $LASTEXITCODE."
}

$state = Initialize-ResDBToolchain -Flavor $flavor
$runtimeRelative = if ($Offline) {
    'runtime\sidecar-c4\offline-validation\win-x64'
} else {
    'runtime\sidecar-c4\win-x64'
}
$runtimeRoot = Assert-ResDBGeneratedPath -Path (
    (Join-Path $script:ResDBGeneratedRoot $runtimeRelative))
Remove-ResDBGeneratedDirectory -Path $runtimeRoot
New-Item -ItemType Directory -Force -Path $runtimeRoot | Out-Null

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

& (Join-Path $PSScriptRoot 'Verify-Distribution.ps1') `
    -RuntimeRoot $runtimeRoot -ProjectRoot $ProjectRoot
if ($LASTEXITCODE -ne 0) {
    throw "Verify-Distribution.ps1 failed with exit code $LASTEXITCODE."
}

& (Join-Path $PSScriptRoot 'Install-ClientRuntime.ps1') `
    -RuntimeRoot $runtimeRoot -ProjectRoot $ProjectRoot -Activate
if ($LASTEXITCODE -ne 0) {
    throw "Install-ClientRuntime.ps1 failed with exit code $LASTEXITCODE."
}

Write-Host "Published sidecar: $runtimeRoot"
