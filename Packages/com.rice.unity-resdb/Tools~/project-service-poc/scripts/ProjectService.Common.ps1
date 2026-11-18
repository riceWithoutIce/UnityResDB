Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot '..\..\common\ToolchainEnvironment.Common.ps1')

$script:ProjectServiceToolRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$script:ProjectServiceRepositoryRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $script:ProjectServiceToolRoot '..\..\..\..'))
$script:ProjectServiceProjectRoot = Join-Path $script:ProjectServiceRepositoryRoot 'FixtureProject'
$script:ProjectServiceProject = Join-Path $script:ProjectServiceToolRoot (
    'src\UnityResDB.ProjectService.Poc\UnityResDB.ProjectService.Poc.csproj')
$script:ProjectServiceNuGetConfig = Join-Path $script:ProjectServiceToolRoot 'NuGet.config'
$script:ProjectServiceSidecarRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $script:ProjectServiceToolRoot '..\resdb-mcp'))
$script:ProjectServiceSidecarProject = Join-Path $script:ProjectServiceSidecarRoot (
    'src\UnityResDB.Sidecar\UnityResDB.Sidecar.csproj')
$script:ProjectServiceSidecarNuGetConfig = Join-Path $script:ProjectServiceSidecarRoot (
    'NuGet.config')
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
        'Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/src/UnityResDB.StableReader.Poc/packages.lock.json',
        'Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/UnityResDB.Sidecar/packages.lock.json')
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

function Get-ProjectServiceValidationSourcePaths {
    $roots = @(
        (Join-Path $script:ProjectServiceToolRoot '..\common'),
        $script:ProjectServiceToolRoot,
        (Join-Path $script:ProjectServiceToolRoot '..\resdb-mcp\src'),
        (Join-Path $script:ProjectServiceToolRoot '..\stable-reader-poc'),
        (Join-Path $script:ProjectServiceToolRoot '..\unity-yaml-provider-poc'),
        (Join-Path $script:ProjectServiceToolRoot '..\fact-aggregator-poc'))
    $extensions = @(
        '.cs', '.csproj', '.props', '.targets', '.ps1', '.json', '.config', '.md')
    $relativePaths = [System.Collections.Generic.List[string]]::new()
    foreach ($root in $roots) {
        foreach ($file in Get-ChildItem -LiteralPath $root -Recurse -File) {
            if ($file.Extension -notin $extensions -or
                $file.FullName.Contains(
                    [System.IO.Path]::DirectorySeparatorChar + 'artifacts' +
                    [System.IO.Path]::DirectorySeparatorChar,
                    [System.StringComparison]::OrdinalIgnoreCase) -or
                $file.FullName.Contains(
                    [System.IO.Path]::DirectorySeparatorChar + '.codex-artifacts' +
                    [System.IO.Path]::DirectorySeparatorChar,
                    [System.StringComparison]::OrdinalIgnoreCase)) {
                continue
            }
            $relative = [System.IO.Path]::GetRelativePath(
                $script:ProjectServiceRepositoryRoot,
                $file.FullName).Replace('\', '/')
            $relativePaths.Add($relative)
        }
    }

    # Validation links the production Editor writer inputs and binds the static
    # callback, query, Project Control, and Sidecar consumers to the same
    # immutable source snapshot without scanning Editor/** or unrelated tools.
    foreach ($relative in @(
        'docs/contracts/project-binding-and-admission-v2.md',
        'docs/contracts/index-job-phase-timing-v1.md',
        'docs/tasks/TASK-069-project-adoption-closure.md',
        'Packages/com.rice.unity-resdb/Editor/Core/UnityResDBEditorReadiness.cs',
        'Packages/com.rice.unity-resdb/Editor/Core/UnityResDBEditorReadiness.cs.meta',
        'Packages/com.rice.unity-resdb/Editor/Control/UnityResDBEditorSessionPublisher.cs',
        'Packages/com.rice.unity-resdb/Editor/Core/UnityResDBJson.cs',
        'Packages/com.rice.unity-resdb/Editor/Core/UnityResDBProtocol.cs',
        'Packages/com.rice.unity-resdb/Editor/Core/UnityResDBProjectBindingIdentity.cs',
        'Packages/com.rice.unity-resdb/Editor/Core/UnityResDBCommandSlotOwnershipPolicy.cs',
        'Packages/com.rice.unity-resdb/Editor/Control/UnityResDBParallelSettings.cs',
        'Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProductionExecutionProfileControl.cs',
        'Packages/com.rice.unity-resdb/Editor/Core/UnityResDBServiceCommandOptions.cs',
        'Packages/com.rice.unity-resdb/Editor/Core/UnityResDBServiceLaunch.cs',
        'Packages/com.rice.unity-resdb/Editor/Core/UnityResDBSettings.cs',
        'Packages/com.rice.unity-resdb/Editor/Control/UnityResDBExternalControlProtocol.cs',
        'Packages/com.rice.unity-resdb/Editor/Control/UnityResDBExternalControlPaths.cs',
        'Packages/com.rice.unity-resdb/Editor/Control/UnityResDBExternalControlStore.cs',
        'Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectBindingTransition.cs',
        'Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectServiceSupervisor.cs',
        'Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectWindow.cs',
        'Packages/com.rice.unity-resdb/Editor/Export/UnityResDBAtomicFile.cs',
        'Packages/com.rice.unity-resdb/Editor/Query/UnityResDBExternalQueryWire.cs',
        'Packages/com.rice.unity-resdb/Editor/Query/UnityResDBExternalQueryRun.cs',
        'Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBImportQueueV2.cs',
        'Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBAssetChangeIngress.cs',
        'Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBAssetPostprocessor.cs',
        'Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBFormalObservationJournal.cs',
        'Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBFormalObservationCapture.cs',
        'Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBFormalObservationHeartbeat.cs',
        'Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBFormalProducerDiagnostics.cs',
        'Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBFormalObservationRecovery.cs',
        'Packages/com.rice.unity-resdb/Tools~/query-transport/ExternalQueryWireProtocol.cs',
        'Packages/com.rice.unity-resdb/Tools~/resdb-mcp/Directory.Build.props',
        'Packages/com.rice.unity-resdb/Tools~/resdb-mcp/Directory.Packages.props',
        'Packages/com.rice.unity-resdb/Tools~/resdb-mcp/global.json',
        'Packages/com.rice.unity-resdb/Tools~/resdb-mcp/NuGet.config',
        'Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/UnityResDB.Sidecar/ExternalMcpBridge.cs',
        'Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/UnityResDB.Sidecar/UnityResDB.Sidecar.csproj')) {
        $path = Join-Path $script:ProjectServiceRepositoryRoot $relative
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            throw "Required validation source is missing: $relative"
        }
        $relativePaths.Add($relative)
    }

    return @($relativePaths | Sort-Object -Unique)
}

