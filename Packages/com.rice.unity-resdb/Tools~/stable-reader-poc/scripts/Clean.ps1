[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string] $ProjectRoot,
    [switch] $IncludeReports
)

. (Join-Path $PSScriptRoot 'StableReader.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-StableReaderProject -ProjectRoot $ProjectRoot
}

$layout = Get-StableReaderLayout
$targets = @($layout.PocRoot)
if ($IncludeReports) {
    $targets += $layout.ReportsRoot
}

foreach ($target in $targets) {
    $safeTarget = Assert-StableReaderOwnedPath -Path $target -AllowRoot
    if ($PSCmdlet.ShouldProcess($safeTarget, 'Remove Stable Reader POC data')) {
        Remove-StableReaderOwnedDirectory -Path $safeTarget
    }
}

Write-Host 'Removed only explicitly selected Stable Reader POC roots below project Library/ResDB.'
