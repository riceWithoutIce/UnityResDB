# Unity ResDB Stable Reader POC

This test-only `.NET 10` `win-x64` POC is Project #17. It validates stable file
reads, source/meta pair sealing, meta-first identity, and reviewed
`.meta externalObjects` semantics entirely below a selected Unity project's
`Library/ResDB`.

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

Discovery evidence cannot approve production integration or lock numeric
budgets. Project #20 receives test-only friend access for the reviewed external
Worker integration contract; this does not create a public Package API or
activate source scanning.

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
