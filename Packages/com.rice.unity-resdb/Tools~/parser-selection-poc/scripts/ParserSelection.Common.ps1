Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:ParserSelectionToolRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$script:ParserSelectionRepositoryRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $script:ParserSelectionToolRoot '..\..\..\..'))
$script:ParserSelectionProjectRoot = Join-Path $script:ParserSelectionRepositoryRoot 'FixtureProject'
$script:ParserSelectionProject = Join-Path $script:ParserSelectionToolRoot (
    'src\UnityResDB.ParserSelection.Poc\UnityResDB.ParserSelection.Poc.csproj')
$script:ParserSelectionNuGetConfig = Join-Path $script:ParserSelectionToolRoot 'NuGet.config'
$script:ParserSelectionExpectedSdk = '10.0.300'

function Set-ParserSelectionProject {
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

    $script:ParserSelectionProjectRoot = $fullRoot
}

function Get-ParserSelectionLayout {
    $generatedRoot = Join-Path $script:ParserSelectionProjectRoot 'Library\ResDB'
    $pocRoot = Join-Path $generatedRoot 'poc\parser-selection-v1'
    $reportsRoot = Join-Path $generatedRoot 'reports\parser-selection-v1'
    return [pscustomobject]@{
        GeneratedRoot = $generatedRoot
        PocRoot = $pocRoot
        ReportsRoot = $reportsRoot
        ToolchainRoot = Join-Path $pocRoot 'toolchain'
        PackagesRoot = Join-Path $pocRoot 'toolchain\packages'
        ArtifactsRoot = Join-Path $pocRoot 'artifacts'
        RuntimeRoot = Join-Path $pocRoot 'runtime\win-x64'
        FixturesRoot = Join-Path $pocRoot 'fixtures'
        TempRoot = Join-Path $pocRoot 'temp'
    }
}

function Assert-ParserSelectionOwnedPath {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [switch] $AllowRoot
    )

    $layout = Get-ParserSelectionLayout
    $fullPath = [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
    $comparison = [System.StringComparison]::OrdinalIgnoreCase
    foreach ($root in @($layout.PocRoot, $layout.ReportsRoot)) {
        $fullRoot = [System.IO.Path]::GetFullPath($root).TrimEnd('\', '/')
        if (($AllowRoot -and [string]::Equals($fullPath, $fullRoot, $comparison)) -or
            $fullPath.StartsWith(
                $fullRoot + [System.IO.Path]::DirectorySeparatorChar,
                $comparison)) {
            return $fullPath
        }
    }

    throw "Path escapes Parser selection POC ownership: $fullPath"
}

function Assert-ParserSelectionNoReparseBoundary {
    param([Parameter(Mandatory = $true)][string] $Path)

    $layout = Get-ParserSelectionLayout
    $generatedRoot = [System.IO.Path]::GetFullPath($layout.GeneratedRoot).TrimEnd('\', '/')
    $fullPath = [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
    $comparison = [System.StringComparison]::OrdinalIgnoreCase
    if (-not ($fullPath.StartsWith(
        $generatedRoot + [System.IO.Path]::DirectorySeparatorChar,
        $comparison))) {
        throw "Path escapes the selected project Library/ResDB: $fullPath"
    }

    $current = $generatedRoot
    $relative = $fullPath.Substring($generatedRoot.Length).TrimStart('\', '/')
    foreach ($segment in $relative.Split(@('\', '/'), [System.StringSplitOptions]::RemoveEmptyEntries)) {
        $current = Join-Path $current $segment
        if (Test-Path -LiteralPath $current) {
            $item = Get-Item -LiteralPath $current -Force
            if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw "Parser selection path crosses a reparse point: $current"
            }
        }
    }
}

function Remove-ParserSelectionOwnedDirectory {
    param([Parameter(Mandatory = $true)][string] $Path)

    $safePath = Assert-ParserSelectionOwnedPath -Path $Path -AllowRoot
    Assert-ParserSelectionNoReparseBoundary -Path $safePath
    if (Test-Path -LiteralPath $safePath) {
        Remove-Item -LiteralPath $safePath -Recurse -Force
    }
}

function Initialize-ParserSelectionToolchain {
    $layout = Get-ParserSelectionLayout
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
        PARSER_SELECTION_ARTIFACTS_ROOT = $layout.ArtifactsRoot
    }

    foreach ($directory in @(
        $layout.PocRoot,
        $layout.ReportsRoot,
        $layout.RuntimeRoot,
        $layout.FixturesRoot,
        $environment.DOTNET_CLI_HOME,
        $environment.NUGET_PACKAGES,
        $environment.NUGET_HTTP_CACHE_PATH,
        $environment.NUGET_PLUGINS_CACHE_PATH,
        $environment.TEMP,
        $environment.PARSER_SELECTION_ARTIFACTS_ROOT)) {
        $safeDirectory = Assert-ParserSelectionOwnedPath -Path $directory -AllowRoot
        New-Item -ItemType Directory -Force -Path $safeDirectory | Out-Null
    }

    return [pscustomobject]@{
        Layout = $layout
        Environment = $environment
    }
}

function Invoke-ParserSelectionDotNet {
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

        Push-Location -LiteralPath $script:ParserSelectionToolRoot
        $pushedLocation = $true
        $actualSdk = (& dotnet --version)
        if ($LASTEXITCODE -ne 0 -or
            -not [string]::Equals(
                $actualSdk.Trim(),
                $script:ParserSelectionExpectedSdk,
                [System.StringComparison]::Ordinal)) {
            throw "Parser selection POC requires .NET SDK $script:ParserSelectionExpectedSdk; selected '$actualSdk'."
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

function Assert-ParserSelectionRestoreIsolation {
    param(
        [Parameter(Mandatory = $true)][string] $AssetsPath,
        [Parameter(Mandatory = $true)] $ToolchainState
    )

    if (-not (Test-Path -LiteralPath $AssetsPath -PathType Leaf)) {
        throw "Restore assets file is missing: $AssetsPath"
    }

    $assets = Get-Content -LiteralPath $AssetsPath -Raw -Encoding UTF8 | ConvertFrom-Json
    [string[]] $packageFolders = @($assets.packageFolders.PSObject.Properties.Name)
    $expectedPackages = [System.IO.Path]::GetFullPath(
        $ToolchainState.Layout.PackagesRoot).TrimEnd('\', '/')
    if ($packageFolders.Length -ne 1 -or
        -not [string]::Equals(
            [System.IO.Path]::GetFullPath($packageFolders[0]).TrimEnd('\', '/'),
            $expectedPackages,
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Restore used a package folder outside the project-local cache: $($packageFolders -join '; ')"
    }

    [string[]] $sources = @($assets.project.restore.sources.PSObject.Properties.Name)
    if ($sources.Length -ne 1 -or
        -not [string]::Equals(
            $sources[0].TrimEnd('/'),
            'https://api.nuget.org/v3/index.json',
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Restore used an unexpected source: $($sources -join '; ')"
    }
}
