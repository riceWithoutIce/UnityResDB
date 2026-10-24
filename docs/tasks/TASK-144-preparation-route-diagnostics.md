# TASK-144: Preparation and route diagnostics

## Status

DISPATCHED TO CODER — 2026-10-21. User approved both diagnostic slices after reviewing TASK-143's slowdown evidence. This task covers source implementation and bounded local generated-input validation only.

- Parent task: `TASK-143`.

## Execution Profiles

- Execution mode: subagent; no cross-session dispatch.
- Coder: `resdb.coder.deep`, sole source writer.
- Verifier: `resdb.verifier.deep`, independent read-only after a stable Coder Result.
- Reasoning: inherit main session at each role's dispatch; no override.
- Selection reason: cross-module production observation wiring, receipt semantics, snapshot consistency, and failure containment.

## Objective and hypothesis

TASK-143 reached only 45,369/133,989 records in 599.398 seconds. Compared with TASK-140, preparation increased from 181.415s to 216.963s and first dispatch from 231.750s to 287.390s; the traversal interval also progressed more slowly while the Worker remained CPU-active at about two aggregate CPU seconds per wall second. Existing collection groups explain preparation totals but do not identify the responsible sub-boundaries, and terminal aggregation cannot distinguish less work from more expensive work at the same progress. The hypothesis is unresolved waiting/file-observation or per-work cost rather than a proven parser, disk, antivirus, or memory cause.

Serve the next causal decision by adding bounded, opt-in evidence at the existing production path. This is a diagnostic slice, not an optimization, concurrency change, cache change, or performance acceptance.

## Scope

- Existing production diagnostics and receipt wiring under `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`, principally `StartupPrefixDiagnostics.cs`, `ProductionProjectService.cs`, `ProductionManifestScanner.Path.cs`, `SourceEpochProductionWorkerSession.cs`, `FastFullRebuildProduction.cs`, and the existing protocol/receipt types only where additive fields are required.
- Focused generated fixtures and selector wiring in the existing Harness boundary, principally `StartupPrefixDiagnosticsContractTests.cs` and `Program.cs`.
- Owned task evidence only under `.codex-artifacts/task144-preparation-route-diagnostics-20261021/`.
- A narrow helper may be added under the same production source directory when needed for aggregate snapshot semantics.

## Frozen diagnostic design

### S1 — preparation detail

- Preserve the authoritative `collection` total and existing seven-group meanings. Add nested detail fields under a distinct `collection.detail.*` object or equivalent; do not create names under `collection.cost.*`, whose current reader treats them as additive spans.
- Detail boundaries are aggregate, disjoint where claimed, and tied to the existing control flow: `lease_open_and_initial_identity`, `fingerprint_before_after`, `bounded_buffer_read`, `source_prefix_open_read_close`, `final_meta_fingerprint`, and a clearly named classify/record remainder. Parent minus children may remain `unassigned`; it must not be labelled I/O.
- Add bounded counters for YAML prefix/non-prefix entries, fingerprint calls, prefix open/read calls and bytes, and presence outcomes. For presence retain the existing no-reparse behavior and error priority; count attribute success, missing, access/security, reparse compatibility, and actual `File.Exists`/`Directory.Exists` compatibility calls plus aggregate compatibility ticks. Do not write paths or bodies.
- Do not add extra open/stat/read operations, per-file scopes, per-file CPU, durable per-resource logs, or additional filesystem queries. Use local raw ticks and one aggregate update per existing boundary; diagnostic failures remain contained and cannot replace business errors.
- Keep default-off behavior free of new production scopes/samples and preserve existing receipt size/identity bounds and terminal semantics.

### S2 — low-frequency traversal snapshot

- At existing bounded milestone/status sampling points, add a fixed-capacity aggregate snapshot bound to the same job/worker/handoff/config/scope/fence identities. Each sample must carry synchronized `processed`, route completed/count, source bytes, facts and provider cumulative work counters, plus sample lifecycle (`complete`, `partial`, `inflight` or equivalent) and whether data was dropped/truncated.
- Samples must be low frequency and fixed/upper-bounded; do not write per-resource status, paths, or durable heartbeat records. Use anonymous/bounded active identifiers only if needed to disambiguate work, and keep existing heartbeat cadence unchanged.
- Keep CPU at process aggregate sample scope; do not claim per-route or per-thread CPU. Document that parallel cumulative CPU is not wall-additive. Preserve snapshot consistency so counters from one sample cannot mix different progress points.
- Record diagnostic collection/update cost as an evidence warning field where possible. Do not claim zero overhead or representative speedup.

