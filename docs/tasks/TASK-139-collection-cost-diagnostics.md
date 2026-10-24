# TASK-139: Production collection cost diagnostics

## Status

CODER STABLE / READY FOR READ-ONLY VERIFIER — 2026-10-21. User approved the proposed diagnostic source slice with “好的 同意”. This grant covers implementation, bounded local self-checks and the subsequent independent read-only Verifier; not consumer delivery or another real run.

- Parent task: TASK-138.

## Execution Profiles

- Execution mode: subagent; no cross-session dispatch.
- Coder: resdb.coder.deep, sole source writer.
- Verifier: resdb.verifier.deep, independent read-only after stable Coder Result.
- Reasoning: native inheritance from main session at each role's dispatch; no override.
- Selection reason: production observation boundaries, failure containment and evidence correctness. Actual model/reasoning values must not be inferred from Profile names if not exposed.

## Objective and hypothesis

TASK-138 measured manifest preparation 320.979120s, including collection/classification/meta 313.982807s (97.82%). The complete manifest is a barrier before first route dispatch at 371.718422s. TASK-136 collection measured 230.913652s; neither single-version timing nor generated harness profiles establish historical causal regression. File acquisition/strong identity checks, meta decoding/parse and projection/hash remain unresolved contributors. Ordinary meta is acquired once and parsed once within collection; repeated metadata observations protect distinct temporal boundaries.

Serve the overall complete Full Rebuild <=600s objective by adding enough bounded production observation to select a justified optimization. This is a diagnostic slice, not a speedup claim or algorithm change. Governing design: `.codex-artifacts/task138-zt-20261021a/collection-boundaries-and-measurement-design.md`; use existing source/receipt contracts rather than inventing a new launch path.

## Scope

- `StartupPrefixDiagnostics.cs` and narrow new production diagnostic helpers, if needed.
- Real collection wiring in `ProductionManifestScanner.Path.cs`, `ProductionProjectService.cs`, `SourceEpochProductionWorkerSession.cs`; direct existing receipt validation/serialization wiring only if required for additive diagnostic fields.
- Focused generated fixtures in `StartupPrefixDiagnosticsContractTests.cs` or a narrowly named collection diagnostic fixture; Program/project/selector wiring only as necessary.
- Owned preparation/evidence under `.codex-artifacts/task139-collection-diagnostics-20261021/`, and this task card.
- Direct helper changes are allowed only for observational wiring; a required change in product meaning or an out-of-scope dependency returns to Planner/User.

## Frozen behavior and diagnostic design

1. Reuse explicit process-only TASK-137 opt-in, default off. No new per-file timing scopes/allocations/CPU sampling when off; no extra receipt when off. Existing receipt and source/binary/handoff/result/config/profile/scope/fence bindings remain intact.
2. Instrument the actual production collection path, not harness-only alternate methods. Use bounded aggregate wall ticks and counts. Reuse existing read-byte/classification observations; add no body reads, file opens, stat/identity queries, scans or durable per-resource output for measurement. No resource path/body contents in aggregates. No per-file CPU samples; coarse existing process CPU retains its documented semantics.
3. Distinguish these costs in the final receipt: lazy enumeration/sort/path resolution; outer pre/post Inventory and independent read-start checks; meta acquisition (lease open, fingerprints, bounded read); conflict/decode/YAML parse; final strong identity lease validation; projection/content-hash/identity-hash/limits; source classification and final record/fingerprint work. Names may follow repository conventions. Boundaries must fit actual control flow without changing it.
4. Explicitly define top-level versus nested spans; the same work cannot appear twice in a claimed exclusive partition. If nested subgroups are retained, label their relationships. Preserve the authoritative collection total, report aggregate subtotal/residual/measurement completeness where defensible, and do not force uncovered iterator/callback/diagnostic overhead or exception cleanup into I/O. Do not claim perfect closure if it is not measured. Counts and incomplete scopes must distinguish success, exclusions, cancellation and partial terminal results. Existing errors remain authoritative.
5. Preserve source read and identity check order; pre/read-start/post temporal boundaries, strict UTF-8 and YAML structure consumption, GUID/externalObjects semantics, bounded projection, content and identity hashes, conflict/exclusion policy, open-handle lease lifetime and cleanup. No caching mutable filesystem observations across boundaries, no deduplication/removal of checks, parser/buffer changes, collection parallelization/pipelining or queue tuning.
6. Diagnostic failures, including scope/disposal/aggregation/receipt failures, cannot change initiating errors, results or cleanup. Keep existing aggregate/receipt size bounds; do not introduce one entry per resource. Retain durable status/ack/sequence/Flush/Replace behavior.
7. Document measurement overhead and uncertainty. Generated fixture timing is functional observation evidence only; do not extrapolate it to ZT speed or use old harness subgroup proportions as real production attribution.

