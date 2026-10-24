# TASK-141: Consolidate Manifest presence queries

## Status

CODER SOURCE FUNCTIONAL PASS / EVIDENCE WARNING — 2026-10-21. Independent read-only Verifier pending. User accepted the bounded same-observation presence/reparse design and its Coder then independent read-only Verifier workflow. This authorization covers source work and focused generated verification only.

- Parent task: TASK-140.

## Execution Profiles

- Execution mode: subagent.
- Coder: resdb.coder.deep, sole writer.
- Verifier: resdb.verifier.deep, independent read-only after stable Coder completion.
- Reasoning: inherit main session at each dispatch, no override; actual values unavailable from tools must not be invented.
- Selection reason: filesystem observation/error compatibility and stability boundaries.

## Objective

Reduce repeated presence/reparse metadata queries inside each existing Manifest observation boundary. Strategic objective remains complete Full Rebuild <=600 seconds. TASK-140 measured collection 173.7050024 seconds; outer_checks 91.2710649 seconds (52.54%), source_record 37.6267253 seconds (21.66%). Outer checks include both presence/reparse and strong identity: their individual real costs are unknown. This tactical slice targets repeated metadata observations, not the entire 91-second group.

Source fact: each normal directory currently passes File.Exists, Directory.Exists and File.GetAttributes; file leaves also receive a later presence query. Hypothesis: one successful attributes observation per visited node, reused within that same boundary for presence/type/reparse classification, reduces normal-path work. Generated query counts prove work reduction, not ZT speedup or the cause of historical timing changes. Attribute error semantics and path-to-handle observations must remain owned and explicit.

Governing contracts: fast-full-rebuild-v2.md sections 5.3/5.6; existing TASK-101/TASK-107 observation guarantees and TASK-139 diagnostics semantics remain. TASK-140 terminal diagnostic is valid but its administrative chain remains STOPPED_FIRST_FAILURE.

## Scope

- Product changes limited to `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionManifestScanner.Path.cs`, specifically presence/reparse helper logic and immediate callers.
- Extend `ManifestObservationReuseContractTests.cs` under the same directory and its existing selector; a minimal harness-only hook in existing `PreparationWriterHarnessControl.cs` is allowed if necessary to attribute actual query calls or deterministic error/race observations. No production-wide abstraction or new dependency.
- Task-owned evidence under `.codex-artifacts/task141-presence-query-consolidation-20261021/`, plus this task card. Capture genuine pre-edit copies/hashes before edits; enumerate every changed file and final stable evidence.

## Frozen behavior and error ownership

- Keep all three separate pre-Inventory/read-start/post-Inventory observations, their order and source/meta strong-identity comparisons. Every boundary queries mutable state afresh; no cross-boundary/resource/run attribute cache or second enumeration.
- Normal accessible path: reuse a successful attributes observation inside that boundary to determine existence, file versus directory and ReparsePoint. Preserve traversal order and root/path ownership. Do not mistake an existing directory for an existing source/meta file.
- Attribute lookup failure uses a bounded explicit compatibility path following the existing Exists/attribute rules and failure precedence. Genuine missing input, inaccessible input and unknown I/O error must not be indiscriminately converted to the same outcome. Do not silently treat unknown exceptions as absence, introduce retries, weaken fail-closed behavior or broaden policy exclusions. Document the exact success/failure branch and evidence. No demand for identical micro-timing of OS races; preserve required later observations and rejection guarantees.
- Retain meta/source read order, lease lifetime, handle-to-current-path checks, fingerprints, prefix bytes, parsing/projection/hash, cancellation and cleanup. An old handle is not evidence of the current path. No changes to WindowsFileIdentity, StableFileReader or ProductionProjectService.
- Keep existing collection timing meanings and opt-in behavior. No new production timing scopes, per-file CPU, filesystem reads for diagnostics, durable path logs or test instrumentation in the Production build.

## Constraints and non-goals

- Preserve all unrelated dirty/untracked files and TASK-139/TASK-140/history receipts. Starting accepted source digest is `1fec2b525f2ac8119ee6699b790179f060720c72c78a006e9130f902af41a443` (389 inputs). Stop on unexplained pre-edit drift. Keep source-before/source-after manifests so non-owned input drift is attributable.
- No consumer reads, package publication/install, Unity/Service/MCP/observer/Full Rebuild, SDK benchmark loops, cleanup, commit/stage/push or remote work. No source-record optimization, parser/buffer/concurrency/queue tuning or cross-stage pipeline.
- TASK-140 administrative self-log hashing P2 is separately deferred for user disposition; do not repair or rerun its capture here. Missing postrun protection gates, historical WARNING/PARTIAL and Service anomaly FOLLOW-UP remain.
- Do not query AIServer Memory/Wiki. Coder remains sole writer until FINAL; parent does not audit changing source; Verifier remains read-only and returns consolidated findings to User/Planner, without contacting Coder.
- Every SDK entry, even version probes, forces process `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`. Reuse guarded shared runner, isolated outputs and locked dependencies; compare persistent User/Machine environment for each executed interval and restore process variables. No ad-hoc dotnet build or existing FixtureProject Library outputs.

