#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$ScannerDirectory)

$ErrorActionPreference = 'Stop'
$resDbRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Common.ps1')
$ScannerDirectory = [IO.Path]::GetFullPath($ScannerDirectory)
$exe = Join-Path $ScannerDirectory 'ResDb.Scanner.exe'
$sqlite = Join-Path $resDbRoot 'Editor/Plugins/Windows/x64/ricewithoutice_resdb_sqlite3_3540100.dll'
$run = [Guid]::NewGuid().ToString('N').Substring(0, 8)
$testRoot = Join-Path $resDbRoot "Temp~/Validation/ScannerCandidate/$run"
$project = Join-Path $testRoot '工程 空格'
$assets = Join-Path $project 'Assets/Samples'
New-Item -ItemType Directory -Path $assets -Force | Out-Null
$utf8 = [Text.UTF8Encoding]::new($false)
$prefabGuid = '11111111111111111111111111111111'
$materialGuid = '22222222222222222222222222222222'
$textureGuid = '33333333333333333333333333333333'
# These are plain synthetic files in an ignored test directory, never imported Unity assets.
[IO.File]::WriteAllText((Join-Path $assets 'Sample.prefab'), "%YAML 1.1`n%TAG !u! tag:unity3d.com,2011:`n--- !u!1 &1`nGameObject:`n  m_Name: Sample`n  m_Material: {fileID: 2100000, guid: $materialGuid, type: 2}`n", $utf8)
[IO.File]::WriteAllText((Join-Path $assets 'Sample.prefab.meta'), "fileFormatVersion: 2`nguid: $prefabGuid`n", $utf8)
[IO.File]::WriteAllText((Join-Path $assets 'Surface.mat'), "%YAML 1.1`n%TAG !u! tag:unity3d.com,2011:`n--- !u!21 &2100000`nMaterial:`n  m_Name: Surface`n  m_Texture: {fileID: 2800000, guid: $textureGuid, type: 3}`n", $utf8)
[IO.File]::WriteAllText((Join-Path $assets 'Surface.mat.meta'), "fileFormatVersion: 2`nguid: $materialGuid`n", $utf8)
[IO.File]::WriteAllText((Join-Path $assets 'Image.png'), 'synthetic binary placeholder; never imported', $utf8)
[IO.File]::WriteAllText((Join-Path $assets 'Image.png.meta'), "fileFormatVersion: 2`nguid: $textureGuid`n", $utf8)

function Invoke-CandidateScan([string]$Name, [string]$Mode, [string]$Baseline, $Moves) {
    $session = Join-Path $project "LocalData/Sessions/$Name"
    New-Item -ItemType Directory -Path $session -Force | Out-Null
    $request = [ordered]@{
        projectRoot = $project
        scope = 'Assets'
        sessionDirectory = $session
        includePackages = $false
        sqliteLibraryPath = $sqlite
        mode = $Mode
        pathConfigurationVersion = 1
        metaCacheDirectory = (Join-Path $project 'LocalData/Cache')
        excludedPaths = @()
    }
    if ($Baseline) { $request.baselinePath = $Baseline }
    if ($Moves) {
        $request.movedPaths = @($Moves)
        $request.changedPaths = @('Assets/Samples/Renamed.mat')
        $request.deletedPaths = @()
    }
    $requestFile = Join-Path $session 'request.json'
    Write-ResDbJson $requestFile $request
    $start = [Diagnostics.ProcessStartInfo]::new($exe)
    $start.ArgumentList.Add('--request')
    $start.ArgumentList.Add($requestFile)
    $start.WorkingDirectory = $session
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    # Only change this child process; no host PATH or .NET installation is changed.
    $start.Environment['PATH'] = [Environment]::GetFolderPath('System')
    $start.Environment['DOTNET_ROOT'] = Join-Path $testRoot 'no-system-dotnet'
    $start.Environment['DOTNET_ROOT_X64'] = $start.Environment['DOTNET_ROOT']
    $start.Environment['DOTNET_MULTILEVEL_LOOKUP'] = '0'
    $start.Environment['TEMP'] = $session
    $start.Environment['TMP'] = $session
    $process = [Diagnostics.Process]::Start($start)
    try {
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        if (-not $process.WaitForExit(60000)) { $process.Kill(); throw 'Synthetic scanner test timed out.' }
        [IO.File]::WriteAllText((Join-Path $session 'stdout.log'), $stdout.GetAwaiter().GetResult(), $utf8)
        [IO.File]::WriteAllText((Join-Path $session 'stderr.log'), $stderr.GetAwaiter().GetResult(), $utf8)
        if ($process.ExitCode -ne 0) { throw "Scanner test failed: $Name" }
    }
    finally { $process.Dispose() }
    $result = Read-ResDbJson (Join-Path $session 'result.json')
    if ($result.Status -ne 'Completed' -or $result.AssetCount -ne 3 -or $result.DependencyCount -ne 2) {
        throw "Unexpected synthetic scanner result: $Name"
    }
    return $result
}

$full = Invoke-CandidateScan 'full' 'Full' $null $null
Move-Item -LiteralPath (Join-Path $assets 'Surface.mat') -Destination (Join-Path $assets 'Renamed.mat')
Move-Item -LiteralPath (Join-Path $assets 'Surface.mat.meta') -Destination (Join-Path $assets 'Renamed.mat.meta')
$move = @{ fromPath = 'Assets/Samples/Surface.mat'; toPath = 'Assets/Samples/Renamed.mat' }
$incremental = Invoke-CandidateScan 'incremental' 'Incremental' $full.SqlitePath $move
$rebuilt = Invoke-CandidateScan 'rebuilt' 'Full' $null $null
$report = [ordered]@{
    passed = $true
    systemDotNetSearchRemoved = $true
    spacesAndUnicode = $true
    full = $full.SqlitePath
    incremental = $incremental.SqlitePath
    rebuilt = $rebuilt.SqlitePath
    assets = 3
    dependencies = 2
    countsMatch = $true
    note = 'Counts checked here; row-level parity is a separate database validation.'
}
Write-ResDbJson (Join-Path $testRoot 'result.json') $report
Write-Host "Scanner validation: $testRoot/result.json"
[pscustomobject]$report
