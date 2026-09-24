[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $ProjectRoot,
    [switch] $ValidateOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Assert-ResDBExactProperties {
    param(
        [Parameter(Mandatory = $true)] $Value,
        [Parameter(Mandatory = $true)][string[]] $Expected,
        [Parameter(Mandatory = $true)][string] $Label
    )

    if ($null -eq $Value -or $null -eq $Value.PSObject) {
        throw "$Label must be a JSON object."
    }
    $actual = @($Value.PSObject.Properties.Name | Sort-Object)
    $expectedSorted = @($Expected | Sort-Object)
    $difference = @(Compare-Object -ReferenceObject $expectedSorted -DifferenceObject $actual)
    if ($difference.Count -ne 0) {
        throw "$Label has an unsupported field shape."
    }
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

function Resolve-ResDBContainedRelativePath {
    param(
        [Parameter(Mandatory = $true)][string] $Root,
        [Parameter(Mandatory = $true)][string] $RelativePath,
        [Parameter(Mandatory = $true)][string] $Label
    )

    if ([string]::IsNullOrWhiteSpace($RelativePath) -or
        [System.IO.Path]::IsPathRooted($RelativePath)) {
        throw "$Label must be a non-empty relative path."
    }
    $segments = @($RelativePath.Replace('/', '\').Split('\'))
    if ($segments.Count -eq 0 -or @($segments | Where-Object {
        [string]::IsNullOrWhiteSpace($_) -or $_ -eq '.' -or $_ -eq '..' -or $_.Contains(':')
    }).Count -ne 0) {
        throw "$Label contains an invalid path segment."
    }

    $fullRoot = [System.IO.Path]::GetFullPath($Root).TrimEnd('\', '/')
    $fullPath = [System.IO.Path]::GetFullPath((Join-Path $fullRoot ($segments -join '\')))
    $prefix = $fullRoot + [System.IO.Path]::DirectorySeparatorChar
    if (-not $fullPath.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "$Label escapes its project-local root."
    }
    return $fullPath
}

try {
    $serverVersion = '0.3.0-preview.1'
    $projectRoot = [System.IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\', '/')
    foreach ($directory in @('Assets', 'Packages', 'ProjectSettings')) {
        if (-not (Test-Path -LiteralPath (Join-Path $projectRoot $directory) -PathType Container)) {
            throw "ProjectRoot is not a Unity project. Missing: $directory"
        }
    }
    if (-not (Test-Path -LiteralPath (
        Join-Path $projectRoot 'ProjectSettings\UnityResDBSettings.json') -PathType Leaf)) {
        throw 'ProjectRoot is not opted into Unity ResDB.'
    }

    $runtimeBase = Join-Path $projectRoot 'Library\ResDB\runtime'
    if (-not (Test-Path -LiteralPath $runtimeBase -PathType Container)) {
        throw 'Project-local Unity ResDB runtime is missing.'
    }
    Assert-ResDBNoReparsePoint -Path $runtimeBase -Label 'Runtime root'

    $launcherPath = [System.IO.Path]::GetFullPath($MyInvocation.MyCommand.Path)
    $expectedLauncher = [System.IO.Path]::GetFullPath(
        (Join-Path $runtimeBase 'Start-UnityResDBMcp.ps1'))
    if (-not [string]::Equals(
        $launcherPath,
        $expectedLauncher,
        [System.StringComparison]::OrdinalIgnoreCase)) {
        throw 'Launcher must run from the selected project Library/ResDB/runtime directory.'
    }
    Assert-ResDBNoReparsePoint -Path $launcherPath -Label 'Launcher'

    $activePath = Join-Path $runtimeBase 'active-runtime.json'
    if (-not (Test-Path -LiteralPath $activePath -PathType Leaf)) {
        throw 'Project-local active runtime pointer is missing.'
    }
    Assert-ResDBNoReparsePoint -Path $activePath -Label 'Active runtime pointer'
    $active = Get-Content -LiteralPath $activePath -Raw -Encoding UTF8 | ConvertFrom-Json
    Assert-ResDBExactProperties -Value $active -Label 'Active runtime pointer' -Expected @(
        'active_runtime_schema_version',
        'server_version',
        'runtime_identifier',
        'runtime_directory',
        'manifest_file',
        'manifest_sha256')
    if ($active.active_runtime_schema_version -ne 1 -or
        $active.server_version -cne $serverVersion -or
        $active.runtime_identifier -cne 'win-x64' -or
        $active.manifest_file -cne 'runtime-manifest.json' -or
        $active.manifest_sha256 -cnotmatch '^[0-9a-f]{64}$') {
        throw 'Active runtime pointer has an unsupported identity.'
    }

    $distributionRoot = Resolve-ResDBContainedRelativePath -Root $runtimeBase `
        -RelativePath ([string]$active.runtime_directory) -Label 'runtime_directory'
    if (-not (Test-Path -LiteralPath $distributionRoot -PathType Container)) {
        throw 'Selected runtime distribution is missing.'
    }
    Assert-ResDBNoReparsePoint -Path $distributionRoot -Label 'Selected runtime distribution'

    $manifestPath = Resolve-ResDBContainedRelativePath -Root $distributionRoot `
        -RelativePath ([string]$active.manifest_file) -Label 'manifest_file'
    if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
        throw 'Selected runtime manifest is missing.'
    }
    Assert-ResDBNoReparsePoint -Path $manifestPath -Label 'Runtime manifest'
    $manifestHash = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($manifestHash -cne [string]$active.manifest_sha256) {
        throw 'Selected runtime manifest hash does not match the active pointer.'
    }

    $manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
    Assert-ResDBExactProperties -Value $manifest -Label 'Runtime manifest' -Expected @(
        'runtime_manifest_schema_version',
        'server_version',
        'runtime_identifier',
        'entry_point',
        'files')
    if ($manifest.runtime_manifest_schema_version -ne 1 -or
        $manifest.server_version -cne $serverVersion -or
        $manifest.runtime_identifier -cne 'win-x64' -or
        $manifest.entry_point -cne 'UnityResDB.Sidecar.exe') {
        throw 'Runtime manifest has an unsupported identity.'
    }

    $entries = @($manifest.files)
    if ($entries.Count -eq 0) {
        throw 'Runtime manifest contains no files.'
    }
    $manifestFiles = New-Object System.Collections.Generic.List[string]
    $manifestEntries = @{}
    $previous = $null
    foreach ($entry in $entries) {
        Assert-ResDBExactProperties -Value $entry -Label 'Runtime file entry' -Expected @(
            'path', 'length', 'sha256')
        $relative = [string]$entry.path
        if ($null -ne $previous -and [string]::CompareOrdinal($previous, $relative) -ge 0) {
            throw 'Runtime manifest file entries are not unique ordinally sorted paths.'
        }
        $previous = $relative
        if ($entry.length -lt 0 -or [string]$entry.sha256 -cnotmatch '^[0-9a-f]{64}$') {
            throw 'Runtime manifest file entry has invalid metadata.'
        }
        $null = Resolve-ResDBContainedRelativePath -Root $distributionRoot `
            -RelativePath $relative -Label 'Runtime file path'
        $manifestFiles.Add($relative)
        $manifestEntries.Add($relative, $entry)
    }

    if (@($manifestFiles | Where-Object { $_ -ceq 'UnityResDB.Sidecar.exe' }).Count -ne 1) {
        throw 'Runtime manifest must contain exactly one entry point.'
    }

    foreach ($requiredFile in @(
        'UnityResDB.Sidecar.exe',
        'UnityResDB.Sidecar.dll',
        'UnityResDB.Sidecar.deps.json',
        'UnityResDB.Sidecar.runtimeconfig.json',
        'UnityResDB.ProjectService.Poc.dll',
        'UnityResDB.StableReader.Poc.dll',
        'UnityResDB.UnityYamlProvider.Poc.dll',
        'UnityResDB.FactAggregator.Poc.dll',
        'YamlDotNet.dll',
        'coreclr.dll',
        'hostfxr.dll',
        'hostpolicy.dll',
        'e_sqlite3.dll')) {
        if (-not $manifestEntries.ContainsKey($requiredFile)) {
            throw 'Runtime manifest is missing a startup-critical file.'
        }
        $requiredPath = Resolve-ResDBContainedRelativePath -Root $distributionRoot `
            -RelativePath $requiredFile -Label 'Startup-critical runtime file'
        if (-not (Test-Path -LiteralPath $requiredPath -PathType Leaf)) {
            throw 'Runtime distribution is missing a startup-critical file.'
        }
        Assert-ResDBNoReparsePoint -Path $requiredPath -Label 'Startup-critical runtime file'
        $requiredItem = Get-Item -LiteralPath $requiredPath -Force
        if ($requiredItem.Length -ne [long]$manifestEntries[$requiredFile].length) {
            throw 'Startup-critical runtime file length does not match its manifest entry.'
        }
    }

    $executable = Join-Path $distributionRoot 'UnityResDB.Sidecar.exe'
    if ($ValidateOnly) {
        Write-Output $executable
        exit 0
    }
    & $executable 'mcp-bridge' '--project-root' $projectRoot
    exit $LASTEXITCODE
} catch {
    [Console]::Error.WriteLine('Unity ResDB MCP launcher failed: ' + $_.Exception.Message)
    exit 1
}
