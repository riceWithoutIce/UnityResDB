[CmdletBinding()]
param(
    [string] $RuntimeRoot,
    [string] $ProjectRoot,
    [string] $ExpectedVersion = '0.3.0-preview.1'
)

. (Join-Path $PSScriptRoot 'Toolchain.Common.ps1')
Assert-ResDBCompatibleHost
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ResDBUnityProject -ProjectRoot $ProjectRoot
}

if ([string]::IsNullOrWhiteSpace($RuntimeRoot)) {
    $RuntimeRoot = Join-Path $script:ResDBGeneratedRoot 'runtime\sidecar-c4\win-x64'
}

$RuntimeRoot = [System.IO.Path]::GetFullPath($RuntimeRoot).TrimEnd('\', '/')
if (-not (Test-Path -LiteralPath $RuntimeRoot -PathType Container)) {
    throw "Runtime directory is missing: $RuntimeRoot"
}

$nativeLibraries = @(Get-ChildItem -LiteralPath $RuntimeRoot -Recurse -File -Filter 'e_sqlite3.dll')
if ($nativeLibraries.Count -ne 1) {
    throw "Expected exactly one e_sqlite3.dll, found $($nativeLibraries.Count)."
}

$bytes = [System.IO.File]::ReadAllBytes($nativeLibraries[0].FullName)
if ($bytes.Length -lt 64) {
    throw 'e_sqlite3.dll is too small to be a valid PE image.'
}

$peOffset = [System.BitConverter]::ToInt32($bytes, 0x3c)
if ($peOffset -lt 0 -or $peOffset + 6 -gt $bytes.Length) {
    throw 'e_sqlite3.dll has an invalid PE header offset.'
}

$machine = [System.BitConverter]::ToUInt16($bytes, $peOffset + 4)
if ($machine -ne 0x8664) {
    throw ('e_sqlite3.dll is not x64 (PE machine 0x{0:x4}).' -f $machine)
}

$executable = Join-Path $RuntimeRoot 'UnityResDB.Sidecar.exe'
if (-not (Test-Path -LiteralPath $executable -PathType Leaf)) {
    throw "Self-contained executable is missing: $executable"
}

$productionEntryPoints = @(
    Get-ChildItem -LiteralPath $RuntimeRoot -Recurse -File -Filter 'UnityResDB*.exe')
if ($productionEntryPoints.Count -ne 1 -or
    -not [string]::Equals(
        $productionEntryPoints[0].Name,
        'UnityResDB.Sidecar.exe',
        [System.StringComparison]::Ordinal)) {
    throw 'Production distribution must contain exactly one UnityResDB executable entry point.'
}

$validationHarnessArtifacts = @(
    Get-ChildItem -LiteralPath $RuntimeRoot -Recurse -File |
        Where-Object { $_.Name -like 'UnityResDB.*Harness*' })
if ($validationHarnessArtifacts.Count -ne 0) {
    throw 'Production distribution contains validation Harness artifacts.'
}

$licenseRoot = Join-Path $RuntimeRoot 'licenses'
$expectedLicenseHashes = @{
    'Microsoft.Data.Sqlite-LICENSE.txt' = '18647d26bc4c4d892a5fd29de1264d10906b3124cafa98313300ff300441c7f0'
    'ModelContextProtocol-LICENSE.txt' = '7c6a686d2b34b86ad8c726e0ac4d76903b525f251d73e617f8db3879fa8f11fc'
    'YamlDotNet-LICENSE.txt' = 'daea8b7f1b2bab48ea12ad50b0ce91634669d99d7dd0cb64aed8dffeeef69ed3'
    'dotnet-runtime-LICENSE.txt' = 'd7a68596ab69b06f51ca278a6545148e4269a9381c26d597c13df5d88e08cf5b'
    'dotnet-runtime-THIRD-PARTY-NOTICES.txt' = '6d15e10a101c6bfff2ab4429ed061bf76c456fc4b23ad6b03e0d0f8377148a21'
}
foreach ($entry in $expectedLicenseHashes.GetEnumerator()) {
    $path = Join-Path $licenseRoot $entry.Key
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Published runtime is missing license: $($entry.Key)"
    }

    $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
    if (-not [string]::Equals($hash, $entry.Value, [System.StringComparison]::Ordinal)) {
        throw "Published runtime license hash mismatch for $($entry.Key): $hash"
    }
}

foreach ($required in @(
    'SQLitePCLRaw-LICENSE.txt',
    'SQLite-PUBLIC-DOMAIN.txt',
    'YamlDotNet-THIRD-PARTY-NOTICES.md')) {
    if (-not (Test-Path -LiteralPath (Join-Path $licenseRoot $required) -PathType Leaf)) {
        throw "Published runtime is missing license: $required"
    }
}

foreach ($required in @('coreclr.dll', 'hostfxr.dll', 'hostpolicy.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $RuntimeRoot $required) -PathType Leaf)) {
        throw "Self-contained runtime is missing $required."
    }
}

