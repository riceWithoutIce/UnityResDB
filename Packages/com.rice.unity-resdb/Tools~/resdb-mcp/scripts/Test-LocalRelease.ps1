[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string] $RunId,
    [ValidateRange(120, 600)][int] $HardTimeoutSeconds = 600,
    [switch] $RetirementOnly,
    [string] $ExistingReleaseRoot
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ($PSVersionTable.PSEdition -ne 'Core' -or
    [Runtime.InteropServices.RuntimeInformation]::FrameworkDescription -notmatch '^\.NET 10(?:\.|$)') {
    throw 'resdb_incompatible_host: Test-LocalRelease requires PowerShell Core on .NET 10.'
}
if ($RunId -cnotmatch '^[A-Za-z0-9][A-Za-z0-9-]{0,39}$') {
    throw 'RunId must contain 1-40 ASCII letters, digits, or hyphens.'
}
if ($RetirementOnly -and [string]::IsNullOrWhiteSpace($ExistingReleaseRoot)) {
    throw 'ExistingReleaseRoot is mandatory with RetirementOnly.'
}
if (-not $RetirementOnly -and -not [string]::IsNullOrWhiteSpace($ExistingReleaseRoot)) {
    throw 'ExistingReleaseRoot is supported only with RetirementOnly.'
}

