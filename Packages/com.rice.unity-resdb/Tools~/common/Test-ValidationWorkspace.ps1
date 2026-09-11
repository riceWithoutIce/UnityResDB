[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string] $ValidationRoot,
    [Parameter(Mandatory = $true)][string] $RepositoryRoot,
    [Parameter(Mandatory = $true)][int] $LiveProcessId,
    [Parameter(Mandatory = $true)][long] $LiveProcessStartUtcTicks
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ValidationWorkspace.Common.ps1')

$script:FixtureResults = [System.Collections.Generic.List[object]]::new()
$script:Digest = '0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef'
$script:RunSequence = 0

function Invoke-ValidationFixture {
    param(
        [Parameter(Mandatory = $true)][string] $Name,
        [Parameter(Mandatory = $true)][scriptblock] $Action
    )

    try {
        & $Action
        $script:FixtureResults.Add([pscustomobject]@{
            Name = $Name
            Passed = $true
            Difference = 'none'
        })
    } catch {
        $script:FixtureResults.Add([pscustomobject]@{
            Name = $Name
            Passed = $false
            Difference = $_.Exception.Message.ReplaceLineEndings(' ')
        })
    }
}

function Require-ValidationCondition {
    param(
        [Parameter(Mandatory = $true)][bool] $Condition,
        [Parameter(Mandatory = $true)][string] $Message
    )
    if (-not $Condition) {
        throw $Message
    }
}

function Require-ValidationFailure {
    param(
        [Parameter(Mandatory = $true)][scriptblock] $Action,
        [Parameter(Mandatory = $true)][string] $Code
    )

    try {
        & $Action
    } catch {
        if ($_.Exception.Message.Contains($Code, [StringComparison]::Ordinal)) {
            return
        }
        throw "Expected $Code, observed $($_.Exception.Message)."
    }
    throw "Expected $Code."
}

function Require-NoValidationAtomicJsonResidue {
    param([Parameter(Mandatory = $true)][string] $Path)

    $directory = Split-Path -Parent $Path
    $fileName = [System.IO.Path]::GetFileName($Path)
    $residue = @(Get-ChildItem -LiteralPath $directory -File -Force |
        Where-Object {
            $_.Name -clike "$fileName.tmp-*" -or
            $_.Name -clike "$fileName.bak-*"
        })
    Require-ValidationCondition `
        -Condition ($residue.Count -eq 0) `
        -Message "Atomic JSON residue remained for $fileName."
}

function New-FocusedValidationRun {
    param(
        [string] $Prefix = 'case',
        [Nullable[long]] $AvailableBytesForTest
    )

    $script:RunSequence++
    $arguments = @{
        ValidationRoot = $ValidationRoot
        RepositoryRoot = $RepositoryRoot
        Suite = 'storage-lifecycle'
        RunId = ('{0}-{1:D3}' -f $Prefix, $script:RunSequence)
        MaximumWorkspaceBytes = 1048576
        ReservedBytes = 1048576
    }
    if ($null -ne $AvailableBytesForTest) {
        $arguments.AvailableBytesForTest = $AvailableBytesForTest
    }
    return New-ValidationWorkspaceRun @arguments
}

