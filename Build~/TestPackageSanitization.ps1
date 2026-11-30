#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$PackageDirectory)

$ErrorActionPreference = 'Stop'
$resDbRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Common.ps1')
$PackageDirectory = [IO.Path]::GetFullPath($PackageDirectory)
$checker = Join-Path $PSScriptRoot 'TestPackage.ps1'
$run = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
$testRoot = Join-Path $resDbRoot "Temp~/Validation/PackageSanitization/$run"
$package = Join-Path $testRoot 'package'
$source = Join-Path $testRoot 'source'
$dictionary = Join-Path $testRoot 'private-identifiers.json'
New-Item -ItemType Directory -Path $testRoot -Force | Out-Null
$originalManifest = @(Get-ResDbFileManifest $PackageDirectory)
Copy-Item -LiteralPath $PackageDirectory -Destination $package -Recurse
$whitelist = Read-ResDbJson (Join-Path $PSScriptRoot 'PackageFiles.json')
foreach ($relative in @($whitelist.packageFiles) + @($whitelist.sourceOnlyFiles)) {
    Copy-ResDbFile $resDbRoot $relative $source
    if (Test-Path -LiteralPath (Join-Path $resDbRoot "$relative.meta")) {
        Copy-ResDbFile $resDbRoot "$relative.meta" $source
    }
}
$sourceManifest = @(Get-ResDbFileManifest $source)

# Construct synthetic words so the distributed test source does not itself
# contain the complete dictionary entries when the source candidate is checked.
$word = 'ResDb' + 'Private' + 'Probe'
$literal = 'ResDb' + '[Private].Probe+'
$unicode = '保密' + '样例'
$words = @($word, $literal, $unicode)
Write-ResDbJson $dictionary $words
$utf8 = [Text.UTF8Encoding]::new($false)
$utf16 = [Text.Encoding]::Unicode
$results = [Collections.Generic.List[object]]::new()
$activeCase = 'setup'

function Invoke-Check([bool]$UseDictionary, [string]$ManifestPath) {
    $arguments = @{ PackageDirectory = $package; SourceDirectory = $source }
    if ($UseDictionary) { $arguments.PrivateIdentifiersFile = $dictionary }
    if ($ManifestPath) { $arguments.ManifestPath = $ManifestPath }
    & $checker @arguments
}

function Assert-Check([string]$Name, [bool]$UseDictionary, [string]$ExpectedFinding, [string]$ManifestPath) {
    $check = Invoke-Check $UseDictionary $ManifestPath
    Write-ResDbJson (Join-Path $testRoot "$Name.json") $check
    $expected = if ($ExpectedFinding) { @($ExpectedFinding) } else { @() }
    $actual = @($check.findings)
    if ($check.passed -ne (-not $ExpectedFinding) -or
        $actual.Count -ne $expected.Count -or
        @($actual | Where-Object { $_ -notin $expected }).Count -gt 0) {
        throw "Unexpected sanitization result: $Name. See its JSON report."
    }
    if ($check.projectIdentifierRuleCount -ne $(if ($UseDictionary) { $words.Count } else { 0 })) {
        throw "Incorrect identifier rule count: $Name"
    }
    $results.Add([pscustomobject]@{ name = $Name; passed = $true; rejected = [bool]$ExpectedFinding })
    Write-Host "Sanitization case passed: $Name"
}

function Invoke-Probe([string]$Name, [string]$Root, [string]$Relative, [byte[]]$Payload,
    [string]$ExpectedFinding, [bool]$UseDictionary = $true) {
    $script:activeCase = $Name
    $path = Join-Path $Root $Relative
    $original = [IO.File]::ReadAllBytes($path)
    try {
        # Each case supplies its own delimiters/alignment; the binary is never executed.
        [IO.File]::WriteAllBytes($path, [byte[]]($original + $Payload))
        # Deliberately omit the integrity manifest: rejection must come from the
        # content rule, not from a hash mismatch or a changed filename.
        Assert-Check $Name $UseDictionary $ExpectedFinding $null
    }
    finally { [IO.File]::WriteAllBytes($path, $original) }
}

function Get-BinaryPayload([string]$Relative, [string]$Value, [int]$Alignment) {
    $size = (Get-Item -LiteralPath (Join-Path $package $Relative)).Length
    $prefix = [byte[]]@(0, 0)
    if ((($size + $prefix.Length) % 2) -ne $Alignment) { $prefix = [byte[]]@(0, 0, 0) }
    return ,([byte[]]($prefix + $utf16.GetBytes($Value) + [byte[]]@(0, 0)))
}

