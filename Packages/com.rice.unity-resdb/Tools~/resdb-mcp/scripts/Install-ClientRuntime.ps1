[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string] $ReleaseRoot,
    [Parameter(Mandatory = $true)][string] $ProjectRoot,
    [switch] $Activate
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Assert-CompatibleHost {
    $framework = [Runtime.InteropServices.RuntimeInformation]::FrameworkDescription
    if ($PSVersionTable.PSEdition -ne 'Core' -or $framework -notmatch '^\.NET 10(?:\.|$)') {
        throw "resdb_incompatible_host: Installation requires PowerShell Core on .NET 10; selected '$($PSVersionTable.PSEdition) $($PSVersionTable.PSVersion) / $framework'."
    }
}

function Assert-ExactProperties {
    param($Value, [string[]] $Expected, [string] $Label)
    if ($null -eq $Value -or $null -eq $Value.PSObject) { throw "$Label must be a JSON object." }
    $actual = @($Value.PSObject.Properties.Name | Sort-Object)
    $expectedSorted = @($Expected | Sort-Object)
    if (@(Compare-Object -ReferenceObject $expectedSorted -DifferenceObject $actual).Count -ne 0) {
        throw "$Label has an unsupported field shape."
    }
}

function Assert-NoReparsePoint {
    param([string] $Path, [string] $Label)
    $item = Get-Item -LiteralPath $Path -Force -ErrorAction Stop
    if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "$Label must not be a reparse point."
    }
}

