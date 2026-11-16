"""Offline optional-package validation. No installation, network or Unity calls."""
from pathlib import Path
import argparse, hashlib, json, re

def verify():
    package=Path(__file__).resolve().parents[1]
    expected={'package.json','README.md','Editor.meta','package.json.meta','README.md.meta','Tools~/verify_package.py'}
    names=['AutomationContract.cs','AutomationEngine.cs','AutomationFiles.cs','UnityAutomationHost.cs','ResdbAutomationTool.cs','AutomationQueries.cs','FixedCoreQueryHost.cs','RiceWithoutIce.UnityResDB.McpAutomation.Editor.asmdef']
    expected.update('Editor/'+n for n in names)
    expected.update('Editor/'+n+'.meta' for n in names)
    actual={str(p.relative_to(package)).replace('\\','/') for p in package.rglob('*') if p.is_file()}
    if actual!=expected:raise ValueError('inventory differs: '+str(sorted(actual^expected)))
    manifest=json.loads((package/'package.json').read_text())
    if manifest['name']!='com.rice.unity-resdb.mcp-automation' or manifest['dependencies']!={}:raise ValueError('package dependencies/name')
    assembly=json.loads((package/'Editor'/names[-1]).read_text())
    if assembly['references']!=['MCPForUnity.Editor'] or assembly['includePlatforms']!=['Editor'] or assembly['precompiledReferences']!=['Newtonsoft.Json.dll'] or assembly['autoReferenced'] or not assembly['overrideReferences']:raise ValueError('assembly contract')
    guids=[]
    for path in sorted(package.rglob('*.meta')):
        match=re.search(r'^guid: ([0-9a-f]{32})$',path.read_text(),re.M)
        if not match:raise ValueError('invalid meta '+str(path))
        guids.append(match[1])
    if len(set(guids))!=len(guids):raise ValueError('duplicate GUID')
    tool=(package/'Editor/ResdbAutomationTool.cs').read_text()
    for term in ['McpForUnityTool("resdb_automation_v1"','AutoRegister=false','Group="testing"','RequiresPolling=false','public string request_json { get; set; }']:
        if term not in tool:raise ValueError('tool contract '+term)
    sources='\n'.join((package/'Editor'/n).read_text() for n in names if n.endswith('.cs'))
    for term in ['SaveAssets(','.Refresh(','.DeleteAsset(','.SaveAsset','EditorPrefs.','CodeDom','CSharpCodeProvider','Assembly.Load','Process.Start(','.CompileAssembly','Assets/ResdbSmoke','ResdbTest','G:/','F:/']:
        if term in sources:raise ValueError('forbidden source '+term)
    if sources.count('AssetDatabase.CopyAsset(')!=1:raise ValueError('sole effect call')
    for term in ['.Wait(','.Result;','GetAwaiter(', 'UnityResDBProjectWindow','InitializeDefault(', 'UnityResDBExternalQueryRunner']:
        if term in sources:raise ValueError('forbidden blocking/UI/retired seam '+term)
    bridge=(package/'Editor/FixedCoreQueryHost.cs').read_text()
    for term in ['UnityResDBExternalControlStore','UnityResDBExternalProjectConfiguration','UnityResDBFormalBaseQueryRunner','TryReadConfiguration','MatchesProject','RecordSha256','QualifySignaturesOnly']:
        if term not in bridge:raise ValueError('fixed seam missing '+term)
    files=[dict(path=n,sha256=hashlib.sha256((package/n).read_bytes()).hexdigest(),bytes=(package/n).stat().st_size) for n in sorted(actual)]
    return dict(schema='resdb-optional-package-seal-v1',pass_=True,evidence_class='offline_package_inventory_and_source_seal',file_count=len(files),files=files)

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--output',required=True);args=parser.parse_args()
    output=Path(args.output)
    if output.exists():raise FileExistsError(output)
    result=verify();output.write_text(json.dumps(result,indent=2),encoding='utf-8');print('PASS files='+str(result['file_count']))
