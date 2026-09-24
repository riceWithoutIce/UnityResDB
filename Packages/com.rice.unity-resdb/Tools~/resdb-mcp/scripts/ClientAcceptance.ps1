[CmdletBinding()]
param(
    [switch] $Offline,
    [string] $CodexCommand = 'codex.exe'
)

. (Join-Path $PSScriptRoot 'Toolchain.Common.ps1')

function Get-ResDBConfigFileState {
    param([Parameter(Mandatory = $true)][string] $Path)

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        return [ordered]@{ exists = $false; length = $null; sha256 = $null }
    }

    $file = Get-Item -LiteralPath $Path -Force
    return [ordered]@{
        exists = $true
        length = $file.Length
        sha256 = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
    }
}

function Get-ResDBUserConfigState {
    $userHome = [System.Environment]::GetFolderPath(
        [System.Environment+SpecialFolder]::UserProfile)
    return [ordered]@{
        codex_config = Get-ResDBConfigFileState -Path (
            Join-Path $userHome '.codex\config.toml')
        codex_auth = Get-ResDBConfigFileState -Path (
            Join-Path $userHome '.codex\auth.json')
    }
}

function Assert-ResDBPortableClientConfig {
    param([Parameter(Mandatory = $true)][string] $Path)

    $content = Get-Content -LiteralPath $Path -Raw -Encoding UTF8
    if ($content -match '(?i)[a-z]:[\\/]' -or
        $content -match '\\\\' -or
        $content -match '(?i)https?://') {
        throw "Client configuration contains an absolute path or network URL: $Path"
    }
}

function Assert-ResDBSequenceEqual {
    param(
        [Parameter(Mandatory = $true)][object[]] $Expected,
        [Parameter(Mandatory = $true)][object[]] $Actual,
        [Parameter(Mandatory = $true)][string] $Label
    )

    if (($Expected -join "`n") -cne ($Actual -join "`n")) {
        throw "$Label does not match the frozen project-client contract."
    }
}

function Assert-ResDBCodexServer {
    param(
        [Parameter(Mandatory = $true)][object] $Server,
        [Parameter(Mandatory = $true)][object[]] $ExpectedArguments,
        [Parameter(Mandatory = $true)][object[]] $ExpectedTools,
        [Parameter(Mandatory = $true)][string] $Label
    )

    if ($Server.name -cne 'unity_resdb' -or -not $Server.enabled -or
        $Server.transport.type -cne 'stdio' -or
        $Server.transport.command -cne 'powershell.exe') {
        throw "$Label does not define the expected project-scoped stdio server."
    }
    Assert-ResDBSequenceEqual -Label "$Label MCP arguments" `
        -Expected $ExpectedArguments -Actual @($Server.transport.args)
    Assert-ResDBSequenceEqual -Label "$Label enabled tools" `
        -Expected $ExpectedTools -Actual @($Server.enabled_tools)
}

$flavor = if ($Offline) { 'offline' } else { 'online' }
$workspaceRoot = $script:ResDBRepositoryRoot
$projectRoot = $script:ResDBUnityProject
$runtimeBase = Assert-ResDBGeneratedPath -Path (
    Join-Path $script:ResDBGeneratedRoot 'runtime')
$launcherPath = Join-Path $runtimeBase 'Start-UnityResDBMcp.ps1'
$reportRoot = Assert-ResDBGeneratedPath -Path (
    Join-Path $script:ResDBGeneratedRoot 'reports\integration-c4-v1')
