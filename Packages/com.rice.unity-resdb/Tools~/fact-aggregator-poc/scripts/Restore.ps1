[CmdletBinding()]
param(
    [switch] $Initial,
    [string] $ProjectRoot
)

. (Join-Path $PSScriptRoot 'Aggregator.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-AggregatorProject -ProjectRoot $ProjectRoot
}

$state = Initialize-AggregatorToolchain
$lockArguments = if ($Initial) {
    @('--force-evaluate', '-p:RestoreLockedMode=false')
} else {
    @('--locked-mode')
}
Invoke-AggregatorDotNet -Arguments (@(
    'restore',
    $script:AggregatorProject,
    '--runtime', 'win-x64',
    '--configfile', $script:AggregatorNuGetConfig
) + $lockArguments + @(
    '-p:RestoreFallbackFolders=',
    '-p:RestoreAdditionalProjectFallbackFolders=',
    '-p:ResDBValidationHarness=true',
    "-p:AggregatorArtifactsRoot=$($state.Layout.ArtifactsRoot)"
)) -ToolchainState $state

Assert-AggregatorRestoreIsolation `
    -AssetsPath (Join-Path $state.Layout.ArtifactsRoot (
        'obj\UnityResDB.FactAggregator.Poc\project.assets.json')) `
    -ToolchainState $state

Write-Host "Fact Aggregator restore complete. Packages: $($state.Layout.PackagesRoot)"