## Constraints and non-goals

- Preserve all existing dirty/untracked source/config/fixture/evidence. Capture contemporaneous pre-edit copies for every touched existing file and an attributable starting manifest; do not inverse-reconstruct later. No reset/cleanup/stage/commit/push or broad review of unrelated work.
- Use current source digest `0eff309bd019c7dad33a65e7b8679194d79105b8a292e3abe5b311df14df75ac` as the expected accepted baseline; establish actual task-start identity and stop for unexplained drift instead of silently replacing it.
- SDK: force process `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before ANY SDK entry, even version probes; use existing guarded shared runner with isolated outputs and locked dependencies; snapshot/compare User/Machine persistent environment across every executed check and restore process variables. No direct ad-hoc dotnet build or existing FixtureProject Library outputs. Retain failures and raw receipts.
- Do not read the target consumer or resources, launch Unity/BatchMode/MCP/Service, publish/install distributions, arm observers, run real Full Rebuild or performance benchmarks. TASK-138's single run is consumed. Any new delivery or real experiment is a later gate.
- Red Service/result-missing anomaly remains FOLLOW-UP; do not fix heartbeat, UI, Service status or Cancel in this slice. TASK-137 historical Evidence WARNING and TASK-138 raw Integrity PARTIAL remain unchanged.
- No AIServer Memory/Wiki queries. No cross-session dispatch. Coder alone writes; parent waits without reviewing evolving work. Verifier stays read-only, does not contact Coder or rerun checks, returns findings once to User/Planner.

## Acceptance Criteria

- [x] Default-off and production opt-in collection integration proven; independent Harness and real Sidecar Production graphs build via guarded tooling.
- [x] Real successful collection populates the declared groups and meaningful counts, binds existing receipt identities, and preserves results/read counts and semantics with off/on.
- [x] Group hierarchy and residual/completeness semantics are explicit; no double-counted exclusive totals or per-file CPU/resource output. No arbitrary timing threshold or synthetic speedup acceptance.
- [x] Focused fixtures cover ordinary meta, conflict/exclusion/short path, cancellation/exception/partial scopes, and diagnostic failure containment using meaningful boundary assertions. Preserve error and lease cleanup ordering.
- [x] Original Inventory pre/post, reparse, meta/source stability, projection/exclusion semantics pass the named adjacent regression.
- [x] Stable Result contains exact changed/pre-edit/current manifests, source digests, actual guarded selectors, failed and passing receipts, budgets, environmental interval evidence and limitations. No product/consumer performance acceptance claim.

## Gate Classification

- Functional hard gates: correct actual boundaries, preserved read/check/lease/error behavior, default-off bypass, bounded/failure-contained receipt and identity bindings, focused checks passing.
- Evidence warnings: nonzero observer overhead, generated inputs and unmeasured real distribution; historical deviations retained. They do not independently establish a new product blocker.
- External gates: target delivery, human Unity validation and real performance are NOT RUN / not authorized by this card.

## Verification

- Primary selector: extend `focused-startup-prefix-diagnostics` with the meaningful collection fixtures, or add one focused collection selector that retains the original six startup fixtures in its bounded run. Record the exact executed entry and actual coverage, not only a suite name.
- Adjacent regression: `focused-manifest-observation-reuse` (no full regression by default).
- Two selector allowances, at most 300 seconds EACH cumulative including failed development invocations/build time; exact named RunIds and raw logs retained. Routine compile/wiring repairs may proceed inside those allowances; do not reset budgets by renaming RunIds. First semantic/protected-state failure returns to Planner/User; stop and report if time allowance is exhausted. No timing loops to seek favorable performance.
- Verifier uses stable source/evidence only, with no SDK/test/runtime rerun or consumer access. Review the frozen task and immediate boundaries, stop once original blockers are closed and agreed checks pass.

## Result

### Coder stable result — 2026-10-21

Functional verdict: PASS (bounded generated-source self-checks). Evidence status: WARNING (new observation overhead and real distribution unmeasured; inherited TASK-137/TASK-138 evidence qualifications retained). Independent Verifier verdict is pending.

Execution used native parent model/reasoning inheritance with no override; actual values are not exposed by the dispatch/runtime metadata and are not inferred from the Profile. No cross-session dispatch or extra agent was created by Coder.

The contemporaneous pre-edit manifest verified the accepted `0eff309bd019c7dad33a65e7b8679194d79105b8a292e3abe5b311df14df75ac` baseline. Final 389-input validation source SHA-256 is `1fec2b525f2ac8119ee6699b790179f060720c72c78a006e9130f902af41a443`, identical across both passing runs. Five source files changed, all under `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`:

- `ProductionManifestScanner.Path.cs`: scopes the existing Inventory iterator/path, pre/post Inventory checks, independent read-start boundary, source/record assembly; entry and excluded/record counters stop before downstream yield work.
- `ProductionProjectService.cs`: optional diagnostics passed only from that scanner path; acquisition, conflict/decode/parse, final lease validation and projection/hash scopes preserve the existing body reads, temporal checks, error returns and lease lifetime.
- `SourceEpochProductionWorkerSession.cs`: passes existing process-opt-in diagnostics to actual initial Inventory collection.
- `StartupPrefixDiagnostics.cs`: fixed additive raw ticks/collection summary in the existing bound terminal receipt; disjoint subgroup subtotal/residual, inclusive parent and partial/exclusion semantics; default-off and 128/16/256KiB bounds retained. Harness-only fault injection does not compile into production.
- `StartupPrefixDiagnosticsContractTests.cs`: retains the original six fixtures and adds collection parity/exclusion, interruption/lease-cleanup and observer-fault fixtures.

All artifacts are owned by `.codex-artifacts/task139-collection-diagnostics-20261021/`: `pre-edit/`, `pre-edit-manifest.json`, `task-source-manifest.json`, `coder-stable.json`, `measurement-semantics.md`, the guarded `run-focused.ps1`, and each RunId's source-inputs, full build/suite log and command-result. Stable manifest hashes attribute the current files and pre-edit copies. Raw canonical runner receipts remain under `.codex-artifacts/unityresdb-validation/evidence/project-service/<RunId>/result.json`.

| RunId | Exact selector and actual coverage | Wrapper allowance consumed | Outcome |
| --- | --- | ---: | --- |
| `task139-startup-a` | `focused-startup-prefix-diagnostics`: original six plus three collection fixtures, 9/9 | 54.180s / 300s cumulative | PASS; Harness and independent real Sidecar Production graph, each 0 warnings / 0 errors |
| `task139-observation-a` | `focused-manifest-observation-reuse`: primary 12/12 and its built-in adjacent 9/9 | 44.805s / 300s cumulative | PASS; both graphs 0 warnings / 0 errors |

There were no failed SDK/build/test invocations, no reruns, and no budget reset. Canonical runner elapsed times were 53.320s and 43.971s; wrapper times above conservatively include outer evidence bookkeeping. Each invocation forced process `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before entering the shared runner; isolated outputs and locked dependencies were used. Wrapper and shared runner each compared User/Machine persistent environment for their own interval and reported unchanged; source-before/source-after matched and owned run cleanup completed. These intervals do not retroactively repair TASK-137's historical warning.

