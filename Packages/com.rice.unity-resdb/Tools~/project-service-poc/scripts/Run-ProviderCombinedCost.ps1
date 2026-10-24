[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9][A-Za-z0-9._-]{0,59}$')][string] $RunId,
    [Parameter(Mandatory)][ValidateRange(30, 1800)][int] $HardTimeoutSeconds,
    [string] $ValidationRoot
)

# Operational entry only. A source-only repair grant does not authorize invoking it.
$script:CombinedClock = [Diagnostics.Stopwatch]::StartNew()
$script:CombinedBudgetMilliseconds = 1000L * $HardTimeoutSeconds
$script:CombinedDeadline = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() + $script:CombinedBudgetMilliseconds
. (Join-Path $PSScriptRoot 'ProjectService.Common.ps1')
. (Join-Path $PSScriptRoot 'ProviderCombinedCost.Common.ps1')
$repository = $script:ProjectServiceRepositoryRoot
$script:CombinedCommandNumber = 0
$script:CombinedLastCommand = $null
$script:CombinedAttemptRoot = Join-Path $repository ('.codex-artifacts/task119-attempts/' + $RunId)
$script:CombinedCommandRoot = Join-Path $script:CombinedAttemptRoot 'evidence/commands'
$evidence = Join-Path $script:CombinedAttemptRoot 'evidence'
$failure = $null
$secondary = [Collections.Generic.List[string]]::new()
$states = [ordered]@{}
$variants = [Collections.Generic.List[object]]::new()
$phases = [ordered]@{ stage = 'NOT_RUN'; baseline_Harness = 'NOT_RUN'; baseline_Production = 'NOT_RUN'
    candidate_Harness = 'NOT_RUN'; candidate_Production = 'NOT_RUN'; prepare = 'NOT_RUN'
    checks = 'NOT_RUN'; evaluate = 'NOT_RUN'; adjacent = 'NOT_RUN' }
$persistentBefore = $null
$protectedBefore = $null
$processBefore = [ordered]@{}
$processNames = @('DOTNET_CLI_HOME', 'DOTNET_NOLOGO', 'DOTNET_SKIP_FIRST_TIME_EXPERIENCE',
    'DOTNET_GENERATE_ASPNET_CERTIFICATE', 'DOTNET_ADD_GLOBAL_TOOLS_TO_PATH', 'DOTNET_CLI_TELEMETRY_OPTOUT',
    'DOTNET_CLI_UI_LANGUAGE', 'MSBUILDDISABLENODEREUSE', 'NUGET_PACKAGES', 'NUGET_HTTP_CACHE_PATH',
    'NUGET_PLUGINS_CACHE_PATH', 'TEMP', 'TMP', 'TMPDIR', 'UNITY_RESDB_VALIDATION_ROOT',
    'FACT_AGGREGATOR_PROVIDER_LOCK_FILE', 'RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS',
    'RESDB_COMBINED_ATTEMPT_ROOT', 'RESDB_COMBINED_COMMAND_ROOT', 'RESDB_COMBINED_EVIDENCE',
    'RESDB_COMBINED_BINDING', 'RESDB_COMBINED_OPERATION', 'RESDB_COMBINED_ADMISSION',
    'PROJECT_SERVICE_VALIDATION_SOURCE_SHA256', 'PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY',
    'PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256', 'PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256',
    'PROJECT_SERVICE_ARTIFACTS_ROOT', 'RESDB_ARTIFACTS_ROOT', 'STABLE_READER_ARTIFACTS_ROOT',
    'FACT_AGGREGATOR_ARTIFACTS_ROOT', 'UNITY_YAML_PROVIDER_ARTIFACTS_ROOT')

