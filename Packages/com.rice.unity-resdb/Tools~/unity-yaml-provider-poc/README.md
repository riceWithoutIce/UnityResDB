# Unity ResDB Unity YAML Provider

This `.NET 10` tool contains a production Provider class library and a separate
validation Harness. The production runtime freezes the Provider lifecycle,
Evidence/Fact model, bounded FactBatch contract, mandatory Unity YAML extension
registry, and the admitted document-range v4 execution path. YamlDotNet
`18.1.0` is isolated behind a streamed Unity YAML envelope and a ResDB-owned
structural event boundary.

The Provider recognizes reviewed inline and block PPtr structures, normalizes
Evidence, classifies relations, and leaves every valid nonzero GUID unresolved.
Only the Aggregator may classify project, built-in, missing, excluded, or
unavailable targets after it has the complete candidate identity/catalog view.
Downstream runtime components receive friend access; these types are not a
public Package API.

Golden fixtures cover all mandatory extensions, multi-document headers,
anchors, `stripped` documents, supported Scalar styles, reference states,
malformed input, cancellation, and reverse-query reconstruction. Failed or
cancelled files cannot commit provisional FactBatch output. Reports include
correctness, failure taxonomy, elapsed/CPU time, allocation, process memory,
batch pressure, and anomaly data. Numeric budgets remain acceptance inputs.

The validation Harness does not start Unity, call AssetDatabase, write SQLite,
publish a generation, inspect source content to choose a Provider, or modify
source assets, `.meta`, Package or VCS files, user configuration, or Package
versions.

## Assembly boundary

`UnityResDB.UnityYamlProvider.Poc` is always a Class Library. It contains the
ordinary YAML Provider and the production-required document-range v4 profile,
admission, planning, capacity, integrity, and final-reduction runtime.

`UnityResDB.UnityYamlProvider.Harness` is an executable that references the
Runtime. CLI dispatch, contracts, Golden corpus definitions and reports,
calibration, generated and synthetic measurement, real-sample adjudication,
and historical v1-v3 sessions live only in the Harness. Shared digest,
resource-ledger, coordinate, header-grammar, and bounded range-reader
primitives remain in the Runtime because the production v4 route executes
them.

Provider validation scripts restore and publish the Harness. Production
Project Service, Fact Aggregator, and Sidecar builds reference only the Runtime
and never distribute Harness files or dependencies.

## Contract tests

From the repository root:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Restore.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Initial
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>'
```

Generated state is limited to:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/runs/<run-id>/
```

Cleanup is explicit and ownership-checked:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Clean.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Confirm
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Clean.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -IncludeReports `
  -Confirm
```

Contract-test evidence cannot approve production integration or lock numeric
budgets.

## Document-range parallelism v1 contract POC (historical)

The document-range v1 route is disabled and retained only as historical POC
evidence. Its explicit test suite creates synthetic Scene inputs under
`Library/ResDB`,
opens one locked read handle, builds one sequential SHA-256 and complete Unity
document boundary index, and compares independent instances of the same Parser
and Provider with `1`, `2`, and `4` lanes:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRange
```

The suite covers BOM, LF/CRLF, `%TAG`, `stripped`, global document and line
coordinates, uneven ranges, exact range receipts, a dominant indivisible
document, invalid headers, concurrent channel backpressure, spill-budget
exhaustion and cleanup, sibling cancellation, caller cancellation, same-length
source change, zero partial commitment, and balanced handle, view, buffer,
channel, task, cancellation, and session leases. A pass permits only a separate
locked read-only Scene POC; it does not approve production integration or
activate a fallback mode.

After that contract suite passes, the locked maximum-Scene adjudication remains
an independent explicit command. It selects the largest Scene from a complete
verified manifest, fixes the attempt at four lanes and one shared 120-second
deadline, and writes its receipt only below `Library/ResDB`:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-DocumentRangeRealSample.ps1' `
  -SourceProjectRoot '<read-only-source-unity-project>' `
  -ManifestPath '<output-unity-project>/Library/ResDB/.../real-sample-manifest.json' `
  -VerificationPath '<output-unity-project>/Library/ResDB/.../real-sample-verification.json' `
  -ComparisonAddendumPath '<output-unity-project>/Library/ResDB/.../comparison-addendum.json' `
  -OutputProjectRoot '<output-unity-project>'
```

The command has no lane, deadline, retry, or fallback option. The locked v1
maximum-Scene adjudication reached its deadline and rejected the full-index
route. The command is retained for evidence compatibility and must not be used
as another attempt under the same configuration identity.

## Size-targeted document-range v2 contract POC

The disabled-by-default v2 route is a separate synthetic POC for
`unity-yaml-document-range-parallelism/v2`. It plans complete-document ranges
around fixed byte targets, searches only within a bounded local window, merges
a small final tail within its hard range cap, and feeds the resulting range
descriptors to a fixed worker pool. A concurrent complete-source scanner owns
strict UTF-8 validation, SHA-256, zero-based document ordinals, and one-based
physical line coordinates; it progressively releases each range only after its
coordinate base is known.

Run the scaled synthetic contract explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV2
```

