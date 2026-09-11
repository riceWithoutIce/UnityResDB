Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:ProjectServiceToolRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$script:ProjectServiceRepositoryRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $script:ProjectServiceToolRoot '..\..\..\..'))
$script:ProjectServiceProjectRoot = Join-Path $script:ProjectServiceRepositoryRoot 'FixtureProject'
$script:ProjectServiceProject = Join-Path $script:ProjectServiceToolRoot (
    'src\UnityResDB.ProjectService.Poc\UnityResDB.ProjectService.Poc.csproj')
$script:ProjectServiceNuGetConfig = Join-Path $script:ProjectServiceToolRoot 'NuGet.config'
$script:ProjectServiceExpectedSdk = '10.0.300'
$script:ValidationWorkspaceCommon = Join-Path $script:ProjectServiceToolRoot (
    '..\common\ValidationWorkspace.Common.ps1')
. $script:ValidationWorkspaceCommon

function Get-ProjectServiceValidationLockDigests {
    $relativePaths = @(
        'Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/packages.lock.json',
        'Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/packages.validation.lock.json',
        'Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/locks/UnityResDB.UnityYamlProvider.Poc.win-x64.packages.lock.json',
        'Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/packages.lock.json',
        'Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/packages.validation.lock.json',
        'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Harness/packages.lock.json',
        'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/packages.lock.json',
        'Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/src/UnityResDB.StableReader.Harness/packages.lock.json',
        'Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/src/UnityResDB.StableReader.Poc/packages.lock.json')
    $digests = [ordered]@{}
    foreach ($relativePath in $relativePaths) {
        $path = Join-Path $script:ProjectServiceRepositoryRoot $relativePath
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            throw "Required lock file is missing: $relativePath"
        }
        $digests[$relativePath] = (Get-FileHash `
            -LiteralPath $path `
            -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    return [pscustomobject]$digests
}

function Assert-ProjectServiceValidationDigestsEqual {
    param(
        [Parameter(Mandatory = $true)] $Expected,
        [Parameter(Mandatory = $true)] $Actual,
        [Parameter(Mandatory = $true)][string] $FailureCode
    )

    $expectedJson = $Expected | ConvertTo-Json -Depth 4 -Compress
    $actualJson = $Actual | ConvertTo-Json -Depth 4 -Compress
    if ($expectedJson -cne $actualJson) {
        throw $FailureCode
    }
}

function Get-ProjectServiceValidationSourceDigest {
    $roots = @(
        (Join-Path $script:ProjectServiceToolRoot '..\common'),
        $script:ProjectServiceToolRoot,
        (Join-Path $script:ProjectServiceToolRoot '..\stable-reader-poc'),
        (Join-Path $script:ProjectServiceToolRoot '..\unity-yaml-provider-poc'),
        (Join-Path $script:ProjectServiceToolRoot '..\fact-aggregator-poc'))
    $extensions = @(
        '.cs', '.csproj', '.props', '.targets', '.ps1', '.json', '.config', '.md')
    $entries = [System.Collections.Generic.List[string]]::new()
    foreach ($root in $roots) {
        foreach ($file in Get-ChildItem -LiteralPath $root -Recurse -File) {
            if ($file.Extension -notin $extensions -or
                $file.FullName.Contains(
                    [System.IO.Path]::DirectorySeparatorChar + 'artifacts' +
                    [System.IO.Path]::DirectorySeparatorChar,
                    [System.StringComparison]::OrdinalIgnoreCase)) {
                continue
            }
            $relative = [System.IO.Path]::GetRelativePath(
                $script:ProjectServiceRepositoryRoot,
                $file.FullName).Replace('\', '/')
            $digest = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).
                Hash.ToLowerInvariant()
            $entries.Add("$relative`0$digest")
        }
    }
    $canonical = ($entries | Sort-Object -Unique) -join "`n"
    $bytes = [Text.Encoding]::UTF8.GetBytes($canonical)
    return [Convert]::ToHexString(
        [Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
}

function New-ProjectServiceValidationToolchain {
    [CmdletBinding()]
    param(
        [string] $ValidationRoot,
        [Parameter(Mandatory = $true)][string] $RunId,
        [long] $MaximumWorkspaceBytes = 4294967296,
        [long] $ReservedBytes = 1073741824
    )

    $arguments = @{
        RepositoryRoot = $script:ProjectServiceRepositoryRoot
        Suite = 'project-service'
        RunId = $RunId
        MaximumWorkspaceBytes = $MaximumWorkspaceBytes
        ReservedBytes = $ReservedBytes
    }
    if ($PSBoundParameters.ContainsKey('ValidationRoot')) {
        $arguments.ValidationRoot = $ValidationRoot
    }
    $context = New-ValidationWorkspaceRun @arguments
    try {
        $layout = [pscustomobject]@{
            GeneratedRoot = $context.RunRoot
            PocRoot = $context.RunRoot
            ReportsRoot = $context.EvidenceRoot
            ToolchainRoot = $context.RootState.CacheRoot
            PackagesRoot = $context.RootState.PackagesRoot
            ArtifactsRoot = Join-Path $context.ArtifactsRoot 'project-service'
            RuntimeRoot = Join-Path $context.ArtifactsRoot 'runtime'
            TempRoot = $context.TempRoot
            LogsRoot = Join-Path $context.WorkRoot 'logs'
            WorkRoot = $context.WorkRoot
            OfflineFeedRoot = $context.RootState.OfflineFeedRoot
        }
        $environment = [ordered]@{
            DOTNET_CLI_HOME = Join-Path $context.TempRoot 'dotnet-home'
            DOTNET_NOLOGO = '1'
            DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
            DOTNET_CLI_TELEMETRY_OPTOUT = '1'
            MSBUILDDISABLENODEREUSE = '1'
            NUGET_PACKAGES = $context.RootState.PackagesRoot
            NUGET_HTTP_CACHE_PATH = $context.RootState.HttpCacheRoot
            NUGET_PLUGINS_CACHE_PATH = Join-Path $context.RootState.HttpCacheRoot 'plugins'
            TEMP = $context.TempRoot
            TMP = $context.TempRoot
            TMPDIR = $context.TempRoot
            UNITY_RESDB_VALIDATION_ROOT = $context.RootState.Root
            PROJECT_SERVICE_ARTIFACTS_ROOT = $layout.ArtifactsRoot
            STABLE_READER_ARTIFACTS_ROOT = Join-Path $context.ArtifactsRoot 'stable-reader'
            UNITY_YAML_PROVIDER_ARTIFACTS_ROOT = Join-Path $context.ArtifactsRoot 'provider'
            FACT_AGGREGATOR_ARTIFACTS_ROOT = Join-Path $context.ArtifactsRoot 'aggregator'
            FACT_AGGREGATOR_PROVIDER_LOCK_FILE = Join-Path $script:ProjectServiceToolRoot (
                '..\fact-aggregator-poc\locks\UnityResDB.UnityYamlProvider.Poc.win-x64.packages.lock.json')
        }
        foreach ($directory in @(
            $layout.ArtifactsRoot,
            $layout.RuntimeRoot,
            $layout.LogsRoot,
            $environment.DOTNET_CLI_HOME,
            $environment.NUGET_PLUGINS_CACHE_PATH,
            $environment.STABLE_READER_ARTIFACTS_ROOT,
            $environment.UNITY_YAML_PROVIDER_ARTIFACTS_ROOT,
            $environment.FACT_AGGREGATOR_ARTIFACTS_ROOT)) {
            if (-not (Test-ValidationPathDescendant `
                    -Path $directory `
                    -Root $context.RootState.Root)) {
                throw 'validation_workspace_toolchain_path_escape'
            }
            $null = New-Item -ItemType Directory -Force -Path $directory
            $null = Assert-ValidationNoReparsePath -Path $directory
        }
        return [pscustomobject]@{
            Context = $context
            Layout = $layout
            Environment = $environment
        }
    } catch {
        $toolchainError = $_
        try {
            Remove-ValidationWorkspaceRun `
                -RootState $context.RootState `
                -RunPath $context.RunRoot `
                -Suite $context.Suite `
                -RunId $context.RunId
        } catch {
            Write-Warning 'Incomplete validation toolchain allocation was preserved because cleanup was uncertain.'
        }
        throw $toolchainError
    }
}

function Invoke-ProjectServiceLockedRestore {
    param(
        [Parameter(Mandatory = $true)] $ToolchainState,
        [Parameter(Mandatory = $true)] $ExpectedLockDigests
    )

    $cacheLock = Enter-ValidationWorkspaceCacheLock `
        -RootState $ToolchainState.Context.RootState
    try {
        Invoke-ProjectServiceDotNet -Arguments @(
            'restore',
            $script:ProjectServiceProject,
            '--runtime', 'win-x64',
            '--configfile', $script:ProjectServiceNuGetConfig,
            '--locked-mode',
            '--disable-parallel',
            '-p:RestoreFallbackFolders=',
            '-p:RestoreAdditionalProjectFallbackFolders=',
            '-p:ResDBValidationHarness=true',
            '-p:BuildInParallel=false',
            "-p:ProjectServiceArtifactsRoot=$($ToolchainState.Layout.ArtifactsRoot)"
        ) -ToolchainState $ToolchainState

        Assert-ProjectServiceRestoreIsolation `
            -AssetsPath (Join-Path $ToolchainState.Layout.ArtifactsRoot (
                'obj\UnityResDB.ProjectService.Poc\project.assets.json')) `
            -ToolchainState $ToolchainState
        $actualLockDigests = Get-ProjectServiceValidationLockDigests
        Assert-ProjectServiceValidationDigestsEqual `
            -Expected $ExpectedLockDigests `
            -Actual $actualLockDigests `
            -FailureCode 'validation_workspace_lock_drift'
        Write-ValidationWorkspaceCacheReady `
            -RootState $ToolchainState.Context.RootState `
            -LockDigests $actualLockDigests
    } finally {
        $cacheLock.Dispose()
    }
}

function Set-ProjectServiceProject {
    param([Parameter(Mandatory = $true)][string] $ProjectRoot)

    $fullRoot = [System.IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\', '/')
    foreach ($directory in @('Assets', 'Packages', 'ProjectSettings')) {
        if (-not (Test-Path -LiteralPath (Join-Path $fullRoot $directory) -PathType Container)) {
            throw "ProjectRoot is not a Unity project. Missing: $directory"
        }
    }

    $script:ProjectServiceProjectRoot = $fullRoot
}

function Get-ProjectServiceLayout {
    $generatedRoot = Join-Path $script:ProjectServiceProjectRoot 'Library\ResDB'
    $pocRoot = Join-Path $generatedRoot 'poc\project-service-v1'
    $reportsRoot = Join-Path $generatedRoot 'reports\project-service-v1'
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

function Assert-ProjectServiceOwnedPath {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [switch] $AllowRoot
    )

    $layout = Get-ProjectServiceLayout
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

    throw "Path escapes Project Service POC ownership: $fullPath"
}

function Assert-ProjectServiceNoReparseBoundary {
    param([Parameter(Mandatory = $true)][string] $Path)

    $layout = Get-ProjectServiceLayout
    $generatedRoot = [System.IO.Path]::GetFullPath($layout.GeneratedRoot).TrimEnd('\', '/')
    $fullPath = [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
    if (-not $fullPath.StartsWith(
        $generatedRoot + [System.IO.Path]::DirectorySeparatorChar,
        [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Path escapes selected project Library/ResDB: $fullPath"
    }

    $current = $generatedRoot
    $relative = $fullPath.Substring($generatedRoot.Length).TrimStart('\', '/')
    foreach ($segment in $relative.Split(
        @('\', '/'),
        [System.StringSplitOptions]::RemoveEmptyEntries)) {
        $current = Join-Path $current $segment
        if (Test-Path -LiteralPath $current) {
            $item = Get-Item -LiteralPath $current -Force
            if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw "Project Service path crosses a reparse point: $current"
            }
        }
    }
}

function Remove-ProjectServiceOwnedDirectory {
    param([Parameter(Mandatory = $true)][string] $Path)

    $safePath = Assert-ProjectServiceOwnedPath -Path $Path -AllowRoot
    Assert-ProjectServiceNoReparseBoundary -Path $safePath
    if (Test-Path -LiteralPath $safePath) {
        Remove-Item -LiteralPath $safePath -Recurse -Force
    }
}

function Initialize-ProjectServiceToolchain {
    $layout = Get-ProjectServiceLayout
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
        PROJECT_SERVICE_ARTIFACTS_ROOT = $layout.ArtifactsRoot
        STABLE_READER_ARTIFACTS_ROOT = Join-Path $layout.ArtifactsRoot 'stable-reader'
        UNITY_YAML_PROVIDER_ARTIFACTS_ROOT = Join-Path $layout.ArtifactsRoot 'provider'
        FACT_AGGREGATOR_ARTIFACTS_ROOT = Join-Path $layout.ArtifactsRoot 'aggregator'
        FACT_AGGREGATOR_PROVIDER_LOCK_FILE = Join-Path $script:ProjectServiceToolRoot (
            '..\fact-aggregator-poc\locks\UnityResDB.UnityYamlProvider.Poc.win-x64.packages.lock.json')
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
        $environment.PROJECT_SERVICE_ARTIFACTS_ROOT,
        $environment.STABLE_READER_ARTIFACTS_ROOT,
        $environment.UNITY_YAML_PROVIDER_ARTIFACTS_ROOT,
        $environment.FACT_AGGREGATOR_ARTIFACTS_ROOT)) {
        $safeDirectory = Assert-ProjectServiceOwnedPath -Path $directory -AllowRoot
        Assert-ProjectServiceNoReparseBoundary -Path $safeDirectory
        New-Item -ItemType Directory -Force -Path $safeDirectory | Out-Null
    }

    return [pscustomobject]@{
        Layout = $layout
        Environment = $environment
    }
}

function Invoke-ProjectServiceDotNet {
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

        Push-Location -LiteralPath $script:ProjectServiceToolRoot
        $pushedLocation = $true
        $actualSdk = (& dotnet --version)
        if ($LASTEXITCODE -ne 0 -or
            $actualSdk.Trim() -ne $script:ProjectServiceExpectedSdk) {
            throw "Project Service POC requires .NET SDK $script:ProjectServiceExpectedSdk; selected '$actualSdk'."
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

function Assert-ProjectServiceRestoreIsolation {
    param(
        [Parameter(Mandatory = $true)][string] $AssetsPath,
        [Parameter(Mandatory = $true)] $ToolchainState
    )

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
}
