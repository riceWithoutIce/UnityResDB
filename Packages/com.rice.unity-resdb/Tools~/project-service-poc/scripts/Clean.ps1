[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string] $ProjectRoot,
    [switch] $IncludeReports
)

. (Join-Path $PSScriptRoot 'ProjectService.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ProjectServiceProject -ProjectRoot $ProjectRoot
}

$layout = Get-ProjectServiceLayout
$targets = @($layout.PocRoot)
if ($IncludeReports) {
    $targets += $layout.ReportsRoot
}

foreach ($target in $targets) {
    $safeTarget = Assert-ProjectServiceOwnedPath -Path $target -AllowRoot
    if ($PSCmdlet.ShouldProcess($safeTarget, 'Remove Project Service POC data')) {
        Remove-ProjectServiceOwnedDirectory -Path $safeTarget
    }
}

Write-Host 'Removed only selected Project Service POC roots below project Library/ResDB.'
