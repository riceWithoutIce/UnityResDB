param(
    [Parameter(Mandatory=$true)][string]$ReleaseRoot,
    [Parameter(Mandatory=$true)][string]$SourcePackageRoot,
    [Parameter(Mandatory=$true)][string]$DotNet,
    [Parameter(Mandatory=$true)][string]$Csc,
    [Parameter(Mandatory=$true)][string]$NetReferenceRoot,
    [Parameter(Mandatory=$true)][string]$Python,
    [Parameter(Mandatory=$true)][string]$OutputRoot
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot '../common/ToolchainEnvironment.Common.ps1')
$ReleaseRoot=(Resolve-Path -LiteralPath $ReleaseRoot).Path
$SourcePackageRoot=(Resolve-Path -LiteralPath $SourcePackageRoot).Path
$OutputRoot=[IO.Path]::GetFullPath($OutputRoot)
$repository=[IO.Path]::GetFullPath((Join-Path $SourcePackageRoot '../..'))
$ownedParent=[IO.Path]::GetFullPath((Join-Path $repository '.codex-artifacts'))+[IO.Path]::DirectorySeparatorChar
if(-not $OutputRoot.StartsWith($ownedParent,[StringComparison]::OrdinalIgnoreCase)){throw 'Output must be a new owned child under this repository .codex-artifacts.'}
for($ancestor=[IO.DirectoryInfo]$OutputRoot;$null -ne $ancestor;$ancestor=$ancestor.Parent){
    if($ancestor.Exists -and ($ancestor.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Output ancestry must not traverse a reparse point.'}
}
if(Test-Path -LiteralPath $OutputRoot){throw 'Use a fresh output directory; never overwrite prior evidence.'}
if($OutputRoot.Length -gt 88){throw 'Use a short output root (88 characters maximum) for actual Windows worker paths.'}
$null=New-Item -ItemType Directory -Path $OutputRoot
$releasePath=Join-Path $ReleaseRoot 'release.json'
$release=Get-Content -LiteralPath $releasePath -Raw | ConvertFrom-Json
$package=Join-Path $ReleaseRoot $release.package.root
$runtime=Join-Path $ReleaseRoot $release.runtime.root
$runtimePath=Join-Path $runtime $release.runtime.manifest_file
if((Get-FileHash -LiteralPath $runtimePath).Hash.ToLowerInvariant() -cne $release.runtime.manifest_sha256){throw 'Runtime manifest mismatch'}
$runtimeManifest=Get-Content -LiteralPath $runtimePath -Raw | ConvertFrom-Json
$inputs=@()
foreach($section in @('package','runtime')){
    $base=if($section -eq 'package'){$package}else{$runtime}
    $files=if($section -eq 'package'){$release.package.files}else{$runtimeManifest.files}
    $expected=@($files.path)
    if($section -eq 'runtime'){$expected+=$release.runtime.manifest_file}
    $actual=@(Get-ChildItem -LiteralPath $base -File -Recurse | ForEach-Object{[IO.Path]::GetRelativePath($base,$_.FullName).Replace('\','/')})
    if(@(Compare-Object ($actual|Sort-Object) ($expected|Sort-Object)).Count -ne 0){throw "Candidate file set mismatch: $section"}
    foreach($file in $files){
        $path=Join-Path $base $file.path
        if((Get-Item -LiteralPath $path).Length -ne $file.length -or (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant() -cne $file.sha256){throw "Candidate content mismatch: $path"}
        $inputs+=Get-Item -LiteralPath $path
    }
}
$sourceEditor=@(Get-ChildItem -LiteralPath (Join-Path $SourcePackageRoot 'Editor') -File -Recurse)
$packageEditor=@(Get-ChildItem -LiteralPath (Join-Path $package 'Editor') -File -Recurse)
if($sourceEditor.Count -ne $packageEditor.Count){throw 'Source/package Editor count mismatch'}
foreach($file in $sourceEditor){
    $relative=[IO.Path]::GetRelativePath($SourcePackageRoot,$file.FullName)
    if((Get-FileHash -LiteralPath $file.FullName).Hash -cne (Get-FileHash -LiteralPath (Join-Path $package $relative)).Hash){throw "Editor source mismatch: $relative"}
}
$refs=@(Get-ChildItem -LiteralPath $NetReferenceRoot -Filter '*.dll' -File)
$source=@(Get-ChildItem -LiteralPath (Join-Path $SourcePackageRoot 'Tools~') -Recurse -File | Where-Object{
    $_.Extension -in @('.cs','.csproj','.props','.targets','.json') -and $_.FullName -notmatch '[\\/](bin|obj)[\\/]'
})
$inputs+=@($sourceEditor)+@($source)+@($refs)+@(Get-Item -LiteralPath $DotNet)+@(Get-Item -LiteralPath $Csc)+@(Get-Item -LiteralPath $releasePath)+@(Get-Item -LiteralPath $runtimePath)+@(Get-ChildItem -LiteralPath $PSScriptRoot -File)
$binding=[ordered]@{release_id=$release.release_id;release_manifest_sha256=(Get-FileHash -LiteralPath $releasePath).Hash.ToLowerInvariant();source_editor_matches=$true;
    source_package_root=$SourcePackageRoot;release_root=$ReleaseRoot;source_service_provenance='Actual packaged production DLL embedded portable PDB document SHA256 checksums verified against current authored sources.';
    inputs=@($inputs | Sort-Object FullName -Unique | ForEach-Object{[ordered]@{path=$_.FullName;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant()}})}
$binding|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $OutputRoot 'bindings.json') -Encoding utf8
$hostDll=Join-Path $OutputRoot 'FullQueryHost.dll'
Invoke-ResDBToolchainEnvironment -EnvironmentVariables @{DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1';DOTNET_CLI_TELEMETRY_OPTOUT='1'} -Action {
    & $DotNet --info *> (Join-Path $OutputRoot 'dotnet-info.log')
    if($LASTEXITCODE -ne 0){throw 'dotnet info failed'}
    $compilerArgs=@('-nologo','-nostdlib+','-target:exe',('-out:"'+$hostDll+'"'))+@($refs|ForEach-Object{'-r:"'+$_.FullName+'"'})+@('"'+(Join-Path $PSScriptRoot 'FullQueryHost.cs')+'"')
    $rsp=Join-Path $OutputRoot 'host.rsp';$compilerArgs|Set-Content -LiteralPath $rsp -Encoding utf8
    & $DotNet $Csc "@$rsp" *> (Join-Path $OutputRoot 'host.compile.log')
    if($LASTEXITCODE -ne 0){throw 'External host compile failed; see preserved log'}
    @{runtimeOptions=@{tfm='net10.0';framework=@{name='Microsoft.NETCore.App';version='10.0.0'}}}|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $OutputRoot 'FullQueryHost.runtimeconfig.json') -Encoding utf8
    & $DotNet $hostDll source-closure $runtime $repository *> (Join-Path $OutputRoot 'packaged-source-closure.json')
    if($LASTEXITCODE -ne 0){throw 'Actual packaged embedded-PDB source closure failed; see preserved output'}
    & $Python (Join-Path $PSScriptRoot 'run.py') --output $OutputRoot --dotnet $DotNet --host $hostDll --service (Join-Path $runtime 'UnityResDB.ProjectService.Poc.dll') --sidecar (Join-Path $runtime 'UnityResDB.Sidecar.exe') *> (Join-Path $OutputRoot 'run.log')
    if($LASTEXITCODE -ne 0){throw 'Full/query integration failed; see preserved responses/result/logs'}
}
foreach($inputFile in $binding.inputs){if((Get-FileHash -LiteralPath $inputFile.path).Hash.ToLowerInvariant() -cne $inputFile.sha256){throw "Bound input drift: $($inputFile.path)"}}
[ordered]@{input_binding_unchanged=$true;persistent_environment_unchanged=$true;host_sha256=(Get-FileHash -LiteralPath $hostDll).Hash.ToLowerInvariant()}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $OutputRoot 'closure.json') -Encoding utf8
Get-Content -LiteralPath (Join-Path $OutputRoot 'result.json') -Raw