The suite separately asserts the locked 128 MiB target, 16 MiB search radius,
64 MiB small-tail threshold, 192 MiB merged-range cap, four-worker production
limit, 120-second deadline, and 1 GiB Working Set guard while using scaled
fixtures. It covers exact header grammar, deterministic lower-offset ties,
`1`/`2`/`4` worker equivalence, absent local boundaries, spill failure and
cleanup, range failure, caller cancellation, malformed UTF-8, meta drift, and
repeated resource balance. Reports preserve terminal failure details, global
coordinates, range receipts, timing, canonical Fact/diagnostic digests, and the
complete resource ledger under:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v2/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v2/runs/<run-id>/
```

The separate real-sample entry contract uses only generated, scaled inputs and
does not claim the locked maximum-Scene attempt:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV2RealSample
```

It validates explicit acknowledgement, deterministic largest-eligible Scene
selection, activation-threshold rejection, independent-verification drift,
source drift with zero commitment, balanced resources, spill cleanup, and the
atomic one-attempt marker in an isolated synthetic report root. Every generated
attempt reports `maximum_scene_executed = false`.

The historical locked v2 adjudication command remains available only for
evidence compatibility:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-DocumentRangeV2RealSample.ps1' `
  -SourceProjectRoot '<read-only-source-unity-project>' `
  -ManifestPath '<output-unity-project>/Library/ResDB/.../real-sample-manifest.json' `
  -VerificationPath '<output-unity-project>/Library/ResDB/.../real-sample-verification.json' `
  -ComparisonAddendumPath '<output-unity-project>/Library/ResDB/.../comparison-addendum.json' `
  -OutputProjectRoot '<output-unity-project>' `
  -ConfirmLockedMaximumScene
```

The command selected the largest locked `unity_yaml_scene` between the 256 MiB
activation threshold and 2047 MiB source limit and atomically created its
permanent one-attempt marker before source/meta admission. That attempt reached
the shared deadline and rejected the v2 configuration with zero committed
Facts. It must not be rerun, tuned, or bypassed. Both historical v1 and v2
maximum-Scene commands are now evidence-only.

## Isolated document-range v3 POC

The disabled-by-default v3 route evaluates a distinct worker-ownership model
under `unity-yaml-document-range-parallelism/v3`. It reuses the reviewed
fixed-byte-size complete-document planner, then preassigns every range into one
or four immutable contiguous worklists. Four dedicated workers each own an
independent source handle, range reader, Parser, Provider, byte-targeted local
Fact/diagnostic batches, digest spill, and resource ledger. The parsing data
path has no shared Channel, Aggregator, runtime range queue, Parser, stream,
buffer, lock, or peer wait.

Run the generated synthetic contract explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV3
```

The contract compares one and four workers over an identical range plan and
canonical evidence. It also validates four distinct overlapping worker threads
and Parser instances, zero peer/shared-queue wait receipts, high
diagnostic-density local byte batches, integrity independence, global
coordinate rebase, worker-local spill exhaustion, injected worker failure,
caller cancellation, meta drift, zero partial commitment,
source/meta immutability, repeated resource balance, and complete spill
cleanup. Evidence remains below:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v3/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v3/runs/<run-id>/
```

The separately reviewed v3 real-sample entry contract uses generated inputs and
does not claim the formal maximum-Scene marker:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV3RealSample
```

It verifies deterministic largest-eligible selection, fail-closed evidence
admission, four non-empty worker receipts on four distinct threads, concurrent
worker and Parser counts of four, zero peer/shared-queue wait, exact byte and
document coverage, absence of shared data-path resources, all-or-zero commit,
resource balance, source/meta immutability, atomic marker ownership, and spill
cleanup.

The historical locked v3 adjudication command remains available only for
evidence compatibility:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-DocumentRangeV3RealSample.ps1' `
  -SourceProjectRoot '<read-only-source-unity-project>' `
  -ManifestPath '<output-unity-project>/Library/ResDB/.../real-sample-manifest.json' `
  -VerificationPath '<output-unity-project>/Library/ResDB/.../real-sample-verification.json' `
  -ComparisonAddendumPath '<output-unity-project>/Library/ResDB/.../comparison-addendum.json' `
  -OutputProjectRoot '<output-unity-project>' `
  -ConfirmLockedMaximumScene
```

The marker is permanently owned by
`Library/ResDB/reports/unity-yaml-provider-v1/document-range-v3/real-sample/locked-attempt.json`.
The command never modifies or copies the source Scene, never consumes or alters
the rejected v2 marker, and permits no retry, tuning, fallback, Unity, or
AssetDatabase operation. The one authorized attempt reached the shared deadline
with zero committed Facts and rejected the exact four-worker v3 configuration.
It recorded genuine four-worker and four-Parser overlap with zero peer or shared
queue wait, but end-to-end completion remained the acceptance boundary. The
attempt must not be rerun, tuned, extended, or bypassed.

