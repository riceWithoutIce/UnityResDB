# TASK-105: YAML event handoff and deferred field paths

## Status

DONE

- Parent task: `none`; follows TASK-104's closed representative diagnostic.
- Contract: `docs/contracts/fast-full-rebuild-v2.md`, section 5.5.
- Active actor: none; Coder and independent Verifier completed the authorized
  source/generated chain. Functional PASS; evidence COMPLETE for that gate.
- Execution authorization: User granted the declared serial subagent
  Coder-to-Verifier chain on 2026-10-16 ("开始派发任务"). Deployment,
  operational runs and Git publication remain outside this grant.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: shared parser event lifetimes, exact Evidence paths,
  optional diagnostics and V4 coordinate consumers cross module boundaries.
- An execution grant covers one serial Coder-to-Verifier chain. Coder is sole
  writer; parent waits for stable completion before independent read-only review.

## Objective

Reduce complete intermediate event objects and eager path-string construction
for ordinary YAML nodes while preserving the existing single parse and exact
reference results. Treat event handoff and path traversal as one coherent slice.

TASK-104 measured Provider core438.530812s for6352574055 ordinary-route bytes;
route throughput12.793948MiB/s was similar to TASK-102. These partial nested
intervals do not isolate event/path cost. This task demonstrates eliminated
work and correctness, not a promised real-project speedup.

## Scope

- `Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc`:
  `YamlDotNetUnitySyntaxParser`, `UnityYamlSyntaxModels`,
  `UnityYamlReferenceEventConsumer`, `UnityYamlReferenceProvider` and directly
  necessary normalization/coordinate caller wiring.
- Preserve one syntax-validation flow. Adapt direct diagnostic/V4 consumers
  only as needed for changed internal event representation/lifetime; do not
  redesign those routes or their existing summary policy.
- Generated fixtures and Harness-only compilation/selector wiring in Provider
  and Project Service; existing owned validation runner and source identity.
  Preserve TASK-101/103's current uncommitted selector/source edits.
- Append attributable Coder Result here; parent appends independent Verdict.

## Constraints

- Follow section 5.5: lightweight production event handoff; deferred exact
  full paths from active segments; stable emitted Evidence; no second parser,
  syntax bypass, duplicate reference logic or whole-tree/content cache.
- Preserve all syntax validation and failure codes; all descendants remain
  eligible even under a non-reference mapping. Preserve key-order independence,
  pseudo-reference rejection, null/local diagnostics and detailed payloads.
- Preserve exact canonical Facts/Evidence/diagnostic fields, relation classes,
  document identities/coordinates, enabled diagnostic events/fingerprints and
  V4 document counts. Required data cannot be disabled as optional statistics.
- Preserve TASK-103 immutable batches/byte proofs and buffer ownership, reader
  stability, bounds, cancellation, error precedence, Writer isolation,
  publication and owned cleanup. No new route/schema/resource/SQL policy.
- No per-node production instrumentation, resource logs, framework, dependency
  replacement or mandatory elapsed-time speedup threshold. Use bounded
  generated allocation/work evidence, not a second retained production pipeline.
- Preserve dirty local config, FixtureProject, installed releases, consumer
  data and historical evidence. No private assets/Dataset/consumer scan,
  AIServer Memory/Wiki, Unity/MCP/BatchMode, release/install, Index/Full Rebuild,
  process termination, persistent environment/PATH changes or git add/commit/push.

## Non-goals

- Parser replacement, dropping validation, count-only diagnostic redesign,
  V4 summary-retention follow-up, buffer/batch/Writer redesign, Manifest or
  final-publication optimization, UI and incremental queue changes.

## Acceptance Criteria

- [ ] Ordinary production handoff avoids full diagnostic event objects and
  unused diagnostic field conversions per event; enabled diagnostic output
  remains equivalent through the same parser validation flow.
- [ ] Paths are maintained as active segments and rendered only for existing
  output needs. Golden expected paths preserve nested arrays/mappings, complex
  keys, escaping, Unicode, empty keys and stability after traversal advances.
- [ ] Real Provider/ordinary Worker emits identical expected Facts/Evidence/
  Diagnostics for sparse and dense references, non-reference parents containing
  references, null/local references, arbitrary reference-key order and multiple
  documents. No new reference false positives or lost occurrences.