## Constraints and non-goals

- Preserve all dirty/untracked state and create contemporaneous pre-edit copies/manifests for touched existing files. Do not reset, stage, commit, push, clean, install, launch Unity/MCP/Service, read the ZT consumer/resources, arm an observer, or run another real Full Rebuild.
- No parser, YAML, identity, lease, exclusion, queue, scheduling, writer, heartbeat, or cancellation behavior changes. No optimization is authorized by this task.
- Keep diagnostic default-off, bounded, fail-contained, identity-bound, and compatible with existing terminal receipt validation. Existing business errors, cancellation, and fail-closed behavior remain authoritative.
- Use the guarded isolated validation runner. Every SDK entry, including version probes, must set process `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`; compare User/Machine persistent environment and restore process variables. Do not use existing FixtureProject outputs.
- Do not query AIServer Memory/Wiki. Coder is sole writer; Verifier is read-only and returns one consolidated finding set after a stable result.

## Non-goals

- Explaining TASK-143 conclusively, proving disk/antivirus/parser causality, changing Full Rebuild speed, or claiming a <=600s result.
- Adding per-resource logging, exact OS syscall counts, path/body identifiers, or new durable status frequency.
- Delivery, installation, Unity validation, MCP, real resources, or a new performance run.

## Acceptance Criteria

- [ ] With diagnostics disabled, production behavior and existing receipt shape/identity remain unchanged and no new detail/snapshot scopes are emitted.
- [ ] With diagnostics enabled, S1 reports the declared preparation detail/counters, preserves seven-group totals and residual semantics, and does not double-count or mislabel unassigned work.
- [ ] With diagnostics enabled, S2 emits bounded same-point snapshots with synchronized progress/work fields and explicit partial/drop semantics, without changing heartbeat frequency or production results.
- [ ] Diagnostic faults, interruption, cancellation, malformed counters, and receipt-bound violations remain contained; initiating business errors and cleanup remain authoritative.
- [ ] Focused generated fixtures cover default-off/on, preparation counters, snapshot consistency/bounds, interruption and fault containment. The adjacent `focused-manifest-observation-reuse` selector remains passing.
- [ ] Stable Result records exact source delta, pre-edit/current manifests, selectors, budgets, and evidence limitations. It makes no real Full Rebuild or performance claim.

## Gate Classification

- Functional hard gates: production graph correctness, preserved business/error/cleanup semantics, default-off bypass, bounded identity-bound receipts, snapshot consistency, and focused checks.
- External prerequisites: none beyond the guarded local runner; Unity/consumer operations are outside this task.
- Evidence warnings: diagnostic overhead, generated inputs, unmeasured real distribution and unresolved causal attribution.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Primary selector: extend `focused-startup-prefix-diagnostics` with S1/S2 fixtures, retaining all existing fixtures.
- Adjacent regression: `focused-manifest-observation-reuse`.
- Two selector allowances, at most 300 seconds each cumulative including build and evidence bookkeeping; first semantic, protected-state, or identity failure stops the attempt. No retry or timing loop; preserve raw receipts and failed attempts.
- Verifier reviews stable source/evidence only and does not rerun SDK/tests, inspect the consumer, or modify files.

## Result

Coder appends a concise Result with actual model/reasoning (or unavailable), changed files, exact checks and budgets, functional/evidence verdicts, and remaining risks. Verifier appends one read-only Verdict after stable admission. Prior TASK-143 evidence remains immutable.

## Next

- Actor: Coder.
- Action: implement S1 and S2 within this card, run bounded local checks, and return a stable Result. Stable admission triggers the independent read-only Verifier; no delivery or real run follows automatically.

### Coder stable Result — 2026-10-21

