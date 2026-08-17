Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:ProviderToolRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$script:ProviderRepositoryRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $script:ProviderToolRoot '..\..\..\..'))
$script:ProviderProjectRoot = Join-Path $script:ProviderRepositoryRoot 'FixtureProject'
$script:ProviderRuntimeProject = Join-Path $script:ProviderToolRoot (
    'src\UnityResDB.UnityYamlProvider.Poc\UnityResDB.UnityYamlProvider.Poc.csproj')
$script:ProviderHarnessProject = Join-Path $script:ProviderToolRoot (
    'src\UnityResDB.UnityYamlProvider.Harness\UnityResDB.UnityYamlProvider.Harness.csproj')
$script:ProviderProject = $script:ProviderHarnessProject
$script:ProviderNuGetConfig = Join-Path $script:ProviderToolRoot 'NuGet.config'
$script:ProviderExpectedSdk = '10.0.300'

function Set-ProviderProject {
    param([Parameter(Mandatory = $true)][string] $ProjectRoot)

    if ([string]::IsNullOrWhiteSpace($ProjectRoot)) {
        throw 'ProjectRoot is required.'
    }

    $fullRoot = [System.IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\', '/')
    foreach ($directory in @('Assets', 'Packages', 'ProjectSettings')) {
        if (-not (Test-Path -LiteralPath (Join-Path $fullRoot $directory) -PathType Container)) {
            throw "ProjectRoot is not a Unity project. Missing: $directory"
        }
    }

    $script:ProviderProjectRoot = $fullRoot
}

function Get-ProviderLayout {
    $generatedRoot = Join-Path $script:ProviderProjectRoot 'Library\ResDB'
    $pocRoot = Join-Path $generatedRoot 'poc\unity-yaml-provider-v1'
    $reportsRoot = Join-Path $generatedRoot 'reports\unity-yaml-provider-v1'
    return [pscustomobject]@{
        GeneratedRoot = $generatedRoot
        PocRoot = $pocRoot
        ReportsRoot = $reportsRoot
        ToolchainRoot = Join-Path $pocRoot 'toolchain'
        PackagesRoot = Join-Path $pocRoot 'toolchain\packages'
        ArtifactsRoot = Join-Path $pocRoot 'artifacts'
        RuntimeRoot = Join-Path $pocRoot 'runtime\win-x64'
        TempRoot = Join-Path $pocRoot 'temp'
        LogsRoot = Join-Path $pocRoot 'logs'
    }
}

function Assert-ProviderOwnedPath {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [switch] $AllowRoot
    )

    $layout = Get-ProviderLayout
    $fullPath = [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
    foreach ($root in @($layout.PocRoot, $layout.ReportsRoot)) {
        $fullRoot = [System.IO.Path]::GetFullPath($root).TrimEnd('\', '/')
        if (($AllowRoot -and [string]::Equals(
                $fullPath,
                $fullRoot,
                [System.StringComparison]::OrdinalIgnoreCase)) -or
            $fullPath.StartsWith(
                $fullRoot + [System.IO.Path]::DirectorySeparatorChar,
                [System.StringComparison]::OrdinalIgnoreCase)) {
            return $fullPath
        }
    }

    throw "Path escapes Unity YAML Provider POC ownership: $fullPath"
}

function Assert-ProviderNoReparseBoundary {
    param([Parameter(Mandatory = $true)][string] $Path)

    $layout = Get-ProviderLayout
    $generatedRoot = [System.IO.Path]::GetFullPath($layout.GeneratedRoot).TrimEnd('\', '/')
    $fullPath = [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
    if (-not $fullPath.StartsWith(
        $generatedRoot + [System.IO.Path]::DirectorySeparatorChar,
        [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Path escapes selected project Library/ResDB: $fullPath"
    }

    $current = $generatedRoot
    $relative = $fullPath.Substring($generatedRoot.Length).TrimStart('\', '/')
    foreach ($segment in $relative.Split(@('\', '/'), [System.StringSplitOptions]::RemoveEmptyEntries)) {
        $current = Join-Path $current $segment
        if (Test-Path -LiteralPath $current) {
            $item = Get-Item -LiteralPath $current -Force
            if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw "Provider POC path crosses a reparse point: $current"
            }
        }
    }
}

function Remove-ProviderOwnedDirectory {
    param([Parameter(Mandatory = $true)][string] $Path)

    $safePath = Assert-ProviderOwnedPath -Path $Path -AllowRoot
    Assert-ProviderNoReparseBoundary -Path $safePath
    if (Test-Path -LiteralPath $safePath) {
        Remove-Item -LiteralPath $safePath -Recurse -Force
    }
}

function Initialize-ProviderToolchain {
    $layout = Get-ProviderLayout
    $environment = [ordered]@{
        DOTNET_CLI_HOME = Join-Path $layout.ToolchainRoot 'dotnet-home'
        DOTNET_NOLOGO = '1'
        DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
        DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        NUGET_PACKAGES = $layout.PackagesRoot
        NUGET_HTTP_CACHE_PATH = Join-Path $layout.ToolchainRoot 'http-cache'
        NUGET_PLUGINS_CACHE_PATH = Join-Path $layout.ToolchainRoot 'plugins-cache'
        TEMP = $layout.TempRoot
        TMP = $layout.TempRoot
        UNITY_YAML_PROVIDER_ARTIFACTS_ROOT = $layout.ArtifactsRoot
        STABLE_READER_ARTIFACTS_ROOT = Join-Path $layout.ArtifactsRoot 'stable-reader'
    }

    foreach ($directory in @(
        $layout.PocRoot,
        $layout.ReportsRoot,
        $layout.RuntimeRoot,
        $layout.LogsRoot,
        $environment.DOTNET_CLI_HOME,
        $environment.NUGET_PACKAGES,
        $environment.NUGET_HTTP_CACHE_PATH,
        $environment.NUGET_PLUGINS_CACHE_PATH,
        $environment.TEMP,
        $environment.UNITY_YAML_PROVIDER_ARTIFACTS_ROOT,
        $environment.STABLE_READER_ARTIFACTS_ROOT)) {
        $safeDirectory = Assert-ProviderOwnedPath -Path $directory -AllowRoot
        New-Item -ItemType Directory -Force -Path $safeDirectory | Out-Null
    }

    return [pscustomobject]@{
        Layout = $layout
        Environment = $environment
    }
}

function Invoke-ProviderDotNet {
    param(
        [Parameter(Mandatory = $true)][string[]] $Arguments,
        [Parameter(Mandatory = $true)] $ToolchainState
    )

    $previousEnvironment = @{}
    $pushedLocation = $false
    $exitCode = 1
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

        Push-Location -LiteralPath $script:ProviderToolRoot
        $pushedLocation = $true
        $actualSdk = (& dotnet --version)
        if ($LASTEXITCODE -ne 0 -or $actualSdk.Trim() -ne $script:ProviderExpectedSdk) {
            throw "Provider POC requires .NET SDK $script:ProviderExpectedSdk; selected '$actualSdk'."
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

function Normalize-ProviderProcessPathEnvironment {
    $target = [System.EnvironmentVariableTarget]::Process
    $variables = [System.Environment]::GetEnvironmentVariables($target)
    $pathKeys = @($variables.Keys | Where-Object {
        [string]::Equals(
            [string]$_,
            'Path',
            [System.StringComparison]::OrdinalIgnoreCase)
    })
    if ($pathKeys.Count -le 1) {
        return
    }

    $pathValue = $null
    foreach ($key in $pathKeys) {
        if ([string]::Equals(
            [string]$key,
            'Path',
            [System.StringComparison]::Ordinal)) {
            $pathValue = [string]$variables[$key]
            break
        }
    }
    if ([string]::IsNullOrWhiteSpace($pathValue)) {
        $pathValue = [string]$variables[$pathKeys[0]]
    }

    foreach ($key in $pathKeys) {
        [System.Environment]::SetEnvironmentVariable(
            [string]$key,
            $null,
            $target)
    }
    [System.Environment]::SetEnvironmentVariable('Path', $pathValue, $target)
}

function Assert-ProviderRestoreIsolation {
    param(
        [Parameter(Mandatory = $true)][string] $AssetsPath,
        [Parameter(Mandatory = $true)] $ToolchainState
    )

    if (-not (Test-Path -LiteralPath $AssetsPath -PathType Leaf)) {
        throw "Restore assets file is missing: $AssetsPath"
    }

    $assets = Get-Content -LiteralPath $AssetsPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $packageFolders = [System.Collections.Generic.List[string]]::new()
    foreach ($property in $assets.packageFolders.PSObject.Properties) {
        $packageFolders.Add([string]$property.Name)
    }
    $expectedPackages = [System.IO.Path]::GetFullPath(
        $ToolchainState.Layout.PackagesRoot).TrimEnd('\', '/')
    if ($packageFolders.Count -ne 1 -or
        -not [string]::Equals(
            [System.IO.Path]::GetFullPath($packageFolders[0]).TrimEnd('\', '/'),
            $expectedPackages,
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Restore used a package folder outside the project-local cache: $($packageFolders -join '; ')"
    }

    $sourcesProperty = $assets.project.restore.PSObject.Properties['sources']
    $sources = [System.Collections.Generic.List[string]]::new()
    if ($null -ne $sourcesProperty) {
        foreach ($property in $sourcesProperty.Value.PSObject.Properties) {
            $sources.Add([string]$property.Name)
        }
    }
    if ($sources.Count -ne 1 -or
        -not [string]::Equals(
            $sources[0].TrimEnd('/'),
            'https://api.nuget.org/v3/index.json',
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Restore used an unexpected package source: $($sources -join '; ')"
    }

    $librariesProperty = $assets.PSObject.Properties['libraries']
    $packageLibraries = [System.Collections.Generic.List[string]]::new()
    if ($null -ne $librariesProperty) {
        foreach ($property in $librariesProperty.Value.PSObject.Properties) {
            if ([string]::Equals(
                    [string]$property.Value.type,
                    'package',
                    [System.StringComparison]::OrdinalIgnoreCase)) {
                $packageLibraries.Add([string]$property.Name)
            }
        }
    }
    if ($packageLibraries.Count -ne 1 -or
        -not [string]::Equals(
            $packageLibraries[0],
            'YamlDotNet/18.1.0',
            [System.StringComparison]::Ordinal)) {
        throw "Restore used unexpected package libraries: $($packageLibraries -join '; ')"
    }
}
