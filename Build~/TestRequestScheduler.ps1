#Requires -Version 7.0
[CmdletBinding()]
param([string]$OutputDirectory)

$ErrorActionPreference = 'Stop'
$resDbRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Common.ps1')
if (-not $OutputDirectory) {
    $OutputDirectory = Join-Path $resDbRoot ('Temp~/RequestScheduler/' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
}
$OutputDirectory = Get-ResDbOutputPath $OutputDirectory $resDbRoot
if ((Test-Path -LiteralPath $OutputDirectory) -and @(Get-ChildItem -LiteralPath $OutputDirectory -Force).Count -gt 0) {
    throw 'Choose a new query-test output directory.'
}
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $resDbRoot 'Scanner~/global.json') -Destination (Join-Path $OutputDirectory 'global.json')
$inputs = @('Editor/ResDbRequestScheduler.cs', 'Editor/ResDbReadOnlyQuery.cs', 'Editor/ResDbModels.cs', 'Editor/ResDbAssetPolicy.cs',
    'Editor/Storage/ResDbStore.cs', 'Editor/Storage/ResDbNativeSqliteConnection.cs', 'Build~/RequestSchedulerTests.cs')
foreach ($relative in $inputs) {
    Copy-Item -LiteralPath (Join-Path $resDbRoot $relative) -Destination (Join-Path $OutputDirectory ([IO.Path]::GetFileName($relative)))
}
$project = @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType>
    <LangVersion>9</LangVersion><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable>
    <DebugType>None</DebugType><EnableSourceControlManagerQueries>false</EnableSourceControlManagerQueries>
  </PropertyGroup>
</Project>
'@
[IO.File]::WriteAllText((Join-Path $OutputDirectory 'SchedulerTests.csproj'), $project)
$temporary = Join-Path $OutputDirectory 'tmp'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$environment = @{
    DOTNET_CLI_HOME = (Join-Path $resDbRoot 'Temp~/BuildEnvironment/dotnet')
    DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = 'true'
    DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    DOTNET_NOLOGO = '1'
    NUGET_PACKAGES = (Join-Path $resDbRoot 'Temp~/Dependencies/NuGet')
    NUGET_HTTP_CACHE_PATH = (Join-Path $resDbRoot 'Temp~/Dependencies/NuGetHttp')
    MSBUILDDISABLENODEREUSE = '1'
    TEMP = $temporary
    TMP = $temporary
}
$previous = @{}
try {
    foreach ($name in $environment.Keys) {
        $previous[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
        [Environment]::SetEnvironmentVariable($name, $environment[$name], 'Process')
    }
    Push-Location $OutputDirectory
    try {
        & dotnet build 'SchedulerTests.csproj' --configfile (Join-Path $PSScriptRoot 'NuGet.Config') --artifacts-path (Join-Path $OutputDirectory 'artifacts') -o (Join-Path $OutputDirectory 'runner') --disable-build-servers 2>&1 |
            Tee-Object -FilePath (Join-Path $OutputDirectory 'build.log') | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw 'Request scheduler test build failed.' }
        $settings = Read-ResDbJson (Join-Path $PSScriptRoot 'BuildSettings.json')
        & dotnet (Join-Path $OutputDirectory 'runner/SchedulerTests.dll') (Join-Path $resDbRoot $settings.sqliteFile) $OutputDirectory 2>&1 |
            Tee-Object -FilePath (Join-Path $OutputDirectory 'test.log') | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw 'Request scheduler regression failed; see the preserved report.' }
    }
    finally { Pop-Location }
    [pscustomobject]@{ OutputDirectory = $OutputDirectory; Report = (Join-Path $OutputDirectory 'report.json') }
}
finally {
    foreach ($name in $previous.Keys) { [Environment]::SetEnvironmentVariable($name, $previous[$name], 'Process') }
}