- [ ] Existing malformed syntax/duplicate key/invalid reference and cancellation
  failures retain reason and provisional cleanup. Enabled diagnostic consumers
  and the nearest V4 count/coordinate regression remain valid.
- [ ] Test-only bounded counts/allocation evidence demonstrates reduced event
  objects/path materialization. Retain primary evidence before adjacent tests
  can fail; do not infer representative improvement from generated evidence.
- [ ] Production and Harness builds are zero warnings/errors; primary and one
  named adjacent suite pass completely, then independent read-only review.

## Gate Classification

- Functional gates: incorrect output/path/diagnostic, weakened syntax or bounds,
  borrowed/reused mutable path data, invalid lifetime, changed failures/cleanup,
  or task-scoped failing tests.
- Evidence limits: source/generated PASS is not representative performance,
  full-index completion or <=600s acceptance. Prior PARTIAL/WARNING stays intact.
- Functional verdict: PASS / FAIL / BLOCKED / INCONCLUSIVE.
- Evidence status: COMPLETE / WARNING / PARTIAL / DEFERRED.

## Verification

- Add owned runner selector `focused-yaml-event-paths` and Harness-only dispatch.
  Primary cases exercise the actual implementations above with independent
  expected output, not alternate readers/routes. Report exact names/counts and
  reject absent/skipped required cases.
- One adjacent suite: `IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused`
  (all nine existing cases, including ordinary graph and V4 ownership/admission).
  No additional historical suites or broad audit by default.
- Development self-check allowance:30 cumulative minutes of affected builds
  and focused checks; ordinary in-scope compile/wiring/fixture corrections may
  be fixed and rerun inside that budget with failure evidence preserved.
- After source stabilizes, one frozen chain:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-yaml-event-paths -HardTimeoutSeconds 600`.
- Use existing guarded pinned locked restore, serial Release/win-x64 no-restore
  Production/Harness graph builds and source/lock/environment/owned cleanup
  evidence. Retain primary reduction evidence before adjacent dispatch. No
  duplicate manual frozen run or new runner.
- Frozen first failure/timeout/drift/ownership/evidence/cleanup failure stops
  as PARTIAL; no automatic new acceptance attempt. Semantic conflict, budget
  exhaustion or protected-state impact returns to Planner. Notify for a check
  exceeding10 minutes; do not terminate external processes or expand suites.
- Stable Result includes snapshot, exact changed files/commands/exits,
  names/counts, real caller coverage, reduction evidence and limits, errors,
  cleanup, NOT RUN and next owner/action/gate. Passing stable Result admits
  independent Verifier automatically under execution grant; Verifier remains
  read-only and returns one consolidated report without rerunning checks.

## Result

Coder source/generated PASS and independent Verifier PASS are recorded below.
This task's source/generated gate is complete; operational evidence is deferred.

## Next

- Actor: User/Planner.
- Action: Align the next separately authorized operational acceptance step.
- Gate: No deployment, real-project run or Git publication is authorized here.

### Coder Result — 2026-10-16 — immutable source/generated record

Actor: `resdb.coder.deep`, dispatched subagent, `gpt-6.1-sol` / `high`.
Functional verdict: **PASS**. Evidence status: **COMPLETE** for this task's
source/generated gate; representative performance and operational acceptance
remain **DEFERRED**. No independent Verdict is claimed here.

Snapshot and ownership:

- Checkout: `G:\RiceProgram\UnityResDB-clean`, branch
  `codex/resdb-development`; HEAD before/after
  `16c5cb09a397abc644d8e54155e346c461d59c69`.
- Frozen runner source snapshot SHA-256:
  `174621feb7f7412cb3e431cead4ca9bee6c0631b6ac1c4b8ca61bf6aedf63710`.
  This binds the existing runner source inventory, including inherited dirty
  TASK-101/103 implementation and selectors. Task-result prose is outside that
  inventory. No implementation changed after the frozen chain started.
- Repository identity:
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`.
- Frozen Harness assembly SHA-256:
  `76988d4f3cc4335298fd19dbc56a47e89d0a583e9f2a05f29876d1a34f0ad2c1`;
  Production Sidecar executable SHA-256:
  `98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`.