- Functional: **PASS**. Evidence: **WARNING**. Stable source input digest `b92b61c3832993ea7ccd35f3b9ea199dcd81211ec38e9046e16c2d15d9f12ccb` (390 inputs); pre-edit 389-input digest `3fbe977bb5e67a133eb423c5b2ac9447909d8ac4448cc03c0ba37bf0357846f9`.
- Role: sole Coder; model/reasoning **unavailable**, native parent inheritance without override. No other agent was dispatched by Coder.
- Exact delta: seven existing files under `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`: `IndexWorkerProductionRoutes.cs`, `IndexWorkerRuntime.cs`, `ProductionManifestScanner.Path.cs`, `ProductionProjectService.cs`, `SourceEpochProductionWorkerSession.cs`, `StartupPrefixDiagnostics.cs`, `StartupPrefixDiagnosticsContractTests.cs`; one new helper `StartupWorkDiagnostics.cs`. The runtime/route additions carry opt-in route-local work counters only, not scheduling, provider behavior, parser or writer changes. Existing selector was extended; `Program.cs` required no edit.
- S1: fixed-field nested detail, raw local tick accumulation, one aggregate update at existing boundaries, source prefix/fingerprint work, final meta fingerprint, and presence outcome/compatibility call counters. No new filesystem queries. The authoritative collection groups retain their old names and meanings; child ticks are never `collection.cost.*`. Parent-minus-child values explicitly remain unassigned classify/record/callback/cleanup/diagnostic work, not I/O.
- S2: a route-local work bundle follows the existing execution context, joins progress at the serialized scheduler accept callback, and samples the committed completed-work prefix no more often than every 30 seconds plus terminal. Capacity is 64 (63 periodic + reserved terminal). Inflight and finished-but-uncommitted bundles are explicitly excluded and counted. Source/meta bytes are logical manifest work lengths; source read bytes are observed read work. Facts mean emitted provider facts, not deduplicated database edges; V4 fact coverage is marked partial. CPU is sampled process aggregate only; parallel provider/route cumulative duration is not wall-additive. No new durable status or heartbeat frequency.
- Primary `focused-startup-prefix-diagnostics`: **10/10 PASS**, Harness and Production graph builds **0 warnings / 0 errors**. Valid `task144-startup-b` attempt 51.801 seconds, plus preserved 0.871-second shell setup failure = **52.672 / 300 seconds** before final evidence bookkeeping. Coverage includes real generated production route off/on equivalence, counters and bounds, partial/inflight snapshot consistency, malformed input and fault containment, cancellation/receipt/lease cleanup.
- Adjacent `focused-manifest-observation-reuse`: **16/16 primary + 9/9 adjacent PASS**, Harness and Production graph builds **0 warnings / 0 errors**. `task144-presence-a` attempt **107.879 seconds**; conservative wrapper tally **108.749 / 300 seconds** includes the earlier setup charge as well. No semantic retry occurred. Both attempts preserved identical before/after source digests, unchanged User/Machine persistent environment, SDK `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`, and restored process variable.
- Setup/evidence warning: initial Windows PowerShell 5.1 entry failed before SDK start in existing Common.ps1 `Contains` overload compatibility; preserved in `setup-shell-failure.json`. Main task authorized correcting the shell to pwsh 7.6.5 under the existing allowance. The primary invocation initially used the standard workspace-local `.codex-artifacts/unityresdb-validation` root, not the owned task root; it is preserved and its retained evidence was copied into the task root without deleting the original. The adjacent invocation used explicit task-local validation root. Both isolated run scratch directories were removed by the runner's declared cleanup.
- Evidence: `.codex-artifacts/task144-preparation-route-diagnostics-20261021/` contains `pre-edit/files/`, pre-edit/current input manifests, `changed-source-files.json`, exact `source-delta.patch` against contemporaneous pre-edit copies, `coder-result.json`, both command receipts/transcripts and retained runner evidence. No HEAD-wide diff was treated as this slice.
- Evidence warnings: diagnostic overhead is nonzero; `DiagnosticUpdateTicks` covers aggregate detail/commit collection and is only a lower bound (not route-local update, Begin/Finish lock, clock, serialization or all collector overhead). Generated adjacent fixture reported enabled 666881us versus disabled 146771us and process allocations 7728288 versus 6920776; this combines all enabled diagnostics, ordering/cache/scheduler effects and is **not** attribution to this delta or representative performance evidence. Long inflight work has no newly forced heartbeat sample; the next completion or terminal marks its state. No speedup or conclusive TASK-143 cause is claimed.
- Not run: consumer/resources, Unity, Service/MCP, installation/delivery, real Full Rebuild, performance acceptance, commit/push/publish. Original dirty/untracked state retained.
- Stable admission: Coder has stopped source writes. Next actor is independent read-only Verifier; no automatic delivery or real run.