function Get-OwnRunOwner {
    param([Parameter(Mandatory = $true)] $Context)
    return New-ValidationOwnerRecord `
        -Schema 'unity-resdb-validation-run-owner-v1' `
        -RepositoryIdentity $Context.RootState.RepositoryIdentity `
        -Suite $Context.Suite `
        -RunId $Context.RunId `
        -ResolvedRoot $Context.RunRoot
}

function Set-RunOwnerForTest {
    param(
        [Parameter(Mandatory = $true)] $Context,
        [Parameter(Mandatory = $true)] $Owner
    )
    Write-ValidationAtomicJson -Path $Context.OwnerPath -Value $Owner
}

function Remove-CurrentTestRun {
    param([Parameter(Mandatory = $true)] $Context)
    Set-RunOwnerForTest -Context $Context -Owner (Get-OwnRunOwner -Context $Context)
    Remove-ValidationWorkspaceRun `
        -RootState $Context.RootState `
        -RunPath $Context.RunRoot `
        -Suite $Context.Suite `
        -RunId $Context.RunId
}

Invoke-ValidationFixture 'resolver_precedence_and_repository_default' {
    $previous = $env:UNITY_RESDB_VALIDATION_ROOT
    try {
        $environmentRoot = Join-Path $ValidationRoot 'environment-choice'
        $explicitRoot = Join-Path $ValidationRoot 'explicit-choice'
        $env:UNITY_RESDB_VALIDATION_ROOT = $environmentRoot
        $explicit = Resolve-ValidationWorkspaceRoot `
            -ValidationRoot $explicitRoot `
            -RepositoryRoot $RepositoryRoot
        $environment = Resolve-ValidationWorkspaceRoot -RepositoryRoot $RepositoryRoot
        $env:UNITY_RESDB_VALIDATION_ROOT = $null
        $default = Resolve-ValidationWorkspaceRoot -RepositoryRoot $RepositoryRoot
        Require-ValidationCondition `
            -Condition ($explicit.Source -ceq 'explicit' -and
                (Test-ValidationPathEqual $explicit.Root $explicitRoot)) `
            -Message 'Explicit validation root did not win precedence.'
        Require-ValidationCondition `
            -Condition ($environment.Source -ceq 'environment' -and
                (Test-ValidationPathEqual $environment.Root $environmentRoot)) `
            -Message 'Environment validation root did not win precedence.'
        $expectedDefault = Join-Path `
            $RepositoryRoot `
            '.codex-artifacts\unityresdb-validation'
        Require-ValidationCondition `
            -Condition ($default.Source -ceq 'repository-default' -and
                (Test-ValidationPathEqual $default.Root $expectedDefault)) `
            -Message 'Repository-local default was not selected.'
        Require-ValidationCondition `
            -Condition (-not (Test-ValidationPathDescendant `
                -Path $default.Root `
                -Root ([System.IO.Path]::GetTempPath()))) `
            -Message 'Repository default resolved below system Temp.'
    } finally {
        $env:UNITY_RESDB_VALIDATION_ROOT = $previous
    }
}

Invoke-ValidationFixture 'unsafe_roots_fail_closed' {
    Require-ValidationFailure `
        -Code 'validation_workspace_path_not_absolute' `
        -Action { Resolve-ValidationWorkspaceRoot -ValidationRoot 'relative-root' `
            -RepositoryRoot $RepositoryRoot }
    Require-ValidationFailure `
        -Code 'validation_workspace_root_is_repository_root' `
        -Action { Resolve-ValidationWorkspaceRoot -ValidationRoot $RepositoryRoot `
            -RepositoryRoot $RepositoryRoot }
    Require-ValidationFailure `
        -Code 'validation_workspace_root_uses_system_temp' `
        -Action { Resolve-ValidationWorkspaceRoot `
            -ValidationRoot ([System.IO.Path]::GetTempPath()) `
            -RepositoryRoot $RepositoryRoot }
    Require-ValidationFailure `
        -Code 'validation_workspace_root_uses_protected_evidence' `
        -Action { Resolve-ValidationWorkspaceRoot `
            -ValidationRoot (Join-Path $RepositoryRoot 'FixtureProject\Library\ResDB') `
            -RepositoryRoot $RepositoryRoot }
    Require-ValidationFailure `
        -Code 'validation_workspace_root_is_volume_root' `
        -Action { Resolve-ValidationWorkspaceRoot `
            -ValidationRoot ([System.IO.Path]::GetPathRoot($ValidationRoot)) `
            -RepositoryRoot $RepositoryRoot }
}

Invoke-ValidationFixture 'existing_nonempty_root_cannot_be_claimed' {
    $unowned = Join-Path $ValidationRoot 'unowned-root-fixture'
    $null = New-Item -ItemType Directory -Force -Path $unowned
    Set-Content `
        -LiteralPath (Join-Path $unowned 'foreign.txt') `
        -Value 'not-owned' `
        -Encoding utf8NoBOM
    try {
        Require-ValidationFailure `
            -Code 'validation_workspace_root_unowned' `
            -Action {
                $resolution = Resolve-ValidationWorkspaceRoot `
                    -ValidationRoot $unowned `
                    -RepositoryRoot $RepositoryRoot
                Initialize-ValidationWorkspaceRoot -Resolution $resolution
            }
        Require-ValidationCondition `
            -Condition (-not (Test-Path -LiteralPath (
                Join-Path $unowned 'root-owner.json'))) `
            -Message 'Existing nonempty directory was assigned an owner record.'
    } finally {
        Remove-Item -LiteralPath $unowned -Recurse -Force
    }
}

