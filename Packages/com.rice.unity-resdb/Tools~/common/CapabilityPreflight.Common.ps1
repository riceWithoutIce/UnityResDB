Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:ResDBCapabilityPreflightRevision = 'environment-capability-preflight-v1'
$script:ResDBCapabilityProbePrefix = 'unityresdb-capability-'

function Get-ResDBCapabilityExceptionDetails {
    param(
        [Parameter(Mandatory = $true)]
        [System.Exception] $Exception
    )

    $root = $Exception
    while ($null -ne $root.InnerException -and
        $root.InnerException -is [System.Exception]) {
        $root = $root.InnerException
    }

    $hResult = $root.HResult
    $win32Code = $hResult -band 0xffff
    $status = 'FAIL'
    $reason = 'unexpected_error'
    if ($root -is [System.PlatformNotSupportedException]) {
        $status = 'BLOCKED'
        $reason = 'platform_unsupported'
    } elseif ($root -is [System.UnauthorizedAccessException] -or
        $root -is [System.Security.SecurityException] -or
        ($root -is [System.IO.IOException] -and $win32Code -eq 5)) {
        $status = 'BLOCKED'
        $reason = 'access_denied'
    }

    return [pscustomobject]@{
        Status = $status
        Reason = $reason
        ErrorType = $root.GetType().FullName
        HResult = $hResult
        Win32Code = $win32Code
    }
}

