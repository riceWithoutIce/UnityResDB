[CmdletBinding()]
param()

. (Join-Path $PSScriptRoot 'DistributionVerification.Common.ps1')

$script:TotalTests = 0
$script:PassedTests = 0

function Assert-DistributionTrue {
    param(
        [Parameter(Mandatory = $true)] [bool] $Condition,
        [Parameter(Mandatory = $true)] [string] $Message
    )

    if (-not $Condition) {
        throw $Message
    }
}

function Assert-DistributionEqual {
    param(
        [Parameter(Mandatory = $true)] $Actual,
        [Parameter(Mandatory = $true)] $Expected,
        [Parameter(Mandatory = $true)] [string] $Message
    )

    if ($Actual -ne $Expected) {
        throw "$Message Actual='$Actual'; expected='$Expected'."
    }
}

function Assert-DistributionThrows {
    param(
        [Parameter(Mandatory = $true)] [scriptblock] $Operation,
        [Parameter(Mandatory = $true)] [string] $ExpectedMessage
    )

    $observed = $null
    try {
        $null = & $Operation
    } catch {
        $observed = $_.Exception
    }
    if ($null -eq $observed) {
        throw "Expected failure containing '$ExpectedMessage'."
    }
    if (-not $observed.Message.Contains(
            $ExpectedMessage,
            [System.StringComparison]::Ordinal)) {
        throw "Unexpected failure '$($observed.Message)'; expected '$ExpectedMessage'."
    }
}

function Invoke-DistributionContractCase {
    param(
        [Parameter(Mandatory = $true)] [string] $Name,
        [Parameter(Mandatory = $true)] [scriptblock] $Case
    )

    $script:TotalTests++
    & $Case
    $script:PassedTests++
    Write-Host "PASS $Name"
}

function Write-DistributionFixtureFile {
    param(
        [Parameter(Mandatory = $true)] [string] $Path,
        [Parameter(Mandatory = $true)] [string] $Content
    )

    $parent = [System.IO.Path]::GetDirectoryName($Path)
    $null = [System.IO.Directory]::CreateDirectory($parent)
    [System.IO.File]::WriteAllText(
        $Path,
        $Content,
        [System.Text.UTF8Encoding]::new($false))
}

