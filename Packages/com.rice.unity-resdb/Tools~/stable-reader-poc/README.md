# Unity ResDB Stable Reader Runtime and Validation Harness

The Stable Reader production assembly and its executable discovery harness are
separate `.NET 10` projects. `UnityResDB.StableReader.Poc.dll` retains the
existing assembly identity consumed by Provider, Aggregator, Project Service,
and Sidecar builds. `UnityResDB.StableReader.Harness.exe` owns synthetic
fixtures, discovery orchestration, reports, options, and CLI behavior.

Production runtime ownership is limited to:

- `LockedSourceTextSession.cs`
- `MetaFirstCoordinator.cs`
- `MetaYamlAdapter.cs`
- `StableFileReader.cs`
- `StableReaderModels.cs`
- `SystemMemory.cs`
- `WindowsFileIdentity.cs`

`SystemMemory.cs` remains in the runtime because Project Service resource
sampling consumes it directly; its original placement beside report models did
not make it harness-only.

Validation harness ownership is limited to:

- `AssemblyBoundaryContract.cs`
- `DiscoveryReport.cs`
- `DiscoveryRunner.cs`
- `FixtureCorpus.cs`
- `PocOptions.cs`
- `Program.cs`

The harness references the production library through one friend assembly. Its
first contract check reflects both built assemblies and rejects a changed
runtime identity, a runtime-to-harness reference, missing runtime types, or any
Fixture/Discovery/Report/Options/CLI type in the production assembly.

It does not start Unity, call AssetDatabase, write SQLite, publish a generation,
watch project files, or modify source assets, `.meta`, Package or VCS files,
user configuration, or Package versions.

## Run

From the repository root:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/scripts/Restore.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Initial
& 'Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/scripts/Run-Discovery.ps1' `
  -ProjectRoot '<output-unity-project>'
```

Generated state is limited to:

```text
<output-unity-project>/Library/ResDB/poc/stable-reader-v1/
<output-unity-project>/Library/ResDB/reports/stable-reader-v1/runs/<run-id>/
```

Cleanup is explicit:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/scripts/Clean.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Confirm
& 'Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/scripts/Clean.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -IncludeReports `
  -Confirm
```

Discovery evidence cannot approve performance budgets. Friend access remains
limited to the validation harness and the existing downstream runtime
assemblies; this does not create a public Package API or activate source
scanning.

## Discovery coverage

Synthetic fixtures cover:

- Windows file identity plus before/after handle and current-path signatures;
- same-handle streaming SHA-256 with a fixed buffer;
- complete-hash pair revalidation and weak-identity fallback;
- meta-first root GUID and importer-level `externalObjects` parsing;
- missing or invalid meta, strict UTF-8, semantic duplicate keys, anchors, aliases,
  merge keys, and complex keys;
- same-length write, replace, move, delete, pair change, weak-pass drift, and
  cancellation; and
- bounded retry, `hot_file`, `unstable_workspace`, and generation-fatal
  duplicate-GUID behavior.

Generated reports record pass-level bytes, hashing and quiet-wait time,
identity mode, wall/CPU time, process memory, managed allocation, GC, and
cancellation latency. Run-specific values remain in ignored reports rather
than tracked documentation.
