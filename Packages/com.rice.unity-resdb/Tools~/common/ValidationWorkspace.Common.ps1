Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:ValidationRootOwnerSchema = 'unity-resdb-validation-root-owner-v1'
$script:ValidationRunOwnerSchema = 'unity-resdb-validation-run-owner-v1'
$script:ValidationEvidenceSchema = 'unity-resdb-validation-evidence-v1'
$script:ValidationCacheReadySchema = 'unity-resdb-validation-cache-ready-v1'
$script:ValidationEvidenceMaximumBytes = 32768
$script:ValidationLogTailMaximumCharacters = 8192
$script:ValidationErrorMaximumCharacters = 2048

function Get-ValidationCanonicalPath {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [switch] $RequireAbsolute
    )

    if ([string]::IsNullOrWhiteSpace($Path)) {
        throw 'validation_workspace_path_empty'
    }
    if ($RequireAbsolute -and -not [System.IO.Path]::IsPathFullyQualified($Path)) {
        throw 'validation_workspace_path_not_absolute'
    }

    $fullPath = [System.IO.Path]::GetFullPath($Path)
    $pathRoot = [System.IO.Path]::GetPathRoot($fullPath)
    if ($fullPath.Length -gt $pathRoot.Length) {
        $fullPath = $fullPath.TrimEnd('\', '/')
    }
    return $fullPath
}

function Test-ValidationPathEqual {
    param(
        [Parameter(Mandatory = $true)][string] $Left,
        [Parameter(Mandatory = $true)][string] $Right
    )

    return [string]::Equals(
        (Get-ValidationCanonicalPath -Path $Left),
        (Get-ValidationCanonicalPath -Path $Right),
        [System.StringComparison]::OrdinalIgnoreCase)
}

function Test-ValidationPathDescendant {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [Parameter(Mandatory = $true)][string] $Root
    )

    $fullPath = Get-ValidationCanonicalPath -Path $Path
    $fullRoot = Get-ValidationCanonicalPath -Path $Root
    return $fullPath.StartsWith(
        $fullRoot + [System.IO.Path]::DirectorySeparatorChar,
        [System.StringComparison]::OrdinalIgnoreCase)
}

function Assert-ValidationNoReparsePath {
    param([Parameter(Mandatory = $true)][string] $Path)

    $fullPath = Get-ValidationCanonicalPath -Path $Path -RequireAbsolute
    $pathRoot = [System.IO.Path]::GetPathRoot($fullPath)
    $current = $pathRoot
    $relative = $fullPath.Substring($pathRoot.Length)
    foreach ($segment in $relative.Split(
        @('\', '/'),
        [System.StringSplitOptions]::RemoveEmptyEntries)) {
        $current = Join-Path $current $segment
        if (-not (Test-Path -LiteralPath $current)) {
            continue
        }

        $item = Get-Item -LiteralPath $current -Force
        if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
            throw 'validation_workspace_reparse_boundary'
        }
    }

    return $fullPath
}

