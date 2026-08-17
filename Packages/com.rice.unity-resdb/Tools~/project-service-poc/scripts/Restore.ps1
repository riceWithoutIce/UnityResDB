[CmdletBinding()]
param(
    [switch] $Initial,
    [string] $ProjectRoot
)

. (Join-Path $PSScriptRoot 'ProjectService.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ProjectServiceProject -ProjectRoot $ProjectRoot
}

$state = Initialize-ProjectServiceToolchain
$lockArguments = if ($Initial) {
    @('--force-evaluate', '-p:RestoreLockedMode=false')
} else {
    @('--locked-mode')
}
Invoke-ProjectServiceDotNet -Arguments (@(
    'restore',
    $script:ProjectServiceProject,
    '--runtime', 'win-x64',
    '--configfile', $script:ProjectServiceNuGetConfig
) + $lockArguments + @(
    '-p:RestoreFallbackFolders=',
    '-p:RestoreAdditionalProjectFallbackFolders=',
    '-p:ResDBValidationHarness=true',
    "-p:ProjectServiceArtifactsRoot=$($state.Layout.ArtifactsRoot)"
)) -ToolchainState $state

Assert-ProjectServiceRestoreIsolation `
    -AssetsPath (Join-Path $state.Layout.ArtifactsRoot (
        'obj\UnityResDB.ProjectService.Poc\project.assets.json')) `
    -ToolchainState $state

Write-Host "Project Service restore complete. Packages: $($state.Layout.PackagesRoot)"