function Get-ProjectServiceValidationSourceDigest {
    $entries = [System.Collections.Generic.List[string]]::new()
    foreach ($relative in @(Get-ProjectServiceValidationSourcePaths)) {
        $path = Join-Path $script:ProjectServiceRepositoryRoot $relative
        $digest = (Get-FileHash -LiteralPath $path -Algorithm SHA256).
            Hash.ToLowerInvariant()
        $entries.Add("$relative`0$digest")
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
        $harnessGraphRoot = Join-Path $context.ArtifactsRoot 'harness'
        $productionGraphRoot = Join-Path $context.ArtifactsRoot 'production'
        $layout = [pscustomobject]@{
            GeneratedRoot = $context.RunRoot
            PocRoot = $context.RunRoot
            ReportsRoot = $context.EvidenceRoot
            ToolchainRoot = $context.RootState.CacheRoot
            PackagesRoot = $context.RootState.PackagesRoot
            HarnessGraphRoot = $harnessGraphRoot
            HarnessProjectServiceArtifactsRoot = Join-Path $harnessGraphRoot 'project-service'
            HarnessSidecarArtifactsRoot = Join-Path $harnessGraphRoot 'sidecar'
            HarnessStableReaderArtifactsRoot = Join-Path $harnessGraphRoot 'stable-reader'
            HarnessFactAggregatorArtifactsRoot = Join-Path $harnessGraphRoot 'aggregator'
            HarnessUnityYamlProviderArtifactsRoot = Join-Path $harnessGraphRoot 'provider'
            ProductionGraphRoot = $productionGraphRoot
            ProductionProjectServiceArtifactsRoot = Join-Path $productionGraphRoot 'project-service'
            ProductionSidecarArtifactsRoot = Join-Path $productionGraphRoot 'sidecar'
            ProductionStableReaderArtifactsRoot = Join-Path $productionGraphRoot 'stable-reader'
            ProductionFactAggregatorArtifactsRoot = Join-Path $productionGraphRoot 'aggregator'
            ProductionUnityYamlProviderArtifactsRoot = Join-Path $productionGraphRoot 'provider'
            RuntimeRoot = Join-Path $context.ArtifactsRoot 'runtime'
            TempRoot = $context.TempRoot
            LogsRoot = Join-Path $context.WorkRoot 'logs'
            WorkRoot = $context.WorkRoot
            OfflineFeedRoot = $context.RootState.OfflineFeedRoot
        }
        $sharedEnvironment = [ordered]@{
            DOTNET_CLI_HOME = Join-Path $context.TempRoot 'dotnet-home'
            DOTNET_NOLOGO = '1'
            DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
            DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
            DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
            DOTNET_CLI_TELEMETRY_OPTOUT = '1'
            MSBUILDDISABLENODEREUSE = '1'
            NUGET_PACKAGES = $context.RootState.PackagesRoot
            NUGET_HTTP_CACHE_PATH = $context.RootState.HttpCacheRoot
            NUGET_PLUGINS_CACHE_PATH = Join-Path $context.RootState.HttpCacheRoot 'plugins'
            TEMP = $context.TempRoot
            TMP = $context.TempRoot
            TMPDIR = $context.TempRoot
            UNITY_RESDB_VALIDATION_ROOT = $context.RootState.Root
            FACT_AGGREGATOR_PROVIDER_LOCK_FILE = Join-Path $script:ProjectServiceToolRoot (
                '..\fact-aggregator-poc\locks\UnityResDB.UnityYamlProvider.Poc.win-x64.packages.lock.json')
        }
        $harnessEnvironment = [ordered]@{}
        $productionEnvironment = [ordered]@{}
        foreach ($entry in $sharedEnvironment.GetEnumerator()) {
            $harnessEnvironment[$entry.Key] = $entry.Value
            $productionEnvironment[$entry.Key] = $entry.Value
        }
        $harnessEnvironment['PROJECT_SERVICE_ARTIFACTS_ROOT'] =
            $layout.HarnessProjectServiceArtifactsRoot
        $harnessEnvironment['RESDB_ARTIFACTS_ROOT'] =
            $layout.HarnessSidecarArtifactsRoot
        $harnessEnvironment['STABLE_READER_ARTIFACTS_ROOT'] =
            $layout.HarnessStableReaderArtifactsRoot
        $harnessEnvironment['FACT_AGGREGATOR_ARTIFACTS_ROOT'] =
            $layout.HarnessFactAggregatorArtifactsRoot
        $harnessEnvironment['UNITY_YAML_PROVIDER_ARTIFACTS_ROOT'] =
            $layout.HarnessUnityYamlProviderArtifactsRoot
        $productionEnvironment['PROJECT_SERVICE_ARTIFACTS_ROOT'] =
            $layout.ProductionProjectServiceArtifactsRoot
        $productionEnvironment['RESDB_ARTIFACTS_ROOT'] =
            $layout.ProductionSidecarArtifactsRoot
        $productionEnvironment['STABLE_READER_ARTIFACTS_ROOT'] =
            $layout.ProductionStableReaderArtifactsRoot
        $productionEnvironment['FACT_AGGREGATOR_ARTIFACTS_ROOT'] =
            $layout.ProductionFactAggregatorArtifactsRoot
        $productionEnvironment['UNITY_YAML_PROVIDER_ARTIFACTS_ROOT'] =
            $layout.ProductionUnityYamlProviderArtifactsRoot
        foreach ($directory in @(
            $layout.HarnessGraphRoot,
            $layout.HarnessProjectServiceArtifactsRoot,
            $layout.HarnessSidecarArtifactsRoot,
            $layout.HarnessStableReaderArtifactsRoot,
            $layout.HarnessFactAggregatorArtifactsRoot,
            $layout.HarnessUnityYamlProviderArtifactsRoot,
            $layout.ProductionGraphRoot,
            $layout.ProductionProjectServiceArtifactsRoot,
            $layout.ProductionSidecarArtifactsRoot,
            $layout.ProductionStableReaderArtifactsRoot,
            $layout.ProductionFactAggregatorArtifactsRoot,
            $layout.ProductionUnityYamlProviderArtifactsRoot,
            $layout.RuntimeRoot,
            $layout.LogsRoot,
            $sharedEnvironment.DOTNET_CLI_HOME,
            $sharedEnvironment.NUGET_PLUGINS_CACHE_PATH) | Select-Object -Unique) {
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
            Environment = $harnessEnvironment
            HarnessEnvironment = $harnessEnvironment
            ProductionEnvironment = $productionEnvironment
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

function Get-ProjectServiceValidationGraphProperties {
    param(
        [Parameter(Mandatory = $true)] $ToolchainState,
        [Parameter(Mandatory = $true)]
        [ValidateSet('Harness', 'Production')]
        [string] $Graph
    )

    if ($Graph -ceq 'Harness') {
        $harness = 'true'
        $projectServiceRoot = $ToolchainState.Layout.HarnessProjectServiceArtifactsRoot
        $sidecarRoot = $ToolchainState.Layout.HarnessSidecarArtifactsRoot
        $stableReaderRoot = $ToolchainState.Layout.HarnessStableReaderArtifactsRoot
        $aggregatorRoot = $ToolchainState.Layout.HarnessFactAggregatorArtifactsRoot
        $providerRoot = $ToolchainState.Layout.HarnessUnityYamlProviderArtifactsRoot
    } else {
        $harness = 'false'
        $projectServiceRoot = $ToolchainState.Layout.ProductionProjectServiceArtifactsRoot
        $sidecarRoot = $ToolchainState.Layout.ProductionSidecarArtifactsRoot
        $stableReaderRoot = $ToolchainState.Layout.ProductionStableReaderArtifactsRoot
        $aggregatorRoot = $ToolchainState.Layout.ProductionFactAggregatorArtifactsRoot
        $providerRoot = $ToolchainState.Layout.ProductionUnityYamlProviderArtifactsRoot
    }

    return @(
        "-p:ResDBValidationHarness=$harness",
        '-p:BuildInParallel=false',
        "-p:ProjectServiceArtifactsRoot=$projectServiceRoot",
        "-p:ResDBArtifactsRoot=$sidecarRoot",
        "-p:StableReaderArtifactsRoot=$stableReaderRoot",
        "-p:AggregatorArtifactsRoot=$aggregatorRoot",
        "-p:ProviderArtifactsRoot=$providerRoot")
}

function Invoke-ProjectServiceLockedRestore {
    param(
        [Parameter(Mandatory = $true)] $ToolchainState,
        [Parameter(Mandatory = $true)] $ExpectedLockDigests
    )

    $cacheLock = Enter-ValidationWorkspaceCacheLock `
        -RootState $ToolchainState.Context.RootState
    try {
        $graphProperties = @(Get-ProjectServiceValidationGraphProperties `
            -ToolchainState $ToolchainState `
            -Graph Harness)
        Invoke-ProjectServiceDotNet -Arguments (@(
            'restore',
            $script:ProjectServiceProject,
            '--runtime', 'win-x64',
            '--configfile', $script:ProjectServiceNuGetConfig,
            '--locked-mode',
            '--disable-parallel',
            '-p:RestoreFallbackFolders=',
            '-p:RestoreAdditionalProjectFallbackFolders='
        ) + $graphProperties) `
            -ToolchainState $ToolchainState `
            -EnvironmentVariables $ToolchainState.HarnessEnvironment

        Assert-ProjectServiceGraphRestoreAssets `
            -ToolchainState $ToolchainState `
            -Graph Harness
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

function Invoke-ProjectServiceSidecarProductionLockedRestore {
    param(
        [Parameter(Mandatory = $true)] $ToolchainState,
        [Parameter(Mandatory = $true)] $ExpectedLockDigests
    )

    $cacheLock = Enter-ValidationWorkspaceCacheLock `
        -RootState $ToolchainState.Context.RootState
    try {
        $graphProperties = @(Get-ProjectServiceValidationGraphProperties `
            -ToolchainState $ToolchainState `
            -Graph Production)
        Invoke-ProjectServiceDotNet -Arguments (@(
            'restore',
            $script:ProjectServiceSidecarProject,
            '--runtime', 'win-x64',
            '--configfile', $script:ProjectServiceSidecarNuGetConfig,
            '--locked-mode',
            '--disable-parallel',
            '-p:RestoreFallbackFolders=',
            '-p:RestoreAdditionalProjectFallbackFolders='
        ) + $graphProperties) `
            -ToolchainState $ToolchainState `
            -EnvironmentVariables $ToolchainState.ProductionEnvironment

        Assert-ProjectServiceGraphRestoreAssets `
            -ToolchainState $ToolchainState `
            -Graph Production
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
        DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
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

function Invoke-ProjectServiceDeadlineDotNet {
    param([string[]] $Arguments, [System.Collections.IDictionary] $EnvironmentVariables,
        [string] $WorkingDirectory, [string] $ExpectedSdk)
    if (-not $EnvironmentVariables.Contains('RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS')) {
        Invoke-ResDBIsolatedDotNet -Arguments $Arguments -EnvironmentVariables $EnvironmentVariables `
            -WorkingDirectory $WorkingDirectory -ExpectedSdk $ExpectedSdk
        return
    }
    # TASK-114 only: preserve the existing environment guard while bounding every SDK entry.
    Invoke-ResDBToolchainEnvironment -EnvironmentVariables $EnvironmentVariables -Action {
        $deadline = [long]$EnvironmentVariables['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS']
        foreach ($entry in @([pscustomobject]@{ Args = @('--version'); Probe = $true },
                [pscustomobject]@{ Args = $Arguments; Probe = $false })) {
            $remaining = $deadline - [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() - 5000
            if ($remaining -le 0) { throw 'provider_scaling_sdk_budget_expired_before_admission' }
            $info = [Diagnostics.ProcessStartInfo]::new('dotnet')
            $info.UseShellExecute = $false
            $info.CreateNoWindow = $true
            $info.WorkingDirectory = $WorkingDirectory
            $info.RedirectStandardOutput = $true
            $info.RedirectStandardError = $true
            $info.Environment['DOTNET_ADD_GLOBAL_TOOLS_TO_PATH'] = 'false'
            foreach ($argument in $entry.Args) { $info.ArgumentList.Add([string]$argument) }
            $temporaryLedger = [Environment]::GetEnvironmentVariable('RESDB_TEMPORARY_STATE_SDK_LEDGER', 'Process')
            $sdkEnvironmentBefore = if ($temporaryLedger) { Get-ResDBPersistentEnvironmentSnapshot } else { $null }
            $sdkClock = [Diagnostics.Stopwatch]::StartNew()
            $sdk = [Diagnostics.Process]::Start($info)
            try {
                $identity = $sdk.StartTime.ToUniversalTime().Ticks
                $stdout = $sdk.StandardOutput.ReadToEndAsync()
                $stderr = $sdk.StandardError.ReadToEndAsync()
                if (-not $sdk.WaitForExit([int][Math]::Min($remaining, [int]::MaxValue))) {
                    if ($sdk.StartTime.ToUniversalTime().Ticks -ne $identity) { throw 'provider_scaling_sdk_owner_changed' }
                    $sdk.Kill($true)
                    $sdk.WaitForExit()
                    throw 'provider_scaling_sdk_budget_expired'
                }
                $out = $stdout.GetAwaiter().GetResult()
                $err = $stderr.GetAwaiter().GetResult()
                if (-not [string]::IsNullOrWhiteSpace($out)) { Write-Host $out }
                if (-not [string]::IsNullOrWhiteSpace($err)) { Write-Host $err }
                if ($sdk.ExitCode -ne 0) { throw "dotnet failed with exit code $($sdk.ExitCode)." }
                if ($entry.Probe -and $out.Trim() -cne $ExpectedSdk) {
                    throw "ResDB toolchain requires .NET SDK $ExpectedSdk; selected '$out'."
                }
            } finally {
                if ($temporaryLedger) {
                    $sdkEnvironmentAfter = Get-ResDBPersistentEnvironmentSnapshot
                    $record = [ordered]@{
                        executable = 'dotnet'; arguments = @($entry.Args); working_directory = $WorkingDirectory
                        probe = $entry.Probe; elapsed_seconds = $sdkClock.Elapsed.TotalSeconds
                        exit_code = if ($sdk.HasExited) { $sdk.ExitCode } else { $null }
                        persistent_environment_unchanged = ($sdkEnvironmentBefore -ceq $sdkEnvironmentAfter)
                        persistent_environment_before_sha256 = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($sdkEnvironmentBefore))).ToLowerInvariant()
                        persistent_environment_after_sha256 = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($sdkEnvironmentAfter))).ToLowerInvariant()
                        global_tools_path = $info.Environment['DOTNET_ADD_GLOBAL_TOOLS_TO_PATH']
                        certificate_generation = $info.Environment['DOTNET_GENERATE_ASPNET_CERTIFICATE']
                        telemetry_opt_out = $info.Environment['DOTNET_CLI_TELEMETRY_OPTOUT']
                        cli_home = $info.Environment['DOTNET_CLI_HOME']; temp = $info.Environment['TEMP']
                        packages = $info.Environment['NUGET_PACKAGES']
                    }
                    Add-Content -LiteralPath $temporaryLedger -Value ($record | ConvertTo-Json -Depth 8 -Compress)
                    if ($sdkEnvironmentBefore -cne $sdkEnvironmentAfter) { throw 'temporary_state_sdk_persistent_environment_changed' }
                }
                $sdk.Dispose()
            }
        }
    }
}

function Invoke-ProjectServiceDotNet {
    param(
        [Parameter(Mandatory = $true)][string[]] $Arguments,
        [Parameter(Mandatory = $true)] $ToolchainState,
        [System.Collections.IDictionary] $EnvironmentVariables
    )

    if ($null -eq $EnvironmentVariables) {
        $EnvironmentVariables = $ToolchainState.Environment
    }
    if ($EnvironmentVariables.Contains('RESDB_COMBINED_COMMAND_ROOT')) {
        # TASK-119 supplies this mandatory durable, guarded path before any restore.
        # A missing task helper fails closed rather than falling back to raw SDK.
        Invoke-ProviderCombinedDotNet -Arguments $Arguments `
            -EnvironmentVariables $EnvironmentVariables `
            -WorkingDirectory $script:ProjectServiceToolRoot `
            -ExpectedSdk $script:ProjectServiceExpectedSdk
        return
    }
    if ($null -ne $ToolchainState.PSObject.Properties['OwnedBuildLogRoot']) {
        $ToolchainState.OwnedBuildLogCount++
        $buildLog = Join-Path $ToolchainState.OwnedBuildLogRoot (
            'dotnet-' + $ToolchainState.OwnedBuildLogCount + '.log')
        $null = Assert-ValidationNoReparsePath -Path $ToolchainState.OwnedBuildLogRoot
        try {
            Invoke-ProjectServiceDeadlineDotNet -Arguments $Arguments `
                -EnvironmentVariables $EnvironmentVariables `
                -WorkingDirectory $script:ProjectServiceToolRoot `
                -ExpectedSdk $script:ProjectServiceExpectedSdk *>&1 |
                Tee-Object -FilePath $buildLog | ForEach-Object { Write-Host $_ }
        } finally {
            if ((Test-Path -LiteralPath $buildLog) -and
                (Get-Item -LiteralPath $buildLog).Length -gt 4194304) {
                throw 'worker_memory_build_log_exceeded_bound'
            }
        }
    } else {
        Invoke-ProjectServiceDeadlineDotNet -Arguments $Arguments `
            -EnvironmentVariables $EnvironmentVariables `
            -WorkingDirectory $script:ProjectServiceToolRoot `
            -ExpectedSdk $script:ProjectServiceExpectedSdk
    }
}

function Assert-ProjectServiceGraphRestoreAssets {
    param(
        [Parameter(Mandatory = $true)] $ToolchainState,
        [Parameter(Mandatory = $true)]
        [ValidateSet('Harness', 'Production')]
        [string] $Graph
    )

    if ($Graph -ceq 'Harness') {
        $projects = @(
            [pscustomobject]@{
                Name = 'UnityResDB.ProjectService.Poc'
                Root = $ToolchainState.Layout.HarnessProjectServiceArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.StableReader.Poc'
                Root = $ToolchainState.Layout.HarnessStableReaderArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.FactAggregator.Poc'
                Root = $ToolchainState.Layout.HarnessFactAggregatorArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.UnityYamlProvider.Poc'
                Root = $ToolchainState.Layout.HarnessUnityYamlProviderArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.UnityYamlProvider.Harness'
                Root = $ToolchainState.Layout.HarnessUnityYamlProviderArtifactsRoot
            })
    } else {
        $projects = @(
            [pscustomobject]@{
                Name = 'UnityResDB.Sidecar'
                Root = $ToolchainState.Layout.ProductionSidecarArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.ProjectService.Poc'
                Root = $ToolchainState.Layout.ProductionProjectServiceArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.StableReader.Poc'
                Root = $ToolchainState.Layout.ProductionStableReaderArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.FactAggregator.Poc'
                Root = $ToolchainState.Layout.ProductionFactAggregatorArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.UnityYamlProvider.Poc'
                Root = $ToolchainState.Layout.ProductionUnityYamlProviderArtifactsRoot
            })
    }

    foreach ($project in $projects) {
        Assert-ProjectServiceRestoreIsolation `
            -AssetsPath (Join-Path $project.Root (
                "obj\$($project.Name)\project.assets.json")) `
            -ExpectedArtifactsRoot $project.Root `
            -ToolchainState $ToolchainState
    }
    $productionHarnessRoot = Join-Path (
        $ToolchainState.Layout.ProductionUnityYamlProviderArtifactsRoot) (
        'obj\UnityResDB.UnityYamlProvider.Harness')
    if ($Graph -ceq 'Production' -and
        (Test-Path -LiteralPath $productionHarnessRoot)) {
        throw 'validation_production_graph_contains_harness_project'
    }
}

function Assert-ProjectServiceGraphBuildOutputs {
    param(
        [Parameter(Mandatory = $true)] $ToolchainState,
        [Parameter(Mandatory = $true)]
        [ValidateSet('Harness', 'Production')]
        [string] $Graph
    )

    if ($Graph -ceq 'Harness') {
        $assemblies = @(
            [pscustomobject]@{
                Name = 'UnityResDB.ProjectService.Poc'
                Root = $ToolchainState.Layout.HarnessProjectServiceArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.StableReader.Poc'
                Root = $ToolchainState.Layout.HarnessStableReaderArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.FactAggregator.Poc'
                Root = $ToolchainState.Layout.HarnessFactAggregatorArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.UnityYamlProvider.Poc'
                Root = $ToolchainState.Layout.HarnessUnityYamlProviderArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.UnityYamlProvider.Harness'
                Root = $ToolchainState.Layout.HarnessUnityYamlProviderArtifactsRoot
            })
    } else {
        $assemblies = @(
            [pscustomobject]@{
                Name = 'UnityResDB.Sidecar'
                Root = $ToolchainState.Layout.ProductionSidecarArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.ProjectService.Poc'
                Root = $ToolchainState.Layout.ProductionProjectServiceArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.StableReader.Poc'
                Root = $ToolchainState.Layout.ProductionStableReaderArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.FactAggregator.Poc'
                Root = $ToolchainState.Layout.ProductionFactAggregatorArtifactsRoot
            },
            [pscustomobject]@{
                Name = 'UnityResDB.UnityYamlProvider.Poc'
                Root = $ToolchainState.Layout.ProductionUnityYamlProviderArtifactsRoot
            })
    }

    foreach ($assembly in $assemblies) {
        $binRoot = Join-Path $assembly.Root ("bin\$($assembly.Name)")
        $assemblyOutputs = @(
            if (Test-Path -LiteralPath $binRoot -PathType Container) {
                Get-ChildItem -LiteralPath $binRoot -Recurse -File `
                    -Filter "$($assembly.Name).dll"
            } else {
                @()
            })
        if ($assemblyOutputs.Count -eq 0) {
            throw "validation_${Graph}_graph_missing_output_$($assembly.Name)"
        }
        foreach ($output in $assemblyOutputs) {
            if (-not (Test-ValidationPathDescendant `
                    -Path $output.FullName `
                    -Root $assembly.Root)) {
                throw 'validation_workspace_build_output_escape'
            }
        }
        Write-Host "Validated $Graph graph output: $($assembly.Name)"
    }
}

function Assert-ProjectServiceRestoreIsolation {
    param(
        [Parameter(Mandatory = $true)][string] $AssetsPath,
        [Parameter(Mandatory = $true)][string] $ExpectedArtifactsRoot,
        [Parameter(Mandatory = $true)] $ToolchainState
    )

    if (-not (Test-ValidationPathDescendant `
            -Path $AssetsPath `
            -Root $ExpectedArtifactsRoot)) {
        throw 'validation_workspace_restore_assets_escape'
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
}