foreach ($required in @(
    'UnityResDB.ProjectService.Poc.dll',
    'UnityResDB.StableReader.Poc.dll',
    'UnityResDB.UnityYamlProvider.Poc.dll',
    'UnityResDB.FactAggregator.Poc.dll',
    'YamlDotNet.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $RuntimeRoot $required) -PathType Leaf)) {
        throw "Production Project Service runtime is missing $required."
    }
}

$stableReaderRuntimeAssemblies = @(
    Get-ChildItem -LiteralPath $RuntimeRoot -Recurse -File -Filter (
        'UnityResDB.StableReader.Poc.dll'))
if ($stableReaderRuntimeAssemblies.Count -ne 1) {
    throw "Expected exactly one Stable Reader production assembly, found $($stableReaderRuntimeAssemblies.Count)."
}

$stableReaderHarnessArtifacts = @(
    Get-ChildItem -LiteralPath $RuntimeRoot -Recurse -File |
        Where-Object { $_.Name -like 'UnityResDB.StableReader.Harness*' })
if ($stableReaderHarnessArtifacts.Count -ne 0) {
    throw "Production distribution contains Stable Reader validation harness artifacts."
}

$providerRuntimeAssemblies = @(
    Get-ChildItem -LiteralPath $RuntimeRoot -Recurse -File -Filter (
        'UnityResDB.UnityYamlProvider.Poc.dll'))
if ($providerRuntimeAssemblies.Count -ne 1) {
    throw "Expected exactly one Unity YAML Provider production assembly, found $($providerRuntimeAssemblies.Count)."
}

$providerHarnessArtifacts = @(
    Get-ChildItem -LiteralPath $RuntimeRoot -Recurse -File |
        Where-Object { $_.Name -like 'UnityResDB.UnityYamlProvider.Harness*' })
if ($providerHarnessArtifacts.Count -ne 0) {
    throw "Production distribution contains Unity YAML Provider validation harness artifacts."
}

$providerRuntimeAssembly = [System.Reflection.Assembly]::LoadFrom(
    $providerRuntimeAssemblies[0].FullName)
$providerRuntimeName = $providerRuntimeAssembly.GetName().Name
if (-not [string]::Equals(
        $providerRuntimeName,
        'UnityResDB.UnityYamlProvider.Poc',
        [System.StringComparison]::Ordinal)) {
    throw "Unity YAML Provider production assembly identity changed: $providerRuntimeName"
}
try {
    $providerRuntimeTypes = @(
        $providerRuntimeAssembly.GetTypes() | ForEach-Object Name)
} catch [System.Reflection.ReflectionTypeLoadException] {
    $loaderDetails = @($_.Exception.LoaderExceptions | ForEach-Object {
        if ($null -eq $_) {
            return
        }

        $typeName = $_.GetType().FullName
        $message = ([string]$_.Message).Trim()
        if ($message.Length -gt 512) {
            $message = $message.Substring(0, 512)
        }
        "$typeName`: $message"
    })
    if ($loaderDetails.Count -eq 0) {
        $loaderDetails = @('none')
    }

    throw (
        'ReflectionTypeLoadException while inspecting Unity YAML Provider production assembly. ' +
        'LoaderExceptions: ' + [string]::Join(' | ', $loaderDetails))
}
foreach ($forbiddenType in @(
        'AssemblyBoundaryContract',
        'Program',
        'PocOptions',
        'ContractTestSuite',
        'GoldenCorpusDefinitions',
        'GoldenDiscoverySuite',
        'ParallelParseSession',
        'ParallelParseSessionV2',
        'ParallelParseSessionV3',
        'DocumentRangeV4GeneratedCalibrationRunner',
        'DocumentRangeV4CrossoverMeasurementRunner',
        'DocumentRangeV4LaneStepMeasurementRunner',
        'DocumentRangeV4RealSampleRunner')) {
    if ($providerRuntimeTypes -contains $forbiddenType) {
        throw "Unity YAML Provider production assembly contains validation type: $forbiddenType"
    }
}
$forbiddenProviderTypeFragments = @(
    'ContractReport',
    'ContractRunner',
    'ContractSuite',
    'ContractTest',
    'Golden',
    'Fixture',
    'Report',
    'Calibration',
    'Measurement',
    'RealSample',
    'ParallelParseSession')
foreach ($runtimeType in $providerRuntimeTypes) {
    foreach ($fragment in $forbiddenProviderTypeFragments) {
        if ($runtimeType.Contains($fragment, [System.StringComparison]::Ordinal)) {
            throw "Unity YAML Provider production assembly contains classified validation type: $runtimeType"
        }
    }
}
$providerRuntimeReferences = @(
    $providerRuntimeAssembly.GetReferencedAssemblies() | ForEach-Object Name)
if ($providerRuntimeReferences -contains 'UnityResDB.UnityYamlProvider.Harness') {
    throw 'Unity YAML Provider production assembly references its validation harness.'
}

$runtimeConfigPath = Join-Path $RuntimeRoot 'UnityResDB.Sidecar.runtimeconfig.json'
if (-not (Test-Path -LiteralPath $runtimeConfigPath -PathType Leaf)) {
    throw "Runtime config is missing: $runtimeConfigPath"
}

