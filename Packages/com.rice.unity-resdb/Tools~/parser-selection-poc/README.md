# Unity ResDB Parser Selection POC

This test-only `.NET 10` `win-x64` POC measures YamlDotNet `18.1.0` behind a
ResDB-owned normalized event boundary. It is Project #15 discovery evidence,
not a production Parser, Worker, Provider, index, or Package dependency.

## Technology gate

| Gate | Result | Boundary |
| --- | --- | --- |
| Target environment | Pass | Pinned SDK, `net10.0`, `win-x64` |
| Official distribution | Pass | Reviewed NuGet package and upstream release |
| Generated data | Pass | Only the selected project's `Library/ResDB` |
| Ignore/isolation | Pass | Unity project's rooted `/Library/` rule |
| Runtime side effects | Pass by design | No runtime network, credentials, Unity, or AssetDatabase |
| Repeatable setup/removal | Pass | Locked restore and ownership-checked cleanup |
| Integration boundary | Pass | YamlDotNet types remain inside the adapter |
| Baseline advantage | Evidence required | Numeric budgets remain acceptance inputs |

The alternatives remain the no-new-dependency text baseline, which cannot
provide the accepted YAML structural contract, and the strict Unity Parser in
Project #16, which is considered only when measured evidence triggers it.

## Synthetic discovery

The discovery corpus covers golden and malformed YAML, bounded generated Scalar
sizes, cancellation, allocation, process memory, and deterministic output. A
controlled bad-golden probe must fail closed before large-input measurement.
Run-specific counts, timings, hashes, and machine data belong only in the
generated report, not in this tracked README.

From the repository root:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/parser-selection-poc/scripts/Restore.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Initial
& 'Packages/com.rice.unity-resdb/Tools~/parser-selection-poc/scripts/Run-Discovery.ps1' `
  -ProjectRoot '<output-unity-project>'
```

All NuGet caches, CLI state, temporary files, build output, generated fixtures,
and reports remain below:

```text
<output-unity-project>/Library/ResDB/poc/parser-selection-v1/
<output-unity-project>/Library/ResDB/reports/parser-selection-v1/runs/<run-id>/
```

Cleanup is explicit and exact-path only:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/parser-selection-poc/scripts/Clean.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Confirm
& 'Packages/com.rice.unity-resdb/Tools~/parser-selection-poc/scripts/Clean.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -IncludeReports `
  -Confirm
```

The POC never changes `Assets`, `.meta`, Package or VCS files, user-level NuGet
configuration, Unity state, or the Package version.

## Bounded representative sample

The same isolated executable can create a read-only stratified manifest before
any whole-project build. It selects file-size representatives for
contract-relevant resource classes, then adds bounded YAML Scalar-size and
GUID-token-density strata. The complete required set must fit the hard sample
limit or the run fails.

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/parser-selection-poc/scripts/Run-RealSample.ps1' `
  -SourceProjectRoot '<read-only-source-unity-project>' `
  -OutputProjectRoot '<output-unity-project>'
```

Source and `.meta` SHA-256 values are streamed with before/after length and
timestamp checks; `.meta` is hashed on both sides of capture. After independent
Unity AssetDatabase type inspection, verify every pair without silently
refreshing the manifest:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/parser-selection-poc/scripts/Run-RealSample.ps1' `
  -SourceProjectRoot '<read-only-source-unity-project>' `
  -OutputProjectRoot '<output-unity-project>' `
  -VerifyManifestPath '<output-unity-project>/Library/ResDB/reports/parser-selection-v1/runs/<run-id>/real-sample-manifest.json'
```

The manifest and detailed verification remain in the selected output project's
ignored `Library/ResDB`. Tracked summaries must not embed consumer asset paths,
GUIDs, hashes, run identifiers, machine identities, or live performance data.
Capture and verification do not activate a producer, modify the source project,
or authorize a whole-project run.
