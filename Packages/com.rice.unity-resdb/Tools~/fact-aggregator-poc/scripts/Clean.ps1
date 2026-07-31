[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string] $ProjectRoot,
    [switch] $IncludeReports
)

. (Join-Path $PSScriptRoot 'Aggregator.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-AggregatorProject -ProjectRoot $ProjectRoot
}

$layout = Get-AggregatorLayout
$targets = @($layout.PocRoot)
if ($IncludeReports) {
    $targets += $layout.ReportsRoot
}

foreach ($target in $targets) {
    $safeTarget = Assert-AggregatorOwnedPath -Path $target -AllowRoot
    if ($PSCmdlet.ShouldProcess($safeTarget, 'Remove Fact Aggregator POC data')) {
        Remove-AggregatorOwnedDirectory -Path $safeTarget
    }
}

Write-Host 'Removed only explicitly selected Fact Aggregator POC roots below project Library/ResDB.'