A separately identified four-Parser completion baseline measures the complete
v3 path without reopening that historical attempt. It preserves the 4-worker,
128 MiB target-range, 1 GiB spill, 1 GiB Working Set, identity, reduction, and
cleanup boundaries. Its only changed limit is a fixed 600-second measurement
safety deadline, protected by a 660-second external cleanup guard. Neither the
PowerShell wrapper nor the CLI accepts a runtime deadline value. The reviewed
follow-up is implemented in the v4 replacement profile: the deadline is derived
from formal first-touch evidence, stored only in a validated profile, bounded by
the non-configurable 600000 ms engine ceiling, and rejected before Parser start
with the old active profile retained. No raw deadline argument was added.

The current replacement contract is fixed at
`unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration/v2`.
The historical `/v1` contract and matrix remain immutable with their original
formal rejection. The `/v2` policy requires every workload warm ratio to remain
at or below `1.00` and each stage geometric mean to remain at or below `0.97`;
both inclusive gates must pass independently.
It derives spill from the maximum successful worker-local receipt with 2/1
headroom and 1 MiB per-lane rounding, reserves against all 32 structural lanes,
and fixes the non-configurable deadline ceiling at 600000 ms. The lane-receipt
and spill-formula implementation passes its compact generated contract 9/9;
the historical profile v2 matrix remains 13/13 and capacity admission remains
14/14. Reviewed deadline derivation and the non-configurable 600000 ms profile
ceiling now pass the expanded replacement contract 12/12 and profile
schema/promotion contract 11/11. A 600001 ms candidate preserves the old active
profile with zero Parser/source/fallback activity, and the command surface
rejects a raw deadline argument. At that checkpoint, formal generated
calibration remained open; no representative read or Unity operation was
authorized.

The formal v3 matrix keeps the reviewed 128 MiB candidate range axis and the
256 MiB, 1 GiB, and 2047 MiB staged semantic/performance chain. A separate
16 MiB absolute calibration axis creates exact 1/4/15/32-lane balanced,
Fact-hot, diagnostic-hot, and combined-hot cells. That supplemental axis feeds
only resource evidence and cannot replace the candidate target configuration.
The expanded compact harness contract passes 18/18, including exact mapping of
every hot lane to an absolute byte segment, the minimum exact session-spill
boundary, and independent enforcement of the per-workload and geometric-mean
performance limits. The `/v2` policy checkpoint is `20260805T104750607Z`. The
independent formal runner was implemented before the adjudication recorded
below.

Run the formal generated calibration explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-DocumentRangeV4SceneProfileV3Calibration.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -HardTimeoutSeconds 7200
```

Generated corpus and reports remain under the distinct v3 identity:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v4/scene-profile-v3-generated-calibration/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/scene-profile-v3-generated-calibration/runs/<run-id>/
```

The runner reviews the fixed candidate axes over all 12 planning workloads,
requires the 88-case fault matrix, runs all 16 density cells plus exact and
one-byte-over spill boundaries, and then advances through the three dependent
semantic/performance stages. Only a complete pass may write
`scene-profile-review-v3-candidate.json`; that file remains an unpromoted review
artifact and grants no representative-source authorization.

Historical `/v1` formal run `20260805T101307925Z` completed the fixed planning,
fault, density, capacity, and cleanup gates, then rejected the candidate at
`semantic_256m`.
The two workload warm ratios produced geometric mean `0.958978`, above the
frozen `0.950000` gate. The dependency boundary correctly skipped the 1 GiB and
2047 MiB stages; the fail-fast run took `327.912` seconds. No candidate or
configuration hash was emitted, and no representative source or Unity operation
occurred.

That report remains unchanged. Its two workload ratios are each below `1.00`
and their geometric mean is below the `/v2` limit of `0.97`; only a new clean
run could determine the `/v2` decision.

Clean `/v2` formal run `20260805T105039279Z` then completed all planning
`12/12`, fault `88/88`, density `16/16`, capacity `4/4`, and source-release
`34/34` gates. At `semantic_256m`, its low-density ratio was
`1.1362955965484978`, high-density ratio was `0.8743353306588009`, and geometric
mean was `0.9967464001110664`. The low-density workload exceeded the inclusive
`1.00` limit and the mean exceeded `0.97`, so the runner returned
`reject_document_range_v4_scene_profile_v3_calibration` after `353.419` seconds.
It did not materialize the 1 GiB or 2047 MiB stages or emit a candidate. The
corpus was empty after cleanup, no representative source or Unity operation was
used, and the `/v2` identity is retained as rejected evidence.

The next route is the independent non-adjudicating
`unity-yaml-document-range-v4-crossover-measurement/v1`. It keeps the existing
128 MiB v4 target axis and measures 256 MiB, 512 MiB, 1 GiB, and 2047 MiB
generated sources at approximately 2/4/8/16 lanes. Every size has one
low-density variable-document workload and one high-density 64 KiB-document
workload with deterministic worker skew. Each cell records one first-touch pair
and four balanced warm pairs in `AB / BA / BA / AB` order, where `A` is
`single_stream` and `B` is `document_range_v4`.

