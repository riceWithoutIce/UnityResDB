[CmdletBinding()]
param(
    [switch] $Initial,
    [string] $ProjectRoot
)

. (Join-Path $PSScriptRoot 'Provider.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ProviderProject -ProjectRoot $ProjectRoot
}

$state = Initialize-ProviderToolchain
$lockArguments = if ($Initial) {
    @('--runtime', 'win-x64', '--force-evaluate', '-p:RestoreLockedMode=false')
} else {
    @('--locked-mode')
}
$providerRidLockArguments = if ($Initial) {
    @(
        "-p:FACT_AGGREGATOR_PROVIDER_LOCK_FILE=$(Join-Path $state.Layout.ArtifactsRoot 'UnityResDB.UnityYamlProvider.Poc.win-x64.packages.lock.json')"
    )
} else {
    @()
}

Invoke-ProviderDotNet -Arguments (@(
    'restore',
    $script:ProviderProject,
    '--configfile', $script:ProviderNuGetConfig
) + $lockArguments + $providerRidLockArguments + @(
    '-p:RestoreFallbackFolders=',
    '-p:RestoreAdditionalProjectFallbackFolders=',
    "-p:ProviderArtifactsRoot=$($state.Layout.ArtifactsRoot)"
)) -ToolchainState $state

foreach ($projectName in @(
        'UnityResDB.UnityYamlProvider.Harness',
        'UnityResDB.UnityYamlProvider.Poc')) {
    $assetsPath = Join-Path $state.Layout.ArtifactsRoot "obj\$projectName\project.assets.json"
    Assert-ProviderRestoreIsolation -AssetsPath $assetsPath -ToolchainState $state
}
Write-Host "Unity YAML Provider restore complete. Packages: $($state.Layout.PackagesRoot)"