Invoke-ValidationFixture 'root_owner_is_strict_and_immutable' {
    $context = New-FocusedValidationRun -Prefix 'root-owner'
    $ownerPath = $context.RootState.RootOwnerPath
    $original = Read-ValidationOwnerRecord -Path $ownerPath
    try {
        Require-ValidationCondition `
            -Condition ($original.created_utc -is [string]) `
            -Message 'Canonical owner timestamp did not round-trip as a string.'
        $null = Assert-ValidationOwnerRecord `
            -Record $original `
            -Schema 'unity-resdb-validation-root-owner-v1' `
            -RepositoryIdentity $context.RootState.RepositoryIdentity `
            -Suite 'shared' `
            -RunId 'root' `
            -ResolvedRoot $context.RootState.Root

        $invalid = $original.PSObject.Copy()
        $invalid | Add-Member -NotePropertyName unexpected -NotePropertyValue $true
        Write-ValidationAtomicJson -Path $ownerPath -Value $invalid
        Require-ValidationFailure `
            -Code 'validation_workspace_owner_malformed' `
            -Action {
                $resolution = Resolve-ValidationWorkspaceRoot `
                    -ValidationRoot $ValidationRoot `
                    -RepositoryRoot $RepositoryRoot
                Initialize-ValidationWorkspaceRoot -Resolution $resolution
            }

        $noncanonical = $original.PSObject.Copy()
        $noncanonical.created_utc = ([string]$original.created_utc).TrimEnd('Z')
        Write-ValidationAtomicJson -Path $ownerPath -Value $noncanonical
        Require-ValidationFailure `
            -Code 'validation_workspace_owner_mismatch' `
            -Action {
                $resolution = Resolve-ValidationWorkspaceRoot `
                    -ValidationRoot $ValidationRoot `
                    -RepositoryRoot $RepositoryRoot
                Initialize-ValidationWorkspaceRoot -Resolution $resolution
            }

        $wrongType = $original.PSObject.Copy()
        $wrongType.created_utc = 1
        Write-ValidationAtomicJson -Path $ownerPath -Value $wrongType
        Require-ValidationFailure `
            -Code 'validation_workspace_owner_malformed' `
            -Action { Read-ValidationOwnerRecord -Path $ownerPath }

        $booleanIdentity = $original.PSObject.Copy()
        $booleanIdentity.repository_identity = $true
        Write-ValidationAtomicJson -Path $ownerPath -Value $booleanIdentity
        Require-ValidationFailure `
            -Code 'validation_workspace_owner_malformed' `
            -Action { Read-ValidationOwnerRecord -Path $ownerPath }

        $alternateCase = $original.PSObject.Copy()
        $alternateCase.PSObject.Properties.Remove('schema')
        $alternateCase | Add-Member `
            -NotePropertyName Schema `
            -NotePropertyValue $original.schema
        Write-ValidationAtomicJson -Path $ownerPath -Value $alternateCase
        Require-ValidationFailure `
            -Code 'validation_workspace_owner_malformed' `
            -Action { Read-ValidationOwnerRecord -Path $ownerPath }
    } finally {
        try {
            Write-ValidationAtomicJson -Path $ownerPath -Value $original
            $restored = Read-ValidationOwnerRecord -Path $ownerPath
            $null = Assert-ValidationOwnerRecord `
                -Record $restored `
                -Schema 'unity-resdb-validation-root-owner-v1' `
                -RepositoryIdentity $context.RootState.RepositoryIdentity `
                -Suite 'shared' `
                -RunId 'root' `
                -ResolvedRoot $context.RootState.Root
            Require-NoValidationAtomicJsonResidue -Path $ownerPath
        } finally {
            Remove-CurrentTestRun -Context $context
        }
    }
}