- Coder issued no writes to `.codex/config.toml`, `FixtureProject`, other
  inherited dirty files outside the list below, installed releases or consumer
  data. Initial protected dirty/deleted/untracked status remains present.
  No agent was created and no external process was terminated.

Exact TASK-105 changed files (paths below are repository-relative):

| File | Change |
| --- | --- |
| `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/UnityYamlSyntaxModels.cs` | Immutable lightweight value event carrying reference-extraction data; diagnostic adapter preserves existing event model. |
| `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/YamlDotNetUnitySyntaxParser.cs` | One shared validation core; ordinary `ParseReferences` avoids diagnostic event allocation/style/tag/hash conversions; full diagnostic events are constructed only for enabled diagnostic/summary consumers. Harness-only construction observer. |
| `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/UnityYamlReferenceEventConsumer.cs` | Active key/index segments with parent-length restoration; exact immutable path strings rendered at recognized reference output; shared consumer logic for both event types. Harness-only render count. |
| `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/UnityYamlReferenceProvider.cs` | Actual Provider calls lightweight entry; existing opt-in summary policy retained. |
| `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/ProviderRuntimeInfrastructure.cs` | Lightweight coordinate-map overload preserves document, source-line and envelope transforms. |
| `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/YamlEventPathsContractTests.cs` | New Harness-only nine-case primary selector, actual Provider/ordinary Worker golden outputs, bounded reduction evidence and separately closed primary/adjacent receipts. |
| `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs` | Harness-only selector dispatch. |
| `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/UnityResDB.ProjectService.Poc.csproj` | Explicit Production exclusion for the new fixture source. |
| `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1` | Owned selector, existing graph/transcript/build-identity wiring, bounded primary/adjacent artifact retention in `finally`, including adjacent failure. |
| `docs/tasks/TASK-105-yaml-event-paths.md` | This attributable Result appended. |

The scalar payload is an immutable parser-owned string, not a borrowed reader
buffer. Traversal storage remains local to the active parse/depth; emitted
Evidence contains a completed string. Non-reference parents still admit all
descendants. No alternate parser, reference-normalization implementation,
production per-node instrumentation or whole-tree/content cache was added.
The normalizer, immutable batches/byte proofs, buffer ownership, Writer and
publication policy were not redesigned. V4's retained summaries/counts remain
enabled where previously required; their policy change is deferred.

Commands, budgets and original development errors:

- All four development self-checks used exactly the frozen command below plus
  `-RunId task105-dev01`, `-RunId task105-dev02`, `-RunId task105-dev03` or
  `-RunId task105-dev04`, respectively. Runner elapsed totals were 24.325s,
  41.101s, 59.427s and 44.171s: **169.024s cumulative runner time**, plus small
  toolchain setup overhead, within the 30-minute development allowance.
- `task105-dev01`: exit 1; four Harness compile/wiring errors preserved:
  CS8418 async-disposal requirement, CS7036 missing Worker limits, and two
  CS0136 local-name collisions. Corrected only the fixture/selector wiring.
- `task105-dev02`: exit 1; both builds zero warnings/errors, first four primary
  cases passed, diagnostic golden failed because the fixture incorrectly
  expected implicit YamlDotNet tags to be null rather than `?`. Corrected the
  independent expected tag/fingerprint; no production validation was weakened.
- `task105-dev03`: exit 0, primary 9/9 and adjacent 9/9. Subsequent receipt
  inspection found omitted selector build-identity wiring (both build hashes
  null); this earlier receipt remains incomplete attribution evidence. Added
  existing build-hash wiring and explicit non-null identity checks. Also
  completed nested-sequence, six key-permutation and zero-GUID payload cases.
- `task105-dev04`: exit 0, builds zero warnings/errors, primary 9/9, adjacent
  9/9, all identity fields populated. Development failures/receipts were not
  deleted or rewritten. Every development run reports owned cleanup `removed`.
- One frozen acceptance command, issued once, exit **0**:

```powershell
pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-yaml-event-paths -HardTimeoutSeconds 600
```

