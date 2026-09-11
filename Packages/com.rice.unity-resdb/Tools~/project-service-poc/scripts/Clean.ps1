[CmdletBinding()]
param(
    [string] $ValidationRoot,
    [ValidatePattern('^[a-z0-9][a-z0-9-]{0,63}$')]
    [string] $Suite = 'project-service',
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9._-]{0,79}$')]
    [string] $RunId
)

. (Join-Path $PSScriptRoot 'ProjectService.Common.ps1')
$resolveArguments = @{ RepositoryRoot = $script:ProjectServiceRepositoryRoot }
if ($PSBoundParameters.ContainsKey('ValidationRoot')) {
    $resolveArguments.ValidationRoot = $ValidationRoot
}
$resolution = Resolve-ValidationWorkspaceRoot @resolveArguments
$rootState = Initialize-ValidationWorkspaceRoot -Resolution $resolution
$runPath = Join-Path (Join-Path $rootState.RunsRoot $Suite) $RunId
Remove-ValidationWorkspaceRun `
    -RootState $rootState `
    -RunPath $runPath `
    -Suite $Suite `
    -RunId $RunId `
    -AllowAbandoned
Write-Host 'Owned abandoned validation run removed.'