function Assert-ValidationTreeHasNoReparsePoint {
    param([Parameter(Mandatory = $true)][string] $Path)

    $safePath = Assert-ValidationNoReparsePath -Path $Path
    if (-not (Test-Path -LiteralPath $safePath -PathType Container)) {
        return
    }

    $pending = [System.Collections.Generic.Stack[string]]::new()
    $pending.Push($safePath)
    while ($pending.Count -ne 0) {
        $directory = $pending.Pop()
        $directoryInfo = [System.IO.DirectoryInfo]::new($directory)
        foreach ($entry in $directoryInfo.EnumerateFileSystemInfos()) {
            if (($entry.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw 'validation_workspace_reparse_boundary'
            }
            if (($entry.Attributes -band [System.IO.FileAttributes]::Directory) -ne 0) {
                $pending.Push($entry.FullName)
            }
        }
    }
}

function Get-ValidationRepositoryIdentity {
    param([Parameter(Mandatory = $true)][string] $RepositoryRoot)

    $canonical = (Get-ValidationCanonicalPath -Path $RepositoryRoot -RequireAbsolute).
        ToUpperInvariant()
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($canonical)
    return [Convert]::ToHexString(
        [System.Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
}

function Assert-ValidationWorkspaceRootSafe {
    param(
        [Parameter(Mandatory = $true)][string] $Root,
        [Parameter(Mandatory = $true)][string] $RepositoryRoot
    )

    $fullRoot = Get-ValidationCanonicalPath -Path $Root -RequireAbsolute
    $fullRepository = Get-ValidationCanonicalPath -Path $RepositoryRoot -RequireAbsolute
    $volumeRoot = Get-ValidationCanonicalPath -Path (
        [System.IO.Path]::GetPathRoot($fullRoot)) -RequireAbsolute
    if (Test-ValidationPathEqual -Left $fullRoot -Right $volumeRoot) {
        throw 'validation_workspace_root_is_volume_root'
    }
    if (Test-ValidationPathEqual -Left $fullRoot -Right $fullRepository) {
        throw 'validation_workspace_root_is_repository_root'
    }

    $profileRoot = [Environment]::GetFolderPath(
        [Environment+SpecialFolder]::UserProfile)
    if (-not [string]::IsNullOrWhiteSpace($profileRoot) -and
        (Test-ValidationPathEqual -Left $fullRoot -Right $profileRoot)) {
        throw 'validation_workspace_root_is_user_profile'
    }

    $systemTemp = Get-ValidationCanonicalPath -Path ([System.IO.Path]::GetTempPath())
    if ((Test-ValidationPathEqual -Left $fullRoot -Right $systemTemp) -or
        (Test-ValidationPathDescendant -Path $fullRoot -Root $systemTemp)) {
        throw 'validation_workspace_root_uses_system_temp'
    }

    $protectedEvidence = Join-Path $fullRepository 'FixtureProject\Library\ResDB'
    if ((Test-ValidationPathEqual -Left $fullRoot -Right $protectedEvidence) -or
        (Test-ValidationPathDescendant -Path $fullRoot -Root $protectedEvidence)) {
        throw 'validation_workspace_root_uses_protected_evidence'
    }

    if (Test-ValidationPathDescendant -Path $fullRoot -Root $fullRepository) {
        $allowedRepositoryRoot = Join-Path $fullRepository '.codex-artifacts'
        if (-not (Test-ValidationPathDescendant `
                -Path $fullRoot `
                -Root $allowedRepositoryRoot)) {
            throw 'validation_workspace_root_uses_source_tree'
        }
    }

    $null = Assert-ValidationNoReparsePath -Path $fullRoot
    return $fullRoot
}

function Resolve-ValidationWorkspaceRoot {
    [CmdletBinding()]
    param(
        [string] $ValidationRoot,
        [Parameter(Mandatory = $true)][string] $RepositoryRoot
    )

    $fullRepository = Get-ValidationCanonicalPath `
        -Path $RepositoryRoot `
        -RequireAbsolute
    if ($PSBoundParameters.ContainsKey('ValidationRoot')) {
        if ([string]::IsNullOrWhiteSpace($ValidationRoot)) {
            throw 'validation_workspace_path_empty'
        }
        $selectedRoot = $ValidationRoot
        $source = 'explicit'
    } elseif (-not [string]::IsNullOrWhiteSpace(
        [Environment]::GetEnvironmentVariable(
            'UNITY_RESDB_VALIDATION_ROOT',
            [EnvironmentVariableTarget]::Process))) {
        $selectedRoot = [Environment]::GetEnvironmentVariable(
            'UNITY_RESDB_VALIDATION_ROOT',
            [EnvironmentVariableTarget]::Process)
        $source = 'environment'
    } else {
        $selectedRoot = Join-Path `
            $fullRepository `
            '.codex-artifacts\unityresdb-validation'
        $source = 'repository-default'
    }

    $fullRoot = Assert-ValidationWorkspaceRootSafe `
        -Root $selectedRoot `
        -RepositoryRoot $fullRepository
    return [pscustomobject]@{
        Root = $fullRoot
        Source = $source
        RepositoryRoot = $fullRepository
        RepositoryIdentity = Get-ValidationRepositoryIdentity `
            -RepositoryRoot $fullRepository
    }
}

function Get-ValidationCurrentProcessIdentity {
    $process = [Diagnostics.Process]::GetCurrentProcess()
    return [pscustomobject]@{
        ProcessId = [int]$process.Id
        ProcessStartUtcTicks = [long]$process.StartTime.ToUniversalTime().Ticks
    }
}

function New-ValidationOwnerRecord {
    param(
        [Parameter(Mandatory = $true)][string] $Schema,
        [Parameter(Mandatory = $true)][string] $RepositoryIdentity,
        [Parameter(Mandatory = $true)][string] $Suite,
        [Parameter(Mandatory = $true)][string] $RunId,
        [Parameter(Mandatory = $true)][string] $ResolvedRoot
    )

    $process = Get-ValidationCurrentProcessIdentity
    return [pscustomobject][ordered]@{
        schema = $Schema
        repository_identity = $RepositoryIdentity
        suite = $Suite
        run_id = $RunId
        creator_process_id = $process.ProcessId
        creator_process_start_utc_ticks = $process.ProcessStartUtcTicks
        created_utc = [DateTime]::UtcNow.ToString(
            'yyyy-MM-ddTHH:mm:ss.fffffffZ',
            [Globalization.CultureInfo]::InvariantCulture)
        resolved_root = Get-ValidationCanonicalPath -Path $ResolvedRoot -RequireAbsolute
    }
}

function Write-ValidationBytesNew {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [Parameter(Mandatory = $true)][byte[]] $Bytes
    )

    $stream = [System.IO.FileStream]::new(
        $Path,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write,
        [System.IO.FileShare]::None)
    try {
        $stream.Write($Bytes, 0, $Bytes.Length)
        $stream.Flush($true)
    } finally {
        $stream.Dispose()
    }
}

function Write-ValidationJsonNew {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [Parameter(Mandatory = $true)] $Value
    )

    $json = ($Value | ConvertTo-Json -Depth 12 -Compress) + "`n"
    Write-ValidationBytesNew `
        -Path $Path `
        -Bytes ([Text.UTF8Encoding]::new($false).GetBytes($json))
}

function Write-ValidationAtomicJson {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [Parameter(Mandatory = $true)] $Value,
        [int] $MaximumBytes = $script:ValidationEvidenceMaximumBytes
    )

    $directory = Split-Path -Parent $Path
    $null = New-Item -ItemType Directory -Force -Path $directory
    $json = ($Value | ConvertTo-Json -Depth 12 -Compress) + "`n"
    $bytes = [Text.UTF8Encoding]::new($false).GetBytes($json)
    if ($bytes.Length -gt $MaximumBytes) {
        throw 'validation_workspace_evidence_too_large'
    }

    $temporaryPath = Join-Path $directory (
        ([System.IO.Path]::GetFileName($Path)) + '.tmp-' + [Guid]::NewGuid().ToString('N'))
    $backupPath = Join-Path $directory (
        ([System.IO.Path]::GetFileName($Path)) + '.bak-' + [Guid]::NewGuid().ToString('N'))
    try {
        Write-ValidationBytesNew -Path $temporaryPath -Bytes $bytes
        if (Test-Path -LiteralPath $Path -PathType Leaf) {
            [System.IO.File]::Replace($temporaryPath, $Path, $backupPath, $true)
            Remove-Item -LiteralPath $backupPath -Force
        } else {
            [System.IO.File]::Move($temporaryPath, $Path)
        }
    } finally {
        if (Test-Path -LiteralPath $temporaryPath -PathType Leaf) {
            Remove-Item -LiteralPath $temporaryPath -Force
        }
        if (Test-Path -LiteralPath $backupPath -PathType Leaf) {
            Remove-Item -LiteralPath $backupPath -Force
        }
    }
}

function Get-ValidationJsonObjectProperties {
    param([Parameter(Mandatory = $true)][System.Text.Json.JsonElement] $Element)

    if ($Element.ValueKind -ne [System.Text.Json.JsonValueKind]::Object) {
        throw 'validation_workspace_json_object_invalid'
    }
    $properties = [System.Collections.Generic.Dictionary[
        string, System.Text.Json.JsonElement]]::new([StringComparer]::Ordinal)
    foreach ($property in $Element.EnumerateObject()) {
        if ($properties.ContainsKey($property.Name)) {
            throw 'validation_workspace_json_property_duplicate'
        }
        $properties.Add($property.Name, $property.Value.Clone())
    }
    return $properties
}

function Test-ValidationExactPropertyNames {
    param(
        [Parameter(Mandatory = $true)][string[]] $Actual,
        [Parameter(Mandatory = $true)][string[]] $Expected
    )

    if ($Actual.Count -ne $Expected.Count) {
        return $false
    }
    [string[]] $actualCopy = @($Actual)
    [string[]] $expectedCopy = @($Expected)
    [Array]::Sort($actualCopy, [StringComparer]::Ordinal)
    [Array]::Sort($expectedCopy, [StringComparer]::Ordinal)
    for ($index = 0; $index -lt $actualCopy.Count; $index++) {
        if (-not [string]::Equals(
                $actualCopy[$index],
                $expectedCopy[$index],
                [StringComparison]::Ordinal)) {
            return $false
        }
    }
    return $true
}

function Get-ValidationJsonStringValue {
    param(
        [Parameter(Mandatory = $true)] $Properties,
        [Parameter(Mandatory = $true)][string] $Name
    )

    $element = $Properties[$Name]
    if ($element.ValueKind -ne [System.Text.Json.JsonValueKind]::String) {
        throw 'validation_workspace_json_string_property_invalid'
    }
    [string] $value = $element.GetString()
    if ($null -eq $value) {
        throw 'validation_workspace_json_string_property_invalid'
    }
    return $value
}

function Read-ValidationOwnerRecord {
    param([Parameter(Mandatory = $true)][string] $Path)

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw 'validation_workspace_owner_missing'
    }
    try {
        $json = Get-Content -LiteralPath $Path -Raw -Encoding UTF8
        $document = [System.Text.Json.JsonDocument]::Parse($json)
        try {
            $properties = Get-ValidationJsonObjectProperties `
                -Element $document.RootElement
            [string[]] $expected = @(
                'created_utc',
                'creator_process_id',
                'creator_process_start_utc_ticks',
                'repository_identity',
                'resolved_root',
                'run_id',
                'schema',
                'suite')
            if (-not (Test-ValidationExactPropertyNames `
                    -Actual @($properties.Keys) `
                    -Expected $expected)) {
                throw 'validation_workspace_json_property_set_invalid'
            }

            $processIdElement = $properties['creator_process_id']
            [int] $processId = 0
            if ($processIdElement.ValueKind -ne
                    [System.Text.Json.JsonValueKind]::Number -or
                -not $processIdElement.TryGetInt32([ref]$processId)) {
                throw 'validation_workspace_json_process_id_invalid'
            }
            $processStartElement = $properties['creator_process_start_utc_ticks']
            [long] $processStart = 0
            if ($processStartElement.ValueKind -ne
                    [System.Text.Json.JsonValueKind]::Number -or
                -not $processStartElement.TryGetInt64([ref]$processStart)) {
                throw 'validation_workspace_json_process_start_invalid'
            }

            return [pscustomobject][ordered]@{
                schema = Get-ValidationJsonStringValue $properties 'schema'
                repository_identity = Get-ValidationJsonStringValue `
                    $properties 'repository_identity'
                suite = Get-ValidationJsonStringValue $properties 'suite'
                run_id = Get-ValidationJsonStringValue $properties 'run_id'
                creator_process_id = $processId
                creator_process_start_utc_ticks = $processStart
                created_utc = Get-ValidationJsonStringValue $properties 'created_utc'
                resolved_root = Get-ValidationJsonStringValue $properties 'resolved_root'
            }
        } finally {
            $document.Dispose()
        }
    } catch {
        throw 'validation_workspace_owner_malformed'
    }
}

function Assert-ValidationOwnerRecord {
    param(
        [Parameter(Mandatory = $true)] $Record,
        [Parameter(Mandatory = $true)][string] $Schema,
        [Parameter(Mandatory = $true)][string] $RepositoryIdentity,
        [Parameter(Mandatory = $true)][string] $Suite,
        [Parameter(Mandatory = $true)][string] $RunId,
        [Parameter(Mandatory = $true)][string] $ResolvedRoot
    )

    [string[]] $expected = @(
        'created_utc',
        'creator_process_id',
        'creator_process_start_utc_ticks',
        'repository_identity',
        'resolved_root',
        'run_id',
        'schema',
        'suite')
    [string[]] $actual = @($Record.PSObject.Properties.Name)
    if (-not (Test-ValidationExactPropertyNames `
            -Actual $actual `
            -Expected $expected) -or
        $Record.schema -isnot [string] -or
        $Record.repository_identity -isnot [string] -or
        $Record.suite -isnot [string] -or
        $Record.run_id -isnot [string] -or
        $Record.creator_process_id -isnot [int] -or
        $Record.creator_process_start_utc_ticks -isnot [long] -or
        $Record.created_utc -isnot [string] -or
        $Record.resolved_root -isnot [string]) {
        throw 'validation_workspace_owner_malformed'
    }

    [DateTimeOffset] $created = [DateTimeOffset]::MinValue
    if ($Record.schema -cne $Schema -or
        $Record.repository_identity -cne $RepositoryIdentity -or
        $Record.suite -cne $Suite -or
        $Record.run_id -cne $RunId -or
        $Record.creator_process_id -le 0 -or
        $Record.creator_process_start_utc_ticks -le 0 -or
        -not [DateTimeOffset]::TryParseExact(
            $Record.created_utc,
            'yyyy-MM-ddTHH:mm:ss.fffffffZ',
            [Globalization.CultureInfo]::InvariantCulture,
            [Globalization.DateTimeStyles]::AssumeUniversal,
            [ref]$created) -or
        -not (Test-ValidationPathEqual `
            -Left $Record.resolved_root `
            -Right $ResolvedRoot)) {
        throw 'validation_workspace_owner_mismatch'
    }
    return $Record
}

function Initialize-ValidationWorkspaceRoot {
    param([Parameter(Mandatory = $true)] $Resolution)

    $root = Assert-ValidationWorkspaceRootSafe `
        -Root $Resolution.Root `
        -RepositoryRoot $Resolution.RepositoryRoot
    $rootExisted = Test-Path -LiteralPath $root -PathType Container
    if ($rootExisted) {
        $existingOwnerPath = Join-Path $root 'root-owner.json'
        if (-not (Test-Path -LiteralPath $existingOwnerPath -PathType Leaf)) {
            $enumerator = [System.IO.Directory]::EnumerateFileSystemEntries(
                $root).GetEnumerator()
            try {
                if ($enumerator.MoveNext()) {
                    throw 'validation_workspace_root_unowned'
                }
            } finally {
                $enumerator.Dispose()
            }
        }
    }
    $null = New-Item -ItemType Directory -Force -Path $root
    $null = Assert-ValidationNoReparsePath -Path $root
    $ownerPath = Join-Path $root 'root-owner.json'
    if (-not (Test-Path -LiteralPath $ownerPath -PathType Leaf)) {
        $owner = New-ValidationOwnerRecord `
            -Schema $script:ValidationRootOwnerSchema `
            -RepositoryIdentity $Resolution.RepositoryIdentity `
            -Suite 'shared' `
            -RunId 'root' `
            -ResolvedRoot $root
        try {
            Write-ValidationJsonNew -Path $ownerPath -Value $owner
        } catch [System.IO.IOException] {
            if (-not (Test-Path -LiteralPath $ownerPath -PathType Leaf)) {
                throw
            }
        }
    }

    $record = Read-ValidationOwnerRecord -Path $ownerPath
    $null = Assert-ValidationOwnerRecord `
        -Record $record `
        -Schema $script:ValidationRootOwnerSchema `
        -RepositoryIdentity $Resolution.RepositoryIdentity `
        -Suite 'shared' `
        -RunId 'root' `
        -ResolvedRoot $root

    $cacheRoot = Join-Path $root 'cache'
    $runsRoot = Join-Path $root 'runs'
    $evidenceRoot = Join-Path $root 'evidence'
    foreach ($directory in @(
        $cacheRoot,
        (Join-Path $cacheRoot 'nuget-packages'),
        (Join-Path $cacheRoot 'nuget-http'),
        (Join-Path $cacheRoot 'offline-feed'),
        $runsRoot,
        $evidenceRoot)) {
        $null = New-Item -ItemType Directory -Force -Path $directory
        $null = Assert-ValidationNoReparsePath -Path $directory
    }

    return [pscustomobject]@{
        Root = $root
        RootOwnerPath = $ownerPath
        CacheRoot = $cacheRoot
        PackagesRoot = Join-Path $cacheRoot 'nuget-packages'
        HttpCacheRoot = Join-Path $cacheRoot 'nuget-http'
        OfflineFeedRoot = Join-Path $cacheRoot 'offline-feed'
        RunsRoot = $runsRoot
        EvidenceRoot = $evidenceRoot
        RepositoryRoot = $Resolution.RepositoryRoot
        RepositoryIdentity = $Resolution.RepositoryIdentity
        ResolutionSource = $Resolution.Source
    }
}

function Test-ValidationWorkspaceCapacity {
    param(
        [Parameter(Mandatory = $true)][string] $Root,
        [Parameter(Mandatory = $true)][long] $RequiredBytes,
        [Parameter(Mandatory = $true)][long] $ReservedBytes,
        [Nullable[long]] $AvailableBytesForTest
    )

    if ($RequiredBytes -le 0 -or $ReservedBytes -lt 0) {
        throw 'validation_workspace_capacity_invalid'
    }
    $available = if ($null -ne $AvailableBytesForTest) {
        [long]$AvailableBytesForTest
    } else {
        $volume = [System.IO.DriveInfo]::new([System.IO.Path]::GetPathRoot($Root))
        [long]$volume.AvailableFreeSpace
    }
    if ($RequiredBytes -gt ([long]::MaxValue - $ReservedBytes)) {
        throw 'validation_workspace_capacity_invalid'
    }
    $totalRequired = $RequiredBytes + $ReservedBytes
    $result = [pscustomobject]@{
        RequiredBytes = $RequiredBytes
        AvailableBytes = $available
        ReservedBytes = $ReservedBytes
        TotalRequiredBytes = $totalRequired
        Admitted = $available -ge $totalRequired
    }
    if (-not $result.Admitted) {
        throw (
            'validation_workspace_capacity_exceeded;' +
            "required=$RequiredBytes;available=$available;reserved=$ReservedBytes")
    }
    return $result
}

function New-ValidationWorkspaceRun {
    [CmdletBinding()]
    param(
        [string] $ValidationRoot,
        [Parameter(Mandatory = $true)][string] $RepositoryRoot,
        [Parameter(Mandatory = $true)][string] $Suite,
        [Parameter(Mandatory = $true)][string] $RunId,
        [Parameter(Mandatory = $true)][long] $MaximumWorkspaceBytes,
        [long] $ReservedBytes = 536870912,
        [Nullable[long]] $AvailableBytesForTest
    )

    if ($Suite -notmatch '^[a-z0-9][a-z0-9-]{0,63}$' -or
        $RunId -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,79}$') {
        throw 'validation_workspace_run_identity_invalid'
    }
    $resolveArguments = @{ RepositoryRoot = $RepositoryRoot }
    if ($PSBoundParameters.ContainsKey('ValidationRoot')) {
        $resolveArguments.ValidationRoot = $ValidationRoot
    }
    $resolution = Resolve-ValidationWorkspaceRoot @resolveArguments
    $rootState = Initialize-ValidationWorkspaceRoot -Resolution $resolution
    $capacity = Test-ValidationWorkspaceCapacity `
        -Root $rootState.Root `
        -RequiredBytes $MaximumWorkspaceBytes `
        -ReservedBytes $ReservedBytes `
        -AvailableBytesForTest $AvailableBytesForTest

    $suiteRoot = Join-Path $rootState.RunsRoot $Suite
    $runRoot = Join-Path $suiteRoot $RunId
    if (-not (Test-ValidationPathDescendant -Path $runRoot -Root $rootState.RunsRoot)) {
        throw 'validation_workspace_run_path_escape'
    }
    if (Test-Path -LiteralPath $runRoot) {
        throw 'validation_workspace_run_exists'
    }

    $null = New-Item -ItemType Directory -Force -Path $suiteRoot
    $null = Assert-ValidationNoReparsePath -Path $suiteRoot
    $ownerPath = Join-Path $runRoot 'run-owner.json'
    $workRoot = Join-Path $runRoot 'work'
    $artifactsRoot = Join-Path $runRoot 'artifacts'
    $tempRoot = Join-Path $runRoot 'temp'
    try {
        $null = New-Item -ItemType Directory -Path $runRoot
        $owner = New-ValidationOwnerRecord `
            -Schema $script:ValidationRunOwnerSchema `
            -RepositoryIdentity $rootState.RepositoryIdentity `
            -Suite $Suite `
            -RunId $RunId `
            -ResolvedRoot $runRoot
        Write-ValidationJsonNew -Path $ownerPath -Value $owner
        foreach ($directory in @($workRoot, $artifactsRoot, $tempRoot)) {
            $null = New-Item -ItemType Directory -Path $directory
        }
    } catch {
        $allocationError = $_
        if (Test-Path -LiteralPath $runRoot -PathType Container) {
            try {
                Assert-ValidationTreeHasNoReparsePoint -Path $runRoot
                Remove-Item -LiteralPath $runRoot -Recurse -Force
            } catch {
                Write-Warning 'Incomplete validation run allocation was preserved because cleanup was uncertain.'
            }
        }
        throw $allocationError
    }
    return [pscustomobject]@{
        RootState = $rootState
        Suite = $Suite
        RunId = $RunId
        RunRoot = $runRoot
        OwnerPath = $ownerPath
        WorkRoot = $workRoot
        ArtifactsRoot = $artifactsRoot
        TempRoot = $tempRoot
        EvidenceRoot = Join-Path (Join-Path $rootState.EvidenceRoot $Suite) $RunId
        Capacity = $capacity
    }
}

function Assert-ValidationRunOwner {
    param(
        [Parameter(Mandatory = $true)] $RootState,
        [Parameter(Mandatory = $true)][string] $RunPath,
        [Parameter(Mandatory = $true)][string] $Suite,
        [Parameter(Mandatory = $true)][string] $RunId
    )

    $safeRun = Get-ValidationCanonicalPath -Path $RunPath -RequireAbsolute
    if (-not (Test-ValidationPathDescendant `
            -Path $safeRun `
            -Root $RootState.RunsRoot)) {
        throw 'validation_workspace_run_path_escape'
    }
    $rootOwner = Read-ValidationOwnerRecord -Path $RootState.RootOwnerPath
    $null = Assert-ValidationOwnerRecord `
        -Record $rootOwner `
        -Schema $script:ValidationRootOwnerSchema `
        -RepositoryIdentity $RootState.RepositoryIdentity `
        -Suite 'shared' `
        -RunId 'root' `
        -ResolvedRoot $RootState.Root
    $owner = Read-ValidationOwnerRecord -Path (Join-Path $safeRun 'run-owner.json')
    $null = Assert-ValidationOwnerRecord `
        -Record $owner `
        -Schema $script:ValidationRunOwnerSchema `
        -RepositoryIdentity $RootState.RepositoryIdentity `
        -Suite $Suite `
        -RunId $RunId `
        -ResolvedRoot $safeRun
    return $owner
}

function Test-ValidationOwnerMayBeRemoved {
    param(
        [Parameter(Mandatory = $true)] $Owner,
        [switch] $AllowAbandoned
    )

    $current = Get-ValidationCurrentProcessIdentity
    $ownerPid = [int]$Owner.creator_process_id
    $ownerStart = [long]$Owner.creator_process_start_utc_ticks
    if ($ownerPid -eq $current.ProcessId -and
        $ownerStart -eq $current.ProcessStartUtcTicks) {
        return $true
    }
    if (-not $AllowAbandoned) {
        throw 'validation_workspace_ownership_uncertain'
    }

    try {
        $process = [Diagnostics.Process]::GetProcessById($ownerPid)
        $actualStart = [long]$process.StartTime.ToUniversalTime().Ticks
        if ($actualStart -eq $ownerStart) {
            throw 'validation_workspace_owner_live'
        }
        throw 'validation_workspace_ownership_uncertain'
    } catch [System.ArgumentException] {
        return $true
    } catch [System.InvalidOperationException] {
        throw 'validation_workspace_ownership_uncertain'
    } catch [System.ComponentModel.Win32Exception] {
        throw 'validation_workspace_ownership_uncertain'
    }
}

function Remove-ValidationWorkspaceRun {
    param(
        [Parameter(Mandatory = $true)] $RootState,
        [Parameter(Mandatory = $true)][string] $RunPath,
        [Parameter(Mandatory = $true)][string] $Suite,
        [Parameter(Mandatory = $true)][string] $RunId,
        [switch] $AllowAbandoned
    )

    $safeRun = Get-ValidationCanonicalPath -Path $RunPath -RequireAbsolute
    if (Test-ValidationPathEqual -Left $safeRun -Right $RootState.Root) {
        throw 'validation_workspace_root_delete_refused'
    }
    $owner = Assert-ValidationRunOwner `
        -RootState $RootState `
        -RunPath $safeRun `
        -Suite $Suite `
        -RunId $RunId
    $null = Test-ValidationOwnerMayBeRemoved `
        -Owner $owner `
        -AllowAbandoned:$AllowAbandoned
    Assert-ValidationTreeHasNoReparsePoint -Path $safeRun
    Remove-Item -LiteralPath $safeRun -Recurse -Force
    if (Test-Path -LiteralPath $safeRun) {
        throw 'validation_workspace_cleanup_failed'
    }
}

function ConvertTo-ValidationEvidenceText {
    param(
        [AllowNull()][string] $Value,
        [Parameter(Mandatory = $true)] $Context,
        [Parameter(Mandatory = $true)][int] $MaximumCharacters
    )

    if ([string]::IsNullOrEmpty($Value)) {
        return 'none'
    }
    $sanitized = $Value.Replace($Context.RootState.Root, '<validation-root>')
    $sanitized = $sanitized.Replace($Context.RootState.RepositoryRoot, '<repository-root>')
    $profile = [Environment]::GetFolderPath([Environment+SpecialFolder]::UserProfile)
    if (-not [string]::IsNullOrWhiteSpace($profile)) {
        $sanitized = $sanitized.Replace($profile, '<user-profile>')
    }
    $sanitized = $sanitized.Replace([System.IO.Path]::GetTempPath(), '<system-temp>')
    $sanitized = $sanitized.ReplaceLineEndings(' ')
    if ($sanitized.Length -gt $MaximumCharacters) {
        return $sanitized.Substring($sanitized.Length - $MaximumCharacters)
    }
    return $sanitized
}

function Write-ValidationRunEvidence {
    param(
        [Parameter(Mandatory = $true)] $Context,
        [Parameter(Mandatory = $true)][string] $Status,
        [Parameter(Mandatory = $true)][string] $CommandIdentity,
        [Parameter(Mandatory = $true)][string] $SourceSnapshotDigest,
        [Parameter(Mandatory = $true)][long] $ElapsedMilliseconds,
        [AllowNull()][string] $OriginalError,
        [AllowNull()][string] $RetainedLogTail,
        [Parameter(Mandatory = $true)][string] $CleanupOutcome,
        [AllowNull()][string] $CleanupError
    )

    if ($Status -notin @('success', 'failure', 'cancelled', 'timeout', 'exception') -or
        $CommandIdentity -notmatch '^[a-z0-9][a-z0-9-]{0,127}$' -or
        $SourceSnapshotDigest -notmatch '^[0-9a-f]{64}$' -or
        $ElapsedMilliseconds -lt 0) {
        throw 'validation_workspace_evidence_invalid'
    }
    $evidence = [ordered]@{
        schema = $script:ValidationEvidenceSchema
        repository_identity = $Context.RootState.RepositoryIdentity
        suite = $Context.Suite
        run_id = $Context.RunId
        status = $Status
        command_identity = $CommandIdentity
        source_snapshot_sha256 = $SourceSnapshotDigest
        elapsed_milliseconds = $ElapsedMilliseconds
        original_error = ConvertTo-ValidationEvidenceText `
            -Value $OriginalError `
            -Context $Context `
            -MaximumCharacters $script:ValidationErrorMaximumCharacters
        retained_log_tail = ConvertTo-ValidationEvidenceText `
            -Value $RetainedLogTail `
            -Context $Context `
            -MaximumCharacters $script:ValidationLogTailMaximumCharacters
        cleanup_outcome = $CleanupOutcome
        cleanup_error = ConvertTo-ValidationEvidenceText `
            -Value $CleanupError `
            -Context $Context `
            -MaximumCharacters $script:ValidationErrorMaximumCharacters
        completed_utc = [DateTime]::UtcNow.ToString(
            'yyyy-MM-ddTHH:mm:ss.fffffffZ',
            [Globalization.CultureInfo]::InvariantCulture)
    }
    $evidencePath = Join-Path $Context.EvidenceRoot 'result.json'
    $null = Assert-ValidationNoReparsePath -Path $Context.EvidenceRoot
    Write-ValidationAtomicJson -Path $evidencePath -Value $evidence
    return $evidencePath
}

function Complete-ValidationWorkspaceRun {
    param(
        [Parameter(Mandatory = $true)] $Context,
        [Parameter(Mandatory = $true)][string] $Status,
        [Parameter(Mandatory = $true)][string] $CommandIdentity,
        [Parameter(Mandatory = $true)][string] $SourceSnapshotDigest,
        [Parameter(Mandatory = $true)][long] $ElapsedMilliseconds,
        [AllowNull()][string] $OriginalError,
        [AllowNull()][string] $RetainedLogTail,
        [switch] $PreserveRun
    )

    $evidencePath = Join-Path $Context.EvidenceRoot 'result.json'
    $evidenceError = $null
    try {
        $evidencePath = Write-ValidationRunEvidence `
            -Context $Context `
            -Status $Status `
            -CommandIdentity $CommandIdentity `
            -SourceSnapshotDigest $SourceSnapshotDigest `
            -ElapsedMilliseconds $ElapsedMilliseconds `
            -OriginalError $OriginalError `
            -RetainedLogTail $RetainedLogTail `
            -CleanupOutcome 'pending' `
            -CleanupError $null
    } catch {
        $evidenceError = $_.Exception.Message
    }
    $cleanupOutcome = 'removed'
    $cleanupError = $null
    if ($PreserveRun) {
        $cleanupOutcome = 'preserved'
        $cleanupError = 'validation_workspace_owner_process_still_live'
    } else {
        try {
            Remove-ValidationWorkspaceRun `
                -RootState $Context.RootState `
                -RunPath $Context.RunRoot `
                -Suite $Context.Suite `
                -RunId $Context.RunId
        } catch {
            $cleanupOutcome = 'preserved'
            $cleanupError = $_.Exception.Message
        }
    }

    try {
        $null = Write-ValidationRunEvidence `
            -Context $Context `
            -Status $Status `
            -CommandIdentity $CommandIdentity `
            -SourceSnapshotDigest $SourceSnapshotDigest `
            -ElapsedMilliseconds $ElapsedMilliseconds `
            -OriginalError $OriginalError `
            -RetainedLogTail $RetainedLogTail `
            -CleanupOutcome $cleanupOutcome `
            -CleanupError $cleanupError
        $evidenceError = $null
    } catch {
        $evidenceError = $_.Exception.Message
    }
    return [pscustomobject]@{
        EvidencePath = $evidencePath
        EvidenceError = $evidenceError
        CleanupOutcome = $cleanupOutcome
        CleanupError = $cleanupError
    }
}

function Enter-ValidationWorkspaceCacheLock {
    param(
        [Parameter(Mandatory = $true)] $RootState,
        [int] $TimeoutMilliseconds = 15000
    )

    $lockPath = Join-Path $RootState.CacheRoot 'provision.lock'
    $stopwatch = [Diagnostics.Stopwatch]::StartNew()
    do {
        try {
            return [System.IO.FileStream]::new(
                $lockPath,
                [System.IO.FileMode]::OpenOrCreate,
                [System.IO.FileAccess]::ReadWrite,
                [System.IO.FileShare]::None)
        } catch [System.IO.IOException] {
            if ($stopwatch.ElapsedMilliseconds -ge $TimeoutMilliseconds) {
                throw 'validation_workspace_cache_lock_timeout'
            }
            Start-Sleep -Milliseconds 100
        }
    } while ($true)
}

function Write-ValidationWorkspaceCacheReady {
    param(
        [Parameter(Mandatory = $true)] $RootState,
        [Parameter(Mandatory = $true)] $LockDigests
    )

    $record = [ordered]@{
        schema = $script:ValidationCacheReadySchema
        repository_identity = $RootState.RepositoryIdentity
        lock_digests = $LockDigests
        completed_utc = [DateTime]::UtcNow.ToString(
            'yyyy-MM-ddTHH:mm:ss.fffffffZ',
            [Globalization.CultureInfo]::InvariantCulture)
    }
    Write-ValidationAtomicJson `
        -Path (Join-Path $RootState.CacheRoot 'cache-ready.json') `
        -Value $record
}

function Assert-ValidationWorkspaceCacheReady {
    param(
        [Parameter(Mandatory = $true)] $RootState,
        [Parameter(Mandatory = $true)] $ExpectedLockDigests
    )

    $path = Join-Path $RootState.CacheRoot 'cache-ready.json'
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw 'validation_workspace_cache_not_ready'
    }
    try {
        $json = Get-Content -LiteralPath $path -Raw -Encoding UTF8
        $document = [System.Text.Json.JsonDocument]::Parse($json)
        try {
            $properties = Get-ValidationJsonObjectProperties `
                -Element $document.RootElement
            [string[]] $expectedProperties = @(
                'completed_utc', 'lock_digests', 'repository_identity', 'schema')
            if (-not (Test-ValidationExactPropertyNames `
                    -Actual @($properties.Keys) `
                    -Expected $expectedProperties)) {
                throw 'validation_workspace_cache_property_set_invalid'
            }
            $lockElement = $properties['lock_digests']
            $lockProperties = Get-ValidationJsonObjectProperties -Element $lockElement
            $actualDigests = [ordered]@{}
            foreach ($name in $lockProperties.Keys) {
                $actualDigests[$name] = Get-ValidationJsonStringValue `
                    $lockProperties $name
            }
            $record = [pscustomobject][ordered]@{
                schema = Get-ValidationJsonStringValue $properties 'schema'
                repository_identity = Get-ValidationJsonStringValue `
                    $properties 'repository_identity'
                lock_digests = [pscustomobject]$actualDigests
                completed_utc = Get-ValidationJsonStringValue `
                    $properties 'completed_utc'
            }
        } finally {
            $document.Dispose()
        }
    } catch {
        throw 'validation_workspace_cache_record_invalid'
    }
    [DateTimeOffset] $completed = [DateTimeOffset]::MinValue
    if ($record.schema -cne $script:ValidationCacheReadySchema -or
        $record.repository_identity -cne $RootState.RepositoryIdentity) {
        throw 'validation_workspace_cache_record_invalid'
    }
    if (-not [DateTimeOffset]::TryParseExact(
            $record.completed_utc,
            'yyyy-MM-ddTHH:mm:ss.fffffffZ',
            [Globalization.CultureInfo]::InvariantCulture,
            [Globalization.DateTimeStyles]::AssumeUniversal,
            [ref]$completed)) {
        throw 'validation_workspace_cache_record_invalid'
    }
    [string[]] $expectedDigestNames = @(
        $ExpectedLockDigests.PSObject.Properties.Name)
    [string[]] $actualDigestNames = @($record.lock_digests.PSObject.Properties.Name)
    if (-not (Test-ValidationExactPropertyNames `
            -Actual $actualDigestNames `
            -Expected $expectedDigestNames)) {
        throw 'validation_workspace_cache_lock_drift'
    }
    foreach ($property in $ExpectedLockDigests.PSObject.Properties) {
        $actual = $record.lock_digests.PSObject.Properties[$property.Name]
        if ($null -eq $actual -or $actual.Value -cne $property.Value) {
            throw 'validation_workspace_cache_lock_drift'
        }
    }
    return $record
}