The report retains all raw attempts, paired ratios, route medians, minima,
maxima, median absolute deviations, and relative spans. It applies no
performance acceptance limit: ordinary regression or route failure is recorded
and later cells continue. Only source/meta mutation, partial commit, cleanup,
the 32-lane structural limit, resource/storage guards, the fixed 600000 ms
deadline, or invalid telemetry can stop the run. The measurement cannot emit a
candidate, choose an activation threshold, read a representative source, start
Unity, or run the separate five-Parser experiment. Its compact generated
contract passes 8/8 without executing the full matrix.

Run the compact contract:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4CrossoverMeasurementContract
```

Run the complete generated matrix explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4CrossoverMeasurement
```

The full report is owned below:

```text
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/crossover-measurement/runs/<run-id>/
```

Clean run `20260805T125507353Z` completed the full matrix on commit `18e27cc` in
`916.607` seconds with `measurement_completed`: 8/8 cells, 80/80 successful
attempts, 32/32 warm pairs, exact 2/4/8/16 lane counts, 9/9 storage checks, and
8/8 clean source releases. Paired medians for low/high density were
`0.881247/0.840031` at 256 MiB, `0.892226/0.835202` at 512 MiB,
`0.898346/0.878877` at 1 GiB, and `0.947046/0.941209` at 2047 MiB. The final
high-density cell retained a maximum individual pair ratio of `1.112576` and a
relative span of `0.192472`; the report does not hide that sample or turn it
into a performance failure. Peak Working Set was at most `1316409344` bytes,
the corpus was empty after cleanup, and no candidate, threshold, representative
read, Unity operation, or five-Parser experiment occurred. The JSON report hash
is `868e46535e05c6024267e4e07f67e29d64ef52f448b535218206f079a8ee69eb`.

The independent
`unity-yaml-document-range-v4-four-to-five-lane-measurement/v1` isolates the
next causal question. Within each 640 MiB generated low- or high-density cell,
both treatments read the exact same source. `A` uses a 160 MiB target and must
produce four complete ranges/workers/Parsers; `B` uses a 128 MiB target and must
produce five. All other profile and execution fields are identical. Range
boundaries, the additional worker-local data path, scheduling, resource use,
and timing are retained as treatment effects.

Each cell uses `AB / BA / BA / AB` for its four warm pairs after one first-touch
`AB` pair. The primary statistic is five-lane wall time divided by four-lane
wall time. Performance is never adjudicated. The run stops only for source/meta
mutation, partial commit, incomplete ownership or cleanup, structural/resource/
storage/deadline failure, or invalid telemetry.

Run the compact contract without creating the 640 MiB source:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4FourToFiveLaneMeasurementContract
```

Run the formal generated measurement explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4FourToFiveLaneMeasurement
```

Compact run `20260806T023902234Z` passes 8/8. It used one 20 MiB same-source
fixture to prove exact four/five lane planning and maximum Parser concurrency,
ten ordered attempts, semantic parity, source/meta stability, balanced
ownership, and clean release. It did not execute the 640 MiB measurement,
representative source access, Unity, or candidate generation. Formal reports
are owned below:

```text
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/four-to-five-lane-measurement/runs/<run-id>/
```

Clean formal run `20260806T024306816Z` completed on commit `cf67d7f` with
`measurement_completed`: 2/2 cells, 20/20 attempts, 8/8 warm pairs, exact 4/5
lane counts and Parser concurrency, and zero route/safety/telemetry failures.
The low-density five/four paired median was `1.017763` with range
`0.996541..1.029285`; the high-density median was `1.016555` with range
`1.008622..1.026693`. Five lanes therefore did not reduce complete wall time in
either fixed 640 MiB generated workload, but this non-adjudicating result does
not select a production lane count.

The low-density median Parser span changed from `3.820680` to `3.041078`
seconds, while the high-density span changed from `3.189748` to `3.473318`
seconds. The additional boundary probe raised logical source-read amplification
from approximately `2.30` to `2.40`; the independent integrity lane remained
about `6.1` seconds. Maximum Peak Working Set was `508940288` bytes. Storage
passed 3/3, both generated sources were unchanged and released, and the corpus
was empty. No representative source, Unity operation, candidate, threshold, or
publication occurred. The JSON report hash is
`94cd5398300f18998c5500f6b9a986cdd2412b0980ded364d55989144dfc5cd2`.

The accepted development decision retains exact four-range/worker/Parser
execution as the current-version comparison baseline and defers five-or-more
lane optimization to a later versioned iteration. This is not a four-lane
engine cap or production optimum and does not change automatic
`target_range_bytes` planning or the immutable 32-lane safety limit. User-facing
profile parameters are now bounded by
`unity-yaml-document-range-v4-user-settings/v1`: target range and deadline are
collapsed Advanced controls, while direct worker or Parser count controls
remain unsupported. Five-or-more lanes caused by an override have correctness
and safety support but no current-version performance claim.

The generated `DocumentRangeV3RealSample` suite now covers both historical and
completion identities and passes 9/9 without reading a representative source.
After separate authorization, the one-shot representative measurement
completed with decision `record_v3_four_parser_completion_baseline`. The
complete attempt took `141490 ms`; the Parser phase took `134777 ms`, with
`96492 ms` of four-Parser overlap and average process CPU use of `3.103` cores.
All `1969754613` source bytes, 15 complete ranges, 3323482 YAML documents, and
1612141 provisional/committed Facts were covered. Spill reached `736396544`
bytes, Peak Working Set reached `73121792` bytes, every resource was balanced,
and no run-owned temporary artifact remained.

