#Requires -Version 7.0
[CmdletBinding()]
param([string]$OutputDirectory, [switch]$Http, [switch]$Concurrency)

$ErrorActionPreference = 'Stop'
$resDbRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Common.ps1')
if (-not $OutputDirectory) {
    $OutputDirectory = Join-Path $resDbRoot ('Temp~/McpTools/' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
}
$OutputDirectory = Get-ResDbOutputPath $OutputDirectory $resDbRoot
if ((Test-Path -LiteralPath $OutputDirectory) -and @(Get-ChildItem -LiteralPath $OutputDirectory -Force).Count -gt 0) { throw 'Choose a new MCP test output directory.' }
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $resDbRoot 'Scanner~/global.json') -Destination (Join-Path $OutputDirectory 'global.json')
foreach ($relative in @('Editor/ResDbReadOnlyQuery.cs', 'Editor/ResDbMcpTools.cs', 'Editor/ResDbMcpHttpServer.cs', 'Editor/ResDbRequestScheduler.cs', 'Editor/ResDbModels.cs', 'Editor/ResDbAssetPolicy.cs',
    'Editor/Storage/ResDbStore.cs', 'Editor/Storage/ResDbNativeSqliteConnection.cs', 'Build~/McpToolsTests.cs', 'Build~/McpConcurrencyFixture.cs')) {
    Copy-Item -LiteralPath (Join-Path $resDbRoot $relative) -Destination (Join-Path $OutputDirectory ([IO.Path]::GetFileName($relative)))
}
$project = @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><LangVersion>9</LangVersion>
    <ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable><DefineConstants>RESDB_MCP_SDK</DefineConstants>
    <DebugType>None</DebugType><EnableSourceControlManagerQueries>false</EnableSourceControlManagerQueries>
    <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
  </PropertyGroup>
  <ItemGroup><PackageReference Include="ModelContextProtocol.Core" Version="[2.4.0]" /></ItemGroup>
</Project>
'@
[IO.File]::WriteAllText((Join-Path $OutputDirectory 'McpToolsTests.csproj'), $project)
$lock = Join-Path $PSScriptRoot 'McpToolsTests.lock.json'
if (Test-Path -LiteralPath $lock) { Copy-Item -LiteralPath $lock -Destination (Join-Path $OutputDirectory 'packages.lock.json') }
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
        $arguments = @('build', 'McpToolsTests.csproj', '--configfile', (Join-Path $PSScriptRoot 'NuGet.Config'),
            '--artifacts-path', (Join-Path $OutputDirectory 'artifacts'), '-o', (Join-Path $OutputDirectory 'runner'), '--disable-build-servers')
        if (Test-Path -LiteralPath $lock) { $arguments += '-p:RestoreLockedMode=true' }
        & dotnet @arguments 2>&1 | Tee-Object -FilePath (Join-Path $OutputDirectory 'build.log') | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw 'MCP tools test build failed.' }
        $settings = Read-ResDbJson (Join-Path $PSScriptRoot 'BuildSettings.json')
        & dotnet (Join-Path $OutputDirectory 'runner/McpToolsTests.dll') (Join-Path $resDbRoot $settings.sqliteFile) $OutputDirectory 2>&1 |
            Tee-Object -FilePath (Join-Path $OutputDirectory 'test.log') | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw 'MCP tools regression failed; see preserved report.' }
        if ($Http) {
            & py -3.13 -B (Join-Path $PSScriptRoot 'TestMcpHttp.py') (Join-Path $OutputDirectory 'runner/McpToolsTests.dll') `
                (Join-Path $resDbRoot $settings.sqliteFile) $OutputDirectory 2>&1 |
                Tee-Object -FilePath (Join-Path $OutputDirectory 'http-test.log') | ForEach-Object { Write-Host $_ }
            if ($LASTEXITCODE -ne 0) { throw 'MCP HTTP adapter regression failed.' }
        }
        if ($Concurrency) {
            & py -3.13 -B (Join-Path $resDbRoot 'Build~/TestMcpConcurrency.py') (Join-Path $OutputDirectory 'runner/McpToolsTests.dll') `
                (Join-Path $resDbRoot $settings.sqliteFile) (Join-Path $OutputDirectory 'concurrency') 2>&1 |
                Tee-Object -FilePath (Join-Path $OutputDirectory 'concurrency-test.log') | ForEach-Object { Write-Host $_ }
            if ($LASTEXITCODE -ne 0) { throw 'MCP concurrency fixture failed; see preserved evidence.' }
        }
    }
    finally { Pop-Location }
    [pscustomobject]@{ OutputDirectory = $OutputDirectory; Report = (Join-Path $OutputDirectory 'report.json') }
}
finally {
    foreach ($name in $previous.Keys) { [Environment]::SetEnvironmentVariable($name, $previous[$name], 'Process') }
}
