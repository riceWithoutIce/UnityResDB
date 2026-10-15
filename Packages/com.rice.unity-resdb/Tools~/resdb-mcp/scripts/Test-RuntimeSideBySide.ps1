[CmdletBinding()]
param([switch] $Diagnostic)

Set-StrictMode -Version Latest

[Console]::Error.WriteLine(
    'Test-RuntimeSideBySide.ps1 is retired. Use Test-LocalRelease.ps1; for the bounded replacement recheck use -RetirementOnly -ExistingReleaseRoot <release>.')
exit 64