$acceptanceRoot = Assert-ResDBGeneratedPath -Path (
    Join-Path $script:ResDBGeneratedRoot ('client-acceptance\' + $flavor))
$codexHome = Join-Path $acceptanceRoot 'codex-home'
$templateCodexHome = Join-Path $acceptanceRoot 'template-codex-home'
$codexConfig = Join-Path $workspaceRoot '.codex\config.toml'
$codexTemplate = Join-Path $script:ResDBToolRoot 'client-templates\codex.config.toml'
$expectedTools = @(
    'resdb_status',
    'res_search',
    'res_get',
    'res_dependencies',
    'res_references')

foreach ($path in @($codexConfig, $codexTemplate)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Project client configuration is missing: $path"
    }
}
Assert-ResDBPortableClientConfig -Path $codexTemplate

$requiredServiceState = @(
    (Join-Path $script:ResDBGeneratedRoot 'control\external-v1\project.json'),
    (Join-Path $script:ResDBGeneratedRoot (
        'service\external-v1\runtime\worker\index\active-generation.json')),
    (Join-Path $script:ResDBGeneratedRoot 'service\external-v1\service-owner.json'))
if (@($requiredServiceState | Where-Object {
    -not (Test-Path -LiteralPath $_ -PathType Leaf)
}).Count -ne 0) {
    throw ('Integration C-4 client acceptance requires project initialization, a completed ' +
        'external-source generation, and a running Project Service. Complete those explicit ' +
        'Unity Window steps before running this script; MCP acceptance never creates or starts them.')
}

& (Join-Path $PSScriptRoot 'Restore.ps1') -Offline:$Offline
if ($LASTEXITCODE -ne 0) {
    throw "Restore.ps1 failed with exit code $LASTEXITCODE."
}

$activePath = Join-Path $runtimeBase 'active-runtime.json'
$active = Get-Content -LiteralPath $activePath -Raw -Encoding UTF8 | ConvertFrom-Json
$expectedFlavorSuffix = if ($Offline) {
    '/offline-validation/win-x64'
} else {
    '/win-x64'
}
$activeRuntimeDirectory = [string]$active.runtime_directory
if ($activeRuntimeDirectory -notmatch '^releases/[A-Za-z0-9][A-Za-z0-9-]*/' -or
    -not $activeRuntimeDirectory.EndsWith($expectedFlavorSuffix, [System.StringComparison]::Ordinal) -or
    (-not $Offline -and $activeRuntimeDirectory.Contains('/offline-validation/', [System.StringComparison]::Ordinal))) {
    throw "Active runtime does not match the requested $flavor acceptance flavor."
}
$activeRuntimeRoot = Join-Path $runtimeBase (
    ([string]$active.runtime_directory).Replace('/', '\'))
& (Join-Path $PSScriptRoot 'Verify-Distribution.ps1') -RuntimeRoot $activeRuntimeRoot
if ($LASTEXITCODE -ne 0) {
    throw "Verify-Distribution.ps1 failed with exit code $LASTEXITCODE."
}

$state = Initialize-ResDBToolchain -Flavor $flavor
Remove-ResDBGeneratedDirectory -Path (Join-Path $state.ArtifactsRoot 'bin')
Invoke-ResDBDotNet -Arguments @(
    'build',
    $script:ResDBTestsProject,
    '--configuration', 'Release',
    '--no-restore',
    '-p:ResDBProductionRuntime=true',
    "-p:ResDBArtifactsRoot=$($state.ArtifactsRoot)"
) -ToolchainState $state

$testAssembly = Join-Path $state.ArtifactsRoot (
    'bin\UnityResDB.Sidecar.Tests\Release\net10.0\UnityResDB.Sidecar.Tests.dll')
if (-not (Test-Path -LiteralPath $testAssembly -PathType Leaf)) {
    throw "Client acceptance assembly is missing: $testAssembly"
}
Invoke-ResDBDotNet -Arguments @(
    $testAssembly,
    '--client-acceptance',
    '--workspace-root', $workspaceRoot,
    '--project-root', $projectRoot,
    '--launcher', $launcherPath,
    '--flavor', $flavor
) -ToolchainState $state

$sdkReportPath = Join-Path $reportRoot ('mcp-sdk-' + $flavor + '.json')
if (-not (Test-Path -LiteralPath $sdkReportPath -PathType Leaf)) {
    throw "Official MCP SDK report is missing: $sdkReportPath"
}
$sdkReport = Get-Content -LiteralPath $sdkReportPath -Raw -Encoding UTF8 | ConvertFrom-Json
if ($sdkReport.outcome -cne 'pass' -or
    $sdkReport.tools.count -ne 5 -or
    $sdkReport.calls.called_tool_count -ne 5) {
    throw 'Official MCP SDK launcher acceptance did not pass.'
}

if (Test-Path -LiteralPath $acceptanceRoot) {
    Remove-ResDBGeneratedDirectory -Path $acceptanceRoot
}
New-Item -ItemType Directory -Force -Path $codexHome, $templateCodexHome | Out-Null
Copy-Item -LiteralPath $codexTemplate `
    -Destination (Join-Path $templateCodexHome 'config.toml')

$userConfigBefore = Get-ResDBUserConfigState
$userConfigBeforeJson = ConvertTo-Json $userConfigBefore -Depth 4 -Compress
$previousCodexHome = [System.Environment]::GetEnvironmentVariable('CODEX_HOME')
$codexTimer = [System.Diagnostics.Stopwatch]::StartNew()
try {
    $escapedWorkspaceRoot = $workspaceRoot.Replace('\', '\\')
    $isolatedCodexConfig = "[projects.`"$escapedWorkspaceRoot`"]`n" +
        "trust_level = `"trusted`"`n"
    [System.IO.File]::WriteAllText(
        (Join-Path $codexHome 'config.toml'),
        $isolatedCodexConfig.TrimStart() + "`n",
        [System.Text.UTF8Encoding]::new($false))
    [System.Environment]::SetEnvironmentVariable('CODEX_HOME', $codexHome)
    $codexVersionOutput = @(& $CodexCommand --version 2>&1)
    if ($LASTEXITCODE -ne 0) {
        throw "Codex version check failed: $($codexVersionOutput -join ' | ')"
    }
    $codexOutput = @(& $CodexCommand -C $workspaceRoot mcp get unity_resdb --json 2>&1)
    if ($LASTEXITCODE -ne 0) {
        throw "Codex project MCP config check failed: $($codexOutput -join ' | ')"
    }
    $codex = ($codexOutput -join "`n") | ConvertFrom-Json
    Assert-ResDBCodexServer -Label 'Codex project configuration' -Server $codex `
        -ExpectedArguments @(
        '-NoProfile',
        '-NonInteractive',
        '-ExecutionPolicy',
        'Bypass',
        '-File',
        'FixtureProject\Library\ResDB\runtime\Start-UnityResDBMcp.ps1',
        '-ProjectRoot',
        'FixtureProject') -ExpectedTools $expectedTools

    [System.Environment]::SetEnvironmentVariable('CODEX_HOME', $templateCodexHome)
    $templateOutput = @(& $CodexCommand -C ([System.IO.Path]::GetTempPath()) `
        mcp get unity_resdb --json 2>&1)
    if ($LASTEXITCODE -ne 0) {
        throw "Codex template config check failed: $($templateOutput -join ' | ')"
    }
    $template = ($templateOutput -join "`n") | ConvertFrom-Json
    Assert-ResDBCodexServer -Label 'Codex template configuration' -Server $template `
        -ExpectedArguments @(
        '-NoProfile',
        '-NonInteractive',
        '-ExecutionPolicy',
        'Bypass',
        '-File',
        'Library\ResDB\runtime\Start-UnityResDBMcp.ps1',
        '-ProjectRoot',
        '.') -ExpectedTools $expectedTools
    $codexTimer.Stop()
} finally {
    [System.Environment]::SetEnvironmentVariable('CODEX_HOME', $previousCodexHome)
}

$userConfigAfter = Get-ResDBUserConfigState
$userConfigAfterJson = ConvertTo-Json $userConfigAfter -Depth 4 -Compress
if ($userConfigBeforeJson -cne $userConfigAfterJson) {
    throw 'A known user-level Codex configuration or authentication file changed during acceptance.'
}

$active = Get-Content -LiteralPath $activePath -Raw -Encoding UTF8 | ConvertFrom-Json
$manifestPath = Join-Path $runtimeBase (
    ([string]$active.runtime_directory).Replace('/', '\') + '\' + [string]$active.manifest_file)
$actualManifestHash = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualManifestHash -cne [string]$active.manifest_sha256) {
    throw 'Active runtime manifest changed after client acceptance.'
}

$report = [ordered]@{
    report_schema_version = 1
    phase = 'integration-c4-v1'
    outcome = 'pass'
    distribution_flavor = $flavor
    generated_utc = [System.DateTime]::UtcNow.ToString('O')
    runtime = [ordered]@{
        server_version = [string]$active.server_version
        runtime_identifier = [string]$active.runtime_identifier
        runtime_directory = [string]$active.runtime_directory
        manifest_sha256 = [string]$active.manifest_sha256
        launcher_project_local = $true
    }
    official_sdk = [ordered]@{
        outcome = [string]$sdkReport.outcome
        tool_count = [int]$sdkReport.tools.count
        startup_ms = [double]$sdkReport.calls.startup_ms
        status_ms = [double]$sdkReport.calls.status_ms
        search_ms = [double]$sdkReport.calls.search_ms
        get_ms = [double]$sdkReport.calls.get_ms
        dependencies_ms = [double]$sdkReport.calls.dependencies_ms
        references_ms = [double]$sdkReport.calls.references_ms
        search_item_count = [int]$sdkReport.calls.search_item_count
        absolute_path_leaked = [bool]$sdkReport.runtime.absolute_path_leaked
    }
    codex = [ordered]@{
        version = ($codexVersionOutput -join ' ').Trim()
        project_config_loaded = $true
        template_config_loaded = $true
        isolated_config_home = $true
        enabled_tools = $expectedTools
        elapsed_ms = [System.Math]::Round($codexTimer.Elapsed.TotalMilliseconds, 3)
    }
    isolation = [ordered]@{
        user_codex_config_and_auth_unchanged = $true
        network_transport_configured = $false
        generated_state_under_library_resdb = $true
    }
}

New-Item -ItemType Directory -Force -Path $reportRoot | Out-Null
$jsonPath = Join-Path $reportRoot ('client-' + $flavor + '.json')
$markdownPath = Join-Path $reportRoot ('client-' + $flavor + '.md')
[System.IO.File]::WriteAllText(
    $jsonPath,
    (ConvertTo-Json $report -Depth 8) + "`n",
    [System.Text.UTF8Encoding]::new($false))
$markdown = @"
# Integration C-4 client acceptance ($flavor)

- Outcome: pass
- Runtime: $($active.runtime_identifier), server $($active.server_version)
- Runtime directory: $($active.runtime_directory)
- Manifest SHA-256: $($active.manifest_sha256)
- Official SDK tools: $($sdkReport.tools.count)
- Official SDK startup: $($sdkReport.calls.startup_ms) ms
- Official SDK status: $($sdkReport.calls.status_ms) ms
- Official SDK search: $($sdkReport.calls.search_ms) ms
- Official SDK get: $($sdkReport.calls.get_ms) ms
- Official SDK dependencies: $($sdkReport.calls.dependencies_ms) ms
- Official SDK references: $($sdkReport.calls.references_ms) ms
- Codex: $(($codexVersionOutput -join ' ').Trim()), project and template configs loaded
- User-level Codex config/auth changed: false
- Network transport configured: false
"@
[System.IO.File]::WriteAllText(
    $markdownPath,
    $markdown.TrimStart() + "`n",
    [System.Text.UTF8Encoding]::new($false))

Write-Host "Client acceptance passed: $jsonPath"
