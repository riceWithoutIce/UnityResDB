# Unity ResDB Parser Selection POC

This test-only `.NET 10` `win-x64` POC compares YamlDotNet `18.1.0` with an
in-tree, no-new-dependency strict Unity YAML challenger behind a ResDB-owned
normalized event boundary. It is selection evidence, not a production Parser,
Worker, Provider, index, or Package dependency.

## Technology gate

| Gate | Result | Boundary |
| --- | --- | --- |
| Target environment | Pass | Pinned SDK, `net10.0`, `win-x64` |
| Official distribution | Pass | Reviewed NuGet package and upstream release |
| Generated data | Pass | Only the selected project's `Library/ResDB` |
| Ignore/isolation | Pass | Unity project's rooted `/Library/` rule |
| Runtime side effects | Pass by design | No runtime network, credentials, Unity, or AssetDatabase |
| Repeatable setup/removal | Pass | Locked restore and ownership-checked cleanup |
| Integration boundary | Pass | Both candidates implement the same adapter; YamlDotNet types remain isolated |
| Baseline advantage | Evidence required | Numeric budgets remain acceptance inputs |

The strict challenger is intentionally limited to the accepted Unity YAML v1
contract. A passing POC can authorize only the next read-only comparison stage;
it cannot replace the managed baseline or enter production on its own.

## Synthetic discovery

The discovery corpus covers frozen golden and malformed YAML, strict UTF-8 and
input limits, bounded generated Scalar sizes, cancellation, allocation, process
memory, GC/LOH snapshots, process I/O, and deterministic output. Both candidates
parse identical files and must produce identical normalized event digests.
Measurement order alternates by input. Run-specific counts, timings, hashes, and
machine data belong only in the generated report, not in this tracked README.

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

After the synthetic challenger gate passes and the locked manifest has an
independent hash verification, compare both Parsers against every selected
Unity YAML entry without refreshing or expanding the sample:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/parser-selection-poc/scripts/Run-RealSample.ps1' `
  -SourceProjectRoot '<read-only-source-unity-project>' `
  -OutputProjectRoot '<output-unity-project>' `
  -VerifyManifestPath '<output-unity-project>/Library/ResDB/reports/parser-selection-v1/runs/<run-id>/real-sample-manifest.json' `
  -CompareParsers `
  -ComparisonAttemptId '<yyyyMMddTHHmmssfffZ>'
```

Each file/candidate pair runs in an isolated worker with a fixed 30-second
boundary and a 4 GiB private-memory host-protection limit. The latter is a
safety control, not an acceptance budget. Source/meta hashes are checked before
and after parsing. Comparison reports use opaque sample IDs and never persist
the source-project root or source content. A baseline timeout or memory boundary
leaves that sample's semantic equivalence unverified.

When both candidates reach the unchanged timeout on the same Unity scene, the
comparison records one `shared_scene_timeout_boundary`. This is a completed
`valid_degraded` coverage decision, not an exact match or a Parser success. It
stops the challenger because it did not improve the locked boundary; non-scene,
single-candidate, memory, crash, syntax, digest, and stability failures remain
hard stops.

Each comparison creates a new immutable evidence directory at
`runs/<run-id>/comparison-attempts/<library-commit>/<attempt-id>/`. The wrapper
generates the attempt ID when it is omitted and refuses to reuse an existing
attempt or its logs. Earlier run-root comparison reports remain unchanged.

The manifest and detailed verification remain in the selected output project's
ignored `Library/ResDB`. Tracked summaries must not embed consumer asset paths,
GUIDs, hashes, run identifiers, machine identities, or live performance data.
Capture, verification, and comparison do not activate a producer, modify the
source project, or authorize a whole-project run.
