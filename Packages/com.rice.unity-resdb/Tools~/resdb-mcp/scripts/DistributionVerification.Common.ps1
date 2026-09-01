Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:ResDBProviderRuntimeAssemblyName = 'UnityResDB.UnityYamlProvider.Poc'
$script:ResDBProviderHarnessAssemblyName = 'UnityResDB.UnityYamlProvider.Harness'
$script:ResDBForbiddenProviderRuntimeTypes = @(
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
    'DocumentRangeV4RealSampleRunner')
$script:ResDBForbiddenProviderRuntimeTypeFragments = @(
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

function Import-ResDBReflectionMetadata {
    try {
        Add-Type -AssemblyName System.Reflection.Metadata -ErrorAction Stop | Out-Null
    } catch {
        if ($_.FullyQualifiedErrorId -like 'ASSEMBLY_NOT_FOUND,*') {
            throw [System.PlatformNotSupportedException]::new(
                'Distribution verification requires System.Reflection.Metadata.',
                $_.Exception)
        }

        throw
    }
}

function Get-ResDBManagedAssemblyMetadata {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Path
    )

    $fullPath = [System.IO.Path]::GetFullPath($Path)
    if (-not (Test-Path -LiteralPath $fullPath -PathType Leaf)) {
        throw [System.IO.FileNotFoundException]::new(
            'Managed assembly is missing.',
            $fullPath)
    }

    Import-ResDBReflectionMetadata
    $stream = $null
    $peReader = $null
    try {
        $stream = [System.IO.File]::Open(
            $fullPath,
            [System.IO.FileMode]::Open,
            [System.IO.FileAccess]::Read,
            [System.IO.FileShare]::Read)
        $peReader = [System.Reflection.PortableExecutable.PEReader]::new($stream)
        if (-not $peReader.HasMetadata) {
            throw [System.IO.InvalidDataException]::new(
                'File is not a valid managed PE image.')
        }

        $metadataReader = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader(
            $peReader)
        if (-not $metadataReader.IsAssembly) {
            throw [System.IO.InvalidDataException]::new(
                'Managed metadata does not define an assembly.')
        }

        $assemblyDefinition = $metadataReader.GetAssemblyDefinition()
        $assemblyName = $metadataReader.GetString($assemblyDefinition.Name)
        $typeDefinitions = [System.Collections.Generic.List[object]]::new()
        foreach ($handle in $metadataReader.TypeDefinitions) {
            $definition = $metadataReader.GetTypeDefinition($handle)
            $simpleName = $metadataReader.GetString($definition.Name)
            if ([string]::Equals(
                    $simpleName,
                    '<Module>',
                    [System.StringComparison]::Ordinal)) {
                continue
            }

            $namespace = $metadataReader.GetString($definition.Namespace)
            $fullName = if ([string]::IsNullOrEmpty($namespace)) {
                $simpleName
            } else {
                $namespace + '.' + $simpleName
            }
            $null = $typeDefinitions.Add([pscustomobject]@{
                    Name = $simpleName
                    FullName = $fullName
                })
        }

        $references = [System.Collections.Generic.List[string]]::new()
        foreach ($handle in $metadataReader.AssemblyReferences) {
            $reference = $metadataReader.GetAssemblyReference($handle)
            $null = $references.Add($metadataReader.GetString($reference.Name))
        }

        $corHeader = $peReader.PEHeaders.CorHeader
        if ($null -eq $corHeader) {
            throw [System.IO.InvalidDataException]::new(
                'Managed assembly is missing its CLR header.')
        }

        return [pscustomobject]@{
            AssemblyName = $assemblyName
            TypeDefinitions = @($typeDefinitions)
            AssemblyReferences = @($references)
            HasManagedEntryPoint =
                $corHeader.EntryPointTokenOrRelativeVirtualAddress -ne 0
        }
    } catch [System.BadImageFormatException] {
        throw [System.IO.InvalidDataException]::new(
            'File is not a valid managed PE image.',
            $_.Exception)
    } finally {
        if ($null -ne $peReader) {
            $peReader.Dispose()
        }
        if ($null -ne $stream) {
            $stream.Dispose()
        }
    }
}

function Assert-ResDBProviderRuntimeAssemblyBoundary {
    param(
        [Parameter(Mandatory = $true)]
        [string] $AssemblyPath
    )

    $metadata = Get-ResDBManagedAssemblyMetadata -Path $AssemblyPath
    if (-not [string]::Equals(
            $metadata.AssemblyName,
            $script:ResDBProviderRuntimeAssemblyName,
            [System.StringComparison]::Ordinal)) {
        throw "Unity YAML Provider production assembly identity changed: $($metadata.AssemblyName)"
    }
    if ($metadata.HasManagedEntryPoint) {
        throw 'Unity YAML Provider production assembly contains a managed entry point.'
    }

    foreach ($type in $metadata.TypeDefinitions) {
        if ($script:ResDBForbiddenProviderRuntimeTypes -contains $type.Name) {
            throw "Unity YAML Provider production assembly contains validation type: $($type.FullName)"
        }
        foreach ($fragment in $script:ResDBForbiddenProviderRuntimeTypeFragments) {
            if ($type.Name.IndexOf($fragment, [System.StringComparison]::Ordinal) -ge 0) {
                throw "Unity YAML Provider production assembly contains classified validation type: $($type.FullName)"
            }
        }
    }

    if ($metadata.AssemblyReferences -contains $script:ResDBProviderHarnessAssemblyName) {
        throw 'Unity YAML Provider production assembly references its validation harness.'
    }

    return $metadata
}
