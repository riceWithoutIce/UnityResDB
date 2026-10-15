[CmdletBinding()]
param(
    [switch] $Initial,
    [switch] $Offline,
    [string] $ProjectRoot,
    [string] $GeneratedRoot
)

. (Join-Path $PSScriptRoot 'Toolchain.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($GeneratedRoot)) {
    Set-ResDBGeneratedRoot -GeneratedRoot $GeneratedRoot
}
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ResDBUnityProject -ProjectRoot $ProjectRoot
}

$flavor = if ($Offline) { 'offline' } else { 'online' }
$state = Initialize-ResDBToolchain -Flavor $flavor
$config = $script:ResDBOnlineConfig

if ($Offline) {
    $feed = Assert-ResDBGeneratedPath -Path (
        (Join-Path $script:ResDBGeneratedRoot 'toolchain\offline-feed'))
    if (-not (Test-Path -LiteralPath $feed)) {
        throw 'Offline feed is missing. Run Restore.ps1 -Initial online first.'
    }

    Remove-ResDBGeneratedDirectory -Path $state.PackagesRoot
    Remove-ResDBGeneratedDirectory -Path $state.ArtifactsRoot
    $state = Initialize-ResDBToolchain -Flavor $flavor
    $config = Write-ResDBOfflineConfig -FeedPath $feed
}

$lockArguments = if ($Initial -and -not $Offline) {
    @('--force-evaluate', '-p:RestoreLockedMode=false')
} else {
    @('--locked-mode')
}

Invoke-ResDBDotNet -Arguments (@(
    'restore',
    $script:ResDBTestsProject,
    '--configfile', $config
) + $lockArguments + @(
    '-p:RestoreFallbackFolders=',
    '-p:RestoreAdditionalProjectFallbackFolders=',
    "-p:ResDBArtifactsRoot=$($state.ArtifactsRoot)"
)) -ToolchainState $state

$state.Environment.FACT_AGGREGATOR_PROVIDER_LOCK_FILE = $state.ProviderRuntimeLockFile
Invoke-ResDBDotNet -Arguments (@(
    'restore',
    $script:ResDBSidecarProject,
    '--runtime', 'win-x64',
    '--configfile', $config
) + $lockArguments + @(
    '-p:RestoreFallbackFolders=',
    '-p:RestoreAdditionalProjectFallbackFolders=',
    "-p:ResDBArtifactsRoot=$($state.ArtifactsRoot)"
)) -ToolchainState $state

if ($Offline) {
    foreach ($projectName in @('UnityResDB.Sidecar.Tests', 'UnityResDB.Sidecar')) {
        Assert-ResDBOfflineAssets `
            -AssetsPath (Join-Path $state.ArtifactsRoot "obj\$projectName\project.assets.json") `
            -ToolchainState $state `
            -FeedPath $feed
    }
}

if (-not $Offline) {
    $feed = Assert-ResDBGeneratedPath -Path (
        (Join-Path $script:ResDBGeneratedRoot 'toolchain\offline-feed'))
    Remove-ResDBGeneratedDirectory -Path $feed
    New-Item -ItemType Directory -Force -Path $feed | Out-Null
    $packages = Get-ChildItem -LiteralPath $state.PackagesRoot -Recurse -File -Filter '*.nupkg'
    if ($packages.Count -eq 0) {
        throw 'Online restore produced no cached .nupkg files for the offline feed.'
    }

    foreach ($package in $packages) {
        Copy-Item -LiteralPath $package.FullName -Destination (
            Join-Path $feed $package.Name) -Force
    }
}

Write-Host "Restore complete ($flavor). Packages: $($state.PackagesRoot)"