## Acceptance Criteria

- [x] Normal accessible paths perform fewer actual metadata query calls, demonstrated through the real helper/control flow, with presence/type/reparse decisions shared only within a single boundary.
- [x] Pre/read-start/post checks remain separate and fresh; strong identity, handle/path and source/meta read stability behavior unchanged.
- [x] Focused fixtures cover regular file and directory typing, missing source/meta and exclusion behavior, ancestor/leaf reparse rejection, and lookup failure compatibility. Deterministic fault controls cover required error distinctions without claiming real ACL evidence.
- [x] Meaningful mutation observations retain identity/content replacement detection at original boundaries; cancellation/read failures and lease disposal remain covered by existing adjacent cases. No redundant whole-suite expansion.
- [x] Existing `focused-manifest-observation-reuse` cases and its original built-in ManifestPreparationCost adjacency pass; collection timing meanings and diagnostics code remain unchanged. Earlier startup-adjacency naming is corrected in the Result.
- [x] Production build excludes harness-only probes; stable delta, genuine pre-edit copies, full source input manifest, exact commands/receipts, cumulative budget and persistent environment evidence are ready for independent review.

## Gate Classification

- Functional hard gates: normal query work reduction, per-boundary freshness, type/reparse/error and fail-closed compatibility, focused/adjacent regression, protected inputs/environment.
- External prerequisites: no live Unity/consumer gate in this source task; separate delivery and real-run authorization required later.
- Evidence warnings: group cost split and real optimization benefit unknown; generated counts/timings do not prove complete Full Rebuild <=600 seconds. No representative benchmark or publication acceptance.
- Functional verdict: pending. Evidence status: pending, with real-performance WARNING expected even after source PASS.

## Verification

- Primary existing selector: `focused-manifest-observation-reuse`, extended with narrowly scoped presence-consolidation cases. Retain its current built-in `focused-startup-prefix-diagnostics` adjacency; no additional selector or TASK-139 rerun by default.
- Invoke through a task-owned wrapper adapted from retained TASK-139 `run-focused.ps1`, using shared `Run-Contract-Tests.ps1`. Keep unique RunIds and canonical raw shared-runner receipts; record every attempt before starting it.
- One 300-second cumulative development/build/focused allowance across all invocations, including failures. Track remaining time instead of resetting by RunId. Routine compile/wiring/fixture-construction corrections may proceed within this allowance. First semantic/correctness/protected-state failure, scope conflict or exhaustion returns to Planner/User; preserve original failure, no automatic acceptance repair or real run.
- No performance loops or broad regression. Verifier consumes stable source/evidence with no SDK/test rerun or consumer access. Findings returned once; repair recheck later covers only an authorized original finding and immediate regression.

## Result

### Coder stable result — 2026-10-21

