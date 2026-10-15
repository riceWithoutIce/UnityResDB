[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string] $EvidenceRoot
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ToolchainEnvironment.Common.ps1')
. (Join-Path $PSScriptRoot 'ValidationWorkspace.Common.ps1')
$repository = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..\..'))
$evidence = Get-ValidationCanonicalPath -Path $EvidenceRoot -RequireAbsolute
$ownedRoot = Join-Path $repository '.codex-artifacts'
if (-not (Test-ValidationPathDescendant -Path $evidence -Root $ownedRoot)) {
    throw 'Toolchain environment test evidence must be under repository .codex-artifacts.'
}
$null = Assert-ValidationNoReparsePath -Path $evidence
if (-not (Test-Path -LiteralPath $evidence -PathType Container)) {
    throw 'Create the explicit evidence directory before testing.'
}
$runRoot = Join-Path $evidence ('probe-' + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $runRoot
$ownerPath = Join-Path $runRoot 'owner.json'
$owner = [Guid]::NewGuid().ToString('N')
[IO.File]::WriteAllText($ownerPath, $owner, [Text.UTF8Encoding]::new($false))
$results = [Collections.Generic.List[object]]::new()
$before = Get-ResDBPersistentEnvironmentSnapshot
$processPolicyBefore = [Environment]::GetEnvironmentVariable(
    'DOTNET_ADD_GLOBAL_TOOLS_TO_PATH', [EnvironmentVariableTarget]::Process)
$pending = $null
$cleanup = 'not_attempted'

function Require-EnvironmentCondition {
    param([bool] $Condition, [string] $Message)
    if (-not $Condition) { throw $Message }
}

function Invoke-EnvironmentFixture {
    param([string] $Name, [scriptblock] $Action)
    & $Action
    Require-EnvironmentCondition ((Get-ResDBPersistentEnvironmentSnapshot) -ceq $before) 'Persistent environment drift.'
    Require-EnvironmentCondition ([Environment]::GetEnvironmentVariable(
        'DOTNET_ADD_GLOBAL_TOOLS_TO_PATH', [EnvironmentVariableTarget]::Process) -ceq $processPolicyBefore) 'Process policy was not restored.'
    $results.Add([ordered]@{ name = $Name; status = 'pass' })
}

try {
    Invoke-EnvironmentFixture 'process_policy_overrides_caller_and_restores_on_success' {
        Invoke-ResDBToolchainEnvironment -EnvironmentVariables @{
            DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'true'
        } -Action {
            Require-EnvironmentCondition ($env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH -ceq 'false') 'PATH registration was not suppressed.'
        }
    }
    Invoke-EnvironmentFixture 'initiating_failure_and_process_restoration' {
        $caught = $null
        try {
            Invoke-ResDBToolchainEnvironment -EnvironmentVariables @{
                DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'true'
            } -Action { throw 'injected_environment_failure' }
        } catch { $caught = $_ }
        Require-EnvironmentCondition ($null -ne $caught -and $caught.Exception.Message -ceq 'injected_environment_failure') 'Initiating failure changed.'
    }
    Invoke-EnvironmentFixture 'cooperative_cancellation_and_process_restoration' {
        $caught = $null
        try {
            Invoke-ResDBToolchainEnvironment -EnvironmentVariables @{
                DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'true'
            } -Action { throw [OperationCanceledException]::new('injected_environment_cancelled') }
        } catch { $caught = $_ }
        Require-EnvironmentCondition ($null -ne $caught -and $caught.Exception -is [OperationCanceledException] -and
            $caught.Exception.Message -ceq 'injected_environment_cancelled') 'Cancellation type or reason changed.'
    }
    Invoke-EnvironmentFixture 'persistent_drift_guard_and_initiating_error_preservation' {
        # Simulate snapshot drift locally; never mutate the real User/Machine environment.
        & {
            $script:EnvironmentSnapshotSequence = 0
            function Get-ResDBPersistentEnvironmentSnapshot {
                $script:EnvironmentSnapshotSequence++
                return [string]$script:EnvironmentSnapshotSequence
            }
            $caught = $null
            try {
                Invoke-ResDBToolchainEnvironment -EnvironmentVariables @{ RESDB_ENVIRONMENT_PROBE = 'local' } -Action { }
            } catch { $caught = $_ }
            Require-EnvironmentCondition ($null -ne $caught -and $caught.Exception.Message -ceq
                'resdb_toolchain_persistent_environment_changed') 'Successful work concealed persistent drift.'
            $caught = $null
            try {
                Invoke-ResDBToolchainEnvironment -EnvironmentVariables @{ RESDB_ENVIRONMENT_PROBE = 'local' } -Action { throw 'injected_primary_failure' }
            } catch { $caught = $_ }
            Require-EnvironmentCondition ($null -ne $caught -and $caught.Exception.Message -ceq 'injected_primary_failure' -and
                $caught.Exception.Data['persistent_environment_error'] -ceq 'resdb_toolchain_persistent_environment_changed') 'Drift masked initiating failure or lost secondary evidence.'
        }
    }

    $wrappers = @(
        @('project-service-poc/scripts/ProjectService.Common.ps1', 'Invoke-ProjectServiceDotNet'),
        @('stable-reader-poc/scripts/StableReader.Common.ps1', 'Invoke-StableReaderDotNet'),
        @('unity-yaml-provider-poc/scripts/Provider.Common.ps1', 'Invoke-ProviderDotNet'),
        @('fact-aggregator-poc/scripts/Aggregator.Common.ps1', 'Invoke-AggregatorDotNet'),
        @('parser-selection-poc/scripts/ParserSelection.Common.ps1', 'Invoke-ParserSelectionDotNet'),
        @('resdb-mcp/scripts/Toolchain.Common.ps1', 'Invoke-ResDBDotNet')
    )
    foreach ($wrapper in $wrappers) {
        . (Join-Path $PSScriptRoot ('..\' + $wrapper[0]))
        $probeCliHome = Join-Path $runRoot $wrapper[1]
        $null = New-Item -ItemType Directory -Path $probeCliHome
        $state = [pscustomobject]@{ Environment = [ordered]@{
            DOTNET_CLI_HOME = $probeCliHome
            DOTNET_NOLOGO = '1'
            DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
            DOTNET_CLI_TELEMETRY_OPTOUT = '1'
            DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'true'
            DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = 'true'
            TEMP = $runRoot
            TMP = $runRoot
        } }
        Invoke-EnvironmentFixture ($wrapper[1] + '_fresh_home_sdk_help') {
            & $wrapper[1] -Arguments @('help') -ToolchainState $state | Out-Null
            Require-EnvironmentCondition (@(Get-ChildItem -LiteralPath $probeCliHome -Recurse -File -Filter '*.dotnetFirstUseSentinel').Count -gt 0) 'SDK first-use path was not exercised.'
        }
    }
    Invoke-EnvironmentFixture 'sdk_nonzero_exit_preserves_reason_without_environment_drift' {
        $caught = $null
        try {
            Invoke-ResDBDotNet -Arguments @('--resdb-invalid-environment-probe') -ToolchainState $state 2>$null | Out-Null
        } catch { $caught = $_ }
        Require-EnvironmentCondition ($null -ne $caught -and $caught.Exception.Message -match '^dotnet failed with exit code [1-9][0-9]*\.$') 'SDK exit failure was lost.'
    }
} catch {
    $pending = $_
} finally {
    try {
        $null = Assert-ValidationNoReparsePath -Path $runRoot
        Assert-ValidationTreeHasNoReparsePoint -Path $runRoot
        Require-EnvironmentCondition ((Test-ValidationPathDescendant -Path $runRoot -Root $evidence) -and
            [IO.File]::ReadAllText($ownerPath) -ceq $owner) 'Test cleanup ownership mismatch.'
        Remove-Item -LiteralPath $runRoot -Recurse -Force
        $cleanup = 'removed'
    } catch {
        $cleanup = $_.Exception.Message
        if ($null -eq $pending) { $pending = $_ }
    }
    $unchanged = (Get-ResDBPersistentEnvironmentSnapshot) -ceq $before
    $receipt = [ordered]@{
        status = $(if ($null -eq $pending -and $unchanged) { 'success' } else { 'failure' })
        fixtures_passed = $results.Count
        fixtures = $results.ToArray()
        persistent_environment = $(if ($unchanged) { 'unchanged' } else { 'changed' })
        cleanup_outcome = $cleanup
        original_error = $(if ($null -eq $pending) { 'none' } else { $pending.Exception.Message })
        not_run = @('restore', 'build', 'TASK-077 selector', 'Unity/MCP', 'Runtime publish/install', 'real resources', 'Full Rebuild')
    }
    $receiptPath = Join-Path $evidence ((Split-Path -Leaf $runRoot) + '-result.json')
    [IO.File]::WriteAllText($receiptPath, ($receipt | ConvertTo-Json -Depth 8), [Text.UTF8Encoding]::new($false))
    $receipt | ConvertTo-Json -Depth 8
}
if ($null -ne $pending) { throw $pending }
if (-not $unchanged) { throw 'Persistent environment changed during validation.' }