function New-DistributionFixtureProject {
    param(
        [Parameter(Mandatory = $true)] [string] $Root,
        [Parameter(Mandatory = $true)] [string] $ProjectName,
        [Parameter(Mandatory = $true)] [string] $AssemblyName,
        [Parameter(Mandatory = $true)] [string] $Source,
        [ValidateSet('Library', 'Exe')] [string] $OutputType = 'Library',
        [string[]] $ProjectReferences = @()
    )

    $projectRoot = Join-Path $Root $ProjectName
    $referenceItems = @($ProjectReferences | ForEach-Object {
            $escaped = [System.Security.SecurityElement]::Escape(
                [System.IO.Path]::GetFullPath($_))
            "    <ProjectReference Include=`"$escaped`" />"
        })
    $referenceGroup = if ($referenceItems.Count -eq 0) {
        ''
    } else {
        "  <ItemGroup>`n$($referenceItems -join "`n")`n  </ItemGroup>"
    }
    $project = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>$OutputType</OutputType>
    <AssemblyName>$AssemblyName</AssemblyName>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <Deterministic>true</Deterministic>
    <DebugType>none</DebugType>
    <RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources>
    <NuGetAudit>false</NuGetAudit>
    <UseSharedCompilation>false</UseSharedCompilation>
  </PropertyGroup>
$referenceGroup
</Project>
"@
    $projectPath = Join-Path $projectRoot "$ProjectName.csproj"
    Write-DistributionFixtureFile -Path $projectPath -Content $project
    Write-DistributionFixtureFile `
        -Path (Join-Path $projectRoot 'Fixture.cs') `
        -Content $Source
    return $projectPath
}

function Build-DistributionFixtureProject {
    param(
        [Parameter(Mandatory = $true)] [string] $ProjectPath,
        [Parameter(Mandatory = $true)] [string] $AssemblyName
    )

    $output = @(& dotnet build $ProjectPath `
            --configuration Release `
            --nologo `
            --verbosity quiet `
            --disable-build-servers `
            -p:NuGetAudit=false 2>&1)
    if ($LASTEXITCODE -ne 0) {
        $tail = @($output | Select-Object -Last 20) -join [Environment]::NewLine
        throw "Fixture build failed for $AssemblyName.$([Environment]::NewLine)$tail"
    }

    return Join-Path (
        Join-Path ([System.IO.Path]::GetDirectoryName($ProjectPath)) 'bin\Release\net10.0') (
        $AssemblyName + '.dll')
}

$probeRoot = [System.IO.Path]::GetFullPath((Join-Path (
            [System.IO.Path]::GetTempPath()) (
            'unityresdb-distribution-verifier-' + [Guid]::NewGuid().ToString('N'))))
$expectedPrefix = [System.IO.Path]::GetFullPath(
    [System.IO.Path]::GetTempPath()).TrimEnd('\', '/') +
    [System.IO.Path]::DirectorySeparatorChar
if (-not $probeRoot.StartsWith(
        $expectedPrefix,
        [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'Distribution verifier fixture root escaped the system temporary directory.'
}

$previousEnvironment = @{}
try {
    $null = [System.IO.Directory]::CreateDirectory($probeRoot)
    foreach ($name in @(
            'DOTNET_CLI_HOME',
            'DOTNET_NOLOGO',
            'DOTNET_SKIP_FIRST_TIME_EXPERIENCE',
            'DOTNET_CLI_TELEMETRY_OPTOUT',
            'NUGET_PACKAGES',
            'TEMP',
            'TMP')) {
        $previousEnvironment[$name] = [Environment]::GetEnvironmentVariable(
            $name,
            [EnvironmentVariableTarget]::Process)
    }
    $environment = @{
        DOTNET_CLI_HOME = Join-Path $probeRoot 'dotnet-home'
        DOTNET_NOLOGO = '1'
        DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
        DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        NUGET_PACKAGES = Join-Path $probeRoot 'packages'
        TEMP = Join-Path $probeRoot 'temp'
        TMP = Join-Path $probeRoot 'temp'
    }
    foreach ($entry in $environment.GetEnumerator()) {
        $null = [System.IO.Directory]::CreateDirectory($entry.Value)
        [Environment]::SetEnvironmentVariable(
            $entry.Key,
            $entry.Value,
            [EnvironmentVariableTarget]::Process)
    }

    $sdkVersion = (& dotnet --version).Trim()
    if ($LASTEXITCODE -ne 0 -or $sdkVersion -ne '10.0.300') {
        throw "Distribution verifier contracts require .NET SDK 10.0.300; selected '$sdkVersion'."
    }

    $dependencyProject = New-DistributionFixtureProject `
        -Root $probeRoot `
        -ProjectName 'GenericDependency' `
        -AssemblyName 'Generic.Dependency' `
        -Source 'namespace Generic.Dependency; public class DependencyBase { }'
    $validProject = New-DistributionFixtureProject `
        -Root $probeRoot `
        -ProjectName 'ValidRuntime' `
        -AssemblyName 'UnityResDB.UnityYamlProvider.Poc' `
        -Source 'namespace Generic.Runtime; public sealed class RuntimeMarker : Generic.Dependency.DependencyBase { }' `
        -ProjectReferences @($dependencyProject)
    $validAssembly = Build-DistributionFixtureProject `
        -ProjectPath $validProject `
        -AssemblyName 'UnityResDB.UnityYamlProvider.Poc'
    $copiedDependency = Join-Path (
        [System.IO.Path]::GetDirectoryName($validAssembly)) 'Generic.Dependency.dll'
    [System.IO.File]::Delete($copiedDependency)

    $wrongIdentityProject = New-DistributionFixtureProject `
        -Root $probeRoot `
        -ProjectName 'WrongIdentity' `
        -AssemblyName 'Unexpected.Provider.Runtime' `
        -Source 'namespace Generic.Runtime; public sealed class RuntimeMarker { }'
    $wrongIdentityAssembly = Build-DistributionFixtureProject `
        -ProjectPath $wrongIdentityProject `
        -AssemblyName 'Unexpected.Provider.Runtime'

    $exactLeakProject = New-DistributionFixtureProject `
        -Root $probeRoot `
        -ProjectName 'ExactValidationLeak' `
        -AssemblyName 'UnityResDB.UnityYamlProvider.Poc' `
        -Source 'namespace Generic.Runtime; public sealed class contracttestsuite { }'
    $exactLeakAssembly = Build-DistributionFixtureProject `
        -ProjectPath $exactLeakProject `
        -AssemblyName 'UnityResDB.UnityYamlProvider.Poc'

    $fragmentLeakProject = New-DistributionFixtureProject `
        -Root $probeRoot `
        -ProjectName 'FragmentValidationLeak' `
        -AssemblyName 'UnityResDB.UnityYamlProvider.Poc' `
        -Source 'namespace Generic.Runtime; public sealed class SyntheticMeasurementWorker { }'
    $fragmentLeakAssembly = Build-DistributionFixtureProject `
        -ProjectPath $fragmentLeakProject `
        -AssemblyName 'UnityResDB.UnityYamlProvider.Poc'

    $harnessProject = New-DistributionFixtureProject `
        -Root $probeRoot `
        -ProjectName 'ProviderHarness' `
        -AssemblyName 'UnityResDB.UnityYamlProvider.Harness' `
        -Source 'namespace Generic.Harness; public class HarnessBase { }'
    $harnessLeakProject = New-DistributionFixtureProject `
        -Root $probeRoot `
        -ProjectName 'HarnessReferenceLeak' `
        -AssemblyName 'UnityResDB.UnityYamlProvider.Poc' `
        -Source 'namespace Generic.Runtime; public sealed class RuntimeMarker : Generic.Harness.HarnessBase { }' `
        -ProjectReferences @($harnessProject)
    $harnessLeakAssembly = Build-DistributionFixtureProject `
        -ProjectPath $harnessLeakProject `
        -AssemblyName 'UnityResDB.UnityYamlProvider.Poc'

    $entryPointProject = New-DistributionFixtureProject `
        -Root $probeRoot `
        -ProjectName 'ManagedEntryPoint' `
        -AssemblyName 'UnityResDB.UnityYamlProvider.Poc' `
        -OutputType 'Exe' `
        -Source 'namespace Generic.Runtime; public static class EntryPoint { public static int Main() => 0; }'
    $entryPointAssembly = Build-DistributionFixtureProject `
        -ProjectPath $entryPointProject `
        -AssemblyName 'UnityResDB.UnityYamlProvider.Poc'

    $invalidAssembly = Join-Path $probeRoot 'invalid-managed-image.dll'
    [System.IO.File]::WriteAllBytes(
        $invalidAssembly,
        [System.Text.Encoding]::UTF8.GetBytes('not-a-managed-image'))

    Invoke-DistributionContractCase `
        -Name 'metadata validation does not load missing dependencies' `
        -Case {
            Assert-DistributionTrue `
                -Condition (-not (Test-Path -LiteralPath $copiedDependency)) `
                -Message 'The missing dependency fixture was not removed.'
            $before = @([AppDomain]::CurrentDomain.GetAssemblies() |
                    ForEach-Object { $_.GetName().Name })
            Assert-DistributionTrue `
                -Condition ($before -cnotcontains 'UnityResDB.UnityYamlProvider.Poc') `
                -Message 'The Provider runtime fixture was loaded before verification.'
            $metadata = Assert-ResDBProviderRuntimeAssemblyBoundary `
                -AssemblyPath $validAssembly
            Assert-DistributionEqual `
                -Actual $metadata.AssemblyName `
                -Expected 'UnityResDB.UnityYamlProvider.Poc' `
                -Message 'Provider runtime metadata identity changed.'
            Assert-DistributionTrue `
                -Condition ($metadata.AssemblyReferences -ccontains 'Generic.Dependency') `
                -Message 'Metadata references did not include the missing dependency.'
            $after = @([AppDomain]::CurrentDomain.GetAssemblies() |
                    ForEach-Object { $_.GetName().Name })
            Assert-DistributionTrue `
                -Condition ($after -cnotcontains 'UnityResDB.UnityYamlProvider.Poc') `
                -Message 'Metadata verification loaded the Provider runtime fixture.'
        }

    Invoke-DistributionContractCase -Name 'assembly identity mismatch fails closed' -Case {
        Assert-DistributionThrows `
            -Operation {
                Assert-ResDBProviderRuntimeAssemblyBoundary `
                    -AssemblyPath $wrongIdentityAssembly
            } `
            -ExpectedMessage 'production assembly identity changed'
    }

    Invoke-DistributionContractCase -Name 'exact validation type fails closed' -Case {
        Assert-DistributionThrows `
            -Operation {
                Assert-ResDBProviderRuntimeAssemblyBoundary `
                    -AssemblyPath $exactLeakAssembly
            } `
            -ExpectedMessage 'contains validation type'
    }

    Invoke-DistributionContractCase -Name 'classified validation type fails closed' -Case {
        Assert-DistributionThrows `
            -Operation {
                Assert-ResDBProviderRuntimeAssemblyBoundary `
                    -AssemblyPath $fragmentLeakAssembly
            } `
            -ExpectedMessage 'contains classified validation type'
    }

    Invoke-DistributionContractCase -Name 'harness reference fails closed' -Case {
        Assert-DistributionThrows `
            -Operation {
                Assert-ResDBProviderRuntimeAssemblyBoundary `
                    -AssemblyPath $harnessLeakAssembly
            } `
            -ExpectedMessage 'references its validation harness'
    }

    Invoke-DistributionContractCase -Name 'managed entry point fails closed' -Case {
        Assert-DistributionThrows `
            -Operation {
                Assert-ResDBProviderRuntimeAssemblyBoundary `
                    -AssemblyPath $entryPointAssembly
            } `
            -ExpectedMessage 'contains a managed entry point'
    }

    Invoke-DistributionContractCase -Name 'invalid managed image fails closed' -Case {
        Assert-DistributionThrows `
            -Operation {
                Assert-ResDBProviderRuntimeAssemblyBoundary `
                    -AssemblyPath $invalidAssembly
            } `
            -ExpectedMessage 'valid managed PE image'
    }
} catch {
    Write-Error $_
    exit 1
} finally {
    foreach ($name in $previousEnvironment.Keys) {
        [Environment]::SetEnvironmentVariable(
            $name,
            $previousEnvironment[$name],
            [EnvironmentVariableTarget]::Process)
    }
    if (Test-Path -LiteralPath $probeRoot) {
        [System.IO.Directory]::Delete($probeRoot, $true)
    }
}

Write-Host "Distribution verification contract tests: $script:PassedTests/$script:TotalTests"