Frozen run ID: `20261016T044546565Z`; elapsed **58.730s**. Existing pinned
SDK 10.0.300 guarded locked restores and serial Release/win-x64 no-restore
Harness/Production graph builds completed with **0 warnings / 0 errors**.
Source and lock drift guards passed; persistent environment was `unchanged`.
Original error `none`; cleanup `removed`, cleanup error `none`; the owned run
directory is absent. No retry or second frozen acceptance command was issued.

Exact primary cases: **9/9 PASS, zero skipped**:

1. `yaml_paths_nested_sparse_escaped_unicode_stable`
2. `yaml_paths_dense_key_order_relations_and_pseudo_rejection`
3. `yaml_paths_null_local_diagnostic_payloads`
4. `yaml_paths_multiple_documents_and_coordinate_transform`
5. `yaml_events_enabled_diagnostic_golden_fingerprint`
6. `yaml_events_validation_failures_provisional_cleanup`
7. `yaml_events_cancellation_provisional_cleanup`
8. `yaml_paths_actual_ordinary_worker_exact_database`
9. `yaml_events_paths_bounded_reduction`

These execute actual parser/consumer/Provider APIs and the ordinary Worker
launcher/Manifest/Writer/publication chain. Explicit expected Facts/Evidence
cover escaped Unicode/empty/complex scalar keys, nested arrays/mappings,
post-traversal string stability, sparse/dense references, pseudo-reference
rejection, every three-key permutation, all relation classes affected here,
null/local detailed diagnostics, stripped/multiple documents and coordinate
offsets. The ordinary Worker database is checked field-by-field against the
same independent golden values. Enabled full diagnostics use explicit event
kind/depth/tag/scalar/position/document expectations and an independently
constructed fingerprint vector. Ten malformed/unsupported/invalid-reference
inputs retain their exact reason and remove provisional Facts/Evidence/edges;
callback-triggered cancellation retains `cancelled` and provisional cleanup.

Exact adjacent suite:
`IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused`, **9/9 PASS,
zero skipped**:

1. `ordinary_source_prefix_replay_hashes_one_physical_pass`
2. `ordinary_source_encoding_failures_are_strict`
3. `ordinary_worker_publishes_complete_graph_with_exact_read_telemetry`
4. `ordinary_source_and_meta_drift_release_strong_leases`
5. `ordinary_scene_timeout_drains_and_finalizes_before_degradation`
6. `ordinary_non_scene_finalization_timeout_fails_closed`
7. `ordinary_scene_timeout_respects_require_complete`
8. `adjacent_identity_only_and_v4_routes_remain_owned`
9. `v4_admission_rejects_same_fingerprint_source_replacement`

Bounded generated reduction evidence: 256 non-reference branches, **4,882**
events through the actual shared parser. Full diagnostic handoff constructed
**4,882** complete diagnostic objects; lightweight ordinary handoff constructed
**0**, measured by a Harness-only observer. Thread allocation samples with
summaries/fingerprints disabled in both runs were **2,080,752 bytes** versus
**1,408,632 bytes**. These include parser work, not just event objects.
Existing eager traversal would construct **1,282** full container paths;
the actual consumer's Harness-only render count was **1** for one emitted
reference. The full handoff is the supported diagnostic entry of the same
parser, not a retained alternate production pipeline. No elapsed-time ratio,
representative throughput, true peak memory or real-project speedup is claimed.

Retained evidence root:
`.codex-artifacts/unityresdb-validation/evidence/project-service/20261016T044546565Z/`.
Primary receipt is opened with `CreateNew`, flushed to disk, and closed before
adjacent dispatch; runner `finally` retains it even if adjacent checks fail.
Adjacent results use a separate receipt. Both are under 64KiB. Retained files:

- `yaml-event-paths-primary.json`, SHA-256
  `7de2659a0d59f76f5c7121fc43e8364832f9464baac86d67676945c763745991`.
- `yaml-event-paths-adjacent.json`, SHA-256
  `ea74a5860e8fde552575ffaf7678e0542cf8c8081be8e2d29e624dc27fee50d6`.
- `result.json`, SHA-256
  `eab598ecedf08c6d3927c82bcf81160407d96bc7c6c84a761d3964cf6c512638`.