$runtimeConfig = Get-Content -LiteralPath $runtimeConfigPath -Raw -Encoding UTF8 | ConvertFrom-Json
$includedFrameworks = @($runtimeConfig.runtimeOptions.includedFrameworks)
if ($includedFrameworks.Count -ne 1 -or
    -not [string]::Equals($includedFrameworks[0].name, 'Microsoft.NETCore.App', [System.StringComparison]::Ordinal) -or
    -not [string]::Equals($includedFrameworks[0].version, '10.0.8', [System.StringComparison]::Ordinal)) {
    throw 'Runtime config does not declare the bundled Microsoft.NETCore.App 10.0.8 framework.'
}

$depsPath = Join-Path $RuntimeRoot 'UnityResDB.Sidecar.deps.json'
if (-not (Test-Path -LiteralPath $depsPath -PathType Leaf)) {
    throw "Deps file is missing: $depsPath"
}

$deps = Get-Content -LiteralPath $depsPath -Raw -Encoding UTF8 | ConvertFrom-Json
$runtimePackKey = 'runtimepack.Microsoft.NETCore.App.Runtime.win-x64/10.0.8'
if ($null -eq $deps.libraries.PSObject.Properties[$runtimePackKey]) {
    throw "Deps file does not lock the expected runtime pack: $runtimePackKey"
}

foreach ($requiredLibrary in @(
    'Microsoft.Extensions.Hosting/10.0.10',
    'ModelContextProtocol/1.4.1',
    'ModelContextProtocol.Core/1.4.1',
    'YamlDotNet/18.1.0',
    'UnityResDB.ProjectService.Poc/1.0.0',
    'UnityResDB.StableReader.Poc/1.0.0',
    'UnityResDB.UnityYamlProvider.Poc/1.0.0',
    'UnityResDB.FactAggregator.Poc/1.0.0')) {
    if ($null -eq $deps.libraries.PSObject.Properties[$requiredLibrary]) {
        throw "Deps file does not lock the expected MCP runtime library: $requiredLibrary"
    }
}

$providerLibraryKey = 'UnityResDB.UnityYamlProvider.Poc/1.0.0'
$providerLibraryEntries = @(
    $deps.libraries.PSObject.Properties |
        Where-Object { $_.Name -ceq $providerLibraryKey })
if ($providerLibraryEntries.Count -ne 1) {
    throw "Expected exactly one Unity YAML Provider deps library entry, found $($providerLibraryEntries.Count)."
}
$providerTargetEntries = 0
$providerHarnessDependencyEntries = 0
foreach ($target in $deps.targets.PSObject.Properties) {
    if ($null -ne $target.Value.PSObject.Properties[$providerLibraryKey]) {
        $providerTargetEntries++
    }
    $providerHarnessDependencyEntries += @(
        $target.Value.PSObject.Properties |
            Where-Object { $_.Name -like 'UnityResDB.UnityYamlProvider.Harness/*' }).Count
}
if ($providerTargetEntries -ne 1) {
    throw "Expected exactly one Unity YAML Provider deps target entry, found $providerTargetEntries."
}
$providerHarnessDependencyEntries += @(
    $deps.libraries.PSObject.Properties |
        Where-Object { $_.Name -like 'UnityResDB.UnityYamlProvider.Harness/*' }).Count
if ($providerHarnessDependencyEntries -ne 0) {
    throw 'Production distribution deps contain the Unity YAML Provider validation harness.'
}

$reportedVersion = (& $executable version 2>&1 | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $reportedVersion -cne $ExpectedVersion) {
    throw "Published runtime reports an unexpected package version: $reportedVersion"
}

$helpOutput = (& $executable --help 2>&1 | Out-String)
if ($LASTEXITCODE -ne 0 -or
    [System.Text.Encoding]::UTF8.GetByteCount($helpOutput) -gt 16384) {
    throw 'Published runtime help is unavailable or exceeds its bounded output.'
}
$actualRepresentativeCommands = @(
    $helpOutput -split "`r?`n" |
        ForEach-Object { $_.Trim() } |
        Where-Object { $_.StartsWith('representative-', [System.StringComparison]::Ordinal) } |
        ForEach-Object { ($_ -split ' ', 2)[0] })
$expectedRepresentativeCommands = @(
    'representative-prepare-manifest',
    'representative-compose-entry',
    'representative-preflight')
if ($actualRepresentativeCommands.Count -ne $expectedRepresentativeCommands.Count -or
    [string]::Join("`n", $actualRepresentativeCommands) -cne
        [string]::Join("`n", $expectedRepresentativeCommands) -or
    $helpOutput.Contains('focused-', [System.StringComparison]::Ordinal)) {
    throw 'Published runtime representative command allowlist is incomplete or expanded.'
}

& $executable native-info --runtime-root $RuntimeRoot --expected-sqlite-version '3.53.3'
if ($LASTEXITCODE -ne 0) {
    throw "Native runtime verification failed with exit code $LASTEXITCODE."
}

$hash = (Get-FileHash -LiteralPath $nativeLibraries[0].FullName -Algorithm SHA256).Hash.ToLowerInvariant()
Write-Host "e_sqlite3.dll SHA-256: $hash"