try {
    $manifest = Join-Path $testRoot 'distribution-manifest.json'
    Write-ResDbJson $manifest @(Get-ResDbFileManifest $package)
    Assert-Check 'normal-without-dictionary' $false $null $manifest
    Assert-Check 'normal-with-dictionary' $true $null $manifest

    $dll = 'Tools~/Scanner/Windows/x64/ResDb.Scanner.dll'
    $exe = 'Tools~/Scanner/Windows/x64/ResDb.Scanner.exe'
    $vendor = 'Tools~/Scanner/Windows/x64/coreclr.dll'
    foreach ($entry in @(
        @{ name = 'utf8-dll'; relative = $dll; value = $word },
        @{ name = 'utf8-exe-case'; relative = $exe; value = $word.ToLowerInvariant() },
        @{ name = 'utf8-literal'; relative = $dll; value = $literal },
        @{ name = 'utf8-unicode'; relative = $dll; value = $unicode },
        @{ name = 'vendor-no-exemption'; relative = $vendor; value = $word }
    )) {
        $payload = [byte[]](@(0) + $utf8.GetBytes($entry.value) + @(0))
        Invoke-Probe $entry.name $package $entry.relative $payload "Project identifier in binary: $($entry.relative)"
    }
    foreach ($alignment in @(0, 1)) {
        foreach ($entry in @(
            @{ name = 'dll'; relative = $dll; value = $word },
            @{ name = 'exe-case'; relative = $exe; value = $word.ToLowerInvariant() },
            @{ name = 'literal'; relative = $dll; value = $literal },
            @{ name = 'unicode'; relative = $dll; value = $unicode }
        )) {
            $payload = Get-BinaryPayload $entry.relative $entry.value $alignment
            Invoke-Probe "utf16-$alignment-$($entry.name)" $package $entry.relative $payload "Project identifier in binary: $($entry.relative)"
        }
    }
    foreach ($entry in @(
        @{ name = 'text-case'; value = $word.ToLowerInvariant() },
        @{ name = 'text-literal'; value = $literal },
        @{ name = 'text-unicode'; value = $unicode }
    )) {
        Invoke-Probe $entry.name $package 'README.md' $utf8.GetBytes("`n$($entry.value)`n") 'Project identifier in content: README.md'
    }
    $sourceDll = 'Editor/Plugins/Windows/x64/ricewithoutice_resdb_sqlite3_3540100.dll'
    Invoke-Probe 'source-binary' $source $sourceDll ([byte[]](@(0) + $utf8.GetBytes($word) + @(0))) "Project identifier in binary: $sourceDll"
    Invoke-Probe 'source-text' $source 'README.md' $utf8.GetBytes("`n$word`n") 'Project identifier in content: README.md'

    # ASCII alphanumeric/underscore neighbors retain the existing non-match rule;
    # a regex-like near miss must not match a literal dictionary entry.
    $nearMiss = "X${word} ${word}X _${word} ${word}_ ResDbPPrivateXProbe"
    Invoke-Probe 'utf8-near-misses' $package $dll ([byte[]](@(0) + $utf8.GetBytes($nearMiss) + @(0))) $null
    foreach ($alignment in @(0, 1)) {
        Invoke-Probe "utf16-$alignment-near-misses" $package $dll (Get-BinaryPayload $dll $nearMiss $alignment) $null
    }
    Invoke-Probe 'text-near-misses' $package 'README.md' $utf8.GetBytes("`n$nearMiss`n") $null
    Invoke-Probe 'optional-dictionary' $package $dll ([byte[]](@(0) + $utf8.GetBytes($word) + @(0))) $null $false

    # Checkout-path protection remains independent from the optional dictionary.
    Invoke-Probe 'checkout-utf8' $package $dll ([byte[]](@(0) + $utf8.GetBytes($resDbRoot) + @(0))) "Build path in binary: $dll" $false
    foreach ($alignment in @(0, 1)) {
        Invoke-Probe "checkout-utf16-$alignment" $package $dll (Get-BinaryPayload $dll $resDbRoot.Replace('\', '/') $alignment) "Build path in binary: $dll" $false
    }
    Assert-Check 'restored-with-manifest' $true $null $manifest

    $restored = @(Get-ResDbFileManifest $PackageDirectory)
    if (($originalManifest | ConvertTo-Json -Depth 5) -ne ($restored | ConvertTo-Json -Depth 5)) {
        throw 'The original candidate was modified.'
    }
    if (($sourceManifest | ConvertTo-Json -Depth 5) -ne (@(Get-ResDbFileManifest $source) | ConvertTo-Json -Depth 5)) {
        throw 'The source probe copy was not restored.'
    }
    $report = [ordered]@{
        passed = $true
        caseCount = $results.Count
        cases = @($results)
        originalCandidateUnchanged = $true
        probeCopiesRestoredAndManifestVerified = $true
        contentRejectionIndependentOfManifest = $true
        probesNeverExecuted = $true
        note = 'Synthetic dictionary only; no Unity or project-specific private dictionary acceptance.'
    }
    Write-ResDbJson (Join-Path $testRoot 'report.json') $report
    Write-Host "Sanitization regression: $testRoot/report.json"
    [pscustomobject]$report
}
catch {
    Write-ResDbJson (Join-Path $testRoot 'failure.json') @{ case = $activeCase; error = $_.Exception.Message; completed = @($results) }
    throw
}
