Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Get-ResDBPersistentEnvironmentSnapshot {
    # Compare raw registry values and kinds; do not log credentials or expand PATH.
    $snapshot = [ordered]@{}
    foreach ($scope in @('User', 'Machine')) {
        $key = if ($scope -eq 'User') {
            [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Environment', $false)
        } else {
            [Microsoft.Win32.Registry]::LocalMachine.OpenSubKey(
                'SYSTEM\CurrentControlSet\Control\Session Manager\Environment', $false)
        }
        try {
            $values = [ordered]@{}
            if ($null -ne $key) {
                foreach ($name in @($key.GetValueNames() | Sort-Object -CaseSensitive)) {
                    $values[$name] = [ordered]@{
                        kind = $key.GetValueKind($name).ToString()
                        value = $key.GetValue($name, $null,
                            [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
                    }
                }
            }
            $snapshot[$scope] = $values
        } finally {
            if ($null -ne $key) { $key.Dispose() }
        }
    }
    return ($snapshot | ConvertTo-Json -Depth 8 -Compress)
}

function Invoke-ResDBToolchainEnvironment {
    param(
        [Parameter(Mandatory = $true)][System.Collections.IDictionary] $EnvironmentVariables,
        [Parameter(Mandatory = $true)][scriptblock] $Action
    )

    $before = Get-ResDBPersistentEnvironmentSnapshot
    $effective = [ordered]@{}
    foreach ($name in $EnvironmentVariables.Keys) {
        $effective[$name] = $EnvironmentVariables[$name]
    }
    # SKIP_FIRST_TIME_EXPERIENCE does not suppress SDK global-tools PATH registration.
    # Force this policy even if a caller supplies a different inherited/configured value.
    $effective['DOTNET_ADD_GLOBAL_TOOLS_TO_PATH'] = 'false'
    $previous = @{}
    $failure = $null
    try {
        foreach ($name in $effective.Keys) {
            $previous[$name] = [Environment]::GetEnvironmentVariable(
                $name, [EnvironmentVariableTarget]::Process)
            [Environment]::SetEnvironmentVariable(
                $name, [string]$effective[$name], [EnvironmentVariableTarget]::Process)
        }
        & $Action
    } catch {
        $failure = $_
    } finally {
        foreach ($name in $previous.Keys) {
            # PowerShell converts $null to an empty string for .NET string parameters.
            # Modern .NET distinguishes an empty variable from an absent variable.
            $previousValue = if ($null -eq $previous[$name]) {
                [System.Management.Automation.Language.NullString]::Value
            } else {
                $previous[$name]
            }
            [Environment]::SetEnvironmentVariable(
                $name, $previousValue, [EnvironmentVariableTarget]::Process)
        }
        try {
            if ((Get-ResDBPersistentEnvironmentSnapshot) -cne $before) {
                throw 'resdb_toolchain_persistent_environment_changed'
            }
        } catch {
            if ($null -eq $failure) {
                $failure = $_
            } else {
                $failure.Exception.Data['persistent_environment_error'] = $_.Exception.Message
                Write-Warning ("Toolchain environment verification also failed: " +
                    $_.Exception.Message + '; the initiating error remains authoritative.')
            }
        }
    }
    if ($null -ne $failure) { throw $failure }
}

function Invoke-ResDBIsolatedDotNet {
    param(
        [Parameter(Mandatory = $true)][string[]] $Arguments,
        [Parameter(Mandatory = $true)][System.Collections.IDictionary] $EnvironmentVariables,
        [Parameter(Mandatory = $true)][string] $WorkingDirectory,
        [Parameter(Mandatory = $true)][string] $ExpectedSdk
    )

    Invoke-ResDBToolchainEnvironment -EnvironmentVariables $EnvironmentVariables -Action {
        $pushed = $false
        try {
            Push-Location -LiteralPath $WorkingDirectory
            $pushed = $true
            $actualSdk = (& dotnet --version)
            if ($LASTEXITCODE -ne 0 -or $actualSdk.Trim() -cne $ExpectedSdk) {
                throw "ResDB toolchain requires .NET SDK $ExpectedSdk; selected '$actualSdk'."
            }
            & dotnet @Arguments
            if ($LASTEXITCODE -ne 0) {
                throw "dotnet failed with exit code $LASTEXITCODE."
            }
        } finally {
            if ($pushed) { Pop-Location }
        }
    }
}