The generic measurement interface is:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-DocumentRangeV3CompletionBaseline.ps1' `
  -SourceProjectRoot '<read-only-source-unity-project>' `
  -ManifestPath '<output-unity-project>/Library/ResDB/.../real-sample-manifest.json' `
  -VerificationPath '<output-unity-project>/Library/ResDB/.../real-sample-verification.json' `
  -ComparisonAddendumPath '<output-unity-project>/Library/ResDB/.../comparison-addendum.json' `
  -OutputProjectRoot '<output-unity-project>' `
  -ConfirmCompletionBaseline
```

It atomically owns
`Library/ResDB/reports/unity-yaml-provider-v1/document-range-v3/completion-baseline/completion-attempt.json`
and writes a distinct completion-baseline report. Success records measurement
evidence only; it does not approve production, fallback, Provider expansion, or
a retry. The accepted baseline marker is consumed and must not be rerun under
the same identity. The contract is
[`unity-yaml-document-range-v3-four-parser-completion-baseline/v1`](../../../../docs/contracts/unity-yaml-document-range-v3-completion-baseline.md).

Use the generated-only closure benchmark to verify the frozen four-worker data
path without reading project Assets or Packages or claiming a formal marker:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV3Closure
```

The benchmark runs three identical attempts over exactly fifteen complete YAML
document ranges distributed as `4/4/4/3`. It records planning, Parser, join,
deterministic reduction, final drain, process CPU, Working Set, overlap, digest
spill, semantic digests, and complete resource receipts. Passing requires an
identical range plan and semantic result across all attempts, complete source
coverage, source/meta immutability, balanced resources, and no remaining spill.
Generated corpus and reports remain below:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v3/four-worker-closure/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v3/four-worker-closure/runs/<run-id>/
```

The four-worker closure baseline has passed. It closes the frozen v3
architecture evaluation but does not reverse the formal rejection, approve
production integration, or authorize a fifth Parser. Any five-lane experiment
must use five workers and five Parsers under a new reviewed contract version and
configuration identity.

## Automatic document-range v4 profile contract

The v4 successor begins with a profile-only contract. It accepts a strict
candidate containing absolute workload and resource values, rejects unknown
fields and configurable worker/Parser/lane counts, canonicalizes Provider
entries, and derives a lowercase SHA-256 configuration hash. A synchronized
candidate/active store promotes only validated immutable versions; invalid or
same-version drift preserves the previous active profile and epoch.

Run this generated-only contract explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4Profile
```

Reports remain under:

```text
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/profile-schema/runs/<run-id>/
```

The suite executes no source read, Parser, Provider selection, worker, fallback,
or Unity operation. Its scaled values are validation fixtures, not defaults or
calibration proposals. A pass permits only the separate Provider capability
admission slice; it does not enable Scene or Prefab.

## Automatic document-range v4 Provider admission

The next generated-only slice keeps the ordinary Provider route authoritative,
then applies the independent
`unity-yaml-document-range-provider-capabilities-v1` registry. Only Scene is a
capability candidate. An active enabled profile, an enabled Scene entry,
successful source/meta identity, an exact absolute size threshold, and a
bounded Unity YAML directive/tag/envelope prefix must all pass before the
filter issues a parallel admission ticket.

Run the admission contract explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4Admission
```

Reports remain under:

```text
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/provider-admission/runs/<run-id>/
```

Prefab is reserved-disabled; material, asset, animation, and controller YAML
are disabled; code, shader, opaque binary, and unknown routes are unsupported.
Rejection selects the existing ordinary route and is not a fallback. An issued
ticket locks `fail_closed_without_parser_fallback` for any later v4 attempt
failure. The fixtures use in-memory generic prefixes and scaled profiles only;
they perform no file read, Parser start, worker creation, production profile
activation, Unity operation, or representative-project run.

## Automatic document-range v4 planning

The automatic planner consumes an immutable v4 admission ticket and active
profile. It generates candidate cuts from absolute `k * target_range_bytes`
offsets, searches only within the configured asymmetric byte windows, and
selects complete Unity YAML document starts by nearest distance with a
lower-offset tie-break. The admitted first document header remains inside the
directive-owning first range and cannot become a cut.

Run the generated-only planning contract explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4Planning
```

Generated corpus and reports remain under:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v4/automatic-planning/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/automatic-planning/runs/<run-id>/
```

The planner applies the exact small-tail and maximum-merged-range limits before
freezing every half-open interval. Final range count alone determines the
planned worker and Parser counts. A plan identity binds source/meta/pair
identity, active profile hash and epoch, engine binary hash, and all canonical
ranges. Planning performs bounded read-only local probes and creates no source
copy or YAML fragment. It starts no worker or Parser and does not clamp a plan
to the structural lane limit; capacity admission is the next separate gate.
Failure returns `parallel_range_plan_failed` without widening a window or
selecting a Parser fallback.

