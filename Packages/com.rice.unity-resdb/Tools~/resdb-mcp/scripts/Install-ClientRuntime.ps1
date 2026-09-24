[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $RuntimeRoot,
    [string] $ProjectRoot,
    [switch] $Activate
)

. (Join-Path $PSScriptRoot 'Toolchain.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ResDBUnityProject -ProjectRoot $ProjectRoot
}

function Write-ResDBAtomicFile {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [Parameter(Mandatory = $true)][byte[]] $Bytes
    )

    $parent = Split-Path -Parent $Path
    New-Item -ItemType Directory -Force -Path $parent | Out-Null
    $temporary = Join-Path $parent ('.' + [System.IO.Path]::GetFileName($Path) +
        '.' + [System.Guid]::NewGuid().ToString('N') + '.tmp')
    $backup = Join-Path $parent ('.' + [System.IO.Path]::GetFileName($Path) +
        '.' + [System.Guid]::NewGuid().ToString('N') + '.bak')
    $stream = $null
    try {
        $stream = [System.IO.FileStream]::new(
            $temporary,
            [System.IO.FileMode]::CreateNew,
            [System.IO.FileAccess]::Write,
            [System.IO.FileShare]::None)
        $stream.Write($Bytes, 0, $Bytes.Length)
        $stream.Flush($true)
        $stream.Dispose()
        $stream = $null

        if (Test-Path -LiteralPath $Path -PathType Leaf) {
            $attributes = [System.IO.File]::GetAttributes($Path)
            if (($attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw "Refusing to replace a reparse-point file: $Path"
            }

            [System.IO.File]::Replace($temporary, $Path, $backup, $true)
            [System.IO.File]::Delete($backup)
        } else {
            [System.IO.File]::Move($temporary, $Path)
        }
    } finally {
        if ($null -ne $stream) {
            $stream.Dispose()
        }
        if (Test-Path -LiteralPath $temporary -PathType Leaf) {
            [System.IO.File]::Delete($temporary)
        }
        if (Test-Path -LiteralPath $backup -PathType Leaf) {
            [System.IO.File]::Delete($backup)
        }
    }
}

function ConvertTo-ResDBRuntimeRelativePath {
    param(
        [Parameter(Mandatory = $true)][string] $Root,
        [Parameter(Mandatory = $true)][string] $Path
    )

    $prefix = $Root.TrimEnd('\', '/') + [System.IO.Path]::DirectorySeparatorChar
    if (-not $Path.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Runtime file escapes the distribution root: $Path"
    }

    return $Path.Substring($prefix.Length).Replace('\', '/')
}

function Assert-ResDBNoReparsePoint {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [Parameter(Mandatory = $true)][string] $Label
    )

    $item = Get-Item -LiteralPath $Path -Force -ErrorAction Stop
    if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "$Label must not be a reparse point."
    }
}

function Write-ResDBRuntimeOwnershipMarker {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [Parameter(Mandatory = $true)][string] $RuntimeDirectory
    )

    $marker = [ordered]@{
        ownership_schema_version = 1
        runtime_directory = $RuntimeDirectory
        owner = 'unity-resdb-publisher'
    }
    $bytes = [System.Text.UTF8Encoding]::new($false).GetBytes(
        (ConvertTo-Json $marker -Depth 3) + "`n")
    Write-ResDBAtomicFile -Path $Path -Bytes $bytes
}

$RuntimeRoot = Assert-ResDBGeneratedPath -Path $RuntimeRoot
$runtimeBase = Assert-ResDBGeneratedPath -Path (
    (Join-Path $script:ResDBGeneratedRoot 'runtime'))
