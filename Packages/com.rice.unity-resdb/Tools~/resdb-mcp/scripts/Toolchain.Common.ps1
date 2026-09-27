Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:ResDBToolRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$script:ResDBRepositoryRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $script:ResDBToolRoot '..\..\..\..'))
$script:ResDBUnityProject = Join-Path $script:ResDBRepositoryRoot 'FixtureProject'
$script:ResDBGeneratedRoot = Join-Path $script:ResDBUnityProject 'Library\ResDB'
$script:ResDBSidecarProject = Join-Path $script:ResDBToolRoot 'src\UnityResDB.Sidecar\UnityResDB.Sidecar.csproj'
$script:ResDBTestsProject = Join-Path $script:ResDBToolRoot 'tests\UnityResDB.Sidecar.Tests\UnityResDB.Sidecar.Tests.csproj'
$script:ResDBOnlineConfig = Join-Path $script:ResDBToolRoot 'NuGet.config'
$script:ResDBExpectedSdkVersion = '10.0.300'

function Assert-ResDBCompatibleHost {
    $framework = [System.Runtime.InteropServices.RuntimeInformation]::FrameworkDescription
    if ($PSVersionTable.PSEdition -ne 'Core' -or
        $framework -notmatch '^\.NET 10(?:\.|$)') {
        throw "resdb_incompatible_host: Runtime inspection requires PowerShell Core on .NET 10; selected '$($PSVersionTable.PSEdition) $($PSVersionTable.PSVersion) / $framework'."
    }
}

function Get-ResDBHostExecutable {
    $path = (Get-Process -Id $PID -ErrorAction Stop).Path
    if ([string]::IsNullOrWhiteSpace($path) -or
        -not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw 'resdb_host_identity_unavailable: Current PowerShell executable could not be resolved.'
    }

    return [System.IO.Path]::GetFullPath($path)
}

function Invoke-ResDBIsolatedScript {
    param(
        [Parameter(Mandatory = $true)][string] $ScriptPath,
        [Parameter(Mandatory = $true)][string[]] $Arguments
    )

    Assert-ResDBCompatibleHost
    $hostExecutable = Get-ResDBHostExecutable
    & $hostExecutable -NoLogo -NoProfile -NonInteractive -File $ScriptPath @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Isolated script failed with exit code $($LASTEXITCODE): $ScriptPath"
    }
}

function Assert-ResDBNoReparsePoint {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [Parameter(Mandatory = $true)][string] $Label
    )

    $item = Get-Item -LiteralPath $Path -Force -ErrorAction Stop
    if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "$Label must not be a reparse point."
    }
}

