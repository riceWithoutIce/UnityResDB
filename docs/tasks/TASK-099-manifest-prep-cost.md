# TASK-099: Manifest preparation cost attribution

## Status

DONE

- Parent task: `TASK-098`
- Active actor: none; independent frozen-scope review PASS on 2026-10-15.
  Source/generated scope is complete; representative measurement remains pending.
- Preparation attribution is diagnostic work; optimization, local release,
  consumer installation and a representative Full Rebuild remain separate
  decisions informed by its evidence.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: lazy enumeration overlaps external sorting; timing must
  distinguish nested operations while preserving production failure, cancellation,
  bounded memory and terminal diagnostic semantics.

## Objective

Explain the preparation interval inside the real Full Rebuild v2 candidate
build, before resource processing begins. Add bounded observations separating
Manifest collection/meta parsing/classification, sorting/persistence and
readback validation. Use those observations to inform a later optimization
decision while preserving the current execution order and guarantees.

The existing ZT run at admission +299.9s reported 0/0; at +330.2s it reported
1835/133989. Those samples locate a reporting transition, not exact preparation
subphase durations. The 56.1s inventory phase and 693.5s interrupted candidate
phase do not resolve costs within Manifest preparation.

## Scope

- The production `SourceEpochProductionWorkerSession.BuildInitialCandidateAsync`
  Manifest preparation call and its existing metrics snapshot/terminal receipt
  consumers.
- `ReconcileManifestStore.Publish` and its directly invoked record enumeration,
  bounded sorting/persistence and `Open` validation boundaries. Keep observations
  optional for other existing callers.
- Fixed-size attribution types/codec in the existing candidate-cost diagnostic
  path, with a clearly versioned diagnostic extension as needed. Preserve
  historical evidence; development compatibility readers are not required.
- A focused generated contract suite, Harness-only dispatch, owned runner source
  identity and production/Harness graph inclusion, plus one adjacent suite.
- A dated measurement addendum in `docs/contracts/index-job-phase-timing-v1.md`.

## Measurement contract

- Observe the same production call path and lazy input that execution consumes.
  Do not materialize all records, enumerate them again, reorder operations or
  perform an extra source/meta read to obtain timing.
- Record one preparation total and three fixed named components: collection/
  classification/meta parsing; sorting/persistence; readback validation. Define
  exact coverage, nesting, count and completion semantics in the addendum.
- `Sort(records)` consumes the source iterator. Its inclusive duration already
  includes time obtaining records. Separate that nested time with local ticks
  from the same monotonic clock before converting units, or use equally precise
  direct boundaries. Do not label the inclusive sort interval as sort-only.
- Sorting/persistence includes its necessary record validation, JSON encoding,
  intermediate/final file work, identity-index construction, hashes and descriptor
  work as declared. Readback covers the existing `Open()` invoked by `Publish()`.
  State any setup/teardown overhead or gaps rather than inventing attribution.
- Total/components describe one preparation invocation; do not subtract global
  counters belonging to other invocations. Component arithmetic may claim a
  partition only if its covered boundaries actually establish one.
- Retain elapsed work on exceptions/cancellation. Distinguish entered/completed,
  interrupted, unentered and collection-disabled states; unavailable measurement
  is not measured zero. Preserve partial evidence when the existing terminal
  result path remains able to produce diagnostics.
- Reuse the current result/job/launch digest binding and terminal-only diagnostic
  publication with the existing 65,536-byte receipt limit. Diagnostic failures
  remain subordinate to the initiating result and never alter publication or
  cleanup disposition.
- Use fixed counters/scopes. Iterator clock/counter overhead must be disclosed;
  generated enabled/disabled observations are advisory and cannot prove a
  representative-project overhead percentage. No per-resource records, retained
  payloads, unbounded logs, periodic disk writes or added resource I/O.
- Existing Worker phase names/boundaries and ordinary-route/provider/Aggregator
  measurements retain their meanings. Preparation is nested in candidate build;
  do not sum the two as independent wall time.

## Constraints

- Retain one zero-content Inventory and its downstream reuse, single required
  meta parse/projection reuse, scope/root ownership checks, global path/GUID
  checks, persisted Manifest validation and current per-source stability rules.
- Retain current preparation and processing order, sequential resource dispatch,
  content-stream capacity, parser concurrency, single database writer, bounded
  queues/memory, batching/transactions, cancellation and stop-budget policy,
  publication, prior-generation continuity and cleanup behavior.