## Automatic document-range v4 capacity admission

The capacity slice consumes one immutable final plan. It acquires a
process-wide fail-fast session lease, rejects more than 32 ranges without
clamping or fallback, admits the complete logical memory, Working Set, spill,
and generated-storage budget, and constructs one independent worker ownership
graph per final range plus an independent integrity ownership graph.

Run the generated-only capacity contract explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4Capacity
```

Generated corpus and reports remain under:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v4/capacity-admission/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/capacity-admission/runs/<run-id>/
```

The suite covers `N = 32`, hard rejection at `N = 33`, a competing process
session, every construction and readiness fault point, Working Set, GC process-
memory-limit, and storage rejection, exact one-shot gate release, and four
genuinely overlapping `LongRunning` worker lanes. Receipts prove distinct
stream, handle, reader,
Parser, Provider, buffer, batch, spill, result, registration, terminal receipt,
and resource-ledger ownership. Every attempt joins created tasks, disposes
created contexts, balances ledgers, removes its generated session directory,
commits zero Facts, and preserves the active generation. Parser and integrity
hooks are lifecycle probes only. Structured rollback and terminal ownership are
covered by the next suite; actual integrity, deterministic semantic reduction,
staging, and publication remain separate slices.

## Automatic document-range v4 rollback and admission receipt

The rollback slice extends capacity admission with a checked monotonic
lifecycle, a structured primary/secondary failure journal, explicit rollback
and zero-Fact commit receipts, and a reconciled terminal ownership receipt.
Success is impossible when terminal ownership is nonzero. The first
non-cancellation initiating failure remains primary; sibling cancellation and
`rollback_incomplete` cleanup evidence remain secondary when an earlier root
exists.

Run the generated-only rollback contract explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4Rollback
```

Generated corpus and reports remain under:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v4/rollback-admission-receipt/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/rollback-admission-receipt/runs/<run-id>/
```

The suite covers success, startup failure, worker failure, integrity failure,
caller cancellation, deadline expiry, reduction failure, rollback failure, and
independent injection of `parallel_admission_invariant_violation`,
`parallel_start_gate_violation`, `parallel_plan_identity_changed`, and
`rollback_incomplete`. Its `reducing` and `committed` states are lifecycle probes
with zero committed Facts. It does not perform the complete integrity scan,
coordinate rebasing, read-amplification reconciliation, semantic reduction,
staging/publication, Unity work, or representative-project acceptance.

## Automatic document-range v4 integrity and deterministic reduction

The integrity/reduction slice attaches real data-path work to the reviewed v4
admission and one-shot start gate. One independent sequential lane computes the
authoritative standard SHA-256, validates strict UTF-8 and the complete Unity
YAML envelope, counts documents and physical lines, and records the global
coordinate base for every final range. It starts behind the same gate as all
Parser workers and never publishes progressive coordinates to them.

Run the generated-only integrity/reduction contract explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4IntegrityReduction
```

Generated corpus and reports remain under:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v4/integrity-reduction/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/integrity-reduction/runs/<run-id>/
```

Each final range owns one independent Provider and retains only local document
and line coordinates while parsing. After every worker and integrity task has
joined, reduction processes terminal results in canonical byte order, replays
worker-local Fact and diagnostic digest spill, validates local batch/count and
digest receipts, rebases complete Facts and diagnostics, and revalidates the
source and meta identities. Only a complete parity result is exposed; invalid
UTF-8, source/meta drift, or reduction failure returns zero Facts and discards
any provisional result.

Receipts account separately for planning probes, all Parser ranges, integrity,
identity metadata operations, attempted and successful spill reservations,
spill writes, and spill replay. Every worker also retains its immutable spill
budget, attempted/reserved/written bytes and item counts, failed reservation
count, and exhausted state after terminal disposal, including when no range
result completes. Worker-local exhaustion returns
`parallel_spill_capacity_exceeded` and preserves the initiating worker rather
than collapsing to `io_error`. Logical source read amplification is reported
independently from process or operating-system physical I/O, which is explicitly
unavailable in this slice. A worker-composable source digest remains unused and
cannot replace standard SHA-256.

The generated-only suite covers exact and one-byte-over spill boundaries at
1/4/15/32 lanes, separate Fact and diagnostic hot-lane skew, and one 128 MiB
generated range with 4096 Facts, 4096 diagnostics, and exact 256 KiB spill.
Expected capacity failures commit zero results and require complete join,
disposal, ownership balance, input immutability, and spill cleanup. These gates
do not raise a profile spill value or authorize a representative source.
Passing decision
`ready_for_document_range_v4_generated_calibration_and_fault_injection`
permits only the generated calibration and exhaustive fault-injection stage.
It does not activate a profile, publish a generation, call Unity, use a
representative source, or approve production integration.

## Automatic document-range v4 generated calibration

The generated calibration stage runs the frozen
`unity-yaml-document-range-calibration-matrix/v1` and the exhaustive v4 fault
matrix. The largest generated source is 16 MiB. The size grid uses absolute
1/2/4 MiB target candidates; specialized inputs vary document distribution,
reference and diagnostic density, sparse boundaries, a visible short tail, and
deterministic worker skew. Every candidate is compared with the single-stream
Provider over identical generated bytes.