The new parity fixture observes the same three resulting records, five complete meta acquisitions/read observations, and three excluded entries with off/on; ordinary, missing-meta, recognized conflict, projection overflow and orphan paths are included. Generated real worker integration exercises all seven groups and asserts the authoritative raw-tick collection total equals measured subtotal plus nonnegative unattributed residual. The interrupted fixtures preserve original cancellation/IO/structured-parse rejection, partial entry/stage semantics and lease disposal. Injected scope/aggregation faults preserve successful results and initiating IO errors/cleanup. No per-file CPU was added.

Coverage is deliberately initial Inventory/V2 collection; legacy non-Inventory enumeration reports `inventory_path_not_observed`. Normal completed stages can include policy exclusion or parser rejection, so stage completion never implies a valid resource. Residual includes unassigned iterator/control/callback/probe/cleanup work, not assumed I/O. Group boundaries may themselves include existing callbacks and probe overhead. The existing adjacent selector emits its historical generated diagnostics enabled/disabled overhead observation; it was not repeated or used as a new performance result or ZT attribution. Full semantics are in the owned measurement document and receipt.

No consumer read/delivery/install, Unity/MCP/Service launch, observer arming, real Full Rebuild, separate benchmark, source optimization, concurrency change, Service red-error fix, commit/push or cleanup of prior evidence occurred. Full Rebuild <=600s acceptance remains NOT RUN and unproven. The Service mismatch remains FOLLOW-UP; TASK-137 historical Evidence WARNING and TASK-138 raw Integrity PARTIAL are unchanged.

