[CmdletBinding()]
param([switch] $Diagnostic)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Assert-True {
    param([bool] $Condition, [string] $Message)
    if (-not $Condition) { throw $Message }
}

function Get-ByteFingerprint {
    param([byte[]] $Bytes)
    return [Convert]::ToBase64String($Bytes)
}

function Write-Utf8Fixture {
    param([string] $Path, [string] $Content)
    $parent = Split-Path -Parent $Path
    if (-not [string]::IsNullOrWhiteSpace($parent)) {
        New-Item -ItemType Directory -Force -Path $parent | Out-Null
    }
    [System.IO.File]::WriteAllText(
        $Path,
        $Content,
        [System.Text.UTF8Encoding]::new($false))
}

function New-FakeRuntime {
    param([string] $Root)
    New-Item -ItemType Directory -Force -Path $Root | Out-Null
    foreach ($name in @(
        'UnityResDB.Sidecar.exe',
        'UnityResDB.Sidecar.dll',
        'UnityResDB.Sidecar.deps.json',
        'UnityResDB.Sidecar.runtimeconfig.json',
        'UnityResDB.ProjectService.Poc.dll',
        'UnityResDB.StableReader.Poc.dll',
        'UnityResDB.UnityYamlProvider.Poc.dll',
        'UnityResDB.FactAggregator.Poc.dll',
        'YamlDotNet.dll',
        'coreclr.dll',
        'hostfxr.dll',
        'hostpolicy.dll',
        'e_sqlite3.dll')) {
        Write-Utf8Fixture -Path (Join-Path $Root $name) -Content ("fixture-$name`n")
    }
}

$toolRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $toolRoot '..\..\..\..'))
$workRoot = Join-Path $repositoryRoot (
    '.codex-artifacts\runtime-side-by-side\' + [Guid]::NewGuid().ToString('N'))
$fixtureRoot = Join-Path $workRoot 'project'
$scriptRoot = Join-Path $workRoot 'scripts'
$runtimeBase = Join-Path $fixtureRoot 'Library\ResDB\runtime'
$process = $null
$passed = 0
$hostExecutable = (Get-Process -Id $PID -ErrorAction Stop).Path

function Invoke-DiagnosticProbe {
    param(
        [string] $ScriptPath,
        [string[]] $Arguments,
        [string] $EnvironmentFile,
        [string] $Label
    )
    $psi = [Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $hostExecutable
    $psi.UseShellExecute = $false
    $psi.RedirectStandardError = $true
    foreach ($argument in @('-NoLogo', '-NoProfile', '-NonInteractive', '-File', $ScriptPath) + $Arguments) {
        [void] $psi.ArgumentList.Add($argument)
    }
    $psi.Environment['RESDB_TEST_INCOMPATIBLE_HOST'] = '1'
    $psi.Environment['RESDB_TEST_DIAGNOSTIC_ENV_FILE'] = $EnvironmentFile
    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $psi
    if (-not $process.Start()) { throw "diagnostic_probe_start_failed:$Label" }
    $buffer = [char[]]::new(512)
    $capturedBytes = [Collections.Generic.List[byte]]::new()
    $utf8 = [Text.UTF8Encoding]::new($false)
    while (($read = $process.StandardError.Read($buffer, 0, $buffer.Length)) -gt 0) {
        if ($capturedBytes.Count -lt 4096) {
            $chunkBytes = $utf8.GetBytes($buffer, 0, $read)
            $remaining = 4096 - $capturedBytes.Count
            foreach ($byte in $chunkBytes[0..([Math]::Min($chunkBytes.Length, $remaining) - 1)]) {
                [void] $capturedBytes.Add($byte)
            }
        }
    }
    $process.WaitForExit()
    $observed = if (Test-Path -LiteralPath $EnvironmentFile) {
        [IO.File]::ReadAllText($EnvironmentFile)
    } else { '<missing>' }
    [pscustomobject]@{
        Label = $Label
        ExitCode = $process.ExitCode
        ObservedIncompatibleHost = $observed
        Stderr = $utf8.GetString($capturedBytes.ToArray())
        StderrBytes = $capturedBytes.Count
    }
}

try {
    foreach ($directory in @('Assets', 'Packages', 'ProjectSettings')) {
        New-Item -ItemType Directory -Force -Path (Join-Path $fixtureRoot $directory) | Out-Null
    }
    Write-Utf8Fixture `
        -Path (Join-Path $fixtureRoot 'ProjectSettings\UnityResDBSettings.json') `
        -Content "{}`n"
    New-Item -ItemType Directory -Force -Path $scriptRoot, $runtimeBase | Out-Null
    foreach ($name in @(
        'Publish.ps1',
        'Install-ClientRuntime.ps1',
        'Start-UnityResDBMcp.ps1',
        'Cleanup-ClientRuntime.ps1')) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination (Join-Path $scriptRoot $name)
    }

    $common = @'
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$script:ResDBUnityProject = $env:RESDB_TEST_PROJECT_ROOT
$script:ResDBGeneratedRoot = Join-Path $script:ResDBUnityProject 'Library\ResDB'
$script:ResDBSidecarProject = Join-Path $PSScriptRoot 'fake.csproj'
function Set-ResDBUnityProject { param([string] $ProjectRoot) $script:ResDBUnityProject = [IO.Path]::GetFullPath($ProjectRoot); $script:ResDBGeneratedRoot = Join-Path $script:ResDBUnityProject 'Library\ResDB' }
function Assert-ResDBGeneratedPath { param([string] $Path, [switch] $AllowRoot) $root = [IO.Path]::GetFullPath($script:ResDBGeneratedRoot).TrimEnd('\','/'); $full = [IO.Path]::GetFullPath($Path).TrimEnd('\','/'); if (($AllowRoot -and $full -eq $root) -or $full.StartsWith($root + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { return $full }; throw 'fixture path escaped' }
function Assert-ResDBCompatibleHost {
    if ($env:RESDB_TEST_DIAGNOSTIC_ENV_FILE) {
        [IO.File]::WriteAllText($env:RESDB_TEST_DIAGNOSTIC_ENV_FILE, [string]$env:RESDB_TEST_INCOMPATIBLE_HOST)
    }
    if ($env:RESDB_TEST_INCOMPATIBLE_HOST -ceq '1') { throw 'resdb_incompatible_host: fixture host rejection' }
}
function Get-ResDBHostExecutable { return (Get-Process -Id $PID -ErrorAction Stop).Path }
function Invoke-ResDBIsolatedScript { param([string] $ScriptPath, [string[]] $Arguments) & (Get-ResDBHostExecutable) -NoLogo -NoProfile -NonInteractive -File $ScriptPath @Arguments; if ($LASTEXITCODE -ne 0) { throw "Isolated script failed with exit code $($LASTEXITCODE): $ScriptPath" } }
function Assert-ResDBNoReparsePoint { param([string] $Path, [string] $Label) }
function Get-ResDBActiveRuntimeRoot { param([string] $RuntimeBase) return $null }
function Remove-ResDBOwnedReleaseAttempt {
    param([string] $RuntimeRoot, [string] $RuntimeBase, [bool] $DidCreate)
    if (-not $DidCreate -or -not (Test-Path -LiteralPath $RuntimeRoot)) { return }
    if ($env:RESDB_TEST_CLEANUP_FAIL -ceq '1') { throw 'fixture_cleanup_failure' }
    $base = [IO.Path]::GetFullPath($RuntimeBase).TrimEnd('\', '/')
    $candidate = [IO.Path]::GetFullPath($RuntimeRoot).TrimEnd('\', '/')
    $prefix = $base + [IO.Path]::DirectorySeparatorChar + 'releases' + [IO.Path]::DirectorySeparatorChar
    if (-not $candidate.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'fixture_cleanup_unowned' }
    $segments = $candidate.Substring($prefix.Length) -split '[\\/]'
    if ($segments.Count -lt 2) { throw 'fixture_cleanup_ambiguous' }
    $attemptParent = Join-Path (Join-Path $base 'releases') $segments[0]
    Remove-Item -LiteralPath $candidate -Recurse -Force
    $parent = Split-Path -Parent $candidate
    while (-not [IO.Path]::GetFullPath($parent).TrimEnd('\','/').Equals(
        [IO.Path]::GetFullPath($attemptParent).TrimEnd('\','/'), [StringComparison]::OrdinalIgnoreCase)) {
        if ((@(Get-ChildItem -LiteralPath $parent -Force)).Count -ne 0) { return }
        Remove-Item -LiteralPath $parent -Force
        $parent = Split-Path -Parent $parent
    }
    if ((Test-Path -LiteralPath $attemptParent -PathType Container) -and
        ((@(Get-ChildItem -LiteralPath $attemptParent -Force)).Count -eq 0)) {
        Remove-Item -LiteralPath $attemptParent -Force
    }
}
function Initialize-ResDBToolchain { param([string] $Flavor) return [pscustomobject]@{ ArtifactsRoot = (Join-Path $script:ResDBGeneratedRoot 'artifacts'); Environment = @{} } }
function Invoke-ResDBDotNet { param([string[]] $Arguments, $ToolchainState) $index = [Array]::IndexOf($Arguments, '--output'); if ($index -lt 0) { throw 'fixture output missing' }; $root = $Arguments[$index + 1]; New-Item -ItemType Directory -Force -Path $root | Out-Null; Set-Content -LiteralPath (Join-Path $root 'UnityResDB.Sidecar.exe') -Value 'fixture' -NoNewline }
'@
    Write-Utf8Fixture -Path (Join-Path $scriptRoot 'Toolchain.Common.ps1') -Content $common
    Write-Utf8Fixture -Path (Join-Path $scriptRoot 'Restore.ps1') -Content "exit 0`n"
    $verify = @'
. (Join-Path $PSScriptRoot 'Toolchain.Common.ps1')
Assert-ResDBCompatibleHost
if ($env:RESDB_TEST_VERIFY_FAIL -ceq '1') { throw 'fixture_distribution_failure' }
exit 0
'@
    Write-Utf8Fixture -Path (Join-Path $scriptRoot 'Verify-Distribution.ps1') -Content $verify

    foreach ($materialized in @(Get-ChildItem -LiteralPath $scriptRoot -Filter '*.ps1' -File)) {
        $materializedTokens = $null
        $materializedErrors = $null
        [System.Management.Automation.Language.Parser]::ParseFile(
            $materialized.FullName, [ref]$materializedTokens, [ref]$materializedErrors) | Out-Null
        if ($materializedErrors.Count -gt 0) {
            throw ('fixture_materialized_script_parse_failed:' + $materialized.Name + ':' +
                $materializedErrors[0].Message)
        }
    }

    if ($Diagnostic) {
        $diagnosticProbes = @(
            @{ Label = 'Publish'; Script = 'Publish.ps1'; Arguments = @('-ProjectRoot', $fixtureRoot) },
            @{ Label = 'Verify-Distribution'; Script = 'Verify-Distribution.ps1'; Arguments = @('-RuntimeRoot', (Join-Path $runtimeBase 'diagnostic-verify'), '-ProjectRoot', $fixtureRoot) },
            @{ Label = 'Install-ClientRuntime'; Script = 'Install-ClientRuntime.ps1'; Arguments = @('-RuntimeRoot', (Join-Path $runtimeBase 'diagnostic-install'), '-ProjectRoot', $fixtureRoot) })
        $diagnosticResults = foreach ($probe in $diagnosticProbes) {
            $envFile = Join-Path $workRoot ('diagnostic-' + $probe.Label + '.env')
            Invoke-DiagnosticProbe -ScriptPath (Join-Path $scriptRoot $probe.Script) `
                -Arguments $probe.Arguments -EnvironmentFile $envFile -Label $probe.Label
        }
        foreach ($result in $diagnosticResults) {
            $stderrB64 = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($result.Stderr))
            Write-Host ("RUNTIME SIDE-BY-SIDE DIAGNOSTIC probe={0} exit_code={1} child_incompatible_host={2} stderr_bytes={3} stderr_base64={4}" -f `
                $result.Label, $result.ExitCode, $result.ObservedIncompatibleHost, $result.StderrBytes, $stderrB64)
        }
        $firstDivergence = $diagnosticResults | Where-Object {
            $_.ExitCode -eq 0 -or $_.ObservedIncompatibleHost -cne '1'
        } | Select-Object -First 1
        if ($null -eq $firstDivergence) {
            Write-Host 'RUNTIME SIDE-BY-SIDE DIAGNOSTIC boundary=all-probes-rejected-by-child-host-guard'
        } else {
            Write-Host ("RUNTIME SIDE-BY-SIDE DIAGNOSTIC first_divergence={0}" -f $firstDivergence.Label)
        }
        return
    }

    $oldRoot = Join-Path $runtimeBase 'releases\old-release\win-x64'
    $newRoot = Join-Path $runtimeBase 'releases\new-release\win-x64'
    $failedRoot = Join-Path $runtimeBase 'releases\failed-release\win-x64'
    New-FakeRuntime -Root $oldRoot
    New-FakeRuntime -Root $newRoot
    New-FakeRuntime -Root $failedRoot

    $oldManifest = Join-Path $oldRoot 'runtime-manifest.json'
    Write-Utf8Fixture -Path $oldManifest -Content "{}`n"
    $oldPointer = [ordered]@{
        active_runtime_schema_version = 1
        server_version = '0.3.0-preview.1'
        runtime_identifier = 'win-x64'
        runtime_directory = 'releases/old-release/win-x64'
        manifest_file = 'runtime-manifest.json'
        manifest_sha256 = (Get-FileHash -LiteralPath $oldManifest -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    Write-Utf8Fixture -Path (Join-Path $runtimeBase 'active-runtime.json') `
        -Content ((ConvertTo-Json $oldPointer -Depth 3) + "`n")
    $oldPointerBytes = [IO.File]::ReadAllBytes((Join-Path $runtimeBase 'active-runtime.json'))

    $env:RESDB_TEST_PROJECT_ROOT = $fixtureRoot
    $env:RESDB_TEST_INCOMPATIBLE_HOST = '1'
    foreach ($entry in @(
        @{ Script = 'Publish.ps1'; Arguments = @('-ProjectRoot', $fixtureRoot) },
        @{ Script = 'Verify-Distribution.ps1'; Arguments = @('-RuntimeRoot', $newRoot, '-ProjectRoot', $fixtureRoot) },
        @{ Script = 'Install-ClientRuntime.ps1'; Arguments = @('-RuntimeRoot', $newRoot, '-ProjectRoot', $fixtureRoot) })) {
        & $hostExecutable -NoLogo -NoProfile -NonInteractive -File (
            Join-Path $scriptRoot $entry.Script) @($entry.Arguments) 2>$null
        Assert-True ($LASTEXITCODE -ne 0) `
            ("Incompatible host was accepted by " + $entry.Script + '.')
    }
    Assert-True (-not (Test-Path -LiteralPath (Join-Path $runtimeBase 'artifacts'))) `
        'Incompatible host created output before failing closed.'
    $passed++
    Remove-Item Env:RESDB_TEST_INCOMPATIBLE_HOST -ErrorAction SilentlyContinue

    $env:RESDB_TEST_VERIFY_FAIL = '1'
    & $hostExecutable -NoLogo -NoProfile -NonInteractive -File (
        Join-Path $scriptRoot 'Install-ClientRuntime.ps1') `
        -RuntimeRoot $failedRoot -ProjectRoot $fixtureRoot -Activate
    Assert-True ($LASTEXITCODE -ne 0) 'Failed activation unexpectedly succeeded.'
    $oldPointerAfter = Get-ByteFingerprint (
        [IO.File]::ReadAllBytes((Join-Path $runtimeBase 'active-runtime.json')))
    Assert-True ((Get-ByteFingerprint $oldPointerBytes) -ceq $oldPointerAfter) `
        'Failed activation changed the prior pointer.'
    $passed++

    $env:RESDB_TEST_VERIFY_FAIL = '0'
    & $hostExecutable -NoLogo -NoProfile -NonInteractive -File (
        Join-Path $scriptRoot 'Install-ClientRuntime.ps1') `
        -RuntimeRoot $newRoot -ProjectRoot $fixtureRoot -Activate
    Assert-True ($LASTEXITCODE -eq 0) 'Valid activation failed.'
    $active = Get-Content -LiteralPath (Join-Path $runtimeBase 'active-runtime.json') -Raw | ConvertFrom-Json
    Assert-True ([string]$active.runtime_directory -ceq 'releases/new-release/win-x64') `
        'Atomic activation did not select the new immutable runtime.'
    Assert-True (Test-Path -LiteralPath $oldRoot -PathType Container) `
        'Activation removed the old runtime.'
    $passed++

    $resolved = & $hostExecutable -NoLogo -NoProfile -NonInteractive -File (
        Join-Path $runtimeBase 'Start-UnityResDBMcp.ps1') `
        -ProjectRoot $fixtureRoot -ValidateOnly
    Assert-True ($LASTEXITCODE -eq 0) 'Fresh launcher validation failed.'
    Assert-True ([IO.Path]::GetFullPath(($resolved | Select-Object -Last 1)) -ceq (
        Join-Path $newRoot 'UnityResDB.Sidecar.exe')) 'Fresh launcher resolved the wrong runtime.'
    $passed++

    foreach ($entry in @(
        @{ Root = $oldRoot; Relative = 'releases/old-release/win-x64' },
        @{ Root = (Join-Path $runtimeBase 'releases\stale-release\win-x64'); Relative = 'releases/stale-release/win-x64' })) {
        New-FakeRuntime -Root $entry.Root
        Write-Utf8Fixture -Path (Join-Path $entry.Root '.runtime-ownership.json') -Content ((ConvertTo-Json ([ordered]@{
            ownership_schema_version = 1; runtime_directory = $entry.Relative; owner = 'unity-resdb-publisher'
        })) + "`n")
    }
    $unknownRoot = Join-Path $runtimeBase 'releases\unknown-release\win-x64'
    New-FakeRuntime -Root $unknownRoot
    Write-Utf8Fixture -Path (Join-Path $fixtureRoot 'Library\ResDB\service\external-v1\service-owner.json') `
        -Content "{`"leaseState`":`"stopped`"}`n"
    $process = Start-Process $hostExecutable -ArgumentList @(
        '-NoLogo', '-NoProfile', '-NonInteractive', '-Command',
        ('Start-Sleep -Seconds 30 # ' + $oldRoot)) -WindowStyle Hidden -PassThru
    Start-Sleep -Milliseconds 300
    $cleanupJson = & $hostExecutable -NoLogo -NoProfile -NonInteractive -File (
        Join-Path $scriptRoot 'Cleanup-ClientRuntime.ps1') -ProjectRoot $fixtureRoot
    Assert-True ($LASTEXITCODE -eq 0) 'Deferred cleanup failed.'
    $cleanup = ($cleanupJson -join "`n") | ConvertFrom-Json
    Assert-True (Test-Path -LiteralPath $oldRoot -PathType Container) `
        'Cleanup removed a process-referenced runtime.'
    Assert-True (Test-Path -LiteralPath $unknownRoot -PathType Container) `
        'Cleanup removed a runtime with unknown ownership.'
    Assert-True (-not (Test-Path -LiteralPath (
        Join-Path $runtimeBase 'releases\stale-release\win-x64'))) `
        'Cleanup retained a positively owned inactive runtime.'
    Assert-True (@($cleanup.retained | Where-Object {
        $_ -ceq 'releases/new-release/win-x64:active'
    }).Count -eq 1) `
        'Cleanup did not report the active runtime retention.'
    Assert-True (@($cleanup.retained | Where-Object {
        $_ -ceq 'releases/old-release/win-x64:process-reference'
    }).Count -eq 1) `
        'Cleanup did not report the process-referenced runtime retention.'
    Assert-True (@($cleanup.retained | Where-Object {
        $_ -ceq 'releases/unknown-release/win-x64:unknown-or-live'
    }).Count -eq 1) `
        'Cleanup did not report the unknown-owned runtime retention.'
    Assert-True (@($cleanup.removed | Where-Object {
        $_ -ceq 'releases/stale-release/win-x64'
    }).Count -eq 1) `
        'Cleanup did not report the positively owned inactive runtime removal.'
    $passed++

    $validPointerBytes = [IO.File]::ReadAllBytes((Join-Path $runtimeBase 'active-runtime.json'))
    $malformedRoot = Join-Path $runtimeBase 'releases\malformed-release\win-x64'
    New-FakeRuntime -Root $malformedRoot
    Write-Utf8Fixture -Path (Join-Path $malformedRoot '.runtime-ownership.json') -Content ((ConvertTo-Json ([ordered]@{
        ownership_schema_version = 1
        runtime_directory = 'releases/malformed-release/win-x64'
        owner = 'unity-resdb-publisher'
    })) + "`n")
    Write-Utf8Fixture -Path (Join-Path $runtimeBase 'active-runtime.json') `
        -Content "{`"active_runtime_schema_version`":1}`n"
    $malformedCleanupJson = & $hostExecutable -NoLogo -NoProfile -NonInteractive -File (
        Join-Path $scriptRoot 'Cleanup-ClientRuntime.ps1') -ProjectRoot $fixtureRoot
    Assert-True ($LASTEXITCODE -eq 0) 'Malformed-pointer cleanup failed.'
    $malformedCleanup = ($malformedCleanupJson -join "`n") | ConvertFrom-Json
    Assert-True (-not $malformedCleanup.active_pointer_valid) `
        'Malformed active pointer was accepted.'
    foreach ($path in @($newRoot, $oldRoot, $unknownRoot, $malformedRoot)) {
        Assert-True (Test-Path -LiteralPath $path -PathType Container) `
            'Malformed active pointer did not retain every Runtime candidate.'
    }
    Assert-True (@($malformedCleanup.removed).Count -eq 0) `
        'Malformed active pointer allowed Runtime deletion.'
    Assert-True (@($malformedCleanup.retained | Where-Object {
        $_ -like '*:active-pointer-invalid'
    }).Count -ge 4) 'Malformed active pointer did not report all candidates fail-closed.'
    [IO.File]::WriteAllBytes((Join-Path $runtimeBase 'active-runtime.json'), $validPointerBytes)
    $passed++

    $reparseTarget = Join-Path $runtimeBase 'reparse-target\win-x64'
    New-FakeRuntime -Root $reparseTarget
    Write-Utf8Fixture -Path (Join-Path $reparseTarget '.runtime-ownership.json') -Content ((ConvertTo-Json ([ordered]@{
        ownership_schema_version = 1
        runtime_directory = 'releases/reparse-release/win-x64'
        owner = 'unity-resdb-publisher'
    })) + "`n")
    $reparseRelease = Join-Path $runtimeBase 'releases\reparse-release'
    New-Item -ItemType Junction -Path $reparseRelease -Target (
        Split-Path -Parent $reparseTarget) | Out-Null
    $reparseCleanupJson = & $hostExecutable -NoLogo -NoProfile -NonInteractive -File (
        Join-Path $scriptRoot 'Cleanup-ClientRuntime.ps1') -ProjectRoot $fixtureRoot
    Assert-True ($LASTEXITCODE -eq 0) 'Reparse candidate cleanup failed.'
    $reparseCleanup = ($reparseCleanupJson -join "`n") | ConvertFrom-Json
    Assert-True (Test-Path -LiteralPath $reparseRelease -PathType Container) `
        'Cleanup removed a reparse release candidate.'
    Assert-True (Test-Path -LiteralPath (Join-Path $reparseTarget '.runtime-ownership.json') -PathType Leaf) `
        'Cleanup followed a reparse candidate and modified its target.'
    Assert-True (@($reparseCleanup.retained | Where-Object {
        $_ -ceq 'releases/reparse-release:reparse-or-unknown'
    }).Count -eq 1) 'Cleanup did not report the reparse release candidate.'
    $passed++

    $pointerBeforePublishFailure = [IO.File]::ReadAllBytes(
        (Join-Path $runtimeBase 'active-runtime.json'))
    $releaseNamesBefore = @(
        Get-ChildItem -LiteralPath (Join-Path $runtimeBase 'releases') -Directory |
            ForEach-Object Name)
    $env:RESDB_TEST_VERIFY_FAIL = '1'
    $publishFailureOutput = & $hostExecutable -NoLogo -NoProfile -NonInteractive -File (
        Join-Path $scriptRoot 'Publish.ps1') -ProjectRoot $fixtureRoot 2>&1 | Out-String
    Assert-True ($LASTEXITCODE -ne 0) 'Failed publish unexpectedly succeeded.'
    $pointerAfterPublishFailure = Get-ByteFingerprint (
        [IO.File]::ReadAllBytes((Join-Path $runtimeBase 'active-runtime.json')))
    Assert-True ((Get-ByteFingerprint $pointerBeforePublishFailure) -ceq $pointerAfterPublishFailure) `
        'Failed publish changed the active pointer.'
    $releaseNamesAfter = @(
        Get-ChildItem -LiteralPath (Join-Path $runtimeBase 'releases') -Directory |
            ForEach-Object Name)
    Assert-True ([string]::Join("`n", $releaseNamesBefore) -ceq
        [string]::Join("`n", $releaseNamesAfter)) `
        'Failed publish retained its owned release directory.'
    $passed++

    $env:RESDB_TEST_CLEANUP_FAIL = '1'
    $publishCleanupFailureOutput = & $hostExecutable -NoLogo -NoProfile -NonInteractive -File (
        Join-Path $scriptRoot 'Publish.ps1') -ProjectRoot $fixtureRoot 2>&1 | Out-String
    Assert-True ($LASTEXITCODE -ne 0) 'Cleanup-failure publish unexpectedly succeeded.'
    Assert-True ($publishCleanupFailureOutput -like '*fixture_distribution_failure*') `
        'Cleanup-failure publish lost the original error.'
    Assert-True ($publishCleanupFailureOutput -like '*Publish attempt cleanup failed*') `
        'Cleanup-failure publish did not disclose its cleanup error.'
    $passed++

    Write-Host "RUNTIME SIDE-BY-SIDE RESULT passed=$passed total=9"
} finally {
    Remove-Item Env:RESDB_TEST_PROJECT_ROOT -ErrorAction SilentlyContinue
    Remove-Item Env:RESDB_TEST_VERIFY_FAIL -ErrorAction SilentlyContinue
    if ($null -ne $process) {
        try {
            if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force }
        } catch {}
    }
    if (Test-Path -LiteralPath $workRoot) {
        Remove-Item -LiteralPath $workRoot -Recurse -Force
    }
}
