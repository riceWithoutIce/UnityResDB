[CmdletBinding()]
param()

. (Join-Path $PSScriptRoot 'CapabilityPreflight.Common.ps1')

$script:TotalTests = 0
$script:PassedTests = 0

function Assert-CapabilityEqual {
    param(
        [Parameter(Mandatory = $true)] $Actual,
        [Parameter(Mandatory = $true)] $Expected,
        [Parameter(Mandatory = $true)] [string] $Message
    )

    if ($Actual -ne $Expected) {
        throw "$Message Actual='$Actual'; expected='$Expected'."
    }
}

function Assert-CapabilityTrue {
    param(
        [Parameter(Mandatory = $true)] [bool] $Condition,
        [Parameter(Mandatory = $true)] [string] $Message
    )

    if (-not $Condition) {
        throw $Message
    }
}

function Invoke-CapabilityContractCase {
    param(
        [Parameter(Mandatory = $true)] [string] $Name,
        [Parameter(Mandatory = $true)] [scriptblock] $Case
    )

    $script:TotalTests++
    & $Case
    $script:PassedTests++
    Write-Host "PASS $Name"
}

try {
    Invoke-CapabilityContractCase -Name 'exit-code mapping' -Case {
        Assert-CapabilityEqual `
            -Actual (Get-ResDBCapabilityPreflightExitCode -Status 'PASS') `
            -Expected 0 `
            -Message 'PASS exit code changed.'
        Assert-CapabilityEqual `
            -Actual (Get-ResDBCapabilityPreflightExitCode -Status 'BLOCKED') `
            -Expected 2 `
            -Message 'BLOCKED exit code changed.'
        Assert-CapabilityEqual `
            -Actual (Get-ResDBCapabilityPreflightExitCode -Status 'FAIL') `
            -Expected 1 `
            -Message 'FAIL exit code changed.'
    }

    Invoke-CapabilityContractCase -Name 'successful capabilities clean up' -Case {
        $observedRoot = [pscustomobject]@{ Value = $null }
        $operations = @{
            atomic_replace = {
                param($root)
                $observedRoot.Value = $root
            }.GetNewClosure()
            named_pipe_acl = {
                param($root)
            }.GetNewClosure()
        }
        $result = Invoke-ResDBCapabilityPreflight `
            -Capabilities @('atomic_replace', 'named_pipe_acl', 'atomic_replace') `
            -ProbeOperations $operations
        Assert-CapabilityEqual `
            -Actual $result.Status `
            -Expected 'PASS' `
            -Message 'Successful capability probes did not pass.'
        Assert-CapabilityEqual `
            -Actual $result.Checks.Count `
            -Expected 2 `
            -Message 'Duplicate capabilities were not collapsed.'
        Assert-CapabilityEqual `
            -Actual $result.CleanupStatus `
            -Expected 'PASS' `
            -Message 'Successful capability probes did not clean up.'
        Assert-CapabilityTrue `
            -Condition (-not [string]::IsNullOrWhiteSpace($observedRoot.Value)) `
            -Message 'The probe root was not passed to the operation.'
        Assert-CapabilityTrue `
            -Condition (-not (Test-Path -LiteralPath $observedRoot.Value)) `
            -Message 'The capability probe root was not removed.'
    }

    Invoke-CapabilityContractCase -Name 'cleanup failure fails closed' -Case {
        $observedRoot = [pscustomobject]@{ Value = $null }
        $result = Invoke-ResDBCapabilityPreflight `
            -Capabilities @('atomic_replace') `
            -ProbeOperations @{
                atomic_replace = {
                    param($root)
                    $observedRoot.Value = $root
                }.GetNewClosure()
            } `
            -CleanupOperationForTest {
                param($root)
                Remove-ResDBCapabilityProbeRoot -Path $root
                throw [System.IO.IOException]::new('Injected cleanup failure.')
            }
        $cleanupChecks = @($result.Checks | Where-Object {
                $_.Name -eq 'probe_cleanup'
            })
        Assert-CapabilityEqual `
            -Actual $result.Status `
            -Expected 'FAIL' `
            -Message 'Cleanup failure was incorrectly reported as success.'
        Assert-CapabilityEqual `
            -Actual $result.CleanupStatus `
            -Expected 'FAIL' `
            -Message 'Cleanup failure status changed.'
        Assert-CapabilityEqual `
            -Actual $cleanupChecks.Count `
            -Expected 1 `
            -Message 'Cleanup failure check was not emitted exactly once.'
        Assert-CapabilityEqual `
            -Actual $cleanupChecks[0].Status `
            -Expected 'FAIL' `
            -Message 'Cleanup failure check was incorrectly reported as success.'
        Assert-CapabilityEqual `
            -Actual $cleanupChecks[0].Reason `
            -Expected 'cleanup_failed' `
            -Message 'Cleanup failure reason changed.'
        Assert-CapabilityEqual `
            -Actual (Get-ResDBCapabilityPreflightExitCode -Status $result.Status) `
            -Expected 1 `
            -Message 'Cleanup failure did not use the failure exit code.'
        Assert-CapabilityTrue `
            -Condition (-not [string]::IsNullOrWhiteSpace($observedRoot.Value)) `
            -Message 'Cleanup failure test did not observe a probe root.'
        Assert-CapabilityTrue `
            -Condition (-not (Test-Path -LiteralPath $observedRoot.Value)) `
            -Message 'Injected cleanup failure left the probe root in place.'
    }

    Invoke-CapabilityContractCase -Name 'access denied is blocked' -Case {
        $result = Invoke-ResDBCapabilityPreflight `
            -Capabilities @('atomic_replace') `
            -ProbeOperations @{
                atomic_replace = {
                    param($root)
                    throw [System.UnauthorizedAccessException]::new('denied')
                }
            }
        Assert-CapabilityEqual `
            -Actual $result.Status `
            -Expected 'BLOCKED' `
            -Message 'Access denied was not classified as blocked.'
        Assert-CapabilityEqual `
            -Actual $result.Checks[0].Reason `
            -Expected 'access_denied' `
            -Message 'Access denied reason changed.'
        Assert-CapabilityEqual `
            -Actual (Get-ResDBCapabilityPreflightExitCode -Status $result.Status) `
            -Expected 2 `
            -Message 'Blocked result did not use the blocked exit code.'
    }

    Invoke-CapabilityContractCase -Name 'unsupported platform is blocked' -Case {
        $result = Invoke-ResDBCapabilityPreflight `
            -Capabilities @('named_pipe_acl') `
            -ProbeOperations @{
                named_pipe_acl = {
                    param($root)
                    throw [System.PlatformNotSupportedException]::new('unsupported')
                }
            }
        Assert-CapabilityEqual `
            -Actual $result.Status `
            -Expected 'BLOCKED' `
            -Message 'Unsupported platform was not classified as blocked.'
        Assert-CapabilityEqual `
            -Actual $result.Checks[0].Reason `
            -Expected 'platform_unsupported' `
            -Message 'Unsupported platform reason changed.'
    }

    Invoke-CapabilityContractCase -Name 'unexpected error fails closed' -Case {
        $result = Invoke-ResDBCapabilityPreflight `
            -Capabilities @('atomic_replace') `
            -ProbeOperations @{
                atomic_replace = {
                    param($root)
                    throw [System.InvalidOperationException]::new('unexpected')
                }
            }
        Assert-CapabilityEqual `
            -Actual $result.Status `
            -Expected 'FAIL' `
            -Message 'Unexpected probe errors did not fail closed.'
        Assert-CapabilityEqual `
            -Actual $result.Checks[0].Reason `
            -Expected 'unexpected_error' `
            -Message 'Unexpected error reason changed.'
        Assert-CapabilityEqual `
            -Actual (Get-ResDBCapabilityPreflightExitCode -Status $result.Status) `
            -Expected 1 `
            -Message 'Failed result did not use the failure exit code.'
    }
} catch {
    Write-Error $_
    exit 1
}

Write-Host "Capability preflight contract tests: $script:PassedTests/$script:TotalTests"
