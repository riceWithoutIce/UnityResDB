[CmdletBinding()]
param(
    [switch] $Initial,
    [string] $ProjectRoot
)

. (Join-Path $PSScriptRoot 'StableReader.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-StableReaderProject -ProjectRoot $ProjectRoot
}

$state = Initialize-StableReaderToolchain
$lockArguments = if ($Initial) {
    @('--force-evaluate', '-p:RestoreLockedMode=false')
} else {
    @('--locked-mode')
}

Invoke-StableReaderDotNet -Arguments (@(
    'restore',
    $script:StableReaderHarnessProject,
    '--runtime', 'win-x64',
    '--configfile', $script:StableReaderNuGetConfig
) + $lockArguments + @(
    '-p:RestoreFallbackFolders=',
    '-p:RestoreAdditionalProjectFallbackFolders=',
    "-p:StableReaderArtifactsRoot=$($state.Layout.ArtifactsRoot)"
)) -ToolchainState $state

foreach ($projectName in @(
    'UnityResDB.StableReader.Poc',
    'UnityResDB.StableReader.Harness')) {
    $assetsPath = Join-Path $state.Layout.ArtifactsRoot (
        "obj\$projectName\project.assets.json")
    Assert-StableReaderRestoreIsolation -AssetsPath $assetsPath -ToolchainState $state
}
Write-Host "Stable Reader restore complete. Packages: $($state.Layout.PackagesRoot)"
