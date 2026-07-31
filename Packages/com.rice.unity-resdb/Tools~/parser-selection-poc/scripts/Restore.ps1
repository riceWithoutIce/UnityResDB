[CmdletBinding()]
param(
    [switch] $Initial,
    [string] $ProjectRoot
)

. (Join-Path $PSScriptRoot 'ParserSelection.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ParserSelectionProject -ProjectRoot $ProjectRoot
}

$state = Initialize-ParserSelectionToolchain
$lockArguments = if ($Initial) {
    @('--force-evaluate', '-p:RestoreLockedMode=false')
} else {
    @('--locked-mode')
}

Invoke-ParserSelectionDotNet -Arguments (@(
    'restore',
    $script:ParserSelectionProject,
    '--runtime', 'win-x64',
    '--configfile', $script:ParserSelectionNuGetConfig
) + $lockArguments + @(
    '-p:RestoreFallbackFolders=',
    '-p:RestoreAdditionalProjectFallbackFolders=',
    "-p:ParserSelectionArtifactsRoot=$($state.Layout.ArtifactsRoot)"
)) -ToolchainState $state

$assetsPath = Join-Path $state.Layout.ArtifactsRoot (
    'obj\UnityResDB.ParserSelection.Poc\project.assets.json')
Assert-ParserSelectionRestoreIsolation -AssetsPath $assetsPath -ToolchainState $state
Write-Host "Parser selection restore complete. Packages: $($state.Layout.PackagesRoot)"
