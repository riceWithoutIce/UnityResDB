[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string] $ProjectRoot,
    [switch] $IncludeReports
)

. (Join-Path $PSScriptRoot 'Provider.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ProviderProject -ProjectRoot $ProjectRoot
}

$layout = Get-ProviderLayout
$targets = @($layout.PocRoot)
if ($IncludeReports) {
    $targets += $layout.ReportsRoot
}

foreach ($target in $targets) {
    $safeTarget = Assert-ProviderOwnedPath -Path $target -AllowRoot
    if ($PSCmdlet.ShouldProcess($safeTarget, 'Remove Unity YAML Provider POC data')) {
        Remove-ProviderOwnedDirectory -Path $safeTarget
    }
}

Write-Host 'Removed only explicitly selected Unity YAML Provider POC roots below project Library/ResDB.'