### Independent Verifier verdict — 2026-10-21

Functional **PASS** / Evidence **WARNING**; **0 BLOCKER, 1 P2 FOLLOW-UP**. Returned by the independent read-only Verifier and persisted by Planner. Actual model/reasoning unavailable; native inheritance was not overridden. No SDK/test rerun, Unity/consumer/resource access, file modification or Coder contact by Verifier.

- Verified all 390 current source inputs, 389 pre-edit copies and 427 stable evidence entries against their hashes. Exact delta is the declared eight files; stable-evidence-manifest SHA-256 `3ba0fc6ae2061c8322f356a50088103683b10ae88dda1097aab740ada3d02aea`.
- S1 preserves seven-group/authoritative collection meaning, excludes detail from `collection.cost.*` sum, introduces no filesystem queries or changed error priority, and bypasses new scopes/samples when disabled.
- S2 commits completed route bundles through the serial accept callback, binds processed and cumulative work at the same point, explicitly excludes/counts inflight and uncommitted work, and retains capacity 64 with 30-second completed-boundary sampling plus a reserved terminal slot. No new durable heartbeat/status frequency.
- Original receipts/transcripts support main 10/10 and adjacent 16/16 + 9/9; independent Harness/Production outputs are validated. Source and persistent environment are unchanged across both intervals; SDK guard/process restoration evidence is retained. SDK-before-start shell setup failure and retained evidence-root deviation do not constitute a semantic retry.

**P2 FOLLOW-UP — allowed ordinary scene timeout undercounts emitted YAML facts while marking them complete.** In `IndexWorkerRuntime.cs:1744` and `:1818`, the permitted `.unity/file_timeout` branches publish a failure receipt then return normally; `bridge.FactCount` is added only on the successful completion path at `:1845`. `SourceEpochProductionWorkerSession.cs:913` sets `FactsPartial` only for V4 ownership. If a scene emits a FactBatch before its allowed timeout, its completed bundle therefore omits those emitted YAML facts while `FactsPartial=false`. This can mislead per-fact diagnostic interpretation, but changes no business result, database, publication or cancellation behavior. The recommended bounded repair is to count that branch or mark it partial; recheck only this branch and adjacent successful completion. User decides repair, deferral or risk acceptance under the supplied AGENTS review boundary. No repair was applied.

Existing V4 partial coverage, long-inflight sampling limits, overhead lower-bound semantics and generated-input limitations remain warnings. This verdict does not establish real Full Rebuild speedup or resolve TASK-143 causality.

### Current handoff

- Source implementation and independent review are complete; the P2 disposition is pending User decision.
- Next actor: User / Planner. Recommended next action: authorize marking the permitted scene-timeout branch partial with focused repair/recheck before using these counters for real causal analysis.
- No delivery, installation or real run is authorized or started by this handoff.

### Authorized P2 repair — 2026-10-21

User approved the recommended local repair with “同意”. This is a separate bounded repair attempt of the original scene-timeout finding; the preceding Result, Verdict and manifests remain immutable.