Run the stage explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4Calibration `
  -HardTimeoutSeconds 1800
```

Generated corpus and reports remain under:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v4/generated-calibration/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/generated-calibration/runs/<run-id>/
```

The report records one `first_touch` (`cold` contract alias) and two warm
attempts without purging the OS cache, process CPU and I/O, sampled Working Set,
managed allocation, GC/LOH,
Parser overlap, read amplification, spill, reduction, cancellation, and cleanup.
All global faults and every worker-scoped fault at each lane of a four-range plan
are injected, with separate 32/33-lane, session competition, integrity, drift,
explicit spill-capacity, and commit-boundary cases. A passing performance
crossover may emit
`scene-profile-review-candidate.json`; writing that artifact does not promote or
activate the profile. No representative source, Unity, AssetDatabase,
publication, Scene enablement, or Prefab enablement is part of this stage.

## Document-range v4 Scene profile v2 calibration matrix contract

After the first locked Scene profile rejection, the profile v2 matrix contract
freezes the larger generated source classes, target/window/tail candidates,
staged promotion rules, and 31/32/33 capacity boundary without changing the v4
engine. Run the generated-only contract explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4SceneProfileV2Calibration `
  -HardTimeoutSeconds 1800
```

The contract runs a ratio-preserving scaled version of every planning workload
and axis, verifies one-at-a-time generated-source cleanup, and emits no profile
candidate. Generated corpus and reports remain under:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v4/scene-profile-v2-calibration-contract/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/scene-profile-v2-calibration-contract/runs/<run-id>/
```

A pass permits only implementation of the formal staged 256 MiB through 2047
MiB generated matrix. It does not lock or promote profile v2, read a
representative source, authorize another large Scene attempt, start Unity, or
enable Scene, Prefab, fallback, or publication changes.

## Document-range v4 Scene profile v2 generated calibration

The formal generated runner materializes the absolute 256 MiB, 512 MiB,
1 GiB, and 2047 MiB planning workloads one at a time. Before each source it
reserves the exact source size, an 8 GiB spill ceiling, and 8 GiB of fixed free-
space headroom. A failed reservation returns a blocked run without shrinking
the source, axes, or attempt count. Source creation failure removes partial
output, and each completed source receives an unchanged source/meta and
directory-release receipt before the next source can start.

Run the generated calibration explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-DocumentRangeV4SceneProfileV2Calibration.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -HardTimeoutSeconds 7200
```

Generated corpus and reports remain under:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v4/scene-profile-v2-generated-calibration/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/scene-profile-v2-generated-calibration/runs/<run-id>/
```

Planning evaluates every frozen workload and target/window/tail axis before any
Parser starts. Surviving axes expand across both frozen batch candidates. The
256 MiB semantic stage runs one first-touch and two warm attempts per route and
retains one passing near-best candidate per target; the 1 GiB stage retains one
passing near-best candidate overall; only that candidate reaches 2047 MiB.
Every stage uses low-density alternating documents and high-density documents
with deterministic worker skew, and the bounded fault matrix covers
cancellation, deadline, spill, reduction, drift, cleanup, and the 31/32/33 lane
boundary. Ranking occurs only after all candidate-local hard gates pass.

Only a stable generated crossover across the applicable activation threshold
and every later stage may emit `scene-profile-review-v2-candidate.json` with
profile id `generated-scene-profile-review-v2`, version `2`, and a new canonical
configuration hash. The artifact remains unpromoted. A hard external timeout
kills the runner, removes only that run's owned corpus, and writes an external
timeout cleanup receipt. No representative source, Unity, AssetDatabase,
profile activation, Scene routing, Prefab routing, or publication is part of
this command.

The first completed run's candidate hash
`b91275f9b3c0e0747babe6bbc92359362c10345ad14824da4df304aaf4c9b8d6` was
rejected during separate review because cumulative worker allocation churn was
used as multiplied live residency, producing a process ceiling above the
recorded GC process-memory limit. Proposal generation now derives per-lane
reservation from peak Working Set divided by the attempt's final range count,
and capacity admission rejects a complete profile ceiling above the runtime GC
memory limit.

The revised formal run completed under report schema v2 and emitted distinct
configuration hash
`95fa2b200764b40e78dc4ca7de7aee48521cb7b12cba3d5f12ce98da37f288f2`.
Separate review reproduced its canonical hash and resource ceiling and approved
that exact candidate only for an explicit locking slice. That slice now freezes
the exact v2 payload; no representative source is authorized, and Scene,
Prefab, fallback, and publication behavior remain unchanged.

## Document-range v4 locked Scene entry

The revised reviewed candidate is frozen at:

```text
docs/contracts/profiles/unity-yaml-document-range-v4-scene-review-v2.json
```

