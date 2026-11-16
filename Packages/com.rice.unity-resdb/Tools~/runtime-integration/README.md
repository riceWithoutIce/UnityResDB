# Standalone Mono / packaged Service integration

`Test-RuntimeIntegration.ps1` is a repeatable Windows offline integration check.
It compiles **every actual packaged Editor C# source**, with the installed Unity
Editor/reference assemblies and `UNITY_EDITOR;UNITY_EDITOR_WIN` (no harness
conditional or Unity stubs). It compiles one small external reflection host for
Unity's bundled Mono and another for .NET. Those processes load the compiled
Editor and the **packaged Service DLL**, respectively. Neither Unity Editor nor
the production Service command is launched. No consumer project is accessed.

Explicit inputs are mandatory. Example from a repository root (substitute local
tool locations and an existing immutable release; use a fresh output each run):

```powershell
& ./Packages/com.rice.unity-resdb/Tools~/runtime-integration/Test-RuntimeIntegration.ps1 `
  -ReleaseRoot ./dist/<release> `
  -SourcePackageRoot ./Packages/com.rice.unity-resdb `
  -UnityDataRoot '<Unity>/Editor/Data' `
  -DotNet '<dotnet>/dotnet.exe' `
  -Csc '<dotnet>/sdk/10.0.300/Roslyn/bincore/csc.dll' `
  -NetReferenceRoot '<dotnet>/packs/Microsoft.NETCore.App.Ref/10.0.8/ref/net10.0' `
  -Python '<python>/python.exe' `
  -OutputRoot ./.codex-artifacts/runtime-integration/<new-run>
```

Requires already installed .NET 10 SDK/runtime, Unity Windows Mono/reference
assemblies, Python 3 standard library, and PowerShell 7. No restore, dependency
installation, package download, registration, or SDK network command is used.
All SDK calls and the test child processes run inside the existing toolchain
environment wrapper. Persistent environment is checked and process overrides
are restored. Invocation must not run concurrently with edits to bound inputs.

The entry verifies the entire release file set/hash inventory and exact source /
packaged Editor match. `bindings.json` binds source, full Editor compiler inputs,
runtime executable/compiler/reference hashes and release inventory. The release
manifest is the immutable Service binary provenance; use the release's build /
source closure evidence when claiming it corresponds to current Service source.
`closure.json` checks bound inputs remained unchanged and hashes outputs.
Runtime versions, real PID/start identities, exact parameter **and return** types
and all decoded responses are retained. `result.json` is PASS only for this
suite; the wrapper must also exit 0 and produce successful closure/cleanup.

The focused matrix exercises actual product internals across real processes:

| Case | Product boundary |
| --- | --- |
| Recovery + admitted callback | Real Service lease/owner, request/grant, Mono commit to new epochs, Service terminal result; live Service `ObservationStore` admission; Mono validates admission and writes target observation; real 5.3s stall inside explicit window; Service consumes callback/admission |
| Wrong identity, unknown/legacy schema | Mutated isolated disk records reach actual Service reader and latch a gap |
| Expired window | Actual short raw-QPC/UTC deadline expires, no admission |
| Wrong callback GUID, replay/result mismatch | No observation for wrong target; consumed admission cannot authorize replay; strict result reader refuses mismatched new identity |
| Sharing/replacement/lock | Other process retains old reader while atomic replace succeeds, deny-delete handle rejects replace, actual queue lock has bounded contention, cancelled snapshot throws |
| Exit, injected error, cancellation, EOF | Owned Service lock and lease released; stopped owner receipt, queue/lease reacquisition, streams/readers and processes closed |

`signatures.json` contains exact constructors/methods for Journal, Recovery,
ObservationStore, ControlStore, ProjectWindow.Enqueue, RequestRecovery, and the
native `MutateMaterialFloat` overload. Reflecting the native adapter checks its
real compiled entry signature; **it does not invoke Unity APIs**. Callback input
is directly submitted to the actual Journal with an isolated GUID resolver.
There is no native Material save, AssetDatabase import callback, Full, database
publication, freshness, performance, live Unity/MCP or ZT acceptance claim.
Healthy terminal snapshots intentionally remain `baseline_required` because no
Full is executed. This suite complements focused adapter/worker controls.

The script owns all isolated fixtures, logs, output binaries and child processes.
Output is retained for diagnosis until explicit replacement/retirement. Existing
output is never overwritten; failed runs are preserved. Child processes are
registered before startup handshakes so failures still reach cleanup. Normal
exit/error/cancel/EOF all execute product `Dispose`; bounded cleanup forcibly
terminates only this runner's still-owned child if necessary and records failure.
Do not use this entry against a real project or as a production test route.