- Coder is the sole writer when implementation is authorized. Independent
  Verifier reviews the stable Result read-only; parent persists its report.
- Preserve dirty workspace changes, immutable attempts and protected ZT,
  FixtureProject, installed Runtime, existing index and captured evidence.
- Use existing guarded toolchain invocation and process-local settings. Do not
  write User/Machine environment variables or persistent PATH.
- Do not query AIServer Memory/Wiki, read private resources/Dataset, launch or
  operate Unity/MCP, run Index/Full Rebuild, deploy Runtime, terminate processes,
  or stage/commit/push as part of this source/generated task.

## Non-goals

- Removing checks, consolidating Manifest passes, streaming processing ahead of
  complete Manifest validation, or changing resource concurrency.
- UI simplification implementation, per-resource preparation timing, parser/SQL
  optimization, commit-frequency changes or new resource-protection policy.
- Claiming a speedup, identifying the real-project dominant subphase without
  measurements, or completing representative-index/performance acceptance.

## Acceptance Criteria

- [x] A bounded versioned diagnostic extension exposes the declared preparation
  total and components on the actual production path, with explicit nested or
  exclusive semantics and interrupted/unentered/disabled states.
- [x] Deterministic clock fixtures distinguish lazy collection from sort work,
  prevent double counting and retain elapsed work when enumeration or validation
  fails/cancels. Arithmetic checks use ticks before conversion.
- [x] Generated production-path fixtures cover successful Manifest preparation,
  global duplicate rejection, failure/cancellation before preparation completes,
  disabled diagnostics and diagnostic publication failure. They preserve exact
  initiating reason/outcome and expected generation/cleanup behavior.
- [x] Enabled/disabled observations have equivalent Manifest records/descriptor
  identity and route results for the same generated inputs. Collection does not
  cause a second resource enumeration/read, or relax memory/record bounds.
- [x] Strict bounded codec, source/result binding and the unchanged ordinary
  provider/Aggregator timing consumers remain consistent.
- [x] Production and Harness graphs build through their actual dependencies with
  zero warnings/errors; focused fixtures and the named adjacent suite pass.
- [x] Independent Verifier returns one consolidated frozen-scope verdict; repair
  rechecks are limited to its findings and immediate regression.

## Gate Classification

- Functional hard gates: attribution boundaries/codec, actual production-path
  coverage, bounded collection, initiating-result preservation and scoped checks.
- External prerequisites: none for source/generated verification.
- Evidence warnings: absent real-project timing and advisory generated overhead
  do not establish representative performance acceptance.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Add the Harness selector `focused-manifest-preparation-cost` to the existing
  owned runner, including its serial production and Harness build paths.