It is accepted only as profile `generated-scene-profile-review-v2`, version
`2`, with configuration hash
`95fa2b200764b40e78dc4ca7de7aee48521cb7b12cba3d5f12ce98da37f288f2`.
Loading it promotes the candidate into a fresh process-local store for this
adjudication; it does not configure or activate a production Provider route.
The v1 profile and its consumed `locked-attempt.json` remain immutable
historical evidence and are not accepted by the current lock.

Run the generated entry contract first:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV4RealSample
```

Generated corpus and reports remain under:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v4/representative-scene-entry-contract/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v4/representative-scene-entry-contract/runs/<run-id>/
```

The v2 generated entry contract passes all six fixtures and returns
`ready_for_locked_document_range_v4_profile_v2_maximum_scene`. It proves exact
profile identity, deterministic threshold selection, four independent Parser
lanes on the largest generated fixture, complete locked digest coverage,
zero-commit digest drift, profile-bound marker ownership, and terminal cleanup.
It does not claim or execute the formal representative attempt.

After a separate explicit authorization, the one-shot representative entry is:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-DocumentRangeV4RealSample.ps1' `
  -SourceProjectRoot '<read-only-source-unity-project>' `
  -OutputProjectRoot '<output-unity-project>' `
  -ManifestPath '<output-unity-project>/Library/ResDB/<manifest>.json' `
  -VerificationPath '<output-unity-project>/Library/ResDB/<verification>.json' `
  -ComparisonAddendumPath '<output-unity-project>/Library/ResDB/<comparison-addendum>.json' `
  -ExpectedConfigurationHash '95fa2b200764b40e78dc4ca7de7aee48521cb7b12cba3d5f12ce98da37f288f2' `
  -ConfirmLockedMaximumScene
```

The runner deterministically selects the largest eligible locked Scene, claims
one atomic marker named with the exact profile version and full configuration
hash, and begins the 80-second complete-file deadline before opening source/meta
handles. The expected hash is a mandatory command input. Before Parser start it
reads only a bounded 4096-byte classification prefix and bounded local boundary
probes. Each final range owns one worker and one independent Parser; the
integrity lane performs the complete strict UTF-8/envelope read and validates
the independently locked standard SHA-256 before commit. More than 32 final
ranges, unavailable resources, timeout, drift, integrity or reduction failure,
and incomplete cleanup all fail with zero committed Facts and no retry, lane
clamp, source copy, YAML fragment, or ordinary-Parser fallback.

The source and `.meta` are opened read-only and revalidated after the attempt.
All reports, staging, spill, logs, and the marker remain below the output
project's `Library/ResDB`. The entry does not start Unity or AssetDatabase. A
pass permits only a separate production-integration review.

No representative source has been read with the v2 lock and its formal
profile/hash-scoped marker has not been created. The earlier v1 attempt remains
rejected historical evidence: it failed bounded planning before any worker,
Parser, integrity lane, source copy, fragment, fallback, commit, spill, staging
file, or source identity change. Its consumed marker forbids a v1 retry and is
never reused for v2.

## Bounded representative-sample adjudication

The real-sample mode consumes an independently verified parser-selection
manifest and, when required, a separately captured comparison addendum. The
addendum is evidence supplied for adjudication, never generated truth. Every
eligible source and `.meta` pair is read through the stable-reader contract.
Its identity and content seals must match before parsing and are revalidated
before any provisional Fact is counted as committed.

Create a comparison request below the selected output project's
`Library/ResDB`, then capture the locked source/meta pairs:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-RealSample.ps1' `
  -Mode CaptureComparisonAddendum `
  -SourceProjectRoot '<read-only-source-unity-project>' `
  -OutputProjectRoot '<output-unity-project>' `
  -ComparisonRequestPath '<output-unity-project>/Library/ResDB/<request>.json'
```

Adjudicate only entries in the locked manifest and comparison addendum:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-RealSample.ps1' `
  -Mode Adjudicate `
  -SourceProjectRoot '<read-only-source-unity-project>' `
  -OutputProjectRoot '<output-unity-project>' `
  -RunId '<same-run-id>' `
  -ManifestPath '<output-unity-project>/Library/ResDB/<manifest>.json' `
  -VerificationPath '<output-unity-project>/Library/ResDB/<verification>.json' `
  -ComparisonAddendumPath '<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/runs/<same-run-id>/comparison-addendum.json'
```

The launcher enforces independent source admission, per-file time, stage time,
and Working Set guards. `LargeSourceMiB` selects the locked-text processing
lane, not a larger resource budget. Both lanes use the same YamlDotNet Provider,
Fact/Evidence contracts, and provisional commit boundary. The locked-text lane
feeds hashing and Parser decoding from one strong-identity handle and validates
the locked length, hash, and path identity at EOF.

Every failed or timed-out attempt records its class, elapsed time, bytes read,
diagnostics, provisional counts, and zero committed Facts. The production
default requires a complete candidate and preserves the prior generation on
any file failure. The Provider does not filter, split, rewrite, reimport, or
otherwise modify large source assets; alternate coverage policy requires a
separate generic, versioned design.

Detailed paths, GUIDs, hashes, Evidence, machine identities, and performance
measurements remain only in ignored `Library/ResDB` artifacts or external
acceptance records. They are not copied into tracked summaries.
