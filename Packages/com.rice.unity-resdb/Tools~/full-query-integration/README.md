# Packaged Full and Base query integration

`Test-FullQueryIntegration.ps1` runs the existing immutable production package
against a newly owned generated fixture. It uses an external .NET reflection
host to call the packaged `ProductionManifestScanner`, manifest/request code,
formal query services/codec and opened reader. Each Full runs the real bundled
`UnityResDB.Sidecar.exe worker --mode poc` role in a separate ordinary process.
Production libraries are not rebuilt as a validation harness and acquire no test
commands. The fixture only uses POC output isolation; its request is formal v5,
Full-only, require-complete Material/Animation with parser concurrency one.

From the repository root, supply already installed tools and a fresh short output:

```powershell
& ./Packages/com.rice.unity-resdb/Tools~/full-query-integration/Test-FullQueryIntegration.ps1 `
  -ReleaseRoot ./dist/<immutable-release> `
  -SourcePackageRoot ./Packages/com.rice.unity-resdb `
  -DotNet '<dotnet>/dotnet.exe' `
  -Csc '<dotnet>/sdk/10.0.300/Roslyn/bincore/csc.dll' `
  -NetReferenceRoot '<dotnet>/packs/Microsoft.NETCore.App.Ref/10.0.8/ref/net10.0' `
  -Python '<python>/python.exe' `
  -OutputRoot ./.codex-artifacts/<short-new-run>
```

Requires PowerShell 7, existing .NET 10 SDK/runtime and Python standard library.
No restore, downloads or new dependencies. Every SDK invocation and local test
process is wrapped by the existing toolchain environment guard; process overrides
restore and persistent environment must remain unchanged. Output must be a new
child under this repository's `.codex-artifacts`, with no reparse ancestry and at
most 88 absolute path characters, to avoid long worker paths on Windows.
The runner only touches its own generated fixture and retained evidence. It never
accesses an existing Unity consumer, launches Editor/MCP or installs a package.

The fixed two-resource YAML/meta fixtures and independent oracle reuse TASK-300's
authored semantics: Material shader reference, Animation reference, one null
diagnostic and deferred payload each; an excluded subtree and unsupported source
exercise exact coverage. Expected identities, fields, line/columns and hashes
come from fixed input text, not Provider/query output. Query status/get/page
payloads are compared completely, including source identity, facts, diagnostics,
deferred fields, context, coverage and no enrichment. Scanner paths/GUIDs and meta
fingerprints, all five formal resource tables and the assets/meta set are checked.

The minimal matrix is first Full → replacement Full with changed reference →
one input moved out of scope → final input moved out, producing empty Full.
A retained opened reader remains on its old generation across real publication;
an old search cursor rejects `generation_changed`; all successful generation
files retain their bytes throughout. Bad YAML, pre-signalled cancellation,
manifest-sealed source drift before worker launch, formal source byte budget,
duplicate GUID, and a real other-process handle preventing atomic active-pointer
replacement preserve old active. The last fault returns the current production
`index_worker_unhandled` with IOException/CommitBaseActivePointer context. No
test failure-injection backdoor is installed. This is one real publication I/O
boundary, not a claim about every disk/crash fault. Drift is before launch,
not a source-mutation race during parsing; cancellation is before work,
not a claim about every active worker cancellation point.

`bindings.json` checks exact release inventory/hashes and current Editor match.
`packaged-source-closure.json` validates actual production DLL **embedded portable
PDB SHA256 document checksums against every mapped authored source**, including
Service/Provider/Aggregator/StableReader/Sidecar; generated compiler documents are
separately identified. This is current binary/source evidence rather than a
historical harness label. Compiler/reference/source snapshots and unchanged-input
closure are retained. Full requests, scanner manifests, worker status/results,
PID/start ticks/launch IDs, complete query responses, expected payloads, DB checks,
old-generation byte hashes and cleanup are saved in the output root.

PASS requires wrapper exit 0 plus `result.json`, `closure.json`, and `cleanup.json`
success. Workers are owned by the runner, bounded by its timeout, waited and
checked for release of the real worker lock. The host closes its SQLite reader,
pointer handle and streams; a cleanup error is retained separately from first
failure. Temporary duplicate input removal is limited to this run's authored
fixture; all run folders/failure evidence remain owned until explicit replacement
or retirement. Normal move-out operations remain under the same isolated fixture.

Evidence is generated input → actual immutable packaged scanner/ordinary worker /
atomic publisher → real formal query/codec, plus independently read SQLite rows.
Query dispatch is directly into the packaged service methods, **not named-pipe,
MCP, registration or scheduler acceptance**. No Unity native save/import callback,
freshness, recovery/automatic maintenance, performance or ZT scope is exercised.
E1 separately covers real Mono/.NET protocol seams; this entry does not rerun E1.
