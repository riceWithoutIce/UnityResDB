Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Task-local helpers. Dot-sourcing only defines functions; it never launches SDK.
function Get-ProviderCombinedHash {
    param([Parameter(Mandatory)][string] $Path)
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Get-ProviderCombinedTextHash {
    param([Parameter(Mandatory)][string] $Text)
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData(
        [Text.Encoding]::UTF8.GetBytes($Text))).ToLowerInvariant()
}

function Get-ProviderCombinedRemaining {
    # Monotonic elapsed and the inherited absolute deadline both bound admission.
    return [long][Math]::Min(
        $script:CombinedBudgetMilliseconds - $script:CombinedClock.ElapsedMilliseconds,
        $script:CombinedDeadline - [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds())
}

function Assert-ProviderCombinedBudget {
    if ((Get-ProviderCombinedRemaining) -le 10000) { throw 'combined_budget_expired' }
}

function Get-ProviderCombinedInventory {
    param([Parameter(Mandatory)][string] $Root)
    $null = Assert-ValidationNoReparsePath -Path $Root
    $files = [Collections.Generic.List[object]]::new()
    # Descend explicitly so ignored output roots and reparse points are never followed.
    $pending = [Collections.Generic.Stack[string]]::new()
    $pending.Push($Root)
    while ($pending.Count -gt 0) {
        foreach ($item in Get-ChildItem -LiteralPath $pending.Pop() -Force) {
            if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw 'combined_inventory_reparse_point'
            }
            if ($item.PSIsContainer) {
                if ($item.Name -notin @('bin', 'obj', 'artifacts', '.codex-artifacts', '.git')) {
                    $pending.Push($item.FullName)
                }
            } else {
                $files.Add([pscustomobject]@{
                    path = [IO.Path]::GetRelativePath($Root, $item.FullName).Replace('\', '/')
                    sha256 = Get-ProviderCombinedHash $item.FullName
                })
            }
        }
    }
    return @($files | Sort-Object path -CaseSensitive)
}

function Assert-ProviderCombinedInventory {
    param([Parameter(Mandatory)][string] $Root, [Parameter(Mandatory)][object[]] $Expected)
    $actual = @(Get-ProviderCombinedInventory $Root)
    if (($actual | ConvertTo-Json -Depth 5 -Compress) -cne
        ($Expected | ConvertTo-Json -Depth 5 -Compress)) { throw 'combined_input_drift' }
}

function Invoke-ProviderCombinedDotNet {
    param([Parameter(Mandatory)][string[]] $Arguments,
        [Parameter(Mandatory)][Collections.IDictionary] $EnvironmentVariables,
        [Parameter(Mandatory)][string] $WorkingDirectory,
        [Parameter(Mandatory)][string] $ExpectedSdk)

    Assert-ProviderCombinedBudget
    $root = $EnvironmentVariables['RESDB_COMBINED_COMMAND_ROOT']
    if (-not [IO.Path]::IsPathFullyQualified($root) -or
        -not (Test-ValidationPathEqual -Left $root -Right $script:CombinedCommandRoot) -or
        [long]$EnvironmentVariables['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] -ne $script:CombinedDeadline) {
        throw 'combined_command_guard_missing'
    }
    $null = Assert-ValidationNoReparsePath -Path $root
    foreach ($setting in @{
        DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'; DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
        DOTNET_CLI_TELEMETRY_OPTOUT = '1'; DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
        DOTNET_CLI_UI_LANGUAGE = 'en-US'
    }.GetEnumerator()) {
        if ($EnvironmentVariables[$setting.Key] -cne $setting.Value) { throw 'combined_policy_missing' }
    }
    foreach ($name in @('DOTNET_CLI_HOME', 'NUGET_PACKAGES', 'NUGET_HTTP_CACHE_PATH',
            'NUGET_PLUGINS_CACHE_PATH', 'TEMP', 'TMP', 'TMPDIR')) {
        if (-not (Test-ValidationPathDescendant -Path $EnvironmentVariables[$name] -Root $script:CombinedAttemptRoot)) {
            throw 'combined_isolation_escape'
        }
        $null = Assert-ValidationNoReparsePath -Path $EnvironmentVariables[$name]
    }

    # The existing guard restores process values and compares User/Machine registry state.
    Invoke-ResDBToolchainEnvironment -EnvironmentVariables $EnvironmentVariables -Action {
        foreach ($entry in @(@{ Args = @('--version'); Probe = $true },
                @{ Args = $Arguments; Probe = $false })) {
            Assert-ProviderCombinedBudget
            $script:CombinedCommandNumber++
            $prefix = Join-Path $root ('command-{0:D4}' -f $script:CombinedCommandNumber)
            # Resolve through ProcessStartInfo (no shell/alias). A missing executable
            # is then a recorded launch failure after the durable start receipt.
            $info = [Diagnostics.ProcessStartInfo]::new('dotnet')
            $info.UseShellExecute = $false
            $info.CreateNoWindow = $true
            $info.RedirectStandardOutput = $true
            $info.RedirectStandardError = $true
            $info.WorkingDirectory = $WorkingDirectory
            foreach ($arg in $entry.Args) { $info.ArgumentList.Add([string]$arg) }
            $policy = [ordered]@{}
            foreach ($name in @('DOTNET_ADD_GLOBAL_TOOLS_TO_PATH', 'DOTNET_GENERATE_ASPNET_CERTIFICATE',
                    'DOTNET_CLI_TELEMETRY_OPTOUT', 'DOTNET_CLI_UI_LANGUAGE', 'DOTNET_CLI_HOME',
                    'NUGET_PACKAGES', 'NUGET_HTTP_CACHE_PATH', 'NUGET_PLUGINS_CACHE_PATH', 'TEMP', 'TMP', 'TMPDIR')) {
                $policy[$name] = $info.Environment[$name]
                if ($policy[$name] -cne $EnvironmentVariables[$name]) { throw 'combined_effective_policy_mismatch' }
            }
            $before = Get-ResDBPersistentEnvironmentSnapshot
            Write-ValidationJsonNew -Path ($prefix + '.start.json') -Value ([ordered]@{
                executable = $info.FileName; arguments = @($entry.Args); probe = $entry.Probe
                working_directory = $WorkingDirectory; policy = $policy
                deadline_unix_ms = $script:CombinedDeadline
                parent_elapsed_ms = $script:CombinedClock.ElapsedMilliseconds
                remaining_ms = Get-ProviderCombinedRemaining
                persistent_environment_before_sha256 = Get-ProviderCombinedTextHash $before
            })
            $child = $null; $identity = $null; $failure = $null; $after = $null
            $outFile = $null; $errFile = $null; $outCopy = $null; $errCopy = $null
            $secondary = [Collections.Generic.List[string]]::new()
            $clock = [Diagnostics.Stopwatch]::StartNew()
            try {
                # Validate/create streams before spawn. Each destination is exclusive.
                $outFile = [IO.FileStream]::new($prefix + '.stdout.log', [IO.FileMode]::CreateNew)
                $errFile = [IO.FileStream]::new($prefix + '.stderr.log', [IO.FileMode]::CreateNew)
                $child = [Diagnostics.Process]::Start($info)
                $identity = $child.StartTime.ToUniversalTime().Ticks
                $outCopy = $child.StandardOutput.BaseStream.CopyToAsync($outFile)
                $errCopy = $child.StandardError.BaseStream.CopyToAsync($errFile)
                Write-ValidationJsonNew -Path ($prefix + '.owner.json') -Value @{
                    pid = $child.Id; start_utc_ticks = $identity
                }
                while (-not $child.WaitForExit(50)) {
                    # Let runtime children reach their cooperative stop/join reserve first.
                    if ((Get-ProviderCombinedRemaining) -le 3000) { throw 'combined_command_deadline' }
                }
                $outCopy.GetAwaiter().GetResult(); $errCopy.GetAwaiter().GetResult()
                $outFile.Flush($true); $errFile.Flush($true)
                if ($child.ExitCode -ne 0) { throw "combined_sdk_exit:$($child.ExitCode)" }
            } catch { $failure = $_ }
            finally {
                try {
                    if ($null -ne $child -and -not $child.HasExited) {
                        if ($null -eq $identity -or $child.StartTime.ToUniversalTime().Ticks -ne $identity) {
                            throw 'combined_sdk_identity_unverified_no_kill'
                        }
                        $child.Kill($true)
                        if (-not $child.WaitForExit(5000)) { throw 'combined_sdk_join_failed' }
                    }
                    if ($null -eq $child -or $child.HasExited) {
                        if ($null -ne $outCopy) { $outCopy.GetAwaiter().GetResult() }
                        if ($null -ne $errCopy) { $errCopy.GetAwaiter().GetResult() }
                    }
                } catch { $secondary.Add($_.Exception.Message) }
                foreach ($stream in @($outFile, $errFile)) {
                    if ($null -ne $stream) {
                        try { try { $stream.Flush($true) } finally { $stream.Dispose() } }
                        catch { $secondary.Add($_.Exception.Message) }
                    }
                }
                try {
                    $after = Get-ResDBPersistentEnvironmentSnapshot
                    if ($before -cne $after) { $secondary.Add('combined_persistent_environment_changed') }
                    if ($null -eq $failure -and $secondary.Count -eq 0 -and $entry.Probe -and
                        ([IO.File]::ReadAllText($prefix + '.stdout.log').Trim() -cne $ExpectedSdk)) {
                        throw 'combined_sdk_version_mismatch'
                    }
                } catch {
                    if ($null -eq $failure) { $failure = $_ } else { $secondary.Add($_.Exception.Message) }
                }
                $record = [ordered]@{
                    executable = $info.FileName; arguments = @($entry.Args); probe = $entry.Probe
                    pid = $(if ($null -ne $child) { $child.Id } else { $null })
                    start_utc_ticks = $identity
                    exit_code = $(if ($null -ne $child -and $child.HasExited) { $child.ExitCode } else { $null })
                    joined = ($null -eq $child -or $child.HasExited)
                    original_error = $(if ($null -ne $failure) { $failure.Exception.Message } else { $null })
                    secondary_errors = @($secondary); elapsed_ms = $clock.ElapsedMilliseconds
                    parent_elapsed_ms = $script:CombinedClock.ElapsedMilliseconds
                    remaining_ms = Get-ProviderCombinedRemaining; deadline_unix_ms = $script:CombinedDeadline
                    stdout = $prefix + '.stdout.log'; stderr = $prefix + '.stderr.log'
                    persistent_environment_after_sha256 = $(if ($null -ne $after) { Get-ProviderCombinedTextHash $after } else { $null })
                }
                try { Write-ValidationJsonNew -Path ($prefix + '.finish.json') -Value $record }
                catch { if ($null -eq $failure) { $failure = $_ } else { $secondary.Add($_.Exception.Message) } }
                $script:CombinedLastCommand = $record
                if ($null -ne $child) { $child.Dispose() }
            }
            if ($null -ne $failure) {
                if ($secondary.Count -gt 0) { $failure.Exception.Data['combined_secondary_errors'] = $secondary.ToArray() }
                throw $failure
            }
            if ($secondary.Count -gt 0) { throw ('combined_sdk_secondary:' + ($secondary -join ';')) }
        }
    }
}