function Get-ResDBActiveRuntimeRoot {
    param([Parameter(Mandatory = $true)][string] $RuntimeBase)

    $pointerPath = Join-Path $RuntimeBase 'active-runtime.json'
    if (-not (Test-Path -LiteralPath $pointerPath -PathType Leaf)) {
        return $null
    }

    $pointer = Get-Content -LiteralPath $pointerPath -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($null -eq $pointer -or
        [string]::IsNullOrWhiteSpace([string]$pointer.runtime_directory)) {
        throw 'resdb_active_pointer_invalid: Active Runtime pointer is malformed.'
    }

    $runtimeRoot = [System.IO.Path]::GetFullPath($RuntimeBase).TrimEnd('\', '/')
    $active = [System.IO.Path]::GetFullPath((Join-Path $runtimeRoot (
        ([string]$pointer.runtime_directory).Replace('/', '\')))).TrimEnd('\', '/')
    if (-not $active.StartsWith(
            $runtimeRoot + [System.IO.Path]::DirectorySeparatorChar,
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw 'resdb_active_pointer_escape: Active Runtime pointer escapes the Runtime root.'
    }

    return $active
}

function Remove-ResDBOwnedReleaseAttempt {
    param(
        [Parameter(Mandatory = $true)][string] $RuntimeRoot,
        [Parameter(Mandatory = $true)][string] $RuntimeBase,
        [Parameter(Mandatory = $true)][bool] $DidCreate
    )

    if (-not $DidCreate -or -not (Test-Path -LiteralPath $RuntimeRoot)) {
        return
    }

    $base = [System.IO.Path]::GetFullPath($RuntimeBase).TrimEnd('\', '/')
    $candidate = [System.IO.Path]::GetFullPath($RuntimeRoot).TrimEnd('\', '/')
    $releasePrefix = $base + [System.IO.Path]::DirectorySeparatorChar + 'releases' +
        [System.IO.Path]::DirectorySeparatorChar
    if (-not $candidate.StartsWith($releasePrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw 'resdb_release_cleanup_unowned: Attempt release is outside the immutable releases root.'
    }

    $relative = $candidate.Substring($releasePrefix.Length)
    $segments = $relative -split '[\\/]'
    if ($segments.Count -lt 2 -or [string]::IsNullOrWhiteSpace($segments[0])) {
        throw 'resdb_release_cleanup_ambiguous: Attempt release has no owned release parent.'
    }
    $attemptParent = [System.IO.Path]::GetFullPath((Join-Path (Join-Path $base 'releases') $segments[0])).TrimEnd('\', '/')

    Assert-ResDBNoReparsePoint -Path $base -Label 'Runtime base'
    Assert-ResDBNoReparsePoint -Path (Join-Path $base 'releases') -Label 'Runtime releases root'
    Assert-ResDBNoReparsePoint -Path (Split-Path -Parent $candidate) -Label 'Attempt release root'
    Assert-ResDBNoReparsePoint -Path $candidate -Label 'Attempt Runtime release'
    Assert-ResDBNoReparsePoint -Path $attemptParent -Label 'Attempt release parent'
    $active = Get-ResDBActiveRuntimeRoot -RuntimeBase $base
    if ($null -ne $active -and [string]::Equals(
            $active,
            $candidate,
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw 'resdb_release_cleanup_active: Attempt release is active and cannot be removed.'
    }

    Remove-Item -LiteralPath $candidate -Recurse -Force -ErrorAction Stop

    $parent = [System.IO.Path]::GetFullPath((Split-Path -Parent $candidate)).TrimEnd('\', '/')
    while (-not [string]::Equals($parent, $attemptParent, [System.StringComparison]::OrdinalIgnoreCase)) {
        Assert-ResDBNoReparsePoint -Path $parent -Label 'Attempt release intermediate parent'
        if (@(Get-ChildItem -LiteralPath $parent -Force -ErrorAction Stop).Count -ne 0) { return }
        Remove-Item -LiteralPath $parent -Force -ErrorAction Stop
        $parent = [System.IO.Path]::GetFullPath((Split-Path -Parent $parent)).TrimEnd('\', '/')
    }
    if (Test-Path -LiteralPath $attemptParent -PathType Container) {
        Assert-ResDBNoReparsePoint -Path $attemptParent -Label 'Attempt release parent'
        if (@(Get-ChildItem -LiteralPath $attemptParent -Force -ErrorAction Stop).Count -eq 0) {
            Remove-Item -LiteralPath $attemptParent -Force -ErrorAction Stop
        }
    }
}

function Set-ResDBUnityProject {
    param([Parameter(Mandatory = $true)][string] $ProjectRoot)

    if ([string]::IsNullOrWhiteSpace($ProjectRoot)) {
        throw 'ProjectRoot is required.'
    }

    $fullProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\', '/')
    foreach ($directory in @('Assets', 'Packages', 'ProjectSettings')) {
        if (-not (Test-Path -LiteralPath (
            Join-Path $fullProjectRoot $directory) -PathType Container)) {
            throw "ProjectRoot is not a Unity project. Missing: $directory"
        }
    }

    $script:ResDBUnityProject = $fullProjectRoot
    $script:ResDBGeneratedRoot = Join-Path $fullProjectRoot 'Library\ResDB'
}

function Assert-ResDBGeneratedPath {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Path,
        [switch] $AllowRoot
    )

    $fullRoot = [System.IO.Path]::GetFullPath($script:ResDBGeneratedRoot).TrimEnd('\', '/')
    $fullPath = [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
    $comparison = [System.StringComparison]::OrdinalIgnoreCase
    if (($AllowRoot -and [string]::Equals($fullPath, $fullRoot, $comparison)) -or
        $fullPath.StartsWith($fullRoot + [System.IO.Path]::DirectorySeparatorChar, $comparison)) {
        return $fullPath
    }

    throw "Generated path escapes the selected project Library/ResDB: $fullPath"
}

function Remove-ResDBGeneratedDirectory {
    param([Parameter(Mandatory = $true)][string] $Path)

    $fullPath = Assert-ResDBGeneratedPath -Path $Path
    if (Test-Path -LiteralPath $fullPath) {
        Remove-Item -LiteralPath $fullPath -Recurse -Force
    }
}

function Initialize-ResDBToolchain {
    param([ValidateSet('online', 'offline')][string] $Flavor = 'online')

    $toolchainRoot = Assert-ResDBGeneratedPath -Path (Join-Path $script:ResDBGeneratedRoot 'toolchain')
    $packagesRoot = if ($Flavor -eq 'offline') {
        Join-Path $toolchainRoot 'offline-packages'
    } else {
        Join-Path $toolchainRoot 'packages'
    }
    $artifactsRoot = Assert-ResDBGeneratedPath -Path (
        Join-Path $script:ResDBGeneratedRoot ("artifacts\" + $Flavor))
    $tempRoot = Join-Path $toolchainRoot ("temp\" + $Flavor)

    $environment = [ordered]@{
        DOTNET_CLI_HOME = Join-Path $toolchainRoot 'dotnet-home'
        DOTNET_NOLOGO = '1'
        DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
        DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        NUGET_PACKAGES = $packagesRoot
        NUGET_HTTP_CACHE_PATH = Join-Path $toolchainRoot 'http-cache'
        NUGET_PLUGINS_CACHE_PATH = Join-Path $toolchainRoot 'plugins-cache'
        TEMP = $tempRoot
        TMP = $tempRoot
        RESDB_ARTIFACTS_ROOT = $artifactsRoot
        STABLE_READER_ARTIFACTS_ROOT = Join-Path $artifactsRoot 'stable-reader'
        UNITY_YAML_PROVIDER_ARTIFACTS_ROOT = Join-Path $artifactsRoot 'provider'
        FACT_AGGREGATOR_ARTIFACTS_ROOT = Join-Path $artifactsRoot 'aggregator'
        PROJECT_SERVICE_ARTIFACTS_ROOT = Join-Path $artifactsRoot 'project-service'
        FACT_AGGREGATOR_PROVIDER_LOCK_FILE = [System.IO.Path]::GetFullPath(
            (Join-Path $script:ResDBToolRoot (
                '..\unity-yaml-provider-poc\src\UnityResDB.UnityYamlProvider.Poc\packages.lock.json')))
    }

    foreach ($directory in @(
        $environment.DOTNET_CLI_HOME,
        $environment.NUGET_PACKAGES,
        $environment.NUGET_HTTP_CACHE_PATH,
        $environment.NUGET_PLUGINS_CACHE_PATH,
        $environment.TEMP,
        $environment.RESDB_ARTIFACTS_ROOT,
        $environment.STABLE_READER_ARTIFACTS_ROOT,
        $environment.UNITY_YAML_PROVIDER_ARTIFACTS_ROOT,
        $environment.FACT_AGGREGATOR_ARTIFACTS_ROOT,
        $environment.PROJECT_SERVICE_ARTIFACTS_ROOT)) {
        $safeDirectory = Assert-ResDBGeneratedPath -Path $directory
        New-Item -ItemType Directory -Force -Path $safeDirectory | Out-Null
    }

    return [pscustomobject]@{
        Flavor = $Flavor
        ToolchainRoot = $toolchainRoot
        PackagesRoot = $packagesRoot
        ArtifactsRoot = $artifactsRoot
        ProviderRuntimeLockFile = [System.IO.Path]::GetFullPath(
            (Join-Path $script:ResDBToolRoot (
                '..\fact-aggregator-poc\locks\UnityResDB.UnityYamlProvider.Poc.win-x64.packages.lock.json')))
        Environment = $environment
    }
}

function Invoke-ResDBDotNet {
    param(
        [Parameter(Mandatory = $true)][string[]] $Arguments,
        [Parameter(Mandatory = $true)] $ToolchainState
    )

    $previousEnvironment = @{}
    $pushedLocation = $false
    try {
        foreach ($name in $ToolchainState.Environment.Keys) {
            $previousEnvironment[$name] = [System.Environment]::GetEnvironmentVariable(
                $name,
                [System.EnvironmentVariableTarget]::Process)
            [System.Environment]::SetEnvironmentVariable(
                $name,
                [string]$ToolchainState.Environment[$name],
                [System.EnvironmentVariableTarget]::Process)
        }

        Push-Location -LiteralPath $script:ResDBToolRoot
        $pushedLocation = $true
        $actualSdkVersion = (& dotnet --version)
        if ($LASTEXITCODE -ne 0 -or
            -not [string]::Equals(
                $actualSdkVersion.Trim(),
                $script:ResDBExpectedSdkVersion,
                [System.StringComparison]::Ordinal)) {
            throw "Unity ResDB requires .NET SDK $script:ResDBExpectedSdkVersion; selected '$actualSdkVersion'."
        }

        & dotnet @Arguments
        $exitCode = $LASTEXITCODE
    } finally {
        if ($pushedLocation) {
            Pop-Location
        }

        foreach ($name in $previousEnvironment.Keys) {
            [System.Environment]::SetEnvironmentVariable(
                $name,
                $previousEnvironment[$name],
                [System.EnvironmentVariableTarget]::Process)
        }
    }

    if ($exitCode -ne 0) {
        throw "dotnet failed with exit code $exitCode."
    }
}

function Assert-ResDBOfflineAssets {
    param(
        [Parameter(Mandatory = $true)][string] $AssetsPath,
        [Parameter(Mandatory = $true)] $ToolchainState,
        [Parameter(Mandatory = $true)][string] $FeedPath
    )

    if (-not (Test-Path -LiteralPath $AssetsPath -PathType Leaf)) {
        throw "Offline restore assets file is missing: $AssetsPath"
    }

    $assets = Get-Content -LiteralPath $AssetsPath -Raw -Encoding UTF8 | ConvertFrom-Json
    [string[]] $packageFolders = @($assets.packageFolders.PSObject.Properties.Name)
    $expectedPackages = [System.IO.Path]::GetFullPath($ToolchainState.PackagesRoot).TrimEnd('\', '/')
    if ($packageFolders.Length -ne 1 -or
        -not [string]::Equals(
            [System.IO.Path]::GetFullPath($packageFolders[0]).TrimEnd('\', '/'),
            $expectedPackages,
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Offline restore used a package folder outside the fresh project-local cache: $($packageFolders -join '; ')"
    }

    [string[]] $sources = @($assets.project.restore.sources.PSObject.Properties.Name)
    $expectedFeed = [System.IO.Path]::GetFullPath($FeedPath).TrimEnd('\', '/')
    if ($sources.Length -ne 1 -or
        -not [string]::Equals(
            [System.IO.Path]::GetFullPath($sources[0]).TrimEnd('\', '/'),
            $expectedFeed,
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Offline restore used a source other than the project-local feed: $($sources -join '; ')"
    }

    $fallbackProperty = $assets.project.restore.PSObject.Properties['fallbackFolders']
    [string[]] $fallbackFolders = @()
    if ($null -ne $fallbackProperty) {
        $fallbackFolders = @($fallbackProperty.Value)
    }
    if ($fallbackFolders.Length -ne 0) {
        throw "Offline restore retained fallback package folders: $($fallbackFolders -join '; ')"
    }
}

function Write-ResDBOfflineConfig {
    param([Parameter(Mandatory = $true)][string] $FeedPath)

    $safeFeed = Assert-ResDBGeneratedPath -Path $FeedPath
    $configPath = Assert-ResDBGeneratedPath -Path (
        (Join-Path $script:ResDBGeneratedRoot 'toolchain\NuGet.offline.config'))
    $escapedFeed = [System.Security.SecurityElement]::Escape($safeFeed)
    $content = @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="resdb-offline" value="$escapedFeed" />
  </packageSources>
  <fallbackPackageFolders>
    <clear />
  </fallbackPackageFolders>
  <packageSourceMapping>
    <clear />
    <packageSource key="resdb-offline">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
"@
    [System.IO.File]::WriteAllText(
        $configPath,
        $content,
        [System.Text.UTF8Encoding]::new($false))
    return $configPath
}