Invoke-ValidationFixture 'reparse_boundaries_fail_closed' {
    $context = New-FocusedValidationRun -Prefix 'reparse'
    $target = Join-Path $context.WorkRoot 'target'
    $junction = Join-Path $context.WorkRoot 'junction'
    $null = New-Item -ItemType Directory -Path $target
    try {
        $null = New-Item -ItemType Junction -Path $junction -Target $target
        $completion = Complete-ValidationWorkspaceRun `
            -Context $context `
            -Status 'failure' `
            -CommandIdentity 'reparse-fixture' `
            -SourceSnapshotDigest $script:Digest `
            -ElapsedMilliseconds 0 `
            -OriginalError 'expected' `
            -RetainedLogTail 'none'
        Require-ValidationCondition `
            -Condition ($completion.CleanupOutcome -ceq 'preserved' -and
                (Test-Path -LiteralPath $context.RunRoot)) `
            -Message 'Reparse-bearing run was removed.'
    } finally {
        if (Test-Path -LiteralPath $junction) {
            [System.IO.Directory]::Delete($junction)
        }
        if (Test-Path -LiteralPath $context.RunRoot) {
            Remove-CurrentTestRun -Context $context
        }
    }
}

Invoke-ValidationFixture 'shared_cache_is_reused_without_run_copies' {
    $first = New-FocusedValidationRun -Prefix 'cache-first'
    $second = $null
    try {
        $digests = [pscustomobject][ordered]@{
            'packages.lock.json' = $script:Digest
        }
        Write-ValidationWorkspaceCacheReady `
            -RootState $first.RootState `
            -LockDigests $digests
        $firstCache = Assert-ValidationWorkspaceCacheReady `
            -RootState $first.RootState `
            -ExpectedLockDigests $digests
        Require-ValidationCondition `
            -Condition ($firstCache.completed_utc -is [string]) `
            -Message 'Cache-ready timestamp did not remain a string.'
        $second = New-FocusedValidationRun -Prefix 'cache-second'
        $secondCache = Assert-ValidationWorkspaceCacheReady `
            -RootState $second.RootState `
            -ExpectedLockDigests $digests
        Require-ValidationCondition `
            -Condition ($secondCache.completed_utc -is [string]) `
            -Message 'Reused cache-ready timestamp did not remain a string.'

        $cachePath = Join-Path $first.RootState.CacheRoot 'cache-ready.json'
        $validCache = [ordered]@{
            schema = 'unity-resdb-validation-cache-ready-v1'
            repository_identity = $first.RootState.RepositoryIdentity
            lock_digests = $digests
            completed_utc = $firstCache.completed_utc
        }
        try {
            $alternateCacheCase = [ordered]@{
                Schema = $validCache.schema
                repository_identity = $validCache.repository_identity
                lock_digests = $validCache.lock_digests
                completed_utc = $validCache.completed_utc
            }
            Write-ValidationAtomicJson -Path $cachePath -Value $alternateCacheCase
            Require-ValidationFailure `
                -Code 'validation_workspace_cache_record_invalid' `
                -Action { Assert-ValidationWorkspaceCacheReady `
                    -RootState $first.RootState `
                    -ExpectedLockDigests $digests }

            $booleanCacheIdentity = [ordered]@{
                schema = $validCache.schema
                repository_identity = $true
                lock_digests = $validCache.lock_digests
                completed_utc = $validCache.completed_utc
            }
            Write-ValidationAtomicJson -Path $cachePath -Value $booleanCacheIdentity
            Require-ValidationFailure `
                -Code 'validation_workspace_cache_record_invalid' `
                -Action { Assert-ValidationWorkspaceCacheReady `
                    -RootState $first.RootState `
                    -ExpectedLockDigests $digests }

            $booleanDigest = [pscustomobject][ordered]@{
                'packages.lock.json' = $true
            }
            $malformedDigest = [ordered]@{
                schema = $validCache.schema
                repository_identity = $validCache.repository_identity
                lock_digests = $booleanDigest
                completed_utc = $validCache.completed_utc
            }
            Write-ValidationAtomicJson -Path $cachePath -Value $malformedDigest
            Require-ValidationFailure `
                -Code 'validation_workspace_cache_record_invalid' `
                -Action { Assert-ValidationWorkspaceCacheReady `
                    -RootState $first.RootState `
                    -ExpectedLockDigests $digests }

            $alternateDigestName = [pscustomobject][ordered]@{
                'Packages.lock.json' = $script:Digest
            }
            $driftedDigestName = [ordered]@{
                schema = $validCache.schema
                repository_identity = $validCache.repository_identity
                lock_digests = $alternateDigestName
                completed_utc = $validCache.completed_utc
            }
            Write-ValidationAtomicJson -Path $cachePath -Value $driftedDigestName
            Require-ValidationFailure `
                -Code 'validation_workspace_cache_lock_drift' `
                -Action { Assert-ValidationWorkspaceCacheReady `
                    -RootState $first.RootState `
                    -ExpectedLockDigests $digests }
        } finally {
            Write-ValidationWorkspaceCacheReady `
                -RootState $first.RootState `
                -LockDigests $digests
        }
        Require-ValidationCondition `
            -Condition (Test-ValidationPathEqual `
                -Left $first.RootState.CacheRoot `
                -Right $second.RootState.CacheRoot) `
            -Message 'Sequential runs selected different shared caches.'
        foreach ($run in @($first, $second)) {
            $copies = @(Get-ChildItem `
                -LiteralPath $run.RunRoot `
                -Directory `
                -Recurse | Where-Object {
                    $_.Name -in @('nuget-packages', 'nuget-http', 'offline-feed')
                })
            Require-ValidationCondition `
                -Condition ($copies.Count -eq 0) `
                -Message 'A shared cache was copied below a run.'
        }
    } finally {
        if ($null -ne $second -and (Test-Path -LiteralPath $second.RunRoot)) {
            Remove-CurrentTestRun -Context $second
        }
        if (Test-Path -LiteralPath $first.RunRoot) {
            Remove-CurrentTestRun -Context $first
        }
    }
}