function Assert-True { param([bool] $Condition, [string] $Message) if (-not $Condition) { throw $Message } }
function Write-Utf8Json {
    param([string] $Path, $Value, [int] $Depth = 10)
    [IO.File]::WriteAllText($Path, (ConvertTo-Json $Value -Depth $Depth) + "`n", [Text.UTF8Encoding]::new($false))
}
function New-Consumer {
    param([string] $Root)
    New-Item -ItemType Directory -Force -Path (Join-Path $Root 'Assets'),
        (Join-Path $Root 'Packages'), (Join-Path $Root 'ProjectSettings') | Out-Null
    [IO.File]::WriteAllText(
        (Join-Path $Root 'ProjectSettings\UnityResDBSettings.json'),
        "{}`n",
        [Text.UTF8Encoding]::new($false))
}
function Get-Fingerprint {
    param([string] $Path)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return '<missing>' }
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}
function Invoke-Installer {
    param([string] $Installer, [string] $ReleaseRoot, [string] $ProjectRoot, [switch] $Activate)
    $arguments = @('-NoLogo', '-NoProfile', '-NonInteractive', '-File', $Installer,
        '-ReleaseRoot', $ReleaseRoot, '-ProjectRoot', $ProjectRoot)
    if ($Activate) { $arguments += '-Activate' }
    $oldPath = $env:PATH
    try {
        $env:PATH = ''
        $output = & $script:HostExecutable @arguments 2>&1 | Out-String
        $exit = $LASTEXITCODE
    } finally { $env:PATH = $oldPath }
    if ($output.Length -gt 8192) { $output = $output.Substring(0, 8192) + '<truncated>' }
    return [pscustomobject]@{ ExitCode = $exit; Output = $output }
}
function Assert-Deadline {
    if ($script:Stopwatch.Elapsed.TotalSeconds -gt ($HardTimeoutSeconds - 60)) {
        throw 'TASK-072 test reached its reserved reporting boundary.'
    }
}
function Get-TreeFingerprint {
    param([string] $Root)
    if (-not (Test-Path -LiteralPath $Root -PathType Container)) { return '<missing>' }
    $entries = @(Get-ChildItem -LiteralPath $Root -Recurse -Force | Sort-Object FullName | ForEach-Object {
        $relative = $_.FullName.Substring([IO.Path]::GetFullPath($Root).TrimEnd('\', '/').Length + 1).Replace('\', '/')
        if ($_.PSIsContainer) { "D:$relative" } else { "F:$relative`:$($_.Length):$(Get-Fingerprint -Path $_.FullName)" }
    })
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData(
        [Text.Encoding]::UTF8.GetBytes([string]::Join("`n", $entries)))).ToLowerInvariant()
}
function Invoke-LegacyRetirementEntry {
    param([string] $ScriptPath, [string] $WorkingRoot, [switch] $Diagnostic)
    $arguments = @('-NoLogo', '-NoProfile', '-NonInteractive', '-File', $ScriptPath)
    if ($Diagnostic) { $arguments += '-Diagnostic' }
    Push-Location -LiteralPath $WorkingRoot
    try {
        $output = & $script:HostExecutable @arguments 2>&1 | Out-String
        $exitCode = $LASTEXITCODE
    } finally { Pop-Location }
    return [pscustomobject]@{ ExitCode = $exitCode; Output = $output.Trim() }
}

$script:Stopwatch = [Diagnostics.Stopwatch]::StartNew()
$script:HostExecutable = (Get-Process -Id $PID -ErrorAction Stop).Path
$toolRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$repositoryRoot = [IO.Path]::GetFullPath((Join-Path $toolRoot '..\..\..\..'))
$runRoot = Join-Path $repositoryRoot ('.codex-artifacts\task072\' + $RunId)
if (Test-Path -LiteralPath $runRoot) { throw "RunId evidence root already exists: $runRoot" }
$fixtureRoot = Join-Path $runRoot 'fixtures'
$evidenceRoot = Join-Path $runRoot 'evidence'
$receiptPath = Join-Path $evidenceRoot 'receipt.json'
New-Item -ItemType Directory -Force -Path $fixtureRoot, $evidenceRoot | Out-Null
$releaseId = 'task072-' + $RunId
$resultReleaseId = $releaseId
$publishInvocations = 0
$cases = New-Object System.Collections.Generic.List[object]
$cleanup = 'not-started'
$startedUtc = [DateTime]::UtcNow.ToString('o')

try {
    if ($RetirementOnly) {
        $ExistingReleaseRoot = [IO.Path]::GetFullPath($ExistingReleaseRoot).TrimEnd('\', '/')
        $releasePath = Join-Path $ExistingReleaseRoot 'release.json'
        Assert-True (Test-Path -LiteralPath $releasePath -PathType Leaf) `
            'ExistingReleaseRoot does not contain release.json.'
        $releaseTreeBefore = Get-TreeFingerprint -Root $ExistingReleaseRoot
        $release = Get-Content -LiteralPath $releasePath -Raw -Encoding UTF8 | ConvertFrom-Json
        $resultReleaseId = [string]$release.release_id
        Assert-True ($release.release_manifest_schema_version -eq 1) `
            'Existing release schema is unsupported.'
        $packagedRoot = Join-Path $ExistingReleaseRoot 'package\com.rice.unity-resdb'
        $installer = Join-Path $packagedRoot 'Tools~\RuntimeInstall\Install-ClientRuntime.ps1'
        $packagedLauncher = Join-Path $packagedRoot 'Tools~\RuntimeInstall\Start-UnityResDBMcp.ps1'
        foreach ($materialized in @($installer, $packagedLauncher)) {
            Assert-True (Test-Path -LiteralPath $materialized -PathType Leaf) `
                ("Existing release script is missing: " + $materialized)
            $materializedTokens = $null
            $materializedErrors = $null
            [Management.Automation.Language.Parser]::ParseFile(
                $materialized, [ref]$materializedTokens, [ref]$materializedErrors) | Out-Null
            Assert-True ($materializedErrors.Count -eq 0) `
                ("Existing release script failed parsing: " + $materialized)
        }
        $installerCommand = Get-Command $installer -ErrorAction Stop
        $launcherCommand = Get-Command $packagedLauncher -ErrorAction Stop
        foreach ($parameter in @('ReleaseRoot', 'ProjectRoot', 'Activate')) {
            Assert-True $installerCommand.Parameters.ContainsKey($parameter) `
                ("Packaged installer parameter is missing: " + $parameter)
        }
        foreach ($parameter in @('ProjectRoot', 'ValidateOnly')) {
            Assert-True $launcherCommand.Parameters.ContainsKey($parameter) `
                ("Packaged launcher parameter is missing: " + $parameter)
        }
        foreach ($name in @('Install-ClientRuntime.ps1', 'Start-UnityResDBMcp.ps1')) {
            $sourcePath = Join-Path $PSScriptRoot $name
            $packagedPath = Join-Path $packagedRoot ('Tools~\RuntimeInstall\' + $name)
            Assert-True ((Get-Fingerprint -Path $sourcePath) -ceq (Get-Fingerprint -Path $packagedPath)) `
                ("Production package script changed after the accepted release: " + $name)
        }
        $cases.Add([ordered]@{ name = 'accepted-release-reuse-no-publish'; result = 'PASS' })

        $legacyScript = Join-Path $PSScriptRoot 'Test-RuntimeSideBySide.ps1'
        $legacyTokens = $null
        $legacyErrors = $null
        $legacyAst = [Management.Automation.Language.Parser]::ParseFile(
            $legacyScript, [ref]$legacyTokens, [ref]$legacyErrors)
        Assert-True ($legacyErrors.Count -eq 0) 'Retired legacy entry failed parsing.'
        $legacyCommands = @($legacyAst.FindAll({
            param($node) $node -is [Management.Automation.Language.CommandAst]
        }, $true) | ForEach-Object { $_.GetCommandName() })
        Assert-True (@($legacyCommands | Where-Object { $_ -cne 'Set-StrictMode' }).Count -eq 0) `
            'Retired legacy entry contains an executable child-command boundary.'
        $legacyWorkRoot = Join-Path $fixtureRoot 'legacy-entry-work'
        New-Item -ItemType Directory -Path $legacyWorkRoot | Out-Null
        $legacyBefore = Get-TreeFingerprint -Root $legacyWorkRoot
        $legacyDefault = Invoke-LegacyRetirementEntry -ScriptPath $legacyScript -WorkingRoot $legacyWorkRoot
        $legacyAfterDefault = Get-TreeFingerprint -Root $legacyWorkRoot
        $legacyDiagnostic = Invoke-LegacyRetirementEntry -ScriptPath $legacyScript `
            -WorkingRoot $legacyWorkRoot -Diagnostic
        $legacyAfterDiagnostic = Get-TreeFingerprint -Root $legacyWorkRoot
        $retirementNotice = 'Test-RuntimeSideBySide.ps1 is retired. Use Test-LocalRelease.ps1; for the bounded replacement recheck use -RetirementOnly -ExistingReleaseRoot <release>.'
        Assert-True ($legacyDefault.ExitCode -eq 64 -and $legacyDiagnostic.ExitCode -eq 64) `
            'Retired legacy entry did not return its fixed nonzero exit code.'
        Assert-True ($legacyDefault.Output -ceq $retirementNotice -and
            $legacyDiagnostic.Output -ceq $retirementNotice) `
            'Default and Diagnostic retirement notices differ or are incomplete.'
        Assert-True ($legacyBefore -ceq $legacyAfterDefault -and
            $legacyBefore -ceq $legacyAfterDiagnostic) `
            'Retired legacy entry created filesystem output.'
        $cases.Add([ordered]@{ name = 'legacy-default-retired'; result = 'PASS'; exit_code = 64 })
        $cases.Add([ordered]@{ name = 'legacy-diagnostic-retired'; result = 'PASS'; exit_code = 64 })
        Assert-Deadline

        $consumer = Join-Path $fixtureRoot 'consumer-retirement'
        New-Consumer -Root $consumer
        $install = Invoke-Installer -Installer $installer -ReleaseRoot $ExistingReleaseRoot `
            -ProjectRoot $consumer -Activate
        Assert-True ($install.ExitCode -eq 0) ("Existing release install failed: " + $install.Output)
        $runtimeBase = Join-Path $consumer 'Library\ResDB\runtime'
        $activePath = Join-Path $runtimeBase 'active-runtime.json'
        $pointer = Get-Content -LiteralPath $activePath -Raw | ConvertFrom-Json
        Assert-True ([string]$pointer.runtime_directory -ceq "releases/$resultReleaseId/win-x64") `
            'Existing release selected the wrong Runtime.'
        $launcher = Join-Path $runtimeBase 'Start-UnityResDBMcp.ps1'
        $validate = & $script:HostExecutable -NoLogo -NoProfile -NonInteractive -File `
            $launcher -ProjectRoot $consumer -ValidateOnly 2>&1 | Out-String
        Assert-True ($LASTEXITCODE -eq 0) ("Installed launcher ValidateOnly failed: " + $validate)
        $cases.Add([ordered]@{ name = 'mapped-install-selection-launcher'; result = 'PASS' })

        $pointerHash = Get-Fingerprint -Path $activePath
        $repeat = Invoke-Installer -Installer $installer -ReleaseRoot $ExistingReleaseRoot `
            -ProjectRoot $consumer -Activate
        Assert-True ($repeat.ExitCode -eq 0 -and (Get-Fingerprint -Path $activePath) -ceq $pointerHash) `
            'Matching reinstall changed the prior pointer.'
        $cases.Add([ordered]@{ name = 'mapped-idempotent-prior-pointer'; result = 'PASS' })

        $secondRelease = Join-Path $fixtureRoot 'release-retirement-update'
        Copy-Item -LiteralPath $ExistingReleaseRoot -Destination $secondRelease -Recurse
        $secondReleasePath = Join-Path $secondRelease 'release.json'
        $second = Get-Content -LiteralPath $secondReleasePath -Raw | ConvertFrom-Json
        $second.release_id = $resultReleaseId + '-retirement-update'
        Write-Utf8Json -Path $secondReleasePath -Value $second
        $secondInstaller = Join-Path $secondRelease 'package\com.rice.unity-resdb\Tools~\RuntimeInstall\Install-ClientRuntime.ps1'
        $secondReleaseParent = Join-Path $runtimeBase ('releases\' + $second.release_id)
        $secondTarget = Join-Path $secondReleaseParent 'win-x64'
        New-Item -ItemType Directory -Force -Path $secondTarget | Out-Null
        [IO.File]::WriteAllText((Join-Path $secondTarget 'conflict.txt'), 'conflict')
        $conflict = Invoke-Installer -Installer $secondInstaller -ReleaseRoot $secondRelease `
            -ProjectRoot $consumer -Activate
        Assert-True ($conflict.ExitCode -ne 0) 'Conflicting update unexpectedly installed.'
        Assert-True ((Get-Fingerprint -Path $activePath) -ceq $pointerHash) `
            'Conflicting update changed the prior pointer.'
        Assert-True (Test-Path -LiteralPath (Join-Path $runtimeBase "releases\$resultReleaseId\win-x64")) `
            'Conflicting update removed the prior release.'
        $cases.Add([ordered]@{ name = 'mapped-conflict-preserves-pointer-and-release'; result = 'PASS' })
        Remove-Item -LiteralPath $secondReleaseParent -Recurse -Force
        $update = Invoke-Installer -Installer $secondInstaller -ReleaseRoot $secondRelease `
            -ProjectRoot $consumer -Activate
        Assert-True ($update.ExitCode -eq 0) ("Side-by-side update failed: " + $update.Output)
        $updatedPointer = Get-Content -LiteralPath $activePath -Raw | ConvertFrom-Json
        Assert-True ([string]$updatedPointer.runtime_directory -ceq
            ("releases/" + $second.release_id + "/win-x64")) 'Update selected the wrong Runtime.'
        Assert-True (Test-Path -LiteralPath (Join-Path $runtimeBase "releases\$resultReleaseId\win-x64")) `
            'Side-by-side update removed the prior release.'
        $cases.Add([ordered]@{ name = 'mapped-side-by-side-update-preserves-release'; result = 'PASS' })
        Assert-Deadline

        $attempt1Path = Join-Path $repositoryRoot '.codex-artifacts\task072\coder-20261008a\evidence\attempt-1-failure.json'
        $attempt2Path = Join-Path $repositoryRoot '.codex-artifacts\task072\coder-20261008b\evidence\receipt.json'
        Assert-True (Test-Path -LiteralPath $attempt1Path -PathType Leaf) 'Attempt 1 failure evidence is missing.'
        Assert-True (Test-Path -LiteralPath $attempt2Path -PathType Leaf) 'Attempt 2 failure evidence is missing.'
        $attempt1 = Get-Content -LiteralPath $attempt1Path -Raw | ConvertFrom-Json
        $attempt2 = Get-Content -LiteralPath $attempt2Path -Raw | ConvertFrom-Json
        Assert-True ([string]$attempt1.functional_verdict -ceq 'FAIL' -and
            [string]$attempt2.functional_verdict -ceq 'FAIL') 'Historical publisher failures were not preserved.'
        foreach ($failedRun in @('coder-20261008a', 'coder-20261008b')) {
            $failedRelease = Join-Path $repositoryRoot ("dist\0.3.0-preview.1-task072-$failedRun")
            Assert-True (-not (Test-Path -LiteralPath $failedRelease)) `
                ("Failed publisher retained a completed release: " + $failedRun)
            $failedWork = Join-Path $repositoryRoot (".codex-artifacts\local-release\task072-$failedRun")
            if (Test-Path -LiteralPath $failedWork -PathType Container) {
                Assert-True (@(Get-ChildItem -LiteralPath $failedWork -Directory -Filter 'staging-*').Count -eq 0) `
                    ("Failed publisher retained staging: " + $failedRun)
            }
        }
        Assert-True ((Get-TreeFingerprint -Root $ExistingReleaseRoot) -ceq $releaseTreeBefore) `
            'Retirement recheck mutated the accepted release.'
        $cases.Add([ordered]@{ name = 'mapped-publisher-failure-cleanup-evidence'; result = 'PASS' })

        $coverageMapping = @(
            [ordered]@{ legacy_case = 'incompatible-host diagnostic probes'; disposition = 'retired'; replacement = 'supported entry host guards retained; not rerun in retirement mode' },
            [ordered]@{ legacy_case = 'failed activation preserves prior pointer'; disposition = 'mapped'; replacement = 'conflicting supported release install preserves pointer and prior release' },
            [ordered]@{ legacy_case = 'valid activation and selection'; disposition = 'mapped'; replacement = 'packaged installer existing-release install and side-by-side update' },
            [ordered]@{ legacy_case = 'installed launcher ValidateOnly'; disposition = 'mapped'; replacement = 'installed packaged launcher ValidateOnly' },
            [ordered]@{ legacy_case = 'inactive/process/unknown release garbage collection'; disposition = 'retired-uncovered'; replacement = 'unrelated cleanup scope not reintroduced' },
            [ordered]@{ legacy_case = 'malformed active pointer garbage collection'; disposition = 'retired-uncovered'; replacement = 'unrelated cleanup scope not reintroduced' },
            [ordered]@{ legacy_case = 'reparse candidate garbage collection'; disposition = 'retired-uncovered'; replacement = 'unrelated cleanup scope not reintroduced' },
            [ordered]@{ legacy_case = 'publisher failure preserves consumer pointer/releases and cleans staging'; disposition = 'mapped'; replacement = 'new publisher has no consumer target; immutable attempts 1/2 prove failed release/staging cleanup and accepted release preservation' },
            [ordered]@{ legacy_case = 'synthetic cleanup-failure original-error diagnostic'; disposition = 'retired-uncovered'; replacement = 'obsolete test hook not reintroduced' }
        )
        $receipt = [ordered]@{
            schema_version = 1
            task = 'TASK-072'
            mode = 'retirement-only'
            run_id = $RunId
            started_utc = $startedUtc
            completed_utc = [DateTime]::UtcNow.ToString('o')
            elapsed_ms = $script:Stopwatch.ElapsedMilliseconds
            hard_timeout_seconds = $HardTimeoutSeconds
            publish_invocations = $publishInvocations
            existing_release_root = $ExistingReleaseRoot
            release_id = $resultReleaseId
            release_manifest_sha256 = Get-Fingerprint -Path $releasePath
            cases = $cases
            legacy_entry = [ordered]@{
                default_exit_code = $legacyDefault.ExitCode
                diagnostic_exit_code = $legacyDiagnostic.ExitCode
                notice = $retirementNotice
                non_builtin_command_ast_count = @($legacyCommands | Where-Object { $_ -cne 'Set-StrictMode' }).Count
                work_tree_unchanged = $true
            }
            coverage_mapping = $coverageMapping
            functional_verdict = 'PASS'
            evidence_status = 'COMPLETE'
            cleanup = 'fixtures-pending'
        }
        Write-Utf8Json -Path $receiptPath -Value $receipt -Depth 12
    } else {
    $publishOutput = & $script:HostExecutable -NoLogo -NoProfile -NonInteractive -File `
        (Join-Path $PSScriptRoot 'Publish.ps1') -ReleaseId $releaseId 2>&1 | Out-String
    $publishInvocations++
    Assert-True ($LASTEXITCODE -eq 0) ("Publisher failed: " + $publishOutput)
    $releaseRoot = ($publishOutput -split "`r?`n" | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -Last 1).Trim()
    Assert-True (Test-Path -LiteralPath (Join-Path $releaseRoot 'release.json') -PathType Leaf) 'Publisher did not produce release.json.'
    $release = Get-Content -LiteralPath (Join-Path $releaseRoot 'release.json') -Raw | ConvertFrom-Json
    $packagedRoot = Join-Path $releaseRoot 'package\com.rice.unity-resdb'
    $installer = Join-Path $packagedRoot 'Tools~\RuntimeInstall\Install-ClientRuntime.ps1'
    $packagedLauncher = Join-Path $packagedRoot 'Tools~\RuntimeInstall\Start-UnityResDBMcp.ps1'
    Assert-True (Test-Path -LiteralPath $installer -PathType Leaf) 'Packaged installer is missing.'
    Assert-True (Test-Path -LiteralPath $packagedLauncher -PathType Leaf) 'Packaged launcher is missing.'
    foreach ($materialized in @($installer, $packagedLauncher)) {
        $materializedTokens = $null
        $materializedErrors = $null
        [Management.Automation.Language.Parser]::ParseFile(
            $materialized, [ref]$materializedTokens, [ref]$materializedErrors) | Out-Null
        Assert-True ($materializedErrors.Count -eq 0) `
            ("Materialized script failed parsing: " + $materialized)
    }
    $installerCommand = Get-Command $installer -ErrorAction Stop
    $launcherCommand = Get-Command $packagedLauncher -ErrorAction Stop
    foreach ($parameter in @('ReleaseRoot', 'ProjectRoot', 'Activate')) {
        Assert-True $installerCommand.Parameters.ContainsKey($parameter) `
            ("Packaged installer parameter is missing: " + $parameter)
    }
    foreach ($parameter in @('ProjectRoot', 'ValidateOnly')) {
        Assert-True $launcherCommand.Parameters.ContainsKey($parameter) `
            ("Packaged launcher parameter is missing: " + $parameter)
    }
    Assert-True (-not (Test-Path -LiteralPath (Join-Path $packagedRoot 'Tests'))) 'Tests leaked into the release package.'
    Assert-True (-not (Test-Path -LiteralPath (Join-Path $packagedRoot 'Tools~\resdb-mcp'))) 'Development toolchain leaked into the release package.'
    $cases.Add([ordered]@{ name = 'real-production-publish'; result = 'PASS'; release_root = $releaseRoot })
    Assert-Deadline

    $consumer = Join-Path $fixtureRoot 'consumer-main'
    New-Consumer -Root $consumer
    $install = Invoke-Installer -Installer $installer -ReleaseRoot $releaseRoot -ProjectRoot $consumer -Activate
    Assert-True ($install.ExitCode -eq 0) ("Standalone install failed: " + $install.Output)
    $runtimeBase = Join-Path $consumer 'Library\ResDB\runtime'
    $pointer = Get-Content -LiteralPath (Join-Path $runtimeBase 'active-runtime.json') -Raw | ConvertFrom-Json
    Assert-True ([string]$pointer.runtime_directory -ceq "releases/$releaseId/win-x64") 'Install selected the wrong Runtime.'
    $launcher = Join-Path $runtimeBase 'Start-UnityResDBMcp.ps1'
    $validate = & $script:HostExecutable -NoLogo -NoProfile -NonInteractive -File $launcher -ProjectRoot $consumer -ValidateOnly 2>&1 | Out-String
    Assert-True ($LASTEXITCODE -eq 0) ("Packaged launcher ValidateOnly failed: " + $validate)
    $cases.Add([ordered]@{ name = 'standalone-install-and-launcher'; result = 'PASS' })

    $pointerHash = Get-Fingerprint -Path (Join-Path $runtimeBase 'active-runtime.json')
    $repeat = Invoke-Installer -Installer $installer -ReleaseRoot $releaseRoot -ProjectRoot $consumer -Activate
    Assert-True ($repeat.ExitCode -eq 0) 'Matching repeated install failed.'
    Assert-True ((Get-Fingerprint -Path (Join-Path $runtimeBase 'active-runtime.json')) -ceq $pointerHash) 'Matching install changed the active pointer bytes.'
    $cases.Add([ordered]@{ name = 'matching-install-idempotent'; result = 'PASS' })
    Assert-Deadline

    foreach ($negative in @('tamper', 'missing', 'version-mismatch', 'unsafe-path')) {
        $copy = Join-Path $fixtureRoot ('release-' + $negative)
        Copy-Item -LiteralPath $releaseRoot -Destination $copy -Recurse
        $copyReleasePath = Join-Path $copy 'release.json'
        $copyRelease = Get-Content -LiteralPath $copyReleasePath -Raw | ConvertFrom-Json
        switch ($negative) {
            'tamper' { [IO.File]::AppendAllText((Join-Path $copy 'runtime\win-x64\UnityResDB.Sidecar.dll'), 'tamper') }
            'missing' { Remove-Item -LiteralPath (Join-Path $copy 'package\com.rice.unity-resdb\README.md') }
            'version-mismatch' { $copyRelease.runtime.version = '9.9.9' ; Write-Utf8Json -Path $copyReleasePath -Value $copyRelease }
            'unsafe-path' { $copyRelease.package.files[0].path = '../escape' ; Write-Utf8Json -Path $copyReleasePath -Value $copyRelease }
        }
        $negativeConsumer = Join-Path $fixtureRoot ('consumer-' + $negative)
        New-Consumer -Root $negativeConsumer
        $failed = Invoke-Installer -Installer (Join-Path $copy 'package\com.rice.unity-resdb\Tools~\RuntimeInstall\Install-ClientRuntime.ps1') `
            -ReleaseRoot $copy -ProjectRoot $negativeConsumer -Activate
        Assert-True ($failed.ExitCode -ne 0) "$negative release unexpectedly installed."
        Assert-True (-not (Test-Path -LiteralPath (Join-Path $negativeConsumer 'Library\ResDB\runtime\active-runtime.json'))) `
            "$negative failure activated a Runtime."
        $cases.Add([ordered]@{ name = $negative; result = 'PASS'; bounded_error = $failed.Output.Trim() })
    }
    Assert-Deadline

    $secondRelease = Join-Path $fixtureRoot 'release-second-valid'
    Copy-Item -LiteralPath $releaseRoot -Destination $secondRelease -Recurse
    $secondReleasePath = Join-Path $secondRelease 'release.json'
    $second = Get-Content -LiteralPath $secondReleasePath -Raw | ConvertFrom-Json
    $second.release_id = $releaseId + '-update'
    Write-Utf8Json -Path $secondReleasePath -Value $second
    $secondInstaller = Join-Path $secondRelease 'package\com.rice.unity-resdb\Tools~\RuntimeInstall\Install-ClientRuntime.ps1'
    $secondTarget = Join-Path $runtimeBase ('releases\' + $second.release_id + '\win-x64')
    New-Item -ItemType Directory -Force -Path $secondTarget | Out-Null
    [IO.File]::WriteAllText((Join-Path $secondTarget 'conflict.txt'), 'conflict')
    $conflict = Invoke-Installer -Installer $secondInstaller -ReleaseRoot $secondRelease -ProjectRoot $consumer -Activate
    Assert-True ($conflict.ExitCode -ne 0) 'Conflicting target unexpectedly installed.'
    Assert-True ((Get-Fingerprint -Path (Join-Path $runtimeBase 'active-runtime.json')) -ceq $pointerHash) 'Conflicting target changed the prior active pointer.'
    Remove-Item -LiteralPath (Split-Path -Parent $secondTarget) -Recurse -Force
    $update = Invoke-Installer -Installer $secondInstaller -ReleaseRoot $secondRelease -ProjectRoot $consumer -Activate
    Assert-True ($update.ExitCode -eq 0) ("Valid update failed: " + $update.Output)
    $updatedPointer = Get-Content -LiteralPath (Join-Path $runtimeBase 'active-runtime.json') -Raw | ConvertFrom-Json
    Assert-True ([string]$updatedPointer.runtime_directory -ceq ("releases/" + $second.release_id + "/win-x64")) 'Update selected the wrong Runtime.'
    Assert-True (Test-Path -LiteralPath (Join-Path $runtimeBase "releases\$releaseId\win-x64") -PathType Container) 'Update removed the prior Runtime.'
    $cases.Add([ordered]@{ name = 'conflict-preserves-active'; result = 'PASS'; bounded_error = $conflict.Output.Trim() })
    $cases.Add([ordered]@{ name = 'side-by-side-update'; result = 'PASS' })

    $sourceFiles = @(
        'Packages/com.rice.unity-resdb/package.json',
        'Packages/com.rice.unity-resdb/Tools~/resdb-mcp/global.json',
        'Packages/com.rice.unity-resdb/Tools~/resdb-mcp/Directory.Packages.props',
        'Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/UnityResDB.Sidecar/packages.lock.json'
    )
    $sourceIdentity = @(foreach ($relative in $sourceFiles) {
        $path = Join-Path $repositoryRoot $relative.Replace('/', '\')
        [ordered]@{ path = $relative; length = (Get-Item -LiteralPath $path).Length; sha256 = Get-Fingerprint -Path $path }
    })
    $receipt = [ordered]@{
        schema_version = 1
        task = 'TASK-072'
        run_id = $RunId
        started_utc = $startedUtc
        completed_utc = [DateTime]::UtcNow.ToString('o')
        elapsed_ms = $script:Stopwatch.ElapsedMilliseconds
        hard_timeout_seconds = $HardTimeoutSeconds
        publish_invocations = $publishInvocations
        release_id = $releaseId
        release_root = $releaseRoot
        release_manifest_sha256 = Get-Fingerprint -Path (Join-Path $releaseRoot 'release.json')
        package_file_count = @($release.package.files).Count
        runtime_file_count = @((Get-Content -LiteralPath (Join-Path $releaseRoot 'runtime\win-x64\runtime-manifest.json') -Raw | ConvertFrom-Json).files).Count
        source_identity = $sourceIdentity
        cases = $cases
        functional_verdict = 'PASS'
        evidence_status = 'COMPLETE'
        deferred = @('Unity UPM import/compile', 'real consumer Runtime activation', 'Unity Service/readiness/index/query')
        cleanup = 'fixtures-pending'
    }
    Write-Utf8Json -Path $receiptPath -Value $receipt -Depth 12
    }
} catch {
    $message = $_.Exception.GetType().FullName + ': ' + $_.Exception.Message
    if ($message.Length -gt 8192) { $message = $message.Substring(0, 8192) + '<truncated>' }
    $failureReceipt = [ordered]@{
        schema_version = 1
        task = 'TASK-072'
        run_id = $RunId
        started_utc = $startedUtc
        completed_utc = [DateTime]::UtcNow.ToString('o')
        elapsed_ms = $script:Stopwatch.ElapsedMilliseconds
        hard_timeout_seconds = $HardTimeoutSeconds
        publish_invocations = $publishInvocations
        cases = $cases
        original_error = $message
        functional_verdict = 'FAIL'
        evidence_status = 'PARTIAL'
        cleanup = 'fixtures-pending'
    }
    Write-Utf8Json -Path $receiptPath -Value $failureReceipt -Depth 12
    throw
} finally {
    if (Test-Path -LiteralPath $fixtureRoot) {
        Remove-Item -LiteralPath $fixtureRoot -Recurse -Force
        $cleanup = 'fixtures-removed'
    }
    if (Test-Path -LiteralPath $receiptPath -PathType Leaf) {
        $savedReceipt = Get-Content -LiteralPath $receiptPath -Raw | ConvertFrom-Json
        $savedReceipt.cleanup = $cleanup
        Write-Utf8Json -Path $receiptPath -Value $savedReceipt -Depth 12
    }
}

$receipt = Get-Content -LiteralPath $receiptPath -Raw | ConvertFrom-Json
Write-Host "TASK-072 LOCAL RELEASE RESULT passed=$($cases.Count) total=$($cases.Count) release=$resultReleaseId evidence=$receiptPath"
