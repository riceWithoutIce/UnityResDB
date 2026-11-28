function Read-ResDbJson([string]$Path) {
    [IO.File]::ReadAllText($Path) | ConvertFrom-Json
}

function Write-ResDbJson([string]$Path, $Value) {
    [IO.File]::WriteAllText($Path, ($Value | ConvertTo-Json -Depth 20) + "`n", [Text.UTF8Encoding]::new($false))
}

function Get-ResDbOutputPath([string]$Path, [string]$Root) {
    $full = [IO.Path]::GetFullPath($Path)
    $allowed = [IO.Path]::GetFullPath((Join-Path $Root 'Temp~')).TrimEnd([IO.Path]::DirectorySeparatorChar)
    if (-not $full.StartsWith($allowed + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'Build output must be inside this module''s Temp~ directory.'
    }
    return $full
}

function Get-ResDbFileManifest([string]$Root) {
    foreach ($file in Get-ChildItem -LiteralPath $Root -File -Recurse | Sort-Object FullName) {
        [pscustomobject]@{
            path = [IO.Path]::GetRelativePath($Root, $file.FullName).Replace('\', '/')
            size = $file.Length
            sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        }
    }
}

function Copy-ResDbFile([string]$Root, [string]$Relative, [string]$Destination) {
    if ([IO.Path]::IsPathRooted($Relative) -or $Relative.Replace('\', '/').Split('/') -contains '..') {
        throw 'A distribution entry must be a relative path without traversal.'
    }
    $source = Join-Path $Root $Relative
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw "Required distribution file is missing: $Relative" }
    $target = Join-Path $Destination $Relative
    New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
    Copy-Item -LiteralPath $source -Destination $target
}
