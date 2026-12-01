#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$PackageDirectory, [string]$SourceDirectory, [string]$ManifestPath, [string]$PrivateIdentifiersFile)

$ErrorActionPreference = 'Stop'
$resDbRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Common.ps1')
$settings = Read-ResDbJson (Join-Path $PSScriptRoot 'BuildSettings.json')
$whitelist = Read-ResDbJson (Join-Path $PSScriptRoot 'PackageFiles.json')
$PackageDirectory = Get-ResDbOutputPath $PackageDirectory $resDbRoot
$package = Read-ResDbJson (Join-Path $PackageDirectory 'package.json')
if ($package.name -ne 'com.ricewithoutice.resdb' -or $package.author.name -ne 'ricewithoutice') {
    throw 'Unexpected ResDB package identity or author.'
}
$assembly = Read-ResDbJson (Join-Path $PackageDirectory 'Editor/RiceWithoutIce.ResDb.Editor.asmdef')
if ($assembly.name -ne 'RiceWithoutIce.ResDb.Editor' -or $assembly.rootNamespace -ne 'RiceWithoutIce.ResDb' -or @($assembly.includePlatforms).Count -ne 1 -or
    $assembly.includePlatforms[0] -ne 'Editor' -or -not $assembly.overrideReferences) {
    throw 'The candidate must have an isolated Editor-only assembly.'
}
$mcpDependenciesPath = Join-Path $resDbRoot 'Build~/McpDependencies.json'
$mcpDependencies = Read-ResDbJson $mcpDependenciesPath
$mcpFiles = @($mcpDependencies.files)
$expectedMcpNames = @($mcpFiles | ForEach-Object { [IO.Path]::GetFileName($_.file) } | Sort-Object)
$actualMcpNames = @($assembly.precompiledReferences | Sort-Object)
if (($actualMcpNames -join "`n") -ne ($expectedMcpNames -join "`n")) { throw 'MCP SDK precompiled references do not match the pinned dependency manifest.' }
if (@($package.dependencies.PSObject.Properties).Count -ne 0) { throw 'Unexpected package dependency.' }
$sqlite = Join-Path $PackageDirectory $settings.sqliteFile
if ((Get-FileHash -LiteralPath $sqlite -Algorithm SHA256).Hash -ne $settings.sqliteSha256) { throw 'SQLite identity mismatch.' }
$pluginMeta = [IO.File]::ReadAllText("$sqlite.meta")
if ($pluginMeta -notmatch 'PluginImporter:' -or $pluginMeta -notmatch 'OS: Windows' -or $pluginMeta -notmatch 'CPU: x86_64' -or
    $pluginMeta -notmatch '(?s)Any:\s*second:\s*enabled: 0' -or $pluginMeta -notmatch '(?s)Editor: Editor\s*second:\s*enabled: 1') {
    throw 'SQLite plugin metadata is missing Windows x64 Editor settings.'
}
$runtime = Join-Path $PackageDirectory 'Tools~/Scanner/Windows/x64'
$config = Read-ResDbJson (Join-Path $runtime 'ResDb.Scanner.runtimeconfig.json')
if ($config.runtimeOptions.framework -or $config.runtimeOptions.includedFrameworks[0].version -ne $settings.runtimeVersion) {
    throw 'Runtime is not the pinned self-contained deployment.'
}
$runtimeManifest = Read-ResDbJson (Join-Path $runtime 'runtime-manifest.json')
$allowed = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($entry in $whitelist.packageFiles) {
    [void]$allowed.Add($entry)
    [void]$allowed.Add("$entry.meta")
}
foreach ($dependency in $mcpFiles) {
    $path = Join-Path $PackageDirectory $dependency.file
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "MCP dependency is missing: $($dependency.file)" }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $dependency.sha256) { throw "MCP dependency hash mismatch: $($dependency.file)" }
    $meta = [IO.File]::ReadAllText("$path.meta")
    if ($meta -notmatch 'PluginImporter:' -or $meta -notmatch 'isExplicitlyReferenced: 1' -or $meta -notmatch 'OS: Windows' -or
        $meta -notmatch '(?s)Any:\s*second:\s*enabled: 0' -or $meta -notmatch '(?s)Editor: Editor\s*second:\s*enabled: 1') {
        throw "MCP dependency must be explicitly referenced and Windows Editor-only: $($dependency.file)"
    }
    $license = Join-Path $PackageDirectory $dependency.licenseFile
    if (-not (Test-Path -LiteralPath $license) -or (Get-FileHash -LiteralPath $license -Algorithm SHA256).Hash -ne $dependency.licenseSha256) {
        throw "MCP dependency license mismatch: $($dependency.file)"
    }
    foreach ($notice in $dependency.notices) {
        $noticePath = Join-Path $PackageDirectory $notice.file
        if (-not (Test-Path -LiteralPath $noticePath) -or (Get-FileHash -LiteralPath $noticePath -Algorithm SHA256).Hash -ne $notice.sha256) {
            throw "MCP dependency notice mismatch: $($dependency.file)"
        }
    }
}
foreach ($entry in $runtimeManifest.files) {
    [void]$allowed.Add("Tools~/Scanner/Windows/x64/$($entry.path)")
}
foreach ($entry in @('Tools~/Scanner/Windows/x64/runtime-manifest.json')) {
    [void]$allowed.Add($entry)
}
$findings = [Collections.Generic.List[string]]::new()
$manifest = @(Get-ResDbFileManifest $PackageDirectory)
# Project-specific identifiers are optional local input and never enter either distribution.
$identifiers = @()
if ($PrivateIdentifiersFile) { $identifiers = @(Read-ResDbJson $PrivateIdentifiersFile) }
$forbidden = if ($identifiers.Count -gt 0) {
    '(?i)(?<![A-Za-z0-9_])(?:' + (($identifiers | ForEach-Object { [regex]::Escape($_) }) -join '|') + ')(?![A-Za-z0-9_])'
} else { $null }
$modulePath = [IO.Path]::GetFullPath($resDbRoot)
$entries = @(foreach ($entry in $manifest) { [pscustomobject]@{ entry = $entry; root = $PackageDirectory; source = $false } })
if ($SourceDirectory) {
    $SourceDirectory = Get-ResDbOutputPath $SourceDirectory $resDbRoot
    $sourceAllowed = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($relative in @($whitelist.packageFiles) + @($whitelist.sourceOnlyFiles)) {
        [void]$sourceAllowed.Add($relative)
        [void]$sourceAllowed.Add("$relative.meta")
    }
    foreach ($entry in Get-ResDbFileManifest $SourceDirectory) {
        if (-not $sourceAllowed.Contains($entry.path)) { $findings.Add("Source not in whitelist: $($entry.path)") }
        $entries += [pscustomobject]@{ entry = $entry; root = $SourceDirectory; source = $true }
    }
}
foreach ($item in $entries) {
    $entry = $item.entry
    if (-not $item.source -and -not $allowed.Contains($entry.path)) { $findings.Add("Not in whitelist: $($entry.path)") }
    if (($forbidden -and $entry.path -match $forbidden) -or $entry.path -match '(?i)(^|/)(Temp~|Library|BuildSessions|MetaCache|ProjectIntegration)(/|$)|\.pdb$|\.sqlite$') {
        $findings.Add("Internal/generated file: $($entry.path)")
    }
    $path = Join-Path $item.root $entry.path
    $extension = [IO.Path]::GetExtension($path)
    if ($extension -in @('.dll', '.exe')) {
        # Apply the same literal identifier/word-boundary rules as text files.
        # UTF-16LE strings can start at either byte alignment in a binary.
        $bytes = [IO.File]::ReadAllBytes($path)
        $hasIdentifier = $false
        $hasBuildPath = $false
        foreach ($view in @(
            @{ encoding = [Text.Encoding]::UTF8; offset = 0 },
            @{ encoding = [Text.Encoding]::Unicode; offset = 0 },
            @{ encoding = [Text.Encoding]::Unicode; offset = 1 }
        )) {
            if ($bytes.Length -le $view.offset) { continue }
            $content = $view.encoding.GetString($bytes, $view.offset, $bytes.Length - $view.offset)
            if ($forbidden -and $content -match $forbidden) { $hasIdentifier = $true }
            foreach ($privatePath in @($modulePath, $modulePath.Replace('\', '/'))) {
                if ($content.Contains($privatePath, [StringComparison]::OrdinalIgnoreCase)) { $hasBuildPath = $true }
            }
        }
        if ($hasIdentifier) { $findings.Add("Project identifier in binary: $($entry.path)") }
        if ($hasBuildPath) { $findings.Add("Build path in binary: $($entry.path)") }
        $content = $null
        $bytes = $null
        continue
    }
    $content = [IO.File]::ReadAllText($path)
    if ($forbidden -and $content -match $forbidden) { $findings.Add("Project identifier in content: $($entry.path)") }
    # Require real path segments; escaped regular expressions and the generic device prefix are not machine paths.
    if ($content -match '(?i)(?<![A-Za-z0-9])[A-Z]:(?:\\{1,2}|/)[A-Za-z0-9_ .-]+(?:\\{1,2}|/)|\\\\(?:\\\\)?[A-Za-z0-9][A-Za-z0-9._-]+\\{1,2}[A-Za-z0-9._-]+') {
        $findings.Add("Machine path in content: $($entry.path)")
    }
    if ($extension -eq '.md') {
        foreach ($link in [regex]::Matches($content, '\]\(([^)]+)\)')) {
            $target = $link.Groups[1].Value
            if ($target -match '^(https?://|#)') { continue }
            $target = ($target -split '#')[0]
            if (-not (Test-Path -LiteralPath (Join-Path (Split-Path $path) $target))) {
                $findings.Add("Missing document link target: $($entry.path)")
            }
        }
    }
}
$recorded = @()
if ($ManifestPath) {
    if (-not (Test-Path -LiteralPath $ManifestPath -PathType Leaf)) { $findings.Add('Distribution manifest is missing.') }
    else {
        $recorded = @(Read-ResDbJson $ManifestPath)
        foreach ($entry in $recorded) {
            $actual = @($manifest | Where-Object path -eq $entry.path)
            if ($actual.Count -ne 1 -or $actual[0].sha256 -ne $entry.sha256) { $findings.Add("File integrity mismatch: $($entry.path)") }
        }
        if ($recorded.Count -ne $manifest.Count) { $findings.Add('Distribution manifest coverage differs from package contents.') }
    }
}
[pscustomobject]@{
    passed = $findings.Count -eq 0
    package = $package.name
    version = $package.version
    fileCount = $manifest.Count
    runtimeVersion = $settings.runtimeVersion
    projectIdentifierRuleCount = $identifiers.Count
    checks = @('whitelist', 'editor-assembly', 'mcp-dependency-identity', 'mcp-editor-importers', 'mcp-licenses-and-notices', 'sqlite-identity', 'self-contained-runtime', 'file-hashes', 'project-identifiers', 'machine-paths', 'document-links')
    findings = @($findings)
}