- Execution: same sole Coder, then independent read-only Verifier; native main-session model/reasoning inheritance, no override, no cross-session routing.
- Baseline: verified stable source digest `b92b61c3832993ea7ccd35f3b9ea199dcd81211ec38e9046e16c2d15d9f12ccb` (390 inputs). Preserve contemporaneous pre-repair copies and attribute the exact repair delta; unexplained drift stops admission.
- Scope: mark provider facts explicitly partial on BOTH existing allowed ordinary scene `file_timeout` paths, carry that flag through the existing route-local diagnostic bundle into completed-work snapshot, and test this finding plus adjacent successful completion. No change to business timeout policy, emitted facts, receipts, cancellation, cleanup, publication, S1 timing or sampling cadence. Unknown omitted counts must not be presented as complete or converted into known zero.
- Files: narrow diagnostic wiring in `IndexWorkerRuntime.cs`, `StartupWorkDiagnostics.cs`, `SourceEpochProductionWorkerSession.cs` and the existing `StartupPrefixDiagnosticsContractTests.cs`; another directly required diagnostic declaration may change only within the same production directory. No unrelated source/test edits.
- Evidence: new owned `.codex-artifacts/task144-preparation-route-diagnostics-20261021/repair01/`; preserve original evidence and use unique RunIds. All generated outputs/cache/temp remain in this workspace, with explicit task-local ValidationRoot.
- Verification: one `focused-startup-prefix-diagnostics` invocation retaining existing cases and adding generated production-branch coverage for both allowed timeout paths, including facts emitted before timeout, snapshot `FactsPartial=true`, and adjacent successful route `FactsPartial=false`. Use deterministic existing Harness controls where available; do not introduce sleeps or a production dependency on tests. Build Harness and real Production graphs through the existing guarded isolated locked-dependency runner.
- Budget: 300 seconds cumulative including build/test/evidence bookkeeping for this newly authorized repair allowance; routine setup/compile wiring correction may proceed within it, but stop on first semantic/protected-state/identity failure or exhaustion. Preserve failed receipts; no timing loop or broader regression.
- Tooling: pwsh, process `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before every SDK entry, User/Machine environment comparison and process-env restoration. Preserve all dirty state. No Unity/consumer/real resources/Service/MCP/delivery/install/real Rebuild/version-control mutation/AIServer queries.
- Stable repair Result must state exact delta, source identity, actual executed branch coverage, elapsed budget, raw receipts and remaining limitations. After Coder stops all writes, Verifier reviews only the original finding and immediate success-path regression using retained source/evidence, without rerunning tests or broadening review. Parent persists the Verdict.
- Current next actor: Coder. Repair/recheck authorized; delivery and real performance gates remain outside this grant.

### Coder repair01 stopped Result — 2026-10-21

- Functional **FAIL (repair acceptance incomplete)** / Evidence **PARTIAL**. Status **STOPPED_FIRST_SEMANTIC_FAILURE**; no retry or source edit after failure. Actual model/reasoning unavailable, native parent inheritance without override.
- Verified pre-repair baseline `b92b61c3832993ea7ccd35f3b9ea199dcd81211ec38e9046e16c2d15d9f12ccb` (390 inputs). Current stopped source `4192ba8c846d24e37d3c62d51e5faea5289de664377668c5ea28d455e255e675` (390 inputs).
- Exact four-file delta: `IndexWorkerRuntime.cs` adds a route-local diagnostic partial marker on BOTH permitted ordinary scene timeout return paths, plus Harness-only deterministic branch injection after the real generated provider emits its batches; `SourceEpochProductionWorkerSession.cs` preserves the marker with `|=` instead of overwriting it on completed route binding; `StartupWorkDiagnostics.cs` describes timeout omission partial coverage; `StartupPrefixDiagnosticsContractTests.cs` adds local-timeout, provider-declared-timeout and adjacent-success generated cases. No production timeout/publication/cancellation/cleanup policy changed.
- One authorized `focused-startup-prefix-diagnostics` invocation, RunId `r144p2a`, pwsh, explicit task-local `repair01/v` ValidationRoot. Harness and Production graphs built with **0 warnings / 0 errors**. Existing **10/10 PASS**; selector overall **10/13**, exit 1, first new local-timeout fixture failed. It ran the real generated scene provider, emitted **2 YAML facts**, and entered the deterministic local-timeout injection once, then observed terminal `source_epoch_candidate_invalid`. The fixture's downstream snapshot partial assertion was not reached. Provider-timeout and adjacent-success new cases **NOT RUN** because the suite stops at the first failure.
- Read-only failure explanation: the reused `ActivationHarness.WriteHandoff` sets `requireCompleteCandidate: true`; the unchanged `SourceEpochWorkerGate.cs` publication gate rejects a `valid_degraded` candidate under that policy. The new fixture incorrectly expected `code == 0 && Published == true`. This is a fixture acceptance expectation error, not evidence of a changed business policy. A subsequent attempt can validate the existing failed-terminal policy and its diagnostic snapshot instead; it must not change publication policy to satisfy the test. No correction or rerun was applied after the semantic stop.
- Command elapsed **117.041 seconds / 300 seconds**, before final evidence bookkeeping (runner's cumulative field was sampled 1ms earlier: 117.040 seconds). Both source digests match `4192ba...` before/after; persistent User/Machine environment unchanged; process variable restored; SDK global tools PATH mutation disabled. Owned scratch cleanup reports removed. Remaining allowance is not treated as permission to retry.
- New immutable repair evidence is under `.codex-artifacts/task144-preparation-route-diagnostics-20261021/repair01/`: pre-repair copies/manifest, exact source delta and hashes, current input manifest, command receipt/transcript, retained failure result and `coder-result.json`. Original TASK-144 evidence/manifests remain untouched. The unused `freeze-result.ps1` is a success-only helper guarded to reject a failed command; it was not executed; authoritative repair result is `coder-result.json`.
- Not run: Unity/consumer/real resources, delivery/install, Service/MCP, real Full Rebuild, performance acceptance, commit/push. No other agent was dispatched. Coder stopped all source writes; no PASS verifier admission is claimed. Next actor: User/Planner to decide a fresh bounded fixture-correction attempt.

### Independent repair01 stopped-evidence review — 2026-10-21

**STOPPED_FIRST_SEMANTIC_FAILURE; repair acceptance FAIL / Evidence PARTIAL; original P2 remains open.** Actual model/reasoning unavailable. Independent Verifier remained read-only, did not contact Coder, modify files, rerun SDK/tests, or broaden the review. Planner persists the returned verdict here.

- All 29 stopped-manifest evidence entries and 390 current source inputs match hashes; stopped-evidence-manifest SHA-256 `2f0edef853909db87a5270b365b082b930213d75f0d429110d6578f8c7bff05d`.
- Both permitted scene timeout branches call `MarkDiagnosticFactsPartial()` and completed-route binding uses `|=` to preserve it. This matches the intended static repair direction but is not completed runtime acceptance.
- Both builds report zero warnings/errors; existing ten fixtures passed. New local-timeout fixture failed first; provider-timeout and adjacent-success fixtures did not run. Raw receipt supports 117.041 seconds, unchanged source/environment and successful owned cleanup.
- The failure is an incorrect new fixture terminal expectation, not demonstrated business regression: `ActivationHarness.WriteHandoff` requires a complete candidate; the unchanged publication gate correctly rejects `valid_degraded` with `source_epoch_candidate_invalid`. `emitted=2, hooks=1` supports the real generated provider emitted facts and reached injection. The later snapshot-partial assertion was not reached.
- Minimal proposed next attempt: change only new fixture expectations. Both timeout modes must assert failed terminal, `Published=false`, `source_epoch_candidate_invalid`, then the completed route snapshot `FactsPartial=true`; success mode must retain normal publication and `FactsPartial=false`. Do not change production gate or timeout policy. Use a fresh RunId for the same focused selector, followed by read-only original-finding recheck. This new attempt is proposed, not yet authorized; the original remaining budget is not a retry grant.

Current next actor: User. Decide whether to authorize the described fixture-only correction and one new <=300-second guarded validation attempt plus focused independent recheck. No install or real Rebuild is proposed by this step.

### Authorized repair01 fixture correction — 2026-10-21

User authorized the proposed fixture-only correction with “同意”. This is a fresh bounded attempt after `STOPPED_FIRST_SEMANTIC_FAILURE`; all prior source, results and evidence remain immutable.

- Scope is limited to the new Harness expectations: both timeout modes must retain the existing failed terminal (`Published=false`, `source_epoch_candidate_invalid`) and then assert completed-work `FactsPartial=true`; the adjacent successful route must retain normal publication and `FactsPartial=false`. No production gate, timeout policy, receipt, cancellation, cleanup, sampling or S1 change.
- Baseline remains stable source `4192ba8c846d24e37d3c62d51e5faea5289de664377668c5ea28d455e255e675` (390 inputs). Preserve pre-edit copies and use a new RunId/evidence directory under `repair01/`; unexplained drift stops admission.
- One `focused-startup-prefix-diagnostics` invocation, keeping existing cases and the three new cases, through pwsh and the guarded isolated locked-dependency runner. Build Harness and Production graphs; set `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before every SDK entry, compare persistent User/Machine environment, and restore process variables.
- Fresh cumulative allowance: <=300 seconds including setup, build, test and evidence bookkeeping; first semantic/protected/identity failure stops; no retry or timing loop. After Coder stops all writes, independent Verifier reviews only this corrected fixture and the original P2 propagation finding, without rerunning SDK/tests or broadening scope.
- No Unity, consumer, real resources, Service/MCP, delivery/install, real Full Rebuild, version-control mutation or AIServer query.
- Current next actor: Coder; stable PASS is required before the focused Verifier recheck.


