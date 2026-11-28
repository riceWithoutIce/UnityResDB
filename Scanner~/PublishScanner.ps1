#Requires -Version 7.0
[CmdletBinding()]
param([string]$OutputDirectory)

$ErrorActionPreference = 'Stop'
$resDbRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $resDbRoot 'Build~/Common.ps1')
$settings = Read-ResDbJson (Join-Path $resDbRoot 'Build~/BuildSettings.json')
$package = Read-ResDbJson (Join-Path $resDbRoot 'package.json')
$run = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
$buildRoot = Join-Path $resDbRoot "Temp~/ScannerBuild/$run"
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $buildRoot 'runtime' }
$OutputDirectory = Get-ResDbOutputPath $OutputDirectory $resDbRoot
if ((Test-Path -LiteralPath $OutputDirectory) -and @(Get-ChildItem -LiteralPath $OutputDirectory -Force).Count -gt 0) {
    throw 'Scanner output is not empty; choose a new directory to avoid mixing runtime versions.'
}
$temporary = Join-Path $buildRoot 'tmp'
New-Item -ItemType Directory -Path $temporary, $OutputDirectory -Force | Out-Null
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
    Push-Location $PSScriptRoot
    try {
        $sdk = (& dotnet --version | Out-String).Trim()
        if ($LASTEXITCODE -ne 0) { throw 'The SDK recorded in Scanner~/global.json is required to build the scanner.' }
        $arguments = @(
            'publish', (Join-Path $PSScriptRoot 'ResDb.Scanner.csproj'), '-c', 'Release',
            '-r', $settings.runtimeIdentifier, '--self-contained', 'true',
            '--artifacts-path', (Join-Path $buildRoot 'artifacts'), '-o', $OutputDirectory,
            '--configfile', (Join-Path $resDbRoot 'Build~/NuGet.Config'),
            "-p:RuntimeFrameworkVersion=$($settings.runtimeVersion)",
            '-p:PublishSingleFile=false', '-p:PublishTrimmed=false', '-p:PublishAot=false',
            '-p:DebugType=None', '-p:DebugSymbols=false', '-p:ContinuousIntegrationBuild=true',
            '-p:EnableSourceControlManagerQueries=false', '-p:EnableSourceLink=false',
            "-p:Version=$($package.version)", "-p:PathMap=$resDbRoot=/_/ResDB"
        )
        & dotnet @arguments 2>&1 | Tee-Object -FilePath (Join-Path $buildRoot 'publish.log') | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw "Scanner publish failed with exit code $LASTEXITCODE. See $buildRoot/publish.log" }
    }
    finally { Pop-Location }

    $licenseRoot = Join-Path $resDbRoot "Build~/ThirdParty/DotNet/$($settings.runtimeVersion)"
    foreach ($name in @('LICENSE.TXT', 'THIRD-PARTY-NOTICES.TXT')) {
        $source = Join-Path $licenseRoot $name
        if (-not (Test-Path -LiteralPath $source)) { throw "The source distribution is missing its runtime notice: $name" }
        if ((Get-Item -LiteralPath $source).Length -lt 100) { throw "Runtime notice is incomplete: $name" }
        Copy-Item -LiteralPath $source -Destination (Join-Path $OutputDirectory $name)
    }
    $config = Read-ResDbJson (Join-Path $OutputDirectory 'ResDb.Scanner.runtimeconfig.json')
    $frameworks = @($config.runtimeOptions.includedFrameworks)
    if ($config.runtimeOptions.framework -or $frameworks.Count -ne 1 -or
        $frameworks[0].name -ne 'Microsoft.NETCore.App' -or $frameworks[0].version -ne $settings.runtimeVersion) {
        throw 'Scanner is not self-contained with the selected runtime.'
    }
    foreach ($name in @('ResDb.Scanner.exe', 'ResDb.Scanner.dll', 'coreclr.dll', 'hostfxr.dll', 'hostpolicy.dll')) {
        if (-not (Test-Path -LiteralPath (Join-Path $OutputDirectory $name))) { throw "Runtime file missing: $name" }
    }
    if (@(Get-ChildItem -LiteralPath $OutputDirectory -Filter '*.pdb' -Recurse).Count -gt 0) { throw 'Debug symbols must not enter the runtime candidate.' }
    $report = [ordered]@{
        sdk = $sdk
        targetFramework = 'net10.0'
        runtimeIdentifier = $settings.runtimeIdentifier
        runtimeVersion = $settings.runtimeVersion
        selfContained = $true
        version = $package.version
        files = @(Get-ResDbFileManifest $OutputDirectory)
    }
    Write-ResDbJson (Join-Path $OutputDirectory 'runtime-manifest.json') $report
    Write-Host "Scanner candidate: $OutputDirectory"
    [pscustomobject]@{ OutputDirectory = $OutputDirectory; BuildDirectory = $buildRoot; Sdk = $sdk; RuntimeVersion = $settings.runtimeVersion }
}
finally {
    foreach ($name in $previous.Keys) { [Environment]::SetEnvironmentVariable($name, $previous[$name], 'Process') }
}