## Next

- Actor: independent Verifier subagent, after Coder's final stable return.
- Action: read-only review of this frozen task, exact five-file source delta and retained checks; no SDK/test/runtime rerun or consumer access. Return consolidated findings to User/Planner. Coder stops all writes before final handoff.

## Independent Verifier verdict — 2026-10-21

FUNCTIONAL PASS / EVIDENCE WARNING. No necessary finding or blocker; review stops here. Stable task-source manifest SHA-256 `7c6616b513b72c25b193482a5ff16f57facc32e981088e18dd9a1c7eaf946475` independently verified; five current files, five contemporaneous pre-edit files and four owned records match. Both runs have identical 389-input manifests, zero current drift and independently recomputed source `1fec2b525f2ac8119ee6699b790179f060720c72c78a006e9130f902af41a443`. Replacing the five current files with pre-edit yields all 389 accepted TASK-137 baseline inputs.

Actual production Inventory/V2 collection uses seven disjoint groups. Entry is inclusive; authoritative collection iterator total is preserved, subtotal/residual use raw ticks and unassigned work is not labelled I/O. Default-off adds no scopes/samples. Existing read/check/lease/exclusion/error ordering is preserved, diagnostic creation/aggregation/disposal/receipt failures are isolated, and bounded receipt plus original identity bindings remain. Partial/exclusion/returned-parse-rejection versus exception semantics match the frozen design.

Retained evidence: startup-a 9/9 in 54.180 seconds; observation-a 12/12 plus built-in 9/9 in 44.805 seconds. Same source, guarded isolated locked-dependency Harness/Production builds, unchanged persistent environment for each own interval; no SDK or tests rerun by Verifier. No source/record writes, Coder contact, consumer/Unity/MCP access or publish/install by Verifier. Native inheritance was used with no model/reasoning override; actual values were not exposed and are not inferred.

Evidence WARNING: real ZT distribution and diagnostic overhead are unmeasured. Generated fixtures establish function, not historical regression cause, speedup or complete Full Rebuild <=600 seconds. TASK-137 historical WARNING, TASK-138 original Integrity PARTIAL and Service red-error FOLLOW-UP remain unchanged.

Completed: approved diagnostic source slice and independent read-only review. Next actor: User / Planner. Next action: separately align delivery and a new bounded real diagnostic attempt if desired; no automatic installation or real run is authorized by this completed source task.