### Coder repair01 fixture-correction stable Result — 2026-10-21

- Functional **PASS** / Evidence **WARNING**. This is the separately authorized fixture-correction attempt after the prior first-semantic-failure stop. Model/reasoning unavailable; native parent inheritance without override.
- Baseline source remained `4192ba8c846d24e37d3c62d51e5faea5289de664377668c5ea28d455e255e675` (390 inputs) before correction. Current source is `4e3c48a44e9e26a1d3e07656268c295eb58c14ceee81f9dbfb194c56ed39d386` (390 inputs). The only source delta in this correction is the existing Harness file `StartupPrefixDiagnosticsContractTests.cs`: three new branch fixtures now expect the unchanged publication policy: timeout cases return `code=1`, `Published=false`, `Reason=source_epoch_candidate_invalid`; success returns `code=0`, `Published=true`. Production code and the prior diagnostic repair are unchanged.
- RunId `r144p2b`; one pwsh guarded isolated invocation, explicit task-local ValidationRoot, `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`, persistent environment unchanged and process variable restored. Harness and Production graphs built with 0 warnings / 0 errors. Elapsed **116.449 / 300 seconds**, no retry.
- Focused selector completed **13/13 PASS**. Existing 10 fixtures remained passing. Local timeout: real generated provider emitted 2 facts, existing candidate gate failed closed, completed snapshot `Facts=0`, `FactsPartial=true`. Provider-declared timeout: same existing failure terminal and `FactsPartial=true`. Adjacent success: emitted 2 facts, published successfully, `Facts=2`, `FactsPartial=false`.
- This confirms the original P2 repair propagation without changing business timeout/publication, receipt, cancellation, cleanup, sampling, or S1 behavior. Unknown facts omitted by timeout are not converted to complete zero; the aggregate is explicitly partial. Generated deterministic branch injection is Harness-only and does not measure real timeout timing or performance.
- Evidence: `.codex-artifacts/task144-preparation-route-diagnostics-20261021/repair01/correction01/` contains pre-correction source copies/manifest, current manifest, exact delta, command receipt/transcript, task-local validation evidence and `coder-result.json` (SHA-256 `5faad774071d37a84e72af9da10693b2beed60810e74821521e68a6f35f6ab21`). Previous repair evidence and failure receipt remain immutable.
- Not run: Unity, consumer/resources, installation/delivery, MCP/Service, real Full Rebuild, performance acceptance, commit/push. Coder stopped all writes; independent read-only Verifier may review only the original P2 finding and this immediate fixture correction.