function Resolve-ContainedPath {
    param([string] $Root, [string] $RelativePath, [string] $Label)
    if ([string]::IsNullOrWhiteSpace($RelativePath) -or [IO.Path]::IsPathRooted($RelativePath)) {
        throw "$Label must be a non-empty relative path."
    }
    $segments = @($RelativePath.Replace('/', '\').Split('\'))
    if ($segments.Count -eq 0 -or @($segments | Where-Object {
        [string]::IsNullOrWhiteSpace($_) -or $_ -eq '.' -or $_ -eq '..' -or $_.Contains(':')
    }).Count -ne 0) { throw "$Label contains an unsafe path segment." }
    $fullRoot = [IO.Path]::GetFullPath($Root).TrimEnd('\', '/')
    $fullPath = [IO.Path]::GetFullPath((Join-Path $fullRoot ($segments -join '\\')))
    if (-not $fullPath.StartsWith($fullRoot + [IO.Path]::DirectorySeparatorChar,
            [StringComparison]::OrdinalIgnoreCase)) { throw "$Label escapes its root." }
    return $fullPath
}

function Write-AtomicBytes {
    param([string] $Path, [byte[]] $Bytes)
    $parent = Split-Path -Parent $Path
    New-Item -ItemType Directory -Force -Path $parent | Out-Null
    Assert-NoReparsePoint -Path $parent -Label 'Atomic file parent'
    $temporary = Join-Path $parent ('.' + [IO.Path]::GetFileName($Path) + '.' + [Guid]::NewGuid().ToString('N') + '.tmp')
    try {
        [IO.File]::WriteAllBytes($temporary, $Bytes)
        if (Test-Path -LiteralPath $Path -PathType Leaf) {
            Assert-NoReparsePoint -Path $Path -Label 'Atomic file target'
            $backup = $temporary + '.bak'
            [IO.File]::Replace($temporary, $Path, $backup, $true)
            if (Test-Path -LiteralPath $backup) { [IO.File]::Delete($backup) }
        } else { [IO.File]::Move($temporary, $Path) }
    } finally {
        if (Test-Path -LiteralPath $temporary) { [IO.File]::Delete($temporary) }
    }
}

function Assert-Inventory {
    param([string] $Root, $Entries, [string] $Label, [string[]] $AllowedExtra = @())
    $items = @($Entries)
    if ($items.Count -eq 0) { throw "$Label inventory is empty." }
    $expected = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    $previous = $null
    foreach ($entry in $items) {
        Assert-ExactProperties -Value $entry -Expected @('path', 'length', 'sha256') -Label "$Label file entry"
        $relative = [string]$entry.path
        if ($null -ne $previous -and [string]::CompareOrdinal($previous, $relative) -ge 0) {
            throw "$Label paths must be unique and ordinally sorted."
        }
        $previous = $relative
        if ([long]$entry.length -lt 0 -or [string]$entry.sha256 -cnotmatch '^[0-9a-f]{64}$') {
            throw "$Label file metadata is invalid."
        }
        $path = Resolve-ContainedPath -Root $Root -RelativePath $relative -Label "$Label file path"
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "$Label file is missing: $relative" }
        Assert-NoReparsePoint -Path $path -Label "$Label file"
        $file = Get-Item -LiteralPath $path -Force
        if ($file.Length -ne [long]$entry.length -or
            (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() -cne [string]$entry.sha256) {
            throw "$Label file does not match its inventory: $relative"
        }
        if (-not $expected.Add($relative)) { throw "$Label contains a duplicate path." }
    }
    $allowed = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    foreach ($path in $AllowedExtra) { $null = $allowed.Add($path) }
    foreach ($file in Get-ChildItem -LiteralPath $Root -Recurse -File -Force) {
        $prefix = [IO.Path]::GetFullPath($Root).TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
        $relative = $file.FullName.Substring($prefix.Length).Replace('\', '/')
        if (-not $expected.Contains($relative) -and -not $allowed.Contains($relative)) {
            throw "$Label contains an unmanifested file: $relative"
        }
    }
}

Assert-CompatibleHost
$ReleaseRoot = [IO.Path]::GetFullPath($ReleaseRoot).TrimEnd('\', '/')
$ProjectRoot = [IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\', '/')
foreach ($path in @($ReleaseRoot, $ProjectRoot)) {
    if (-not (Test-Path -LiteralPath $path -PathType Container)) { throw "Required directory is missing: $path" }
    Assert-NoReparsePoint -Path $path -Label 'Selected root'
}
foreach ($directory in @('Assets', 'Packages', 'ProjectSettings')) {
    if (-not (Test-Path -LiteralPath (Join-Path $ProjectRoot $directory) -PathType Container)) {
        throw "ProjectRoot is not a Unity project filesystem: missing $directory"
    }
}

$releasePath = Join-Path $ReleaseRoot 'release.json'
if (-not (Test-Path -LiteralPath $releasePath -PathType Leaf)) { throw 'release.json is missing.' }
$release = Get-Content -LiteralPath $releasePath -Raw -Encoding UTF8 | ConvertFrom-Json
Assert-ExactProperties -Value $release -Expected @('release_manifest_schema_version', 'release_id', 'package', 'runtime') -Label 'Release manifest'
Assert-ExactProperties -Value $release.package -Expected @('name', 'version', 'root', 'files') -Label 'Release package'
Assert-ExactProperties -Value $release.runtime -Expected @('version', 'runtime_identifier', 'root', 'manifest_file', 'manifest_sha256') -Label 'Release runtime'
$releaseId = [string]$release.release_id
$version = [string]$release.package.version
if ($release.release_manifest_schema_version -ne 1 -or
    $releaseId -cnotmatch '^[A-Za-z0-9][A-Za-z0-9-]{0,63}$' -or
    [string]$release.package.name -cne 'com.rice.unity-resdb' -or
    [string]$release.package.root -cne 'package/com.rice.unity-resdb' -or
    [string]$release.runtime.version -cne $version -or
    [string]$release.runtime.runtime_identifier -cne 'win-x64' -or
    [string]$release.runtime.root -cne 'runtime/win-x64' -or
    [string]$release.runtime.manifest_file -cne 'runtime-manifest.json' -or
    [string]$release.runtime.manifest_sha256 -cnotmatch '^[0-9a-f]{64}$') {
    throw 'Release manifest has an unsupported or inconsistent identity.'
}

$packageRoot = Resolve-ContainedPath -Root $ReleaseRoot -RelativePath ([string]$release.package.root) -Label 'Package root'
$runtimeSource = Resolve-ContainedPath -Root $ReleaseRoot -RelativePath ([string]$release.runtime.root) -Label 'Runtime root'
Assert-Inventory -Root $packageRoot -Entries $release.package.files -Label 'Package'
$packageJson = Get-Content -LiteralPath (Join-Path $packageRoot 'package.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ([string]$packageJson.name -cne [string]$release.package.name -or [string]$packageJson.version -cne $version) {
    throw 'Package payload identity does not match release.json.'
}

$runtimeManifestPath = Join-Path $runtimeSource 'runtime-manifest.json'
if ((Get-FileHash -LiteralPath $runtimeManifestPath -Algorithm SHA256).Hash.ToLowerInvariant() -cne
    [string]$release.runtime.manifest_sha256) { throw 'Runtime manifest digest does not match release.json.' }
$runtimeManifest = Get-Content -LiteralPath $runtimeManifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
Assert-ExactProperties -Value $runtimeManifest -Expected @('runtime_manifest_schema_version', 'server_version', 'runtime_identifier', 'entry_point', 'files') -Label 'Runtime manifest'
if ($runtimeManifest.runtime_manifest_schema_version -ne 1 -or
    [string]$runtimeManifest.server_version -cne $version -or
    [string]$runtimeManifest.runtime_identifier -cne 'win-x64' -or
    [string]$runtimeManifest.entry_point -cne 'UnityResDB.Sidecar.exe') {
    throw 'Runtime manifest identity does not match release.json.'
}
Assert-Inventory -Root $runtimeSource -Entries $runtimeManifest.files -Label 'Runtime' -AllowedExtra @('runtime-manifest.json')

$runtimeBase = Join-Path $ProjectRoot 'Library\ResDB\runtime'
$releasesRoot = Join-Path $runtimeBase 'releases'
$destinationParent = Join-Path $releasesRoot $releaseId
$destination = Join-Path $destinationParent 'win-x64'
New-Item -ItemType Directory -Force -Path $releasesRoot | Out-Null
Assert-NoReparsePoint -Path $runtimeBase -Label 'Consumer Runtime root'
Assert-NoReparsePoint -Path $releasesRoot -Label 'Consumer releases root'

$installedRelative = "releases/$releaseId/win-x64"
$ownership = [ordered]@{
    ownership_schema_version = 1
    runtime_directory = $installedRelative
    owner = 'unity-resdb-release-installer'
}
$utf8 = [Text.UTF8Encoding]::new($false)
$ownershipBytes = $utf8.GetBytes((ConvertTo-Json $ownership -Depth 3) + "`n")

if (Test-Path -LiteralPath $destination) {
    Assert-NoReparsePoint -Path $destination -Label 'Existing Runtime target'
    Assert-Inventory -Root $destination -Entries $runtimeManifest.files -Label 'Existing Runtime' `
        -AllowedExtra @('runtime-manifest.json', '.runtime-ownership.json')
    $installedManifestHash = (Get-FileHash -LiteralPath (Join-Path $destination 'runtime-manifest.json') -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($installedManifestHash -cne [string]$release.runtime.manifest_sha256) {
        throw 'Existing Runtime target conflicts with this release.'
    }
} else {
    if (Test-Path -LiteralPath $destinationParent) {
        Assert-NoReparsePoint -Path $destinationParent -Label 'Runtime release parent'
        if (@(Get-ChildItem -LiteralPath $destinationParent -Force).Count -ne 0) {
            throw 'Runtime release target parent already contains conflicting content.'
        }
    } else { New-Item -ItemType Directory -Path $destinationParent | Out-Null }
    $staging = Join-Path $destinationParent ('.install-' + [Guid]::NewGuid().ToString('N'))
    try {
        New-Item -ItemType Directory -Path $staging | Out-Null
        Copy-Item -Path (Join-Path $runtimeSource '*') -Destination $staging -Recurse -Force
        Write-AtomicBytes -Path (Join-Path $staging '.runtime-ownership.json') -Bytes $ownershipBytes
        Assert-Inventory -Root $staging -Entries $runtimeManifest.files -Label 'Staged Runtime' `
            -AllowedExtra @('runtime-manifest.json', '.runtime-ownership.json')
        if ((Get-FileHash -LiteralPath (Join-Path $staging 'runtime-manifest.json') -Algorithm SHA256).Hash.ToLowerInvariant() -cne
            [string]$release.runtime.manifest_sha256) { throw 'Staged Runtime manifest changed during copy.' }
        [IO.Directory]::Move($staging, $destination)
    } finally {
        if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
    }
}

$launcherSource = Join-Path $PSScriptRoot 'Start-UnityResDBMcp.ps1'
if (-not (Test-Path -LiteralPath $launcherSource -PathType Leaf)) { throw 'Packaged launcher is missing.' }
Write-AtomicBytes -Path (Join-Path $runtimeBase 'Start-UnityResDBMcp.ps1') -Bytes ([IO.File]::ReadAllBytes($launcherSource))

if ($Activate) {
    $active = [ordered]@{
        active_runtime_schema_version = 1
        server_version = $version
        runtime_identifier = 'win-x64'
        runtime_directory = $installedRelative
        manifest_file = 'runtime-manifest.json'
        manifest_sha256 = [string]$release.runtime.manifest_sha256
    }
    Write-AtomicBytes -Path (Join-Path $runtimeBase 'active-runtime.json') `
        -Bytes $utf8.GetBytes((ConvertTo-Json $active -Depth 3) + "`n")
}

Write-Output $destination
