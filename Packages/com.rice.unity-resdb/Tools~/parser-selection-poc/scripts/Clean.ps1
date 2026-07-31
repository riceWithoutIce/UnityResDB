[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string] $ProjectRoot,
    [switch] $IncludeReports
)

. (Join-Path $PSScriptRoot 'ParserSelection.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ParserSelectionProject -ProjectRoot $ProjectRoot
}

$layout = Get-ParserSelectionLayout
$targets = @($layout.PocRoot)
if ($IncludeReports) {
    $targets += $layout.ReportsRoot
}

foreach ($target in $targets) {
    $safeTarget = Assert-ParserSelectionOwnedPath -Path $target -AllowRoot
    if ($PSCmdlet.ShouldProcess($safeTarget, 'Remove Parser selection POC data')) {
        Remove-ParserSelectionOwnedDirectory -Path $safeTarget
    }
}

Write-Host 'Removed only explicitly selected Parser POC roots below project Library/ResDB.'