- `build-and-suite-transcript.log`, SHA-256
  `a810db96297ff0fe1b2a365bc02d4b78a97d41bd7b919785c55d117b033ecc68`;
  `dotnet-1.log` through `dotnet-4.log` retain restore/build output.
- Development roots `task105-dev01` through `task105-dev04` retain their
  original result/build/transcript and any completed fixture artifacts.

NOT RUN: independent Verifier review, other historical suites, private assets,
Dataset/consumer scans, Unity/MCP/BatchMode, AIServer Memory/Wiki, release,
install/deploy, Index/Full Rebuild, representative performance or <=600s
product-target acceptance, process termination, persistent environment/PATH
writes, staging/commit/push. Prior PARTIAL/WARNING and TASK-104 evidence remain
unchanged.

Completed: frozen TASK-105 implementation and owned source/generated chain.
Next actor: Verifier (`resdb.verifier.deep`, via parent under existing grant).
Next action: independently review this stable snapshot and retained evidence
read-only, return one consolidated report without rerunning checks.
Gate: independent source/generated Verdict; deployment and operational runs
remain separately unauthorized.

### Independent Verifier Result — 2026-10-16 — immutable read-only record

Actor: `resdb.verifier.deep`, separate subagent, `gpt-6.1-sol` / `high`.
Functional verdict: **PASS**. Evidence status: **COMPLETE**, limited to the
TASK-105 source/generated gate. Findings: **none**. Parent persists this report;
Verifier modified no source, task, configuration or evidence and did not rerun
builds or tests.

Frozen binding independently confirmed:

- Branch `codex/resdb-development`; HEAD
  `16c5cb09a397abc644d8e54155e346c461d59c69`.
- Independently recomputed source snapshot SHA-256
  `174621feb7f7412cb3e431cead4ca9bee6c0631b6ac1c4b8ca61bf6aedf63710`,
  matching the frozen result and both receipts.
- Run `20261016T044546565Z`: success, 58.730s; Harness and Production builds
  zero warnings/errors; primary **9/9**, specified adjacent suite **9/9**.
- Primary, adjacent, result and transcript SHA-256 match the Coder Result.
  Environment evidence is `unchanged`, cleanup `removed`; the owned run root
  is absent. Original development-failure evidence remains preserved.

Review conclusions:

- Lightweight and complete diagnostic events share one validation core.
  Ordinary Provider avoids full diagnostic objects and diagnostic-only field
  conversions. Immutable scalar strings and diagnostic coordinate/value
  adaptation preserve required lifetimes and output.
- Active key/index segments restore parent length on container exit. Recognized
  references receive independent completed path strings; non-reference mapping
  descendants remain traversed. No lost references, reused paths or relation
  classification regression was found.
- Actual Provider/ordinary Worker/Writer/publication fixtures compare outputs
  against independent goldens, including complex escaping, Unicode, empty keys,
  nested sequences, six reference-key orders, detailed diagnostics and document
  coordinates. Failure/cancellation checks retain reasons and provisional cleanup.
- V4 still explicitly enables `retainDocumentSummaries: true`; required counts,
  local coordinate checks and global transforms remain intact. Its deferred
  summary-retention policy was not reopened.
- Primary receipt is written with `CreateNew`, flushed and closed before
  adjacent dispatch; runner `finally` retains the separate receipts.

Reduction evidence is valid for the bounded generated workload: complete
diagnostic objects **4,882 → 0**, sampled thread allocations
**2,080,752 → 1,408,632 bytes**. The **1,282** eager full-path count is derived
from the prior algorithm; **1** current full-path render is Harness-measured.
These are generated work-reduction evidence, not representative throughput,
peak-memory or real-project speedup proof.

NOT RUN: repeated builds/tests, other historical suites, Unity/MCP/BatchMode,
AIServer, private resources/consumer scans, actual Index/Full Rebuild, deployment,
release or Git writes. Representative performance, complete real-project
publication and the `<=600s` product target remain **DEFERRED**. Existing
PARTIAL/WARNING records remain unchanged.

Completed: independent frozen-scope review; TASK-105 source/generated gate closed.
Next actor: User/Planner.
Next action: align the next operational acceptance scope and authorization.
Gate: no repair or expanded review required; deployment, real-project execution
and Git publication require their own authorization.