Invoke-ValidationFixture 'representative_dataset_cases_use_one_physical_base' {
    $context = New-FocusedValidationRun -Prefix 'dataset-links'
    try {
        $basePath = Join-Path $context.WorkRoot 'base-records.jsonl'
        $casePath = Join-Path $context.WorkRoot 'case-records.jsonl'
        $content = '{"record":"immutable-base"}'
        Set-Content -LiteralPath $basePath -Value $content -Encoding utf8NoBOM
        $null = New-Item -ItemType HardLink -Path $casePath -Target $basePath
        Require-ValidationCondition `
            -Condition ((Get-Item -LiteralPath $casePath).LinkType -ceq 'HardLink' -and
                (Get-Content -LiteralPath $casePath -Raw -Encoding UTF8).Trim() -ceq $content) `
            -Message 'Representative case did not reuse one physical base file.'
        Remove-Item -LiteralPath $casePath -Force
        Require-ValidationCondition `
            -Condition ((Test-Path -LiteralPath $basePath -PathType Leaf) -and
                (Get-Content -LiteralPath $basePath -Raw -Encoding UTF8).Trim() -ceq $content) `
            -Message 'Removing a representative case link changed the base file.'
    } finally {
        if (Test-Path -LiteralPath $context.RunRoot) {
            Remove-CurrentTestRun -Context $context
        }
    }
}

