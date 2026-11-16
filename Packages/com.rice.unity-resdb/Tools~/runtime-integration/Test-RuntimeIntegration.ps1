param(
    [Parameter(Mandatory=$true)][string] $ReleaseRoot,
    [Parameter(Mandatory=$true)][string] $SourcePackageRoot,
    [Parameter(Mandatory=$true)][string] $UnityDataRoot,
    [Parameter(Mandatory=$true)][string] $DotNet,
    [Parameter(Mandatory=$true)][string] $Csc,
    [Parameter(Mandatory=$true)][string] $NetReferenceRoot,
    [Parameter(Mandatory=$true)][string] $Python,
    [Parameter(Mandatory=$true)][string] $OutputRoot
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../common/ToolchainEnvironment.Common.ps1')
$ReleaseRoot = (Resolve-Path -LiteralPath $ReleaseRoot).Path
$SourcePackageRoot = (Resolve-Path -LiteralPath $SourcePackageRoot).Path
$UnityDataRoot = (Resolve-Path -LiteralPath $UnityDataRoot).Path
$OutputRoot = [IO.Path]::GetFullPath($OutputRoot)
if (Test-Path -LiteralPath $OutputRoot) { throw 'Use a new output directory; existing evidence is never overwritten.' }
$null = New-Item -ItemType Directory -Path $OutputRoot
$package = Join-Path $ReleaseRoot 'package/com.rice.unity-resdb'
$runtime = Join-Path $ReleaseRoot 'runtime/win-x64'
$managed = Join-Path $UnityDataRoot 'Managed'
$mono = Join-Path $UnityDataRoot 'MonoBleedingEdge/bin/mono.exe'
$editor = Join-Path $OutputRoot 'Packaged.Editor.dll'
$monoHost = Join-Path $OutputRoot 'Mono.IntegrationHost.exe'
$netHost = Join-Path $OutputRoot 'DotNet.IntegrationHost.dll'
$service = Join-Path $runtime 'UnityResDB.ProjectService.Poc.dll'
$manifest = Get-Content -LiteralPath (Join-Path $ReleaseRoot 'release.json') -Raw | ConvertFrom-Json
$inventory = @()
foreach ($section in @('package', 'runtime')) {
    $base = Join-Path $ReleaseRoot $manifest.$section.root
    $files = if ($section -eq 'package') { $manifest.package.files } else {
        $runtimeManifest = Join-Path $base $manifest.runtime.manifest_file
        if ((Get-FileHash -LiteralPath $runtimeManifest).Hash.ToLowerInvariant() -cne $manifest.runtime.manifest_sha256) { throw 'Runtime manifest hash mismatch' }
        (Get-Content -LiteralPath $runtimeManifest -Raw | ConvertFrom-Json).files
    }
    foreach ($file in $files) {
        $path = Join-Path $base $file.path
        if ((Get-Item -LiteralPath $path).Length -ne $file.length -or (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() -cne $file.sha256) { throw "Candidate inventory mismatch: $path" }
        $inventory += [ordered]@{section=$section; path=$file.path; sha256=$file.sha256}
    }
    $expected = @($files | ForEach-Object { $_.path.Replace('\','/') })
    if ($section -eq 'runtime') { $expected += $manifest.runtime.manifest_file }
    $actual = @(Get-ChildItem -LiteralPath $base -File -Recurse | ForEach-Object { [IO.Path]::GetRelativePath($base, $_.FullName).Replace('\','/') })
    if (@(Compare-Object ($expected | Sort-Object) ($actual | Sort-Object)).Count -ne 0) { throw "Candidate file set mismatch: $section" }
}
$sourceFiles = @(Get-ChildItem -LiteralPath (Join-Path $package 'Editor') -Filter '*.cs' -Recurse | Sort-Object FullName)
$sourceEditor = @(Get-ChildItem -LiteralPath (Join-Path $SourcePackageRoot 'Editor') -File -Recurse)
$packagedEditor = @(Get-ChildItem -LiteralPath (Join-Path $package 'Editor') -File -Recurse)
if ($sourceEditor.Count -ne $packagedEditor.Count) { throw 'Source/package Editor file count differs' }
foreach ($file in $sourceEditor) {
    $relative = [IO.Path]::GetRelativePath($SourcePackageRoot, $file.FullName)
    if ((Get-FileHash -LiteralPath $file.FullName).Hash -cne (Get-FileHash -LiteralPath (Join-Path $package $relative)).Hash) { throw "Source/package Editor mismatch: $relative" }
}
$refs = @(Get-ChildItem -LiteralPath (Join-Path $UnityDataRoot 'UnityReferenceAssemblies/unity-4.8-api') -Filter '*.dll' -Recurse)
$unityRefs = @(Get-ChildItem -LiteralPath $managed -Filter 'Unity*.dll') + @(Get-ChildItem -LiteralPath (Join-Path $managed 'UnityEngine') -Filter '*.dll')
$compileRefs = @($refs) + @($unityRefs)
$netRefs = @(Get-ChildItem -LiteralPath $NetReferenceRoot -Filter '*.dll')
$binding = [ordered]@{
    release_manifest_sha256=(Get-FileHash -LiteralPath (Join-Path $ReleaseRoot 'release.json')).Hash.ToLowerInvariant()
    release_id=$manifest.release_id; release_root=$ReleaseRoot; unity_data_root=$UnityDataRoot; source_package_root=$SourcePackageRoot; source_editor_matches=$true
    mono=$mono; dotnet=$DotNet; csc=$Csc; net_reference_root=$NetReferenceRoot
    inputs=@(@($sourceFiles) + @($sourceEditor) + @($compileRefs) + @($netRefs) + @(Get-Item -LiteralPath $Csc) + @(Get-Item -LiteralPath $mono) + @(Get-Item -LiteralPath $DotNet) + @(Get-ChildItem -LiteralPath $PSScriptRoot -File) | ForEach-Object { [ordered]@{path=$_.FullName; sha256=(Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant()} })
    candidate_inventory=$inventory
}
$binding | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $OutputRoot 'bindings.json') -Encoding utf8
function Compile([string]$Name, [string[]]$CompilerArgs) {
    $rsp = Join-Path $OutputRoot ($Name + '.rsp')
    $CompilerArgs | Set-Content -LiteralPath $rsp -Encoding utf8
    & $DotNet $Csc "@$rsp" *> (Join-Path $OutputRoot ($Name + '.compile.log'))
    if ($LASTEXITCODE -ne 0) { throw "$Name compilation failed; see preserved compile log." }
}
Invoke-ResDBToolchainEnvironment -EnvironmentVariables @{
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1'; DOTNET_CLI_TELEMETRY_OPTOUT='1'
} -Action {
    & $DotNet --info *> (Join-Path $OutputRoot 'dotnet-info.log')
    if ($LASTEXITCODE -ne 0) { throw 'dotnet info failed' }
    & $mono --version *> (Join-Path $OutputRoot 'mono-version.log')
    if ($LASTEXITCODE -ne 0) { throw 'mono version failed' }
    $referenceArgs = @($compileRefs | ForEach-Object { '-r:"' + $_.FullName + '"' })
    Compile 'editor' (@('-nologo','-nostdlib+','-target:library','-define:UNITY_EDITOR;UNITY_EDITOR_WIN',('-out:"'+$editor+'"')) + $referenceArgs + @($sourceFiles | ForEach-Object {'"'+$_.FullName+'"'}))
    $hostSource = '"' + (Join-Path $PSScriptRoot 'RuntimeIntegrationHost.cs') + '"'
    Compile 'mono-host' (@('-nologo','-nostdlib+','-target:exe',('-out:"'+$monoHost+'"')) + @($refs | ForEach-Object {'-r:"'+$_.FullName+'"'}) + @($hostSource))
    Compile 'dotnet-host' (@('-nologo','-nostdlib+','-target:exe',('-out:"'+$netHost+'"')) + @($netRefs | ForEach-Object {'-r:"'+$_.FullName+'"'}) + @($hostSource))
    @{runtimeOptions=@{tfm='net10.0';framework=@{name='Microsoft.NETCore.App';version='10.0.0'}}} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $OutputRoot 'DotNet.IntegrationHost.runtimeconfig.json') -Encoding utf8
    & $Python (Join-Path $PSScriptRoot 'run.py') --output $OutputRoot --mono $mono --dotnet $DotNet --editor $editor --service $service --managed $managed --mono-host $monoHost --net-host $netHost *> (Join-Path $OutputRoot 'run.log')
    if ($LASTEXITCODE -ne 0) { throw 'Runtime integration failed; see preserved result, response and run logs.' }
}
foreach ($inputFile in $binding.inputs) {
    if ((Get-FileHash -LiteralPath $inputFile.path).Hash.ToLowerInvariant() -cne $inputFile.sha256) { throw "Bound input changed during validation: $($inputFile.path)" }
}
[ordered]@{
    input_binding_unchanged=$true; toolchain_persistent_environment_unchanged=$true
    outputs=@($editor,$monoHost,$netHost,$service | ForEach-Object { [ordered]@{path=$_;sha256=(Get-FileHash -LiteralPath $_).Hash.ToLowerInvariant()} })
} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $OutputRoot 'closure.json') -Encoding utf8
Get-Content -LiteralPath (Join-Path $OutputRoot 'result.json') -Raw