function Set-CombinedVariant {
    param([string] $Root)
    $script:ProjectServiceRepositoryRoot = $Root
    $script:ProjectServiceToolRoot = Join-Path $Root 'Packages/com.rice.unity-resdb/Tools~/project-service-poc'
    $script:ProjectServiceProject = Join-Path $script:ProjectServiceToolRoot 'src/UnityResDB.ProjectService.Poc/UnityResDB.ProjectService.Poc.csproj'
    $script:ProjectServiceNuGetConfig = Join-Path $script:ProjectServiceToolRoot 'NuGet.config'
    $script:ProjectServiceSidecarRoot = Join-Path $Root 'Packages/com.rice.unity-resdb/Tools~/resdb-mcp'
    $script:ProjectServiceSidecarProject = Join-Path $script:ProjectServiceSidecarRoot 'src/UnityResDB.Sidecar/UnityResDB.Sidecar.csproj'
    $script:ProjectServiceSidecarNuGetConfig = Join-Path $script:ProjectServiceSidecarRoot 'NuGet.config'
}

function Get-CombinedInputs {
    $files = [Collections.Generic.List[object]]::new()
    foreach ($relative in @('Packages/com.rice.unity-resdb/Tools~', 'Packages/com.rice.unity-resdb/Editor', 'docs')) {
        foreach ($file in @(Get-ProviderCombinedInventory (Join-Path $repository $relative))) {
            $files.Add([pscustomobject]@{path = $relative + '/' + $file.path; sha256 = $file.sha256})
        }
    }
    foreach ($name in @('global.json', 'NuGet.config', 'Directory.Build.props', 'Directory.Build.targets', 'Directory.Packages.props')) {
        if (Test-Path -LiteralPath (Join-Path $repository $name) -PathType Leaf) {
            $files.Add([pscustomobject]@{path = $name; sha256 = Get-ProviderCombinedHash (Join-Path $repository $name)})
        }
    }
    return @($files | Sort-Object path -CaseSensitive)
}

function Get-CombinedProtected {
    # Fresh current-state inventory; historical manifests are not used as a before proof.
    $paths = @('.codex/config.toml')
    foreach ($relative in @('FixtureProject/Assets/Editor', 'FixtureProject/Packages', 'FixtureProject/ProjectSettings')) {
        foreach ($file in @(Get-ProviderCombinedInventory (Join-Path $repository $relative))) { $paths += $relative + '/' + $file.path }
    }
    return @($paths | Sort-Object -Unique | ForEach-Object {
        $path = Join-Path $repository $_
        [pscustomobject]@{path = $_; exists = (Test-Path -LiteralPath $path -PathType Leaf)
            sha256 = $(if (Test-Path -LiteralPath $path -PathType Leaf) { Get-ProviderCombinedHash $path } else { $null })}
    })
}

