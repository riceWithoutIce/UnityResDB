#Requires -Version 7.0
[CmdletBinding()]
param([string]$OutputDirectory, [string]$PrivateIdentifiersFile)

$ErrorActionPreference = 'Stop'
$resDbRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Common.ps1')
$package = Read-ResDbJson (Join-Path $resDbRoot 'package.json')
$files = Read-ResDbJson (Join-Path $PSScriptRoot 'PackageFiles.json')
$run = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $resDbRoot "Temp~/PackageStaging/$run" }
$OutputDirectory = Get-ResDbOutputPath $OutputDirectory $resDbRoot
if (Test-Path -LiteralPath $OutputDirectory) { throw 'Choose a new candidate directory; existing files will not be removed.' }
$stage = Join-Path $OutputDirectory 'package'
New-Item -ItemType Directory -Path $stage -Force | Out-Null

try {
    foreach ($relative in $files.packageFiles) {
        Copy-ResDbFile $resDbRoot $relative $stage
        if ($relative -notlike '*.meta' -and $relative -notlike 'Documentation~/*') {
            $meta = "$relative.meta"
            if (Test-Path -LiteralPath (Join-Path $resDbRoot $meta)) {
                Copy-ResDbFile $resDbRoot $meta $stage
            }
            elseif ($relative -like 'Editor/*') {
                throw "Unity metadata is missing; import the source in the development Editor first: $relative"
            }
        }
    }
    $sourceStage = Join-Path $OutputDirectory 'source'
    New-Item -ItemType Directory -Path $sourceStage -Force | Out-Null
    foreach ($relative in @($files.packageFiles) + @($files.sourceOnlyFiles)) {
        Copy-ResDbFile $resDbRoot $relative $sourceStage
        if ($relative -notlike '*.meta' -and (Test-Path -LiteralPath (Join-Path $resDbRoot "$relative.meta"))) {
            Copy-ResDbFile $resDbRoot "$relative.meta" $sourceStage
        }
    }
    $runtime = Join-Path $stage 'Tools~/Scanner/Windows/x64'
    $build = & (Join-Path $resDbRoot 'Scanner~/PublishScanner.ps1') -OutputDirectory $runtime
    if (-not $build -or -not (Test-Path -LiteralPath (Join-Path $runtime 'runtime-manifest.json'))) {
        throw 'Scanner build did not produce a complete runtime.'
    }
    $buildInfo = [ordered]@{
        package = $package.name
        version = $package.version
        sdk = $build.Sdk
        runtimeVersion = $build.RuntimeVersion
        selfContained = $true
        fileManifest = '../distribution-manifest.json'
    }
    Write-ResDbJson (Join-Path $OutputDirectory 'build-info.json') $buildInfo
    $manifestPath = Join-Path $OutputDirectory 'distribution-manifest.json'
    Write-ResDbJson $manifestPath @(Get-ResDbFileManifest $stage)
    $check = & (Join-Path $PSScriptRoot 'TestPackage.ps1') -PackageDirectory $stage -SourceDirectory $sourceStage -ManifestPath $manifestPath -PrivateIdentifiersFile $PrivateIdentifiersFile
    Write-ResDbJson (Join-Path $OutputDirectory 'validation-report.json') $check
    if (-not $check.passed) { throw 'Candidate validation failed; see validation-report.json.' }

    $archive = Join-Path $OutputDirectory "$($package.name)-$($package.version).tgz"
    & tar -czf $archive -C $OutputDirectory package
    if ($LASTEXITCODE -ne 0) { throw "Package archive failed with exit code $LASTEXITCODE." }
    $archiveReport = [ordered]@{
        file = [IO.Path]::GetFileName($archive)
        sha256 = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
        size = (Get-Item -LiteralPath $archive).Length
        fileCount = $check.fileCount
        validation = 'passed'
    }
    Write-ResDbJson (Join-Path $OutputDirectory 'candidate-result.json') $archiveReport
    Write-Host "Package candidate: $archive"
    [pscustomobject]@{ PackageDirectory = $stage; SourceDirectory = $sourceStage; Archive = $archive; Report = $archiveReport }
}
catch {
    Write-ResDbJson (Join-Path $OutputDirectory 'build-error.json') @{ message = $_.Exception.Message }
    throw
}
