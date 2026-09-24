[CmdletBinding()]
param(
    [switch] $Offline,
    [string] $ProjectRoot
)

. (Join-Path $PSScriptRoot 'Toolchain.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ResDBUnityProject -ProjectRoot $ProjectRoot
}

$flavor = if ($Offline) { 'offline' } else { 'online' }
& (Join-Path $PSScriptRoot 'Restore.ps1') -Offline:$Offline -ProjectRoot $ProjectRoot
if ($LASTEXITCODE -ne 0) {
    throw "Restore.ps1 failed with exit code $LASTEXITCODE."
}

$state = Initialize-ResDBToolchain -Flavor $flavor
$publishId = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ') + '-' +
    ([Guid]::NewGuid().ToString('N').Substring(0, 12))
$runtimeRelative = if ($Offline) {
    "runtime\releases\$publishId\offline-validation\win-x64"
} else {
    "runtime\releases\$publishId\win-x64"
}
$runtimeRoot = Assert-ResDBGeneratedPath -Path (
    (Join-Path $script:ResDBGeneratedRoot $runtimeRelative))
$releasesRoot = Assert-ResDBGeneratedPath -Path (
    (Join-Path $script:ResDBGeneratedRoot 'runtime\releases'))
$attemptRoot = Assert-ResDBGeneratedPath -Path (Join-Path $releasesRoot $publishId)
if (Test-Path -LiteralPath $runtimeRoot) {
    throw "Generated runtime release path already exists: $runtimeRoot"
}

try {
    New-Item -ItemType Directory -Force -Path $runtimeRoot | Out-Null

    Invoke-ResDBDotNet -Arguments @(
    'publish',
    $script:ResDBSidecarProject,
    '--configuration', 'Release',
    '--runtime', 'win-x64',
    '--self-contained', 'true',
    '--no-restore',
    '--output', $runtimeRoot,
    '-p:PublishSingleFile=false',
    '-p:PublishTrimmed=false',
    '-p:PublishAot=false',
    '-p:PublishReadyToRun=false',
    '-p:ResDBProductionRuntime=true',
    "-p:ResDBArtifactsRoot=$($state.ArtifactsRoot)"
) -ToolchainState $state

    & (Join-Path $PSScriptRoot 'Verify-Distribution.ps1') `
        -RuntimeRoot $runtimeRoot -ProjectRoot $ProjectRoot
    if ($LASTEXITCODE -ne 0) {
        throw "Verify-Distribution.ps1 failed with exit code $LASTEXITCODE."
    }

    & (Join-Path $PSScriptRoot 'Install-ClientRuntime.ps1') `
        -RuntimeRoot $runtimeRoot -ProjectRoot $ProjectRoot -Activate
    if ($LASTEXITCODE -ne 0) {
        throw "Install-ClientRuntime.ps1 failed with exit code $LASTEXITCODE."
    }
} catch {
    $activeUsesAttempt = $false
    $activePath = Join-Path $script:ResDBGeneratedRoot 'runtime\active-runtime.json'
    if (Test-Path -LiteralPath $activePath -PathType Leaf) {
        try {
            $active = Get-Content -LiteralPath $activePath -Raw -Encoding UTF8 | ConvertFrom-Json
            $activeRoot = [System.IO.Path]::GetFullPath((Join-Path (
                Join-Path $script:ResDBGeneratedRoot 'runtime') (
                    ([string]$active.runtime_directory).Replace('/', '\'))))
            $activeUsesAttempt = [string]::Equals(
                $activeRoot,
                $runtimeRoot,
                [System.StringComparison]::OrdinalIgnoreCase)
        } catch {
            $activeUsesAttempt = $true
        }
    }
    if (-not $activeUsesAttempt -and (Test-Path -LiteralPath $runtimeRoot)) {
        Remove-Item -LiteralPath $runtimeRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
    if (-not $activeUsesAttempt) {
        $offlineParent = Join-Path $attemptRoot 'offline-validation'
        if ($Offline -and (Test-Path -LiteralPath $offlineParent -PathType Container)) {
            $offlineItem = Get-Item -LiteralPath $offlineParent -Force
            if (($offlineItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -eq 0 -and
                @(Get-ChildItem -LiteralPath $offlineParent -Force).Count -eq 0) {
                [System.IO.Directory]::Delete($offlineParent, $false)
            }
        }
        if (Test-Path -LiteralPath $attemptRoot -PathType Container) {
            $attemptItem = Get-Item -LiteralPath $attemptRoot -Force
            $expectedAttempt = [System.IO.Path]::GetFullPath((Join-Path $releasesRoot $publishId))
            if ([string]::Equals(
                    $attemptItem.FullName,
                    $expectedAttempt,
                    [System.StringComparison]::OrdinalIgnoreCase) -and
                ($attemptItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -eq 0 -and
                @(Get-ChildItem -LiteralPath $attemptRoot -Force).Count -eq 0) {
                [System.IO.Directory]::Delete($attemptRoot, $false)
            }
        }
    }
    throw
}

Write-Host "Published sidecar: $runtimeRoot"