Invoke-ValidationFixture 'terminal_paths_cleanup_and_retain_bounded_evidence' {
    foreach ($terminal in @('success', 'failure', 'cancelled', 'timeout', 'exception')) {
        $context = New-FocusedValidationRun -Prefix $terminal
        $null = New-Item -ItemType Directory -Path (Join-Path $context.ArtifactsRoot 'bin')
        $null = New-Item -ItemType Directory -Path (Join-Path $context.ArtifactsRoot 'obj')
        $null = New-Item -ItemType Directory -Path (Join-Path $context.ArtifactsRoot 'publish')
        Set-Content `
            -LiteralPath (Join-Path $context.WorkRoot 'records-by-path.jsonl') `
            -Value '{"bounded":true}' `
            -Encoding utf8NoBOM
        $completion = Complete-ValidationWorkspaceRun `
            -Context $context `
            -Status $terminal `
            -CommandIdentity 'terminal-fixture' `
            -SourceSnapshotDigest $script:Digest `
            -ElapsedMilliseconds 1 `
            -OriginalError (Join-Path $context.RunRoot 'private-error') `
            -RetainedLogTail ('x' * 12000)
        Require-ValidationCondition `
            -Condition ($completion.CleanupOutcome -ceq 'removed' -and
                -not (Test-Path -LiteralPath $context.RunRoot)) `
            -Message "Terminal path $terminal did not remove its run."
        $evidence = Get-Content `
            -LiteralPath $completion.EvidencePath `
            -Raw `
            -Encoding UTF8
        $evidenceRecord = ConvertFrom-Json -InputObject $evidence
        Require-ValidationCondition `
            -Condition ($completion.CleanupOutcome -ceq 'removed' -and
                [string]::IsNullOrWhiteSpace($completion.EvidenceError) -and
                $evidenceRecord.cleanup_outcome -ceq 'removed' -and
                $evidenceRecord.cleanup_error -ceq 'none') `
            -Message "Terminal path $terminal did not replace preliminary evidence."
        Require-NoValidationAtomicJsonResidue -Path $completion.EvidencePath
        Require-ValidationCondition `
            -Condition (([Text.Encoding]::UTF8.GetByteCount($evidence) -le 32768) -and
                $evidence.Contains('<validation-root>', [StringComparison]::Ordinal) -and
                -not $evidence.Contains($ValidationRoot, [StringComparison]::OrdinalIgnoreCase)) `
            -Message "Terminal path $terminal retained unbounded or local evidence."
        foreach ($forbidden in @('bin', 'obj', 'publish', 'records-by-path.jsonl')) {
            Require-ValidationCondition `
                -Condition (-not (Test-Path -LiteralPath (
                    Join-Path $context.EvidenceRoot $forbidden))) `
                -Message "Terminal path $terminal retained $forbidden."
        }
    }
}

Invoke-ValidationFixture 'live_and_uncertain_owners_are_preserved' {
    $context = New-FocusedValidationRun -Prefix 'live-owner'
    try {
        $owner = Get-OwnRunOwner -Context $context
        $owner.creator_process_id = $LiveProcessId
        $owner.creator_process_start_utc_ticks = $LiveProcessStartUtcTicks
        Set-RunOwnerForTest -Context $context -Owner $owner
        Require-ValidationFailure `
            -Code 'validation_workspace_owner_live' `
            -Action { Remove-ValidationWorkspaceRun `
                -RootState $context.RootState `
                -RunPath $context.RunRoot `
                -Suite $context.Suite `
                -RunId $context.RunId `
                -AllowAbandoned }

        $owner.creator_process_id = $PID
        $owner.creator_process_start_utc_ticks = (
            (Get-ValidationCurrentProcessIdentity).ProcessStartUtcTicks + 1)
        Set-RunOwnerForTest -Context $context -Owner $owner
        Require-ValidationFailure `
            -Code 'validation_workspace_ownership_uncertain' `
            -Action { Remove-ValidationWorkspaceRun `
                -RootState $context.RootState `
                -RunPath $context.RunRoot `
                -Suite $context.Suite `
                -RunId $context.RunId `
                -AllowAbandoned }

        $malformedOwner = Get-OwnRunOwner -Context $context
        $malformedOwner.creator_process_id = [int]::MaxValue.ToString(
            [Globalization.CultureInfo]::InvariantCulture)
        $malformedOwner.creator_process_start_utc_ticks = '1'
        Set-RunOwnerForTest -Context $context -Owner $malformedOwner
        $preservedMarker = Join-Path $context.WorkRoot 'preserve-on-malformed-owner'
        Set-Content `
            -LiteralPath $preservedMarker `
            -Value 'preserve' `
            -Encoding utf8NoBOM
        Require-ValidationFailure `
            -Code 'validation_workspace_owner_malformed' `
            -Action { Remove-ValidationWorkspaceRun `
                -RootState $context.RootState `
                -RunPath $context.RunRoot `
                -Suite $context.Suite `
                -RunId $context.RunId `
                -AllowAbandoned }
        Require-ValidationCondition `
            -Condition ((Test-Path -LiteralPath $context.RunRoot -PathType Container) -and
                (Test-Path -LiteralPath $preservedMarker -PathType Leaf)) `
            -Message 'Malformed abandoned owner authorized run-tree deletion.'
    } finally {
        if (Test-Path -LiteralPath $context.RunRoot) {
            Remove-CurrentTestRun -Context $context
        }
    }
}

Invoke-ValidationFixture 'stale_owned_run_is_reclaimed_in_isolation' {
    $stale = New-FocusedValidationRun -Prefix 'stale'
    $sibling = New-FocusedValidationRun -Prefix 'sibling'
    try {
        $owner = Get-OwnRunOwner -Context $stale
        $owner.creator_process_id = [int]::MaxValue
        $owner.creator_process_start_utc_ticks = 1
        Set-RunOwnerForTest -Context $stale -Owner $owner
        Remove-ValidationWorkspaceRun `
            -RootState $stale.RootState `
            -RunPath $stale.RunRoot `
            -Suite $stale.Suite `
            -RunId $stale.RunId `
            -AllowAbandoned
        Require-ValidationCondition `
            -Condition (-not (Test-Path -LiteralPath $stale.RunRoot) -and
                (Test-Path -LiteralPath $sibling.RunRoot) -and
                (Test-Path -LiteralPath $stale.RootState.CacheRoot) -and
                (Test-Path -LiteralPath $stale.RootState.EvidenceRoot)) `
            -Message 'Stale reclamation affected a sibling or shared root.'
    } finally {
        if (Test-Path -LiteralPath $sibling.RunRoot) {
            Remove-CurrentTestRun -Context $sibling
        }
        if (Test-Path -LiteralPath $stale.RunRoot) {
            Remove-CurrentTestRun -Context $stale
        }
    }
}

Invoke-ValidationFixture 'path_escape_and_root_target_are_refused' {
    $context = New-FocusedValidationRun -Prefix 'confinement'
    try {
        Require-ValidationFailure `
            -Code 'validation_workspace_root_delete_refused' `
            -Action { Remove-ValidationWorkspaceRun `
                -RootState $context.RootState `
                -RunPath $context.RootState.Root `
                -Suite $context.Suite `
                -RunId $context.RunId }
        Require-ValidationFailure `
            -Code 'validation_workspace_run_path_escape' `
            -Action { Remove-ValidationWorkspaceRun `
                -RootState $context.RootState `
                -RunPath $RepositoryRoot `
                -Suite $context.Suite `
                -RunId $context.RunId }
    } finally {
        Remove-CurrentTestRun -Context $context
    }
}

Invoke-ValidationFixture 'capacity_fails_before_run_allocation' {
    $nextId = 'capacity-rejected'
    $expectedRun = Join-Path (Join-Path (Join-Path $ValidationRoot 'runs') `
        'storage-lifecycle') $nextId
    Require-ValidationFailure `
        -Code 'validation_workspace_capacity_exceeded;required=1048576;available=1;reserved=1048576' `
        -Action { New-ValidationWorkspaceRun `
            -ValidationRoot $ValidationRoot `
            -RepositoryRoot $RepositoryRoot `
            -Suite 'storage-lifecycle' `
            -RunId $nextId `
            -MaximumWorkspaceBytes 1048576 `
            -ReservedBytes 1048576 `
            -AvailableBytesForTest 1 }
    Require-ValidationCondition `
        -Condition (-not (Test-Path -LiteralPath $expectedRun)) `
        -Message 'Capacity rejection allocated a run directory.'
}

$passed = @($script:FixtureResults | Where-Object Passed).Count
$total = $script:FixtureResults.Count
Write-Host "Focused validation storage lifecycle fixtures: $passed/$total"
foreach ($failure in @($script:FixtureResults | Where-Object { -not $_.Passed })) {
    Write-Error "$($failure.Name): $($failure.Difference)"
}
if ($passed -ne $total) {
    exit 1
}
