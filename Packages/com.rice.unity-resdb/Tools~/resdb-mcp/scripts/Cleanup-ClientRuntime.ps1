[CmdletBinding()]
param(
    [string] $ProjectRoot
)

. (Join-Path $PSScriptRoot 'Toolchain.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ResDBUnityProject -ProjectRoot $ProjectRoot
}

$runtimeBase = Assert-ResDBGeneratedPath -Path (
    Join-Path $script:ResDBGeneratedRoot 'runtime')
$runtimeBase = [System.IO.Path]::GetFullPath($runtimeBase).TrimEnd('\', '/')

function Test-ResDBReparsePoint {
    param([Parameter(Mandatory = $true)][string] $Path)
    $item = Get-Item -LiteralPath $Path -Force -ErrorAction Stop
    return ($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0
}

function Assert-ResDBExactProperties {
    param($Value, [string[]] $Expected, [string] $Label)
    if ($null -eq $Value -or $null -eq $Value.PSObject) {
        throw "$Label must be a JSON object."
    }
    $actual = @($Value.PSObject.Properties.Name | Sort-Object)
    $expectedSorted = @($Expected | Sort-Object)
    if (@(Compare-Object -ReferenceObject $expectedSorted -DifferenceObject $actual).Count -ne 0) {
        throw "$Label has an unsupported field shape."
    }
}

function Resolve-ResDBCanonicalRuntimeDirectory {
    param([Parameter(Mandatory = $true)][string] $RelativePath)
    if ($RelativePath -notmatch '^releases/[A-Za-z0-9][A-Za-z0-9-]*/(?:offline-validation/)?win-x64$' -or
        $RelativePath.Contains('\')) {
        throw 'Active runtime_directory is not canonical.'
    }
    $fullPath = [System.IO.Path]::GetFullPath((Join-Path $runtimeBase $RelativePath.Replace('/', '\')))
    $prefix = $runtimeBase + [System.IO.Path]::DirectorySeparatorChar
    if (-not $fullPath.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw 'Active runtime_directory escapes the runtime root.'
    }
    $roundTrip = $fullPath.Substring($prefix.Length).Replace('\', '/')
    if ($roundTrip -cne $RelativePath) {
        throw 'Active runtime_directory is not canonical.'
    }
    return $fullPath
}

$activePath = Join-Path $runtimeBase 'active-runtime.json'
$activeDirectory = $null
$activePointerValid = $false
try {
    if (-not (Test-Path -LiteralPath $activePath -PathType Leaf) -or
        (Test-ResDBReparsePoint -Path $activePath)) {
        throw 'Active runtime pointer is missing or is a reparse point.'
    }
    $active = Get-Content -LiteralPath $activePath -Raw -Encoding UTF8 | ConvertFrom-Json
    Assert-ResDBExactProperties -Value $active -Label 'Active runtime pointer' -Expected @(
        'active_runtime_schema_version', 'server_version', 'runtime_identifier',
        'runtime_directory', 'manifest_file', 'manifest_sha256')
    if ($active.active_runtime_schema_version -ne 1 -or
        [string]$active.server_version -cne '0.3.0-preview.1' -or
        [string]$active.runtime_identifier -cne 'win-x64' -or
        [string]$active.manifest_file -cne 'runtime-manifest.json' -or
        [string]$active.manifest_sha256 -cnotmatch '^[0-9a-f]{64}$') {
        throw 'Active runtime pointer identity is invalid.'
    }
    $activeDirectory = [string]$active.runtime_directory
    $activeRuntimeRoot = Resolve-ResDBCanonicalRuntimeDirectory -RelativePath $activeDirectory
    $relativeParts = $activeDirectory.Split('/')
    $ancestry = @(
        (Join-Path $runtimeBase 'releases'),
        (Join-Path (Join-Path $runtimeBase 'releases') $relativeParts[1]))
    if ($relativeParts.Count -eq 4) {
        $ancestry += Join-Path $ancestry[1] 'offline-validation'
    }
    $ancestry += $activeRuntimeRoot
    foreach ($path in $ancestry) {
        if (-not (Test-Path -LiteralPath $path -PathType Container) -or
            (Test-ResDBReparsePoint -Path $path)) {
            throw 'Active runtime ancestry is missing or contains a reparse point.'
        }
    }
    $manifestPath = Join-Path $activeRuntimeRoot 'runtime-manifest.json'
    if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf) -or
        (Test-ResDBReparsePoint -Path $manifestPath)) {
        throw 'Active runtime manifest is missing or is a reparse point.'
    }
    $manifestHash = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($manifestHash -cne [string]$active.manifest_sha256) {
        throw 'Active runtime manifest hash does not match the pointer.'
    }
    $manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
    Assert-ResDBExactProperties -Value $manifest -Label 'Runtime manifest' -Expected @(
        'runtime_manifest_schema_version', 'server_version', 'runtime_identifier',
        'entry_point', 'files')
    if ($manifest.runtime_manifest_schema_version -ne 1 -or
        [string]$manifest.server_version -cne '0.3.0-preview.1' -or
        [string]$manifest.runtime_identifier -cne 'win-x64' -or
        [string]$manifest.entry_point -cne 'UnityResDB.Sidecar.exe' -or
        @($manifest.files).Count -eq 0) {
        throw 'Active runtime manifest identity is invalid.'
    }
    $activePointerValid = $true
} catch {
    $activeDirectory = $null
    $activePointerValid = $false
}

$leasePath = Join-Path $script:ResDBGeneratedRoot 'service\external-v1\service-owner.json'
$leaseStopped = $false
if (Test-Path -LiteralPath $leasePath -PathType Leaf) {
    try {
        $lease = Get-Content -LiteralPath $leasePath -Raw -Encoding UTF8 | ConvertFrom-Json
        $leaseStopped = [string]$lease.leaseState -ceq 'stopped'
    } catch {
        $leaseStopped = $false
    }
}

$processes = $null
try {
    $processes = @(Get-CimInstance Win32_Process -ErrorAction Stop)
} catch {
    $processes = $null
}

$retained = [System.Collections.Generic.List[string]]::new()
$removed = [System.Collections.Generic.List[string]]::new()
$releaseRoot = Join-Path $runtimeBase 'releases'
if (Test-Path -LiteralPath $releaseRoot -PathType Container) {
    if (Test-ResDBReparsePoint -Path $releaseRoot) {
        $retained.Add('releases:reparse-or-unknown')
    } else {
      $candidates = [System.Collections.Generic.List[object]]::new()
      foreach ($releaseId in @(Get-ChildItem -LiteralPath $releaseRoot -Directory -Force)) {
        $releaseRelative = $releaseId.FullName.Substring($runtimeBase.Length + 1).Replace('\', '/')
        if (Test-ResDBReparsePoint -Path $releaseId.FullName) {
            $retained.Add("${releaseRelative}:reparse-or-unknown")
            continue
        }
        $direct = Join-Path $releaseId.FullName 'win-x64'
        if (Test-Path -LiteralPath $direct -PathType Container) {
            $candidates.Add([pscustomobject]@{ Path = $direct; AncestorsSafe = $true })
        }
        $offline = Join-Path $releaseId.FullName 'offline-validation'
        if (Test-Path -LiteralPath $offline -PathType Container) {
            if (Test-ResDBReparsePoint -Path $offline) {
                $retained.Add(($offline.Substring($runtimeBase.Length + 1).Replace('\', '/') + ':reparse-or-unknown'))
            } else {
                $offlineRuntime = Join-Path $offline 'win-x64'
                if (Test-Path -LiteralPath $offlineRuntime -PathType Container) {
                    $candidates.Add([pscustomobject]@{ Path = $offlineRuntime; AncestorsSafe = $true })
                }
            }
        }
      }
      foreach ($candidate in $candidates) {
        $releasePath = [string]$candidate.Path
        $relative = $releasePath.Substring($runtimeBase.Length + 1).Replace('\', '/')
        if (Test-ResDBReparsePoint -Path $releasePath) {
            $retained.Add("${relative}:reparse-or-unknown")
            continue
        }
        if (-not $activePointerValid) {
            $retained.Add("${relative}:active-pointer-invalid")
            continue
        }
        if ($relative -ceq $activeDirectory) {
            $retained.Add("${relative}:active")
            continue
        }

        $markerPath = Join-Path $releasePath '.runtime-ownership.json'
        $owned = $false
        try {
            if ((Test-Path -LiteralPath $markerPath -PathType Leaf) -and
                -not (Test-ResDBReparsePoint -Path $markerPath)) {
                $marker = Get-Content -LiteralPath $markerPath -Raw -Encoding UTF8 | ConvertFrom-Json
                $owned = $marker.ownership_schema_version -eq 1 -and
                    [string]$marker.owner -ceq 'unity-resdb-publisher' -and
                    [string]$marker.runtime_directory -ceq $relative
            }
        } catch {
            $owned = $false
        }
        if (-not $owned -or -not $leaseStopped -or $null -eq $processes) {
            $retained.Add("${relative}:unknown-or-live")
            continue
        }

        $releasePath = [System.IO.Path]::GetFullPath($releasePath)
        $referenced = @($processes | Where-Object {
            $commandLine = [string]$_.CommandLine
            -not [string]::IsNullOrWhiteSpace($commandLine) -and
                $commandLine.IndexOf($releasePath, [System.StringComparison]::OrdinalIgnoreCase) -ge 0
        }).Count -gt 0
        if ($referenced) {
            $retained.Add("${relative}:process-reference")
            continue
        }

        Remove-Item -LiteralPath $releasePath -Recurse -Force
        $removed.Add($relative)
      }
    }
}

[ordered]@{
    schema = 'unity-resdb-runtime-cleanup-v1'
    active_pointer_valid = $activePointerValid
    lease_stopped = $leaseStopped
    removed = @($removed)
    retained = @($retained)
} | ConvertTo-Json -Depth 4