### Independent repair01 correction verdict — 2026-10-21

**Functional PASS / Evidence WARNING; original P2 FOLLOW-UP CLOSED; 0 BLOCKER.** Actual model/reasoning unavailable. Independent Verifier remained read-only and reviewed only the original finding and immediate success-path regression.

- Only `StartupPrefixDiagnosticsContractTests.cs` changed in this correction; the three production repair files were unchanged. Current source SHA-256 is `4e3c48a44e9e26a1d3e07656268c295eb58c14ceee81f9dbfb194c56ed39d386`; pre-correction comparison shows only that test-file delta.
- All 22 stable evidence entries match hashes; manifest SHA-256 `5cf95e6c9dbe44150921f0b90caaca22228dc4407fc5fa9c36d07509fbb2ea5d`.
- Run `r144p2b` completed `focused-startup-prefix-diagnostics` **13/13 PASS** in 116.449/300 seconds. Harness/Production builds reported zero warnings/errors; SDK guard, persistent environment and process restoration checks passed.
- Both local/provider timeout branches emitted two facts, retained the existing `source_epoch_candidate_invalid` / `Published=false` terminal, and produced `Facts=0, FactsPartial=true`. The adjacent success branch produced `Published=true`, `Facts=2, FactsPartial=false`.
- The partial marker propagation and adjacent success path are therefore verified. The fixture correction only aligned expectations with the unchanged failed-terminal policy; it did not change production gate, timeout, publication, cancellation, cleanup or sampling behavior.
- Evidence remains limited to Harness deterministic injection and does not establish real timeout timing, performance, Unity, consumer or Full Rebuild behavior. No delivery or real run follows automatically.

Current next actor: User / Planner. TASK-144 source diagnostic slice and the original P2 review are complete; any real diagnostic delivery or Full Rebuild attempt requires a separate operational authorization.