- Frozen command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-manifest-preparation-cost -HardTimeoutSeconds 600`.
- Single adjacent suite: `CandidateCostDiagnosticsContractTests.RunFocused`,
  retaining its existing assertions. Record primary and adjacent counts
  separately; selector dispatch must require the declared counts and all PASS.
- Development allowance: up to 20 cumulative minutes of affected builds/focused
  self-checks. Routine in-scope compile/wiring/fixture corrections may use that
  allowance; preserve failure evidence and report any check exceeding 10 minutes.
- After stabilizing source, execute one frozen owned restore/build/focused chain
  with a total 600s limit. Stop on the first frozen-chain build, behavior, timeout,
  source/lock drift, ownership, evidence or cleanup failure; record PARTIAL and
  return to User/Planner. A failed frozen chain does not authorize another attempt.
- Use runner-owned pinned locked restore and serial Release/win-x64 no-restore
  builds. Preserve production/Harness boundaries and avoid duplicate manual runs.
- Result names the snapshot, changed files, exact commands/exits, fixture counts,
  original errors, cleanup/evidence outcome, measured overhead limitations and
  NOT RUN scope. Independent review follows a stable passing source result.

## Result

Implementation authorized on 2026-10-15 by User reply "同意授权" to the prepared
task and serial Coder-to-Verifier grant. The grant covers the
listed development allowance and one frozen source/generated chain; release,
installation and operational execution remain separately scoped.

### Coder Result — 2026-10-15 — immutable

Functional verdict: PASS (source/generated Coder evidence)
Evidence status: WARNING (representative timing and independent review remain separate)

Completed implementation:

- The actual v2 `SourceEpochProductionWorkerSession.BuildInitialCandidateAsync`
  passes an invocation-local measurement to the existing `Publish`. Optional
  callers keep their existing behavior. The same lazy scanner is consumed once;
  no added resource reads, materialization, dispatch or persistence changes.
- Candidate-cost v3 adds `manifest_preparation` v1 with four fixed spans. Local
  iterator ticks are subtracted before conversion; total/components partition
  preparation ticks. Entered/completed/count semantics preserve interrupted,
  unentered and disabled states. Existing ordinary four phase aggregates, route
  totals and provider/Aggregator meanings remain unchanged. Historical receipts
  are not modified. The TASK-097 fixture's schema assertion now follows the
  current version constant; its behavioral assertions are retained.
- Harness-only dispatch and compile exclusion preserve the production boundary.
  Owned runner includes this selector in both actual graph paths. Its existing
  source enumerator automatically includes both new files and the timing contract;
  post-run recomputation matches the frozen digest below.
- Generated fixtures execute actual production preparation, global duplicate
  checks, before-completion failure/cancellation, prior-generation continuity,
  candidate cleanup, terminal publication, strict bounded codec/result binding,
  disabled behavior and subordinate diagnostic publication failure. Direct
  deterministic fixtures cover lazy subtraction, throwing/cancelled iteration,
  existing `Open` failure, record-validation interruption, one enumeration and
  exact enabled/disabled Manifest payload/descriptor equality with bounded sort.

Task-specific changed files (not inferred from the pre-existing dirty diff):

1. `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ManifestPreparationCost.cs` (new)
2. `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ManifestPreparationCostContractTests.cs` (new)
3. `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ManifestReconcile.cs`
4. `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
5. `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`
6. `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/CandidateCostDiagnostics.cs`
7. `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/CandidatePhaseAttributionContractTests.cs`
8. `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
9. `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/UnityResDB.ProjectService.Poc.csproj`
10. `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
11. `docs/contracts/index-job-phase-timing-v1.md`
12. This task card (Result/status only after the frozen snapshot).

Exact command for each owned chain:

```powershell
pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-manifest-preparation-cost -HardTimeoutSeconds 600 -RunId <run-id>
```

| Stage/run-id | Exit | Elapsed | Primary | Adjacent | Original error |
| --- | --- | --- | --- | --- | --- |
| Development `task099-dev01` | 1 | 50.388s | 2/3, stopped | NOT RUN | Fixture expected `manifest_descriptor_invalid` from `{}`, existing `Open` correctly returned `manifest_schema_unsupported`; fixture changed to malformed JSON `{`. |
| Development `task099-dev02` | 1 | 46.940s | 4/5, stopped | NOT RUN | Fixture incorrectly expected Stable Reader meta count 2, actual 0; corrected to preserved count 0 and exact existing `LastSession.ManifestMetaBytesRead` equal to generated meta lengths. |
| Development `task099-dev03` | 0 | 48.520s | 9/9 | 11/11 | none |
| Frozen `task099-frozen01` (only attempt) | 0 | 47.855s | 9/9 | 11/11 | none |

Development cumulative affected-chain allowance used: 145.848s / 1200s.
No check exceeded 10 minutes. All four runs' Harness and Production graphs built
serial Release/win-x64/no-restore through pinned locked restore and actual
references, with zero warnings and zero errors. Frozen Harness build 18.66s;
Production Sidecar dependency graph build 18.76s. No duplicate manual builds or
out-of-scope test suites ran. Original failure receipts remain immutable at:
`.codex-artifacts/unityresdb-validation/evidence/project-service/<run-id>/result.json`.

Frozen source snapshot SHA-256:
`1d2b9639ef2970edfeda7a65ed629cb32fce8bf6eee5bf7c593e2675d6f0b0f4`.
After-chain source digest recomputation: exact match. Lock digest guards passed
before/after restores/builds/execution; no lock file was edited. New collector
SHA-256: `69e40854ed345ee916028eca8d70334bd43007279f62e32de1d5ea1e66a18cd9`;
focused fixture SHA-256:
`82865a106df8daf90e54e1dc9c433f863c9f34e395b5b659d71333abfeeede71`;
timing contract SHA-256:
`e2b7cced411a2229a499f58692f431113027129dfd5df21dbdcc8c3becd13a0f`.
Task Result is outside runner source identity and does not change that snapshot.

