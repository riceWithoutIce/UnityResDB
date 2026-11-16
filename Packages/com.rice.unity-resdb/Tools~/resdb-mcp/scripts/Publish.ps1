[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $ReleaseId,
    [switch] $Offline,
    [string] $ProjectRoot,
    [string] $WorkRoot
)

. (Join-Path $PSScriptRoot 'Toolchain.Common.ps1')
Assert-ResDBCompatibleHost

if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    throw 'Publish.ps1 no longer installs into a consumer. Publish with -ReleaseId, then run the packaged Tools~/RuntimeInstall/Install-ClientRuntime.ps1.'
}
if ($ReleaseId -cnotmatch '^[A-Za-z0-9][A-Za-z0-9-]{0,63}$') {
    throw 'ReleaseId must contain 1-64 ASCII letters, digits, or hyphens and start with a letter or digit.'
}

function ConvertTo-ReleaseRelativePath {
    param([string] $Root, [string] $Path)
    $prefix = [IO.Path]::GetFullPath($Root).TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
    $full = [IO.Path]::GetFullPath($Path)
    if (-not $full.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Release file escapes its root: $full"
    }
    return $full.Substring($prefix.Length).Replace('\', '/')
}

function Get-ReleaseInventory {
    param([string] $Root)
    [string[]] $paths = @(Get-ChildItem -LiteralPath $Root -Recurse -File -Force | ForEach-Object {
        ConvertTo-ReleaseRelativePath -Root $Root -Path $_.FullName
    })
    [Array]::Sort($paths, [StringComparer]::Ordinal)
    return @(foreach ($relative in $paths) {
        $path = Join-Path $Root $relative.Replace('/', '\')
        $item = Get-Item -LiteralPath $path -Force
        [ordered]@{
            path = $relative
            length = $item.Length
            sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
        }
    })
}

function Write-Utf8Json {
    param([string] $Path, $Value, [int] $Depth = 8)
    [IO.File]::WriteAllText($Path, (ConvertTo-Json $Value -Depth $Depth) + "`n", [Text.UTF8Encoding]::new($false))
}

$packageSource = [IO.Path]::GetFullPath((Join-Path $script:ResDBToolRoot '..\..'))
$packageJson = Get-Content -LiteralPath (Join-Path $packageSource 'package.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$packageName = [string]$packageJson.name
$packageVersion = [string]$packageJson.version
if ($packageName -cne 'com.rice.unity-resdb' -or $packageVersion -cnotmatch '^[0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z.-]+)?$') {
    throw 'package.json has an unsupported package identity.'
}

$releaseDirectoryName = "$packageVersion-$ReleaseId"
$distRoot = Join-Path $script:ResDBRepositoryRoot 'dist'
$releaseRoot = Join-Path $distRoot $releaseDirectoryName
if (Test-Path -LiteralPath $releaseRoot) {
    throw "Completed release already exists and will not be overwritten: $releaseRoot"
}

$workRoot = if ([string]::IsNullOrWhiteSpace($WorkRoot)) {
    Join-Path $script:ResDBRepositoryRoot ('.codex-artifacts\local-release\' + $ReleaseId)
} else {
    $candidateWorkRoot = [IO.Path]::GetFullPath($WorkRoot)
    # Validate the caller-selected root through the existing owned-output guard.
    Set-ResDBGeneratedRoot -GeneratedRoot $candidateWorkRoot
    $candidateWorkRoot
}
$generatedRoot = Join-Path $workRoot 'generated'
$stagingRoot = Join-Path $workRoot ('staging-' + [Guid]::NewGuid().ToString('N'))
$stagedPackage = Join-Path $stagingRoot ('package\' + $packageName)
$stagedRuntime = Join-Path $stagingRoot 'runtime\win-x64'
$attemptCreated = $false
$flavor = if ($Offline) { 'offline' } else { 'online' }

try {
    New-Item -ItemType Directory -Force -Path $stagedPackage, $stagedRuntime | Out-Null
    $attemptCreated = $true
    Set-ResDBGeneratedRoot -GeneratedRoot $generatedRoot

    & (Join-Path $PSScriptRoot 'Restore.ps1') -Offline:$Offline -GeneratedRoot $generatedRoot
    if ($LASTEXITCODE -ne 0) { throw "Restore.ps1 failed with exit code $LASTEXITCODE." }

    $state = Initialize-ResDBToolchain -Flavor $flavor
    Invoke-ResDBDotNet -Arguments @(
        'publish', $script:ResDBSidecarProject,
        '--configuration', 'Release',
        '--runtime', 'win-x64',
        '--self-contained', 'true',
        '--no-restore',
        '--output', $stagedRuntime,
        '-p:PublishSingleFile=false',
        '-p:PublishTrimmed=false',
        '-p:PublishAot=false',
        '-p:PublishReadyToRun=false',
        '-p:ResDBProductionRuntime=true',
        "-p:ResDBArtifactsRoot=$($state.ArtifactsRoot)"
    ) -ToolchainState $state

    Invoke-ResDBIsolatedScript -ScriptPath (Join-Path $PSScriptRoot 'Verify-Distribution.ps1') `
        -Arguments @('-RuntimeRoot', $stagedRuntime, '-ExpectedVersion', $packageVersion)

    foreach ($name in @('package.json', 'package.json.meta', 'README.md', 'README.md.meta',
        'LICENSE.md', 'LICENSE.md.meta', 'CHANGELOG.md', 'CHANGELOG.md.meta', 'Editor.meta')) {
        Copy-Item -LiteralPath (Join-Path $packageSource $name) -Destination $stagedPackage
    }
    Copy-Item -LiteralPath (Join-Path $packageSource 'Editor') -Destination $stagedPackage -Recurse
    if (Test-Path -LiteralPath (Join-Path $packageSource 'Documentation~')) {
        Copy-Item -LiteralPath (Join-Path $packageSource 'Documentation~') -Destination $stagedPackage -Recurse
    }
    $runtimeInstallRoot = Join-Path $stagedPackage 'Tools~\RuntimeInstall'
    New-Item -ItemType Directory -Force -Path $runtimeInstallRoot | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Install-ClientRuntime.ps1') -Destination $runtimeInstallRoot
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Start-UnityResDBMcp.ps1') -Destination $runtimeInstallRoot

    $runtimeFiles = Get-ReleaseInventory -Root $stagedRuntime
    if ($runtimeFiles.Count -eq 0) { throw 'Published Runtime contains no files.' }
    $runtimeManifest = [ordered]@{
        runtime_manifest_schema_version = 1
        server_version = $packageVersion
        runtime_identifier = 'win-x64'
        entry_point = 'UnityResDB.Sidecar.exe'
        files = $runtimeFiles
    }
    $runtimeManifestPath = Join-Path $stagedRuntime 'runtime-manifest.json'
    Write-Utf8Json -Path $runtimeManifestPath -Value $runtimeManifest

    $packageFiles = Get-ReleaseInventory -Root $stagedPackage
    $release = [ordered]@{
        release_manifest_schema_version = 1
        release_id = $ReleaseId
        package = [ordered]@{
            name = $packageName
            version = $packageVersion
            root = "package/$packageName"
            files = $packageFiles
        }
        runtime = [ordered]@{
            version = $packageVersion
            runtime_identifier = 'win-x64'
            root = 'runtime/win-x64'
            manifest_file = 'runtime-manifest.json'
            manifest_sha256 = (Get-FileHash -LiteralPath $runtimeManifestPath -Algorithm SHA256).Hash.ToLowerInvariant()
        }
    }
    Write-Utf8Json -Path (Join-Path $stagingRoot 'release.json') -Value $release -Depth 10

    New-Item -ItemType Directory -Force -Path $distRoot | Out-Null
    [IO.Directory]::Move($stagingRoot, $releaseRoot)
    $attemptCreated = $false
} catch {
    $originalError = $_
    if ($attemptCreated -and (Test-Path -LiteralPath $stagingRoot)) {
        Remove-Item -LiteralPath $stagingRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
    throw $originalError
}

Write-Output $releaseRoot