function Get-CombinedBuildInventory {
    param([string] $Root)
    $null = Assert-ValidationTreeHasNoReparsePoint -Path $Root
    return @(Get-ChildItem -LiteralPath $Root -Recurse -File | Sort-Object FullName | ForEach-Object {
        [pscustomobject]@{path = [IO.Path]::GetRelativePath($Root, $_.FullName).Replace('\', '/')
            sha256 = Get-ProviderCombinedHash $_.FullName}
    })
}

function Get-CombinedInheritedInputs {
    $files = [Collections.Generic.List[object]]::new()
    for ($parent = [IO.Directory]::GetParent($repository); $null -ne $parent; $parent = $parent.Parent) {
        foreach ($name in @('global.json', 'NuGet.config', 'Directory.Build.props', 'Directory.Build.targets', 'Directory.Packages.props')) {
            $path = Join-Path $parent.FullName $name
            if (Test-Path -LiteralPath $path -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $path
                $files.Add([pscustomobject]@{path = $path; sha256 = Get-ProviderCombinedHash $path})
            }
        }
    }
    return @($files | Sort-Object path -CaseSensitive)
}

# Refuse collision before writing anything into an earlier attempt.
$null = Assert-ValidationNoReparsePath -Path $script:CombinedAttemptRoot
if (Test-Path -LiteralPath $script:CombinedAttemptRoot) { throw 'combined_attempt_exists' }
if ($PSBoundParameters.ContainsKey('ValidationRoot')) { throw 'combined_external_validation_root_not_supported' }
$null = New-Item -ItemType Directory -Path $script:CombinedAttemptRoot
try {
    $null = New-Item -ItemType Directory -Path $script:CombinedCommandRoot -Force
    Write-ValidationJsonNew -Path (Join-Path $evidence 'attempt-start.json') -Value @{
        schema = 'provider-combined-attempt-v1'; run_id = $RunId; budget_seconds = $HardTimeoutSeconds
        deadline_unix_ms = $script:CombinedDeadline; evidence_reserve_ms = 10000
        historical_attempt = 'task119-development'; historical_cumulative_seconds = 'UNKNOWN'
        budget_scope = 'new separately authorized attempt; no historical reset'
        cleanup_policy = 'retain entire task-owned attempt, including partial sources/builds/cache/logs'
    }
    $persistentBefore = Get-ResDBPersistentEnvironmentSnapshot
    foreach ($name in $processNames) { $processBefore[$name] = [Environment]::GetEnvironmentVariable($name, 'Process') }
    $protectedBefore = @(Get-CombinedProtected)
    Write-ValidationJsonNew (Join-Path $evidence 'protected-before.json') $protectedBefore
    $inputs = @(Get-CombinedInputs)
    Write-ValidationJsonNew (Join-Path $evidence 'inputs-before.json') $inputs
    # Explicitly bind inherited build configuration above the repository too.
    $ancestorInputs = @(Get-CombinedInheritedInputs)
    Write-ValidationJsonNew (Join-Path $evidence 'inherited-inputs.json') @{files = $ancestorInputs}
    $provider = 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/'
    $expectedBaseline = [ordered]@{
        ($provider + 'UnityYamlReferenceEventConsumer.cs') = '521b7a615febc67304a6336eff2f27608c5d0144c54850023b56e0b573f7d5fe'
        ($provider + 'ReferenceNormalization.cs') = 'a724e3a67270dd0f7152660f614eef0bf60e418074354cf44ceb75cc99799bd6'
    }
    $frozen = [ordered]@{}
    foreach ($role in @('baseline', 'candidate')) {
        Assert-ProviderCombinedBudget
        $root = Join-Path $script:CombinedAttemptRoot ('variants/' + $role)
        $null = New-Item -ItemType Directory -Path $root
        foreach ($file in $inputs) {
            $target = Join-Path $root $file.path
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath (Join-Path $repository $file.path) -Destination $target
            if ((Get-ProviderCombinedHash $target) -cne $file.sha256) { throw 'combined_staging_source_drift' }
        }
        if ($role -ceq 'baseline') {
            foreach ($relative in $expectedBaseline.Keys) {
                $archive = Join-Path $repository ('.codex-artifacts/task117-development/task-start/' + $relative)
                if ((Get-ProviderCombinedHash $archive) -cne $expectedBaseline[$relative]) { throw 'combined_baseline_archive_drift' }
                Copy-Item -LiteralPath $archive -Destination (Join-Path $root $relative)
            }
        }
        $frozen[$role] = @(Get-ProviderCombinedInventory $root)
        Write-ValidationJsonNew (Join-Path $evidence ($role + '-source.json')) $frozen[$role]
    }
    # Compare both complete key sets, so added and missing ancillary files cannot escape.
    $old = @{}; $current = @{}
    foreach ($file in $frozen.baseline) { $old[$file.path] = $file.sha256 }
    foreach ($file in $frozen.candidate) { $current[$file.path] = $file.sha256 }
    $delta = @(@($old.Keys) + @($current.Keys) | Sort-Object -Unique | Where-Object { $old[$_] -cne $current[$_] })
    if ($delta.Count -ne 2 -or @($delta | Where-Object { $_ -notin $expectedBaseline.Keys }).Count -ne 0) {
        throw 'combined_exact_two_file_delta'
    }
    Write-ValidationJsonNew (Join-Path $evidence 'source-admission.json') @{
        exact_two_file_delta = $delta; inputs_sha256 = Get-ProviderCombinedHash (Join-Path $evidence 'inputs-before.json')
        inherited_inputs_sha256 = Get-ProviderCombinedHash (Join-Path $evidence 'inherited-inputs.json')
        baseline_source_sha256 = Get-ProviderCombinedHash (Join-Path $evidence 'baseline-source.json')
        candidate_source_sha256 = Get-ProviderCombinedHash (Join-Path $evidence 'candidate-source.json')
    }
    $phases.stage = 'PASS'

    foreach ($role in @('baseline', 'candidate')) {
        Set-CombinedVariant (Join-Path $script:CombinedAttemptRoot ('variants/' + $role))
        $state = New-ProjectServiceValidationToolchain -RunId ($RunId + '-' + $role) `
            -ValidationRoot (Join-Path $script:CombinedAttemptRoot ('workspaces/' + $role))
        $states[$role] = $state
        foreach ($env in @($state.HarnessEnvironment, $state.ProductionEnvironment)) {
            $env['RESDB_COMBINED_ATTEMPT_ROOT'] = $script:CombinedAttemptRoot
            $env['RESDB_COMBINED_COMMAND_ROOT'] = $script:CombinedCommandRoot
            $env['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$script:CombinedDeadline
            $env['DOTNET_CLI_UI_LANGUAGE'] = 'en-US'
        }
        $locks = Get-ProjectServiceValidationLockDigests
        foreach ($graph in @('Harness', 'Production')) {
            Assert-ProviderCombinedBudget
            $phases[$role + '_' + $graph] = 'STARTED'
            if ($graph -ceq 'Harness') {
                Invoke-ProjectServiceLockedRestore -ToolchainState $state -ExpectedLockDigests $locks
                $project = $script:ProjectServiceProject; $env = $state.HarnessEnvironment
            } else {
                Invoke-ProjectServiceSidecarProductionLockedRestore -ToolchainState $state -ExpectedLockDigests $locks
                $project = $script:ProjectServiceSidecarProject; $env = $state.ProductionEnvironment
            }
            $properties = @(Get-ProjectServiceValidationGraphProperties -ToolchainState $state -Graph $graph)
            Invoke-ProjectServiceDotNet -ToolchainState $state -EnvironmentVariables $env -Arguments (@(
                'build', $project, '--configuration', 'Release', '--runtime', 'win-x64', '--no-restore',
                '--no-incremental', '--disable-build-servers', '-maxcpucount:1', '-p:UseSharedCompilation=false',
                '-p:BuildProjectReferences=true', '-warnaserror', '-consoleloggerparameters:Summary') + $properties)
            $buildText = [IO.File]::ReadAllText($script:CombinedLastCommand.stdout) + [IO.File]::ReadAllText($script:CombinedLastCommand.stderr)
            if ($buildText -notmatch '(?m)^\s*0 Warning\(s\)\s*$' -or $buildText -notmatch '(?m)^\s*0 Error\(s\)\s*$') {
                throw 'combined_zero_warning_error_summary_missing'
            }
            Assert-ProjectServiceGraphBuildOutputs -ToolchainState $state -Graph $graph
            Assert-ProjectServiceValidationDigestsEqual -Expected $locks -Actual (Get-ProjectServiceValidationLockDigests) -FailureCode 'combined_lock_drift'
            $phases[$role + '_' + $graph] = 'PASS'
        }
        Assert-ProviderCombinedInventory -Root $script:ProjectServiceRepositoryRoot -Expected $frozen[$role]
        $buildManifest = Join-Path $evidence ($role + '-builds.json')
        Write-ValidationJsonNew $buildManifest @{
            Harness = @{root = $state.Layout.HarnessGraphRoot; files = @(Get-CombinedBuildInventory $state.Layout.HarnessGraphRoot)}
            Production = @{root = $state.Layout.ProductionGraphRoot; files = @(Get-CombinedBuildInventory $state.Layout.ProductionGraphRoot)}
            options = @{configuration = 'Release'; runtime = 'win-x64'; no_incremental = $true; warnings_as_errors = $true; max_cpu = 1}
        }
        $assembly = Join-Path $state.Layout.HarnessProjectServiceArtifactsRoot 'bin/UnityResDB.ProjectService.Poc/Release/net10.0/win-x64/UnityResDB.ProjectService.Poc.dll'
        $production = Join-Path $state.Layout.ProductionSidecarArtifactsRoot 'bin/UnityResDB.Sidecar/Release/net10.0/win-x64/UnityResDB.Sidecar.exe'
        $manifest = Join-Path $evidence ($role + '-source.json')
        $variants.Add([ordered]@{Role = $role; Assembly = $assembly; AssemblySha256 = Get-ProviderCombinedHash $assembly
            ProductionAssembly = $production; ProductionSha256 = Get-ProviderCombinedHash $production
            SourceManifest = $manifest; SourceSha256 = Get-ProviderCombinedHash $manifest
            BuildManifest = $buildManifest; BuildManifestSha256 = Get-ProviderCombinedHash $buildManifest
            ConsumerSha256 = Get-ProviderCombinedHash (Join-Path $script:ProjectServiceRepositoryRoot ($provider + 'UnityYamlReferenceEventConsumer.cs'))
            NormalizerSha256 = Get-ProviderCombinedHash (Join-Path $script:ProjectServiceRepositoryRoot ($provider + 'ReferenceNormalization.cs'))})
    }

    $state = $states.candidate
    Set-CombinedVariant (Join-Path $script:CombinedAttemptRoot 'variants/candidate')
    $env = $state.HarnessEnvironment
    $project = Join-Path $state.Context.WorkRoot 'synthetic-project'
    $null = New-Item -ItemType Directory -Path $project
    foreach ($directory in @('Assets', 'Packages', 'ProjectSettings')) {
        $null = New-Item -ItemType Directory -Path (Join-Path $project $directory)
    }
    $env['RESDB_COMBINED_EVIDENCE'] = $evidence
    $env['PROJECT_SERVICE_VALIDATION_SOURCE_SHA256'] = $variants[1].SourceSha256
    $env['PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY'] = $state.Context.RootState.RepositoryIdentity
    $env['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] = $variants[1].AssemblySha256
    $env['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] = $variants[1].ProductionSha256
    $env['RESDB_COMBINED_OPERATION'] = 'prepare'; $phases.prepare = 'STARTED'
    Invoke-ProjectServiceDotNet -ToolchainState $state -EnvironmentVariables $env -Arguments @(
        $variants[1].Assembly, 'focused-provider-combined-cost', '--project-root', $project, '--run-id', 'combined-prepare')
    $phases.prepare = 'PASS'
    $corpus = Get-Content -LiteralPath (Join-Path $evidence 'corpus.json') -Raw | ConvertFrom-Json -Depth 20
    if ($corpus.input_sha256 -cne '6877afd3e7c5bc573b864ca3c25c360a2c1688f163e14ff1fbe9907e590755d2' -or
        $corpus.source_meta_bytes -ne 8659712 -or $corpus.facts_per_traversal -ne 73760 -or @($corpus.specs).Count -ne 32) {
        throw 'combined_corpus_admission'
    }
    $bindingPath = Join-Path $evidence 'binding.json'
    Write-ValidationJsonNew $bindingPath @{Variants = @($variants); Corpus = $corpus.corpus; Manifest = $corpus.manifest}
    $env['RESDB_COMBINED_BINDING'] = $bindingPath
    $env['RESDB_COMBINED_OPERATION'] = 'checks'; $phases.checks = 'STARTED'
    Invoke-ProjectServiceDotNet -ToolchainState $state -EnvironmentVariables $env -Arguments @(
        $variants[1].Assembly, 'focused-provider-combined-cost', '--project-root', $project, '--run-id', 'combined-checks')
    $checksPath = Join-Path $evidence 'checks.json'
    $checks = Get-Content -LiteralPath $checksPath -Raw | ConvertFrom-Json -Depth 20
    if (-not $checks.complete -or $checks.comparer_checks -ne 12 -or $checks.ownership_checks -ne 9 -or
        $checks.measured_children_started -ne 0) { throw 'combined_checks_admission' }
    $phases.checks = 'PASS'
    # No archive/corpus/build scans run concurrently with the six final windows.
    if (($inputs | ConvertTo-Json -Depth 5 -Compress) -cne ((Get-CombinedInputs) | ConvertTo-Json -Depth 5 -Compress)) { throw 'combined_real_input_drift' }
    if (($ancestorInputs | ConvertTo-Json -Depth 5 -Compress) -cne
        ((Get-CombinedInheritedInputs) | ConvertTo-Json -Depth 5 -Compress)) { throw 'combined_inherited_input_drift' }
    foreach ($role in @('baseline', 'candidate')) {
        Assert-ProviderCombinedInventory -Root (Join-Path $script:CombinedAttemptRoot ('variants/' + $role)) -Expected $frozen[$role]
        $builds = Get-Content -LiteralPath (Join-Path $evidence ($role + '-builds.json')) -Raw | ConvertFrom-Json -Depth 20
        foreach ($graph in @('Harness', 'Production')) {
            $actual = @(Get-CombinedBuildInventory $builds.$graph.root)
            if (($actual | ConvertTo-Json -Depth 5 -Compress) -cne ($builds.$graph.files | ConvertTo-Json -Depth 5 -Compress)) { throw 'combined_build_drift' }
        }
    }
    Assert-ProviderCombinedBudget
    $admissionPath = Join-Path $evidence 'ready.json'
    Write-ValidationJsonNew $admissionPath @{ready = $true; binding_sha256 = Get-ProviderCombinedHash $bindingPath
        checks = $checksPath; checks_sha256 = Get-ProviderCombinedHash $checksPath
        corpus = (Join-Path $evidence 'corpus.json'); corpus_sha256 = Get-ProviderCombinedHash (Join-Path $evidence 'corpus.json')
        source_admission = (Join-Path $evidence 'source-admission.json')
        source_admission_sha256 = Get-ProviderCombinedHash (Join-Path $evidence 'source-admission.json')
        deadline_unix_ms = $script:CombinedDeadline; remaining_ms = Get-ProviderCombinedRemaining; expected_children = 6}
    $env['RESDB_COMBINED_ADMISSION'] = $admissionPath
    $env['RESDB_COMBINED_OPERATION'] = 'evaluate'; $phases.evaluate = 'STARTED'
    Invoke-ProjectServiceDotNet -ToolchainState $state -EnvironmentVariables $env -Arguments @(
        $variants[1].Assembly, 'focused-provider-combined-cost', '--project-root', $project, '--run-id', 'combined-evaluate')
    $comparison = Get-Content -LiteralPath (Join-Path $evidence 'comparison.json') -Raw | ConvertFrom-Json -Depth 50
    $adjacent = Get-Content -LiteralPath (Join-Path $evidence 'adjacent.json') -Raw | ConvertFrom-Json -Depth 20
    if (-not $comparison.complete -or $comparison.functional_verdict -cne 'PASS' -or @($comparison.observations).Count -ne 6 -or
        $adjacent.expected -ne 9 -or $adjacent.actual -ne 9 -or @($adjacent.results | Where-Object { -not $_.Passed }).Count -ne 0) {
        throw 'combined_final_inventory_incomplete'
    }
    $phases.evaluate = 'PASS'; $phases.adjacent = 'PASS'
} catch {
    $failure = $_
    if ($failure.Exception.Data.Contains('combined_secondary_errors')) {
        foreach ($message in $failure.Exception.Data['combined_secondary_errors']) { $secondary.Add([string]$message) }
    }
}
finally {
    # Deliberately retain the entire owned attempt; no shared cleanup path can erase failures.
    try {
        $protectedAfter = @(Get-CombinedProtected)
        Write-ValidationJsonNew (Join-Path $evidence 'protected-after.json') $protectedAfter
        if ($null -ne $protectedBefore -and ($protectedBefore | ConvertTo-Json -Depth 6 -Compress) -cne
            ($protectedAfter | ConvertTo-Json -Depth 6 -Compress)) { throw 'combined_protected_state_changed' }
    } catch { $secondary.Add($_.Exception.Message) }
    try {
        if ($null -ne $persistentBefore) {
            $persistentAfter = Get-ResDBPersistentEnvironmentSnapshot
            $processRestored = $true
            foreach ($name in $processBefore.Keys) {
                if ([Environment]::GetEnvironmentVariable($name, 'Process') -cne $processBefore[$name]) { $processRestored = $false }
            }
            Write-ValidationJsonNew (Join-Path $evidence 'environment.json') @{
                persistent_before_sha256 = Get-ProviderCombinedTextHash $persistentBefore
                persistent_after_sha256 = Get-ProviderCombinedTextHash $persistentAfter
                persistent_environment_unchanged = ($persistentBefore -ceq $persistentAfter)
                process_environment_restored = $processRestored; certificate_store = 'NOT_INSPECTED'
            }
            if ($persistentBefore -cne $persistentAfter -or -not $processRestored) { throw 'combined_environment_changed' }
        }
    } catch { $secondary.Add($_.Exception.Message) }
    foreach ($phase in @($phases.Keys)) {
        if ($phases[$phase] -ceq 'STARTED') { $phases[$phase] = 'FAILED_OR_INTERRUPTED' }
    }
    try {
        if (Test-Path -LiteralPath (Join-Path $evidence 'adjacent.json') -PathType Leaf) {
            $adjacentReceipt = Get-Content -LiteralPath (Join-Path $evidence 'adjacent.json') -Raw | ConvertFrom-Json -Depth 20
            $phases.adjacent = $(if ($adjacentReceipt.actual -eq 9 -and
                @($adjacentReceipt.results | Where-Object {-not $_.Passed}).Count -eq 0) { 'PASS' } else { 'FAIL' })
        } elseif (Test-Path -LiteralPath (Join-Path $evidence 'adjacent-start.json')) {
            $phases.adjacent = 'STARTED_NO_COMPLETE_RECEIPT'
        }
    } catch { $secondary.Add($_.Exception.Message) }
    $children = @(1..6 | ForEach-Object {
        $raw = Join-Path $evidence ('observation-{0:D2}.json' -f $_)
        $owner = Join-Path $evidence ('observation-{0:D2}.owner.json' -f $_)
        $spawned = Join-Path $evidence ('observation-{0:D2}.spawned.json' -f $_)
        $command = Join-Path $evidence ('observation-{0:D2}.command.json' -f $_)
        [pscustomobject]@{ordinal = $_; state = $(if (Test-Path -LiteralPath $raw) { 'PRESENT_NOT_ADMITTED_BY_THIS_RECEIPT' }
            elseif (Test-Path -LiteralPath $owner) { 'OWNERSHIP_RECEIPT_NO_OBSERVATION' }
            elseif (Test-Path -LiteralPath $spawned) { 'STARTED_NO_OBSERVATION' }
            elseif (Test-Path -LiteralPath $command) { 'ADMITTED_START_UNCONFIRMED' } else { 'NOT_RUN' })}
    })
    $rawInventoryHash = $null
    try {
        $rawInventory = @(Get-ProviderCombinedInventory $evidence)
        Write-ValidationJsonNew (Join-Path $evidence 'raw-inventory.json') $rawInventory
        $rawInventoryHash = Get-ProviderCombinedHash (Join-Path $evidence 'raw-inventory.json')
    } catch { $secondary.Add($_.Exception.Message) }
    if ($script:CombinedClock.ElapsedMilliseconds -gt $script:CombinedBudgetMilliseconds) {
        $secondary.Add('combined_budget_expired_during_finalization')
    }
    $script:CombinedClock.Stop()
    try {
        Write-ValidationJsonNew (Join-Path $evidence 'result.json') @{
            functional_verdict = $(if ($null -eq $failure -and $secondary.Count -eq 0) { 'PASS' } else { 'BLOCKED' })
            evidence_status = $(if ($null -eq $failure -and $secondary.Count -eq 0) { 'WARNING' } else { 'PARTIAL' })
            original_error = $(if ($null -ne $failure) { $failure.Exception.Message } else { $null })
            secondary_errors = @($secondary); phases = $phases; children = $children
            elapsed_ms = $script:CombinedClock.ElapsedMilliseconds; budget_seconds = $HardTimeoutSeconds
            raw_inventory_sha256 = $rawInventoryHash
            command_count = $script:CombinedCommandNumber; cleanup_outcome = 'retained_by_contract'
            historical_cumulative_seconds = 'UNKNOWN'; retention = 'User/Planner decision; no automatic adoption'
        }
    } catch { $secondary.Add($_.Exception.Message) }
}
if ($null -ne $failure) { throw $failure }
if ($secondary.Count -gt 0) { throw ($secondary -join ';') }
Write-Host ('TASK119 terminal evidence: ' + $evidence)
