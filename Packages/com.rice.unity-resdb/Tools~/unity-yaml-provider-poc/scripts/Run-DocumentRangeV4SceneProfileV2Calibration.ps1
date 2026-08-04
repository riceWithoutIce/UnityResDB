[CmdletBinding()]
param(
    [string] $ProjectRoot,
    [string] $RunId,
    [ValidateRange(300, 14400)]
    [int] $HardTimeoutSeconds = 7200
)

$arguments = @{
    Suite = 'DocumentRangeV4SceneProfileV2GeneratedCalibration'
    HardTimeoutSeconds = $HardTimeoutSeconds
}
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    $arguments.ProjectRoot = $ProjectRoot
}
if (-not [string]::IsNullOrWhiteSpace($RunId)) {
    $arguments.RunId = $RunId
}

& (Join-Path $PSScriptRoot 'Run-Contract-Tests.ps1') @arguments