Frozen evidence receipt records `status=success`, `original_error=none`,
`cleanup_outcome=removed`, `cleanup_error=none`, `persistent_environment=unchanged`.
All development receipts also record removed cleanup and unchanged persistent
environment. The frozen owned run path is absent after completion. Only owned
generated validation directories were removed by the existing runner; immutable
evidence is retained. Guarded SDK settings were process-local; no User/Machine
variables or persistent PATH were written. No external process was terminated.

Frozen advisory generated observation: enabled 779834us / disabled 160901us;
process allocations 7694000 / 6941608 bytes. These are two generated full-route
runs with order/cache/scheduler and all-diagnostics confounding, not isolated
preparation overhead, a speedup, representative-project attribution, or an
overhead-percent acceptance. No real-project dominant subphase is claimed.

Protection/NOT RUN: preserved pre-existing dirty code/config/FixtureProject and
all prior evidence; no protected ZT/FixtureProject edits or reads, private
resources/Dataset/SQL queries, Unity/MCP, real Index/Full Rebuild, Runtime deploy,
AIServer Memory/Wiki, staging/commit/push, or persistent environment changes.
The generated fixtures' owned synthetic candidate databases are within scope.
No full regression, device/performance/release/consumer acceptance was run.
Independent Verifier is NOT RUN at Coder release and remains the next gate.

Completed: frozen source/generated implementation and owned verification passed;
Coder writer released with no running build/test process.
Next actor: Verifier.
Next action: one independent read-only frozen-scope review of this stable Result.
Next handoff: parent admits the already-authorized `resdb.verifier.deep`; no new
source changes or frozen acceptance retry are authorized by this Result.

### Independent Verifier Result — 2026-10-15 — immutable

Functional verdict: PASS
Evidence status: WARNING
Findings: no frozen-scope issue requiring repair; no BLOCKER.

Parent persisted the independent read-only report after Coder released its
stable snapshot. Verifier independently recomputed the existing source identity:
`1d2b9639ef2970edfeda7a65ed629cb32fce8bf6eee5bf7c593e2675d6f0b0f4`.
Collector, fixture and timing-contract SHA-256 values also match the Coder Result.

Review confirmed:

- Invocation-local ticks separate lazy collection from sorting/persistence before
  conversion. Total/component partition, entered/completed/count and interrupted,
  unentered/disabled states match the measurement contract.
- Production uses the same Inventory/lazy scanner. Bounded sort, global checks,
  persistence and Open validation retain their order; no added resource read,
  second enumeration or processing concurrency change was found.
- Fixtures assert deterministic timing boundaries, exception/cancel partial data,
  single enumeration, descriptor/payload equivalence, production success/duplicate
  GUID/interruption, prior-generation continuity, cleanup and diagnostic failure
  isolation. Existing result binding and TASK-097 metric meanings are retained.
- Harness dispatch requires primary 9 and adjacent 11 all PASS. Production excludes
  the fixture; the owned runner includes the actual Harness/Production graphs.

Frozen receipt `task099-frozen01/result.json` is consistent with success,
47.855s, primary 9/9, adjacent 11/11, no original error, removed cleanup and
unchanged persistent environment. Original development failure receipts remain.
Dual-graph zero-warning/error build statements rely on the stable Coder Result;
Verifier did not repeat builds or tests.

WARNING concerns measurement applicability: generated enabled/disabled values
are whole-route observations confounded by cache/order/scheduling and other
diagnostics. They establish neither preparation overhead percentage nor
representative-project benefit.

Verifier NOT RUN: restore/build/test reruns, Unity/MCP, private resources/SQL,
real Index/Full Rebuild, Runtime publication/installation, performance/device/
consumer/release acceptance. No files/environment were modified, no Coder contact
or added work occurred and no Git mutation was performed.

Completed: independent frozen-scope source/generated review PASS; TASK-099 DONE.
Next actor: User/Planner.
Next action: align a separately scoped release/install and representative
measurement, or another evidence-based next step. No optimization/run is implied.

## Next

- Actor: User/Planner.
- Action: agree the target/action and evidence boundary for obtaining real
  Manifest preparation measurements with the accepted implementation.
- Gate: task authorization covers source/generated work only; release/install
  and representative-project execution retain their own target/action gates.