function New-ResDBCapabilityProbeRoot {
    $tempRoot = [System.IO.Path]::GetFullPath(
        [System.IO.Path]::GetTempPath()).TrimEnd('\', '/')
    $probeName = $script:ResDBCapabilityProbePrefix +
        [Guid]::NewGuid().ToString('N')
    $probeRoot = [System.IO.Path]::GetFullPath(
        (Join-Path $tempRoot $probeName)).TrimEnd('\', '/')

    if (Test-Path -LiteralPath $probeRoot) {
        throw [System.IO.IOException]::new('Capability probe root already exists.')
    }

    [System.IO.Directory]::CreateDirectory($probeRoot) | Out-Null
    $item = Get-Item -LiteralPath $probeRoot -Force
    if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw [System.IO.IOException]::new('Capability probe root is a reparse point.')
    }

    return $probeRoot
}

function Remove-ResDBCapabilityProbeRoot {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Path
    )

    if ([string]::IsNullOrWhiteSpace($Path)) {
        throw [System.ArgumentException]::new('Capability probe root is required.')
    }

    $tempRoot = [System.IO.Path]::GetFullPath(
        [System.IO.Path]::GetTempPath()).TrimEnd('\', '/')
    $fullPath = [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
    $separator = [System.IO.Path]::DirectorySeparatorChar
    $expectedPrefix = $tempRoot + $separator
    $leaf = [System.IO.Path]::GetFileName($fullPath)
    if (-not $fullPath.StartsWith(
            $expectedPrefix,
            [System.StringComparison]::OrdinalIgnoreCase) -or
        $leaf -notmatch '^unityresdb-capability-[0-9a-f]{32}$') {
        throw [System.ArgumentException]::new(
            'Capability probe cleanup path is outside the owned temporary root.')
    }

    if (-not (Test-Path -LiteralPath $fullPath)) {
        return
    }

    $rootItem = Get-Item -LiteralPath $fullPath -Force
    if (($rootItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw [System.IO.IOException]::new('Capability probe root became a reparse point.')
    }

    foreach ($entry in @(Get-ChildItem -LiteralPath $fullPath -Force)) {
        if ($entry.PSIsContainer -or
            ($entry.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
            throw [System.IO.IOException]::new(
                'Capability probe cleanup encountered an unexpected directory or reparse point.')
        }

        Remove-Item -LiteralPath $entry.FullName -Force
    }

    Remove-Item -LiteralPath $fullPath -Force
}

function Invoke-ResDBAtomicReplaceCapabilityProbe {
    param(
        [Parameter(Mandatory = $true)]
        [string] $ProbeRoot
    )

    $sourcePath = Join-Path $ProbeRoot 'replace-source.tmp'
    $destinationPath = Join-Path $ProbeRoot 'replace-destination.tmp'
    [System.IO.File]::WriteAllBytes(
        $destinationPath,
        [System.Text.Encoding]::UTF8.GetBytes('destination-v1'))
    [System.IO.File]::WriteAllBytes(
        $sourcePath,
        [System.Text.Encoding]::UTF8.GetBytes('source-v1'))

    $replaceMethod = @([System.IO.File].GetMethods() | Where-Object {
            $_.Name -eq 'Replace' -and $_.GetParameters().Count -eq 3
        })[0]
    if ($null -eq $replaceMethod) {
        throw [System.MissingMethodException]::new(
            'The three-argument atomic replace operation is unavailable.')
    }

    [object[]] $replaceArguments = [string]$sourcePath, [string]$destinationPath, $null
    $replaceMethod.Invoke($null, $replaceArguments) | Out-Null
    if (Test-Path -LiteralPath $sourcePath) {
        throw [System.IO.InvalidDataException]::new(
            'Atomic replace left the source file in place.')
    }

    $actual = [System.IO.File]::ReadAllText($destinationPath)
    if ($actual -ne 'source-v1') {
        throw [System.IO.InvalidDataException]::new(
            'Atomic replace did not publish the expected sentinel.')
    }
}

function Invoke-ResDBNamedPipeAclCapabilityProbe {
    param(
        [Parameter(Mandatory = $true)]
        [string] $ProbeRoot
    )

    # Environment.OSVersion is available in both Windows PowerShell/.NET Framework
    # and modern PowerShell/.NET, while OperatingSystem.IsWindows is not.
    if ([System.Environment]::OSVersion.Platform -ne [System.PlatformID]::Win32NT) {
        throw [System.PlatformNotSupportedException]::new(
            'Named-pipe ACL capability requires Windows.')
    }

    try {
        Add-Type -AssemblyName System.IO.Pipes.AccessControl | Out-Null
    } catch {
        # Windows PowerShell/.NET Framework may not expose the modern ACL
        # assembly. Treat that missing capability as an environment block.
        if ($_.FullyQualifiedErrorId -like 'ASSEMBLY_NOT_FOUND,*') {
            throw [System.PlatformNotSupportedException]::new(
                'Named-pipe ACL capability assembly is unavailable.')
        }

        throw
    }
    $user = [System.Security.Principal.WindowsIdentity]::GetCurrent().User
    if ($null -eq $user) {
        throw [System.InvalidOperationException]::new(
            'The current process has no Windows user SID.')
    }

    $security = [System.IO.Pipes.PipeSecurity]::new()
    $security.SetOwner($user)
    $security.SetAccessRuleProtection($true, $false)
    $security.AddAccessRule([System.IO.Pipes.PipeAccessRule]::new(
            $user,
            [System.IO.Pipes.PipeAccessRights]::FullControl,
            [System.Security.AccessControl.AccessControlType]::Allow))

    $pipeName = $script:ResDBCapabilityProbePrefix +
        [Guid]::NewGuid().ToString('N')
    $pipe = $null
    try {
        $pipe = [System.IO.Pipes.NamedPipeServerStreamAcl]::Create(
            $pipeName,
            [System.IO.Pipes.PipeDirection]::InOut,
            1,
            [System.IO.Pipes.PipeTransmissionMode]::Byte,
            [System.IO.Pipes.PipeOptions]::Asynchronous,
            4096,
            4096,
            $security,
            [System.IO.HandleInheritability]::None,
            [System.IO.Pipes.PipeAccessRights]0)
    } finally {
        if ($null -ne $pipe) {
            $pipe.Dispose()
        }
    }
}

function Invoke-ResDBCapabilityCheck {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Name,
        [Parameter(Mandatory = $true)]
        [scriptblock] $Operation,
        [Parameter(Mandatory = $true)]
        [string] $ProbeRoot
    )

    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    $status = 'PASS'
    $reason = 'none'
    $errorType = $null
    $hResult = $null
    $win32Code = $null
    try {
        $null = & $Operation $ProbeRoot
    } catch {
        $details = Get-ResDBCapabilityExceptionDetails -Exception $_.Exception
        $status = $details.Status
        $reason = $details.Reason
        $errorType = $details.ErrorType
        $hResult = $details.HResult
        $win32Code = $details.Win32Code
    } finally {
        $stopwatch.Stop()
    }

    return [pscustomobject]@{
        Name = $Name
        Status = $status
        Reason = $reason
        ErrorType = $errorType
        HResult = $hResult
        Win32Code = $win32Code
        ElapsedMilliseconds = [int64]$stopwatch.ElapsedMilliseconds
    }
}

function Get-ResDBCapabilityPreflightExitCode {
    param(
        [Parameter(Mandatory = $true)]
        [ValidateSet('PASS', 'BLOCKED', 'FAIL')]
        [string] $Status
    )

    switch ($Status) {
        'PASS' { return 0 }
        'BLOCKED' { return 2 }
        default { return 1 }
    }
}

function Invoke-ResDBCapabilityPreflight {
    param(
        [Parameter(Mandatory = $true)]
        [ValidateSet('atomic_replace', 'named_pipe_acl')]
        [string[]] $Capabilities,
        [hashtable] $ProbeOperations,
        [scriptblock] $CleanupOperationForTest
    )

    $uniqueCapabilities = @($Capabilities | Select-Object -Unique)
    if ($uniqueCapabilities.Count -eq 0) {
        throw [System.ArgumentException]::new(
            'At least one capability is required.')
    }

    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    $checks = [System.Collections.Generic.List[object]]::new()
    $probeRoot = $null
    $cleanupException = $null
    try {
        $probeRoot = New-ResDBCapabilityProbeRoot
        foreach ($capability in $uniqueCapabilities) {
            $operation = $null
            if ($null -ne $ProbeOperations -and
                $ProbeOperations.ContainsKey($capability)) {
                $operation = $ProbeOperations[$capability]
            } elseif ($capability -eq 'atomic_replace') {
                $operation = {
                    param($root)
                    Invoke-ResDBAtomicReplaceCapabilityProbe -ProbeRoot $root
                }
            } elseif ($capability -eq 'named_pipe_acl') {
                $operation = {
                    param($root)
                    Invoke-ResDBNamedPipeAclCapabilityProbe -ProbeRoot $root
                }
            }

            if ($operation -isnot [scriptblock]) {
                throw [System.InvalidOperationException]::new(
                    "No probe operation is available for capability '$capability'.")
            }

            $null = $checks.Add((Invoke-ResDBCapabilityCheck `
                    -Name $capability `
                    -Operation $operation `
                    -ProbeRoot $probeRoot))
        }
    } catch {
        $details = Get-ResDBCapabilityExceptionDetails -Exception $_.Exception
        $null = $checks.Add([pscustomobject]@{
                Name = 'probe_setup'
                Status = $details.Status
                Reason = $details.Reason
                ErrorType = $details.ErrorType
                HResult = $details.HResult
                Win32Code = $details.Win32Code
                ElapsedMilliseconds = [int64]$stopwatch.ElapsedMilliseconds
            })
    } finally {
        if ($null -ne $probeRoot) {
            try {
                if ($null -ne $CleanupOperationForTest) {
                    $null = & $CleanupOperationForTest $probeRoot
                } else {
                    Remove-ResDBCapabilityProbeRoot -Path $probeRoot
                }
            } catch {
                $cleanupException = $_.Exception
            }
        }
    }

    $stopwatch.Stop()
    $cleanupStatus = 'PASS'
    if ($null -ne $cleanupException) {
        $cleanupStatus = 'FAIL'
        $details = Get-ResDBCapabilityExceptionDetails -Exception $cleanupException
        $null = $checks.Add([pscustomobject]@{
                Name = 'probe_cleanup'
                Status = 'FAIL'
                Reason = 'cleanup_failed'
                ErrorType = $details.ErrorType
                HResult = $details.HResult
                Win32Code = $details.Win32Code
                ElapsedMilliseconds = 0
            })
    }

    $status = 'PASS'
    if ($cleanupStatus -eq 'FAIL' -or
        @($checks | Where-Object { $_.Status -eq 'FAIL' }).Count -gt 0) {
        $status = 'FAIL'
    } elseif (@($checks | Where-Object { $_.Status -eq 'BLOCKED' }).Count -gt 0) {
        $status = 'BLOCKED'
    }

    return [pscustomobject]@{
        Revision = $script:ResDBCapabilityPreflightRevision
        Status = $status
        Capabilities = $uniqueCapabilities
        Checks = @($checks)
        CleanupStatus = $cleanupStatus
        ElapsedMilliseconds = [int64]$stopwatch.ElapsedMilliseconds
    }
}
