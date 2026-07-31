[CmdletBinding()]
param(
    [switch] $Offline
)

. (Join-Path $PSScriptRoot 'Toolchain.Common.ps1')

$flavor = if ($Offline) { 'offline' } else { 'online' }
& (Join-Path $PSScriptRoot 'Restore.ps1') -Offline:$Offline
if ($LASTEXITCODE -ne 0) {
    throw "Restore.ps1 failed with exit code $LASTEXITCODE."
}

$state = Initialize-ResDBToolchain -Flavor $flavor
Remove-ResDBGeneratedDirectory -Path (Join-Path $state.ArtifactsRoot 'bin')
Invoke-ResDBDotNet -Arguments @(
    'build',
    $script:ResDBTestsProject,
    '--configuration', 'Release',
    '--no-restore',
    "-p:ResDBArtifactsRoot=$($state.ArtifactsRoot)"
) -ToolchainState $state

$testAssembly = Join-Path $state.ArtifactsRoot (
    'bin\UnityResDB.Sidecar.Tests\Release\net10.0\UnityResDB.Sidecar.Tests.dll')
if (-not (Test-Path -LiteralPath $testAssembly)) {
    throw "Test assembly was not produced: $testAssembly"
}

Invoke-ResDBDotNet -Arguments @(
    $testAssembly,
    '--capacity-project-root',
    $script:ResDBUnityProject
) -ToolchainState $state
