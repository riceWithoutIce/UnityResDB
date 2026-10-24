Set-StrictMode -Version Latest

function Build-YamlParserCostReader {
    param([Parameter(Mandatory)] $State)
    $readerRoot = Join-Path $State.Context.EvidenceRoot 'trace-reader'
    $null = New-Item -ItemType Directory -Path $readerRoot
    $bundle = Join-Path $script:ProjectServiceRepositoryRoot '.codex-artifacts/task115-development/tools/.store/dotnet-trace/10.0.750501/dotnet-trace/10.0.750501/tools/net8.0/any'
    $receipt = Get-Content -Raw -LiteralPath (Join-Path $script:ProjectServiceRepositoryRoot '.codex-artifacts/task115-development/collector-identity.json') | ConvertFrom-Json
    foreach ($file in $receipt.files) {
        $actual = Join-Path $script:ProjectServiceRepositoryRoot $file.path
        $null = Assert-ValidationNoReparsePath -Path $actual
        if ((Get-Item -LiteralPath $actual).Length -ne $file.bytes -or
            (Get-FileHash -LiteralPath $actual -Algorithm SHA256).Hash.ToLowerInvariant() -cne $file.sha256) { throw 'yaml_cost_retained_tool_drift' }
    }
    $sourceRoot = Join-Path $script:ProjectServiceToolRoot 'src/UnityResDB.ProjectService.Poc'
    $source = [Security.SecurityElement]::Escape((Join-Path $sourceRoot 'YamlParserCostTraceReader.cs'))
    $rules = [Security.SecurityElement]::Escape((Join-Path $sourceRoot 'YamlParserCostRules.cs'))
    $tool = [Security.SecurityElement]::Escape($bundle)
    $project = Join-Path $readerRoot 'YamlCostReader.csproj'
    $xml = @"
<Project Sdk="Microsoft.NET.Sdk">
 <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><DefineConstants>RESDB_YAML_COST_READER</DefineConstants><EnableDefaultCompileItems>false</EnableDefaultCompileItems><RuntimeFrameworkVersion>10.0.8</RuntimeFrameworkVersion><UseSharedCompilation>false</UseSharedCompilation></PropertyGroup>
 <ItemGroup><Compile Include="$source"/><Compile Include="$rules"/>
 <Reference Include="Microsoft.Diagnostics.Tracing.TraceEvent"><HintPath>$tool/Microsoft.Diagnostics.Tracing.TraceEvent.dll</HintPath></Reference>
 <Reference Include="Microsoft.Diagnostics.FastSerialization"><HintPath>$tool/Microsoft.Diagnostics.FastSerialization.dll</HintPath></Reference>
 <None Include="$tool/*.dll" CopyToOutputDirectory="PreserveNewest" Link="%(Filename)%(Extension)"/></ItemGroup>
</Project>
"@
    [IO.File]::WriteAllText($project, $xml, [Text.UTF8Encoding]::new($false))
    Invoke-ProjectServiceDotNet -Arguments @('restore', $project, '--configfile', (Join-Path $script:ProjectServiceToolRoot 'NuGet.config'), '--ignore-failed-sources', '-p:NuGetAudit=false') -ToolchainState $State -EnvironmentVariables $State.HarnessEnvironment
    Invoke-ProjectServiceDotNet -Arguments @('build', $project, '--configuration', 'Release', '--no-restore', '--disable-build-servers', '-maxcpucount:1', '-p:UseSharedCompilation=false') -ToolchainState $State -EnvironmentVariables $State.HarnessEnvironment
    $manifest = @(Get-ChildItem -LiteralPath $readerRoot -File -Recurse | ForEach-Object {
        [pscustomobject]@{path=[IO.Path]::GetRelativePath($readerRoot,$_.FullName);sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}
    })
    Write-ValidationAtomicJson -Path (Join-Path $State.Context.EvidenceRoot 'reader-build-manifest.json') -Value $manifest -MaximumBytes 1048576
}