- Source Functional PASS; Evidence WARNING. Profile `resdb.coder.deep`; native parent model/reasoning inheritance without override. Actual model/reasoning values are not exposed by the dispatch tools and are not inferred from the profile name.
- Changed source files only: `ProductionManifestScanner.Path.cs`, `ManifestObservationReuseContractTests.cs`, `PreparationWriterHarnessControl.cs`. The latter two remain harness-only; production hook references are preprocessor-excluded. No shared runner, Program, dependency, stable-reader or source-record changes.
- Accepted genuine pre-edit digest `1fec2b525f2ac8119ee6699b790179f060720c72c78a006e9130f902af41a443` matched before edits. Stable 389-input digest `3fbe977bb5e67a133eb423c5b2ac9447909d8ac4448cc03c0ba37bf0357846f9`; all 386 non-owned inputs unchanged. Genuine pre-edit backups and full before/after source manifests reside under `.codex-artifacts/task141-presence-query-consolidation-20261021/`.
- Successful ordinary nodes use one attributes observation for file/directory/reparse decisions. Three independent boundaries, original traversal order, strong identities, read/lease lifetime and collection cost scopes are retained. Known missing/access/security lookup failures use one bounded old Exists compatibility gate; if it observes a node, the original attributes error is rethrown, otherwise absence is retained. Unknown I/O errors propagate. Reparse nodes retain the old Exists gate including absent targets; no attribute retry, cross-boundary cache or widened exclusion is added. Exact compatibility and limitations: `compatibility-and-evidence.md` in the evidence directory.
- One invocation: `pwsh -NoLogo -NoProfile -File .codex-artifacts/task141-presence-query-consolidation-20261021/run-focused.ps1 -Selector focused-manifest-observation-reuse -RunId task141-observation-a -BudgetSeconds 300`. Passed first invocation, no correction/retry. Cumulative wrapper time 51.821 seconds out of 300 seconds. Both isolated locked Harness and real Sidecar Production graphs: zero warnings/errors. Primary cases 16/16 (12 retained + 4 narrow additions); existing ManifestPreparationCost adjacency 9/9.
- Query evidence from the actual helper: one nested source/meta across three boundaries uses 9 attributes calls and 0 Exists calls, compared with 27 calls when executing the old predicates over the same generated nodes. This proves managed API work reduction only, not OS syscall counts or real performance. New cases also cover source/meta directory typing, deterministic missing/access/unknown-I/O distinctions and a real leaf symlink introduced at read-start. Existing mutation, cancellation/read failure, ancestor-reparse and lease-disposal coverage passes.
- Naming correction to the earlier acceptance/dispatch description: the selector's built-in nine cases are `ManifestPreparationCostContractTests`, not `StartupPrefixDiagnosticsContractTests`. Program and the selector are unchanged; no separate TASK-139 startup-prefix rerun was performed. Opt-in production diagnostics code remains unchanged.
- Wrapper source-before/source-after digests match; persistent User/Machine environment snapshots match; process `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH` forced false before the shared runner SDK entrance and restored afterward. Canonical shared receipt `.codex-artifacts/unityresdb-validation/evidence/project-service/task141-observation-a/result.json`: success, cleanup removed. Raw build/suite transcript, attempt record, full source inputs and environment snapshots retained under the task evidence RunId directory.
- Unrun: delivery/publish/install, consumer reads, Unity/Service/MCP/observer, real Full Rebuild, representative performance, commit/stage/push. The 91-second outer-check subcost split remains unknown. Deterministic access faults are not real ACL evidence. TASK-140 administrative capture P2 and STOPPED_FIRST_FAILURE, earlier partial/warning evidence and Service anomaly FOLLOW-UP remain unchanged.

Coder stops all writes after final stable evidence; Planner appends the independent read-only verdict without rewriting this result.

### Independent read-only verdict — 2026-10-21

SOURCE FUNCTIONAL PASS / EVIDENCE WARNING; zero blocker and zero new finding. Verifier matched coder-stable SHA `d6931297f50f6a595d2249db46fae21bc7fe53efb33df81ea482b6a90e967fe8`, task-source-manifest SHA `3e227e86dd6b5be9140a81aea41c880778ba1294dea5343462676c15b717de79`, raw canonical receipt and all listed evidence hashes. All 389 before/after input hashes and genuine pre-edit copies match: three authorized source deltas, 386 unchanged inputs, final source digest `3fbe977bb5e67a133eb423c5b2ac9447909d8ac4448cc03c0ba37bf0357846f9`.

Reviewed successful observation reuse, all three fresh boundaries, strong identity/read/lease/failure precedence and finite missing/access/security/unknown-I/O branches. Reparse compatibility retains the existing Exists gate. No cross-boundary cache or actionable normal-flow/data-integrity regression found. Real-helper 9 attributes/zero Exists versus old-predicate 27 managed queries is valid work reduction only. Production excludes the harness probes. Single retained run confirms 16/16 primary and original 9/9 ManifestPreparationCost adjacency, 51.821/300 seconds, two zero-warning/error build graphs, canonical success/cleanup and unchanged source/persistent environment with process restoration. No SDK/test rerun was needed. Earlier wording naming those original nine cases startup diagnostics was inaccurate; actual Program/selector and evidence take precedence and were not changed.

Native model/reasoning inheritance without override; actual values not exposed. Verifier performed no writes, SDK/test/consumer/Unity/MCP entry or Coder contact and has stopped. Actual ACL, real ZT effect, outer-check subcost split and complete Full Rebuild performance remain unverified. Delivery/install/real runs remain separate unstarted gates. TASK-140 administrative capture P2/STOPPED_FIRST_FAILURE and historical Service anomaly/other warnings remain deferred.

## Next

- Actor: User/Planner.
- Action: align the separately deferred TASK-140 capture-script P2 repair and subsequent delivery/real observation gates before a new operational attempt. No automatic package publication, install, capture retry or Full Rebuild is authorized by this source PASS.