$runtimePrefix = $runtimeBase.TrimEnd('\', '/') + [System.IO.Path]::DirectorySeparatorChar
if (-not $RuntimeRoot.StartsWith(
    $runtimePrefix,
    [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Runtime distribution is not below Library/ResDB/runtime: $RuntimeRoot"
}
if (-not (Test-Path -LiteralPath $RuntimeRoot -PathType Container)) {
    throw "Runtime distribution is missing: $RuntimeRoot"
}

$runtimeDirectory = $RuntimeRoot.Substring($runtimePrefix.Length).Replace('\', '/')
if ($runtimeDirectory -notmatch '^releases/[A-Za-z0-9][A-Za-z0-9-]*/') {
    throw "Runtime distribution must use an immutable release directory: $runtimeDirectory"
}
Assert-ResDBNoReparsePoint -Path $RuntimeRoot -Label 'Runtime distribution'
Write-ResDBRuntimeOwnershipMarker `
    -Path (Join-Path $RuntimeRoot '.runtime-ownership.json') `
    -RuntimeDirectory $runtimeDirectory

$manifestName = 'runtime-manifest.json'
$serverVersion = '0.3.0-preview.1'
$manifestPath = Join-Path $RuntimeRoot $manifestName
$runtimeFiles = @(
    Get-ChildItem -LiteralPath $RuntimeRoot -Recurse -File -Force |
        Where-Object {
            -not [string]::Equals(
                $_.FullName,
                $manifestPath,
                [System.StringComparison]::OrdinalIgnoreCase)
        }
)
[string[]] $relativePaths = @($runtimeFiles | ForEach-Object {
    ConvertTo-ResDBRuntimeRelativePath -Root $RuntimeRoot -Path $_.FullName
})
[System.Array]::Sort($relativePaths, [System.StringComparer]::Ordinal)
$files = @(foreach ($relativePath in $relativePaths) {
    $fullPath = Join-Path $RuntimeRoot $relativePath.Replace('/', '\')
    $file = Get-Item -LiteralPath $fullPath -Force
    [ordered]@{
        path = $relativePath
        length = $file.Length
        sha256 = (Get-FileHash -LiteralPath $fullPath -Algorithm SHA256).Hash.ToLowerInvariant()
    }
})
if ($files.Count -eq 0) {
    throw 'Runtime distribution contains no files.'
}
if (@($files | Where-Object { $_.path -eq 'UnityResDB.Sidecar.exe' }).Count -ne 1) {
    throw 'Runtime distribution must contain exactly one UnityResDB.Sidecar.exe entry point.'
}

$manifest = [ordered]@{
    runtime_manifest_schema_version = 1
    server_version = $serverVersion
    runtime_identifier = 'win-x64'
    entry_point = 'UnityResDB.Sidecar.exe'
    files = $files
}
$utf8 = [System.Text.UTF8Encoding]::new($false)
$manifestBytes = $utf8.GetBytes((ConvertTo-Json $manifest -Depth 6) + "`n")
Write-ResDBAtomicFile -Path $manifestPath -Bytes $manifestBytes
$manifestHash = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash.ToLowerInvariant()

$launcherSource = Join-Path $PSScriptRoot 'Start-UnityResDBMcp.ps1'
if (-not (Test-Path -LiteralPath $launcherSource -PathType Leaf)) {
    throw "Tracked client launcher is missing: $launcherSource"
}
$launcherPath = Join-Path $runtimeBase 'Start-UnityResDBMcp.ps1'
Write-ResDBAtomicFile -Path $launcherPath -Bytes ([System.IO.File]::ReadAllBytes($launcherSource))

if ($Activate) {
    & (Join-Path $PSScriptRoot 'Verify-Distribution.ps1') `
        -RuntimeRoot $RuntimeRoot -ProjectRoot $ProjectRoot
    if ($LASTEXITCODE -ne 0) {
        throw "Verify-Distribution.ps1 failed with exit code $LASTEXITCODE."
    }
    $active = [ordered]@{
        active_runtime_schema_version = 1
        server_version = $serverVersion
        runtime_identifier = 'win-x64'
        runtime_directory = $runtimeDirectory
        manifest_file = $manifestName
        manifest_sha256 = $manifestHash
    }
    $activeBytes = $utf8.GetBytes((ConvertTo-Json $active -Depth 3) + "`n")
    Write-ResDBAtomicFile -Path (Join-Path $runtimeBase 'active-runtime.json') -Bytes $activeBytes
}

Write-Host "Installed project-local MCP launcher: $launcherPath"
Write-Host "Runtime manifest SHA-256: $manifestHash"
