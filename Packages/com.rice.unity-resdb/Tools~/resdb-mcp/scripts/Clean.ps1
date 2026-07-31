[CmdletBinding()]
param([string] $ProjectRoot)

. (Join-Path $PSScriptRoot 'Toolchain.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ResDBUnityProject -ProjectRoot $ProjectRoot
}

foreach ($relative in @(
    'toolchain',
    'artifacts',
    'runtime\sidecar-7a',
    'runtime\sidecar-c4',
    'runtime\Start-UnityResDBMcp.ps1',
    'runtime\active-runtime.json',
    'index',
    'locks\consumer-writer.lock')) {
    $path = Assert-ResDBGeneratedPath -Path (Join-Path $script:ResDBGeneratedRoot $relative)
    if (Test-Path -LiteralPath $path -PathType Container) {
        Remove-Item -LiteralPath $path -Recurse -Force
    } elseif (Test-Path -LiteralPath $path -PathType Leaf) {
        Remove-Item -LiteralPath $path -Force
    }
}

Write-Host "Removed only sidecar-generated paths under $script:ResDBGeneratedRoot."
