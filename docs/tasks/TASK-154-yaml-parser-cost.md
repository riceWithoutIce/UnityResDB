# TASK-154: YAML parser cost attribution

## Status

F1/F2 CLOSED / DIAGNOSTIC COMPLETE / ATTRIBUTION INCONCLUSIVE — 2026-10-23.
Parent task: TASK-153. The user agreed to investigate the remaining full scan,
Scalar creation, structural validation and candidate-policy checking costs.
The user approved this exact draft, including Coder, subsequent read-only
Verifier, generated preparation and one <=600s snapshot-only diagnostic.
No production optimization is authorized.

## Execution Profiles

- Execution mode: subagent, no cross-chat dispatch.
- Coder: resdb.coder.deep, sole source writer and bounded diagnostic operator.
- Verifier: resdb.verifier.deep, read-only after a stable result.
- Both inherit the main session model/reasoning without override. Report actual
  unavailable runtime metadata as unavailable; profile names imply no fixed level.
- Selection reason: owned-process sampling, trace-window identity, allocation
  attribution and bounded evidence controls. One task approval covers these
  two sequential roles and the exact snapshot-only diagnostic below.

## Objective

The complete published Full Rebuild target remains <=600s. TASK-153 found that
candidate reference-event work fell 98.8%–99.5% on three captured AnimationClips,
but parser/Scalar counts stayed equal, allocated bytes were essentially unchanged,
and measured wall times did not demonstrate improvement. Determine which retained
work merits a subsequent optimization design rather than extending the whitelist.

Hypotheses: scanning/tokenization/event and Scalar construction dominate;
structural validation dominates; candidate recognition/shape checks offset saved
reference work; or available samples cannot distinguish these explanations.
These remain hypotheses. No predetermined dominant category or speedup is required.

## Inputs and protected state

Use only the three exact asset/meta copies already captured under repository-owned
`.codex-artifacts/task153-animation-sample-diagnostic/real-attempt-01/`, selected
by its capture records and evidence manifest. Verify recorded lengths/hashes and
contained non-reparse ownership before use. Do not enumerate or read ZT, reacquire
inputs, replace samples, edit prior evidence or treat these biased samples as a
representative corpus. New outputs stay in repository-owned TASK-154 roots.

Preserve TASK-151/152/153 frozen evidence and all unrelated dirty/untracked state.
No Unity/MCP/Service/installation/Full Rebuild, external project writes, process-name
termination, commit/reset/push, evidence cleanup or AIServer Memory/Wiki queries.

## Scope

- Harness-only diagnostic orchestration and isolated trace reader/runner, with
  minimal guarded Program/csproj/selector wiring. Preserve normal Production
  graphs, Default behavior, policy schema, parser engine and publication rules.
- Reuse the actual Provider, TASK-152 policy, TASK-153 streaming sinks and capture
  identity controls. Before reusing its pass orchestration, locally resolve the
  TASK-153 P2 finding: compare each completed pass immediately before admitting
  the next one. Add a generated early-mismatch control that proves later passes
  are NOT RUN. Leave the frozen TASK-153 snapshot/result unchanged.
- Reuse the previously screened EventPipe design and pinned collector
  `dotnet-trace 10.0.750501`, TraceEvent `3.1.23.0` and its retained dependencies.
  Locate the exact retained tool/binary receipts and verify identity first.
  Use old tool assets read-only; build any new helper in a fresh owned root.
  No global install, download, symbol-server access, new dependency/version,
  tool manifest, PATH registration, WPR/ETW or system-wide capture. If retained
  capability cannot be reused within this scope, stop before snapshot measures.

## Attribution method and interpretation

Retain authoritative per-pass Provider wall time, process CPU/allocated-byte/GC
deltas, byte/event/Scalar/projected/suppressed counts and ordered semantic digests.
Use EventPipe managed stacks and allocation ticks to locate retained work.

The trace reader must distinguish, where frames allow it:

1. Source reading, decoding and Unity envelope handling.
2. YamlDotNet scanning/tokenization/scalar text handling.
3. YamlDotNet parsing and event/Scalar construction.
4. Generic Unity structure and duplicate-key validation.
5. AnimationClip context recognition and candidate shape checks.
6. Reference projection/normalization/consumer/Fact work.
7. Diagnostic receiver/digest work, runtime/GC/wait and unresolved/other work.

Use one mutually exclusive classification per stack, based on the nearest
recognized executing frame from leaf toward root. Do not let an outer receiver,
validation or Provider frame swallow a more specific inner operation. Preserve
inclusive call paths separately and never add overlapping inclusive shares.
Bind rules to actual loaded method identities and test ambiguity/unknown cases.
Preserve denominators, sample counts, allocation types, unresolved coverage,
window markers and trace loss. If optimized/inlined frames do not resolve a
requested distinction, report the combined category and attribution limit.

Managed thread-residency sample shares are NOT CPU-time percentages. Allocation
tick weights are estimates, not exact per-method bytes; Scalar counts do not
prove Scalar allocation cost. Exact allocation deltas remain process-wide.
Do not subtract nested elapsed counters or infer policy cost simply from A/B
wall-time differences. No per-event stopwatch, forced GC, cache flush, profiler
attachment to existing processes or parser-engine instrumentation/replacement.

## Fixed diagnostic sequence

After generated preparation and the sole adjacent regression pass, freeze source,
loaded build/tool identities, measurement settings and input manifest. Use a fixed
generated warmup, then one <=600s snapshot-only attempt; start its deadline before
the first snapshot metadata/hash access. No extra sample access before this window.

- One full streaming conformance A/B pair per sample (6 Provider calls), excluded
  from timing results. A=Default; B=explicit ValueDenseCandidate. Require accepted
  semantics, full diagnostic fingerprint/document summaries and ordered digests
  to match; preserve positive-reference evidence via generated controls.
- One untraced A-B-B-A block per sample in the TASK-153 fixed list order
  (12 calls), identical counters/sinks, no full fingerprint capture.
- One traced A-B pair per sample in that same list order (6 calls), with the same
  semantic/counter settings as untraced measurements. These are attribution
  observations; collector overhead and fixed-order bias prevent treating them
  as additional baseline speed measurements.
- Sequential only, at most 24 real-copy Provider calls total; no adaptive repeats,
  parallel measures, extra warmup or extension. Hash verification stays outside
  Provider timing but inside the attempt budget. Report individual calls and
  baseline A/B means/drift, including unfavorable results.

Collector launch owns only new diagnostic children. Bind nonce, target PID/start
identity, measured start/end ticks and source/build/input identities. Allow the
collector to drain and join after target completion before decoding. Never invent
or relax missing marker endpoints: the historical TASK-115 endpoint failure is
an evidence limitation to guard against, not authority to change old evidence.

One generated capability target before final admission must show correct window
binding, useful managed/allocation stacks and a fully joined collector. Cap each
raw trace at 64 MiB, total raw traces at 384 MiB; bound helper/conversion output
and monitor deadlines. Cap/output/window failure stops the attempt and preserves
partial evidence. No new collection after failure.

## Verification and stop conditions

- Guarded runner primary: new `focused-yaml-parser-cost`, using the repository's
  locked SDK/environment/isolation/source/build ledgers. No direct dotnet builds
  or FixtureProject outputs. Build actual isolated Harness and Production graphs.
- Sole adjacent selector: `focused-animation-sample-diagnostic`, once before final
  snapshot access; generated checks only, never the old live acquisition command.
- Generated primary covers semantic positive references, immediate mismatch stop,
  category exclusivity/unknowns, marker identity/endpoints, process ownership,
  deadline/cancellation, trace caps and preserved failed receipts.
- At most three primary development invocations, one adjacent invocation and one
  generated collector-capability attempt; <=1800s cumulative executed preparation,
  each invocation <=600s. Preserve routine compile/wiring/fixture failures; stop
  on semantic/protection conflict or exhausted allowance. No full regression.
- One separate final snapshot-only attempt <=600s, no retry or extension. Stop on
  first semantic mismatch, candidate rejection, input drift, missing required
  identity/window evidence, trace cap, process ownership failure or timeout.
  Keep original reasons and mark subsequent passes NOT RUN. Trace loss/unresolved
  coverage must be disclosed and may leave attribution INCONCLUSIVE; do not
  silently convert incomplete coverage into exact cost conclusions.

## Acceptance and review admission

- Functional: no semantic/failure/cancellation/publication drift; generated scoped
  controls and adjacent suite pass; protected state preserved.
- Evidence: source/build/tool/input binding, authoritative raw per-pass records,
  markers/stacks/loss/coverage, exact commands/RunIds/budgets and original failures
  are retained. Distinguish useful attribution from unresolved categories.
- Report Functional PASS/FAIL/BLOCKED separately from Evidence COMPLETE/WARNING/
  PARTIAL and from each supported or unresolved performance hypothesis.
- Stable source snapshot/hash inventory, evidence manifest and command ledger
  precede independent review. Verifier reads those records and declared source;
  no raw asset reads, diagnostic/test/build rerun, new collection or broad audit.
  Findings return once to the user; no direct Coder repair requests or automatic
  repair loop. Stop after scoped review and explicit deferred-item disclosure.
- No whole-project throughput, production activation or publication acceptance
  follows from this sample attribution, even if one category is dominant.

## Next

Actor: User/Planner. Original F1/F2 closed and scoped review stopped. Discuss the
declared ManagedModule classification FOLLOW-UP before any new reader repair or
existing-trace reanalysis. No new measurement, decode or implementation pending
under this task authorization.

## Dated stopped result — 2026-10-23

Coder's tool-discovery rg command incorrectly included the TASK-153 artifact
directory and read frozen sample text before the final timed window. Work stopped
immediately. Source edits, generated preparation, adjacent suite, collector
capability and final diagnostic are recorded as zero; all 24 Provider calls are
NOT RUN. These zero-execution/protection statements rely on the Coder receipt,
not a complete before/after command/hash ledger. No performance conclusion.

Independent narrow Verifier confirmed the original violation, all four stop
manifest hashes, and appropriate disclosure of incomplete output/protection
evidence. No additional finding; this stop review is closed.

Functional BLOCKED_NOT_RUN; Evidence PARTIAL; cost attribution UNKNOWN.
Evidence: `.codex-artifacts/task154-yaml-parser-cost/stop-receipt.json`,
`evidence-manifest.json`, and `independent-review.md`. The exact pre-result task
card remains bound as `approved-task-card.md`; do not overwrite old evidence.
User subsequently approved `proposed-continuation.md` without expanding budgets
or scope. Its historical proposal text and first-stop evidence remain unchanged.

## Continuation-01 result and scoped review — 2026-10-23

Primary 10/10 and adjacent 6/6 PASS; isolated Harness, Production and reader builds
0 warnings/errors. The single generated capability failed Provider acceptance
with capability_provider_failed; decoder NOT RUN, final 0/24 calls. Preparation
cumulative 109.1081101s; owned processes closed. No raw snapshot or ZT access.
Functional BLOCKED / Evidence PARTIAL; all performance hypotheses UNKNOWN.

Independent Verifier confirmed 407 source/563 evidence hashes and original
immediate-mismatch-stop repair. Returned F1/P2 (capability fixture missing Unity
TAG directive) and F2/P2 (original Provider failure fields discarded). Dynamic
underlying cause unconfirmed; no automatic repair or retry. Review is closed.
Stable result and review: `.codex-artifacts/task154-yaml-parser-cost/continuation-01/`.
Original seals/manifests remain unchanged; review is a later administrative file.

## Coder continuation result — 2026-10-23

Stable bounded stop. Functional `BLOCKED`; Evidence `PARTIAL`. Primary generated
10/10 and sole adjacent generated 6/6 passed. Both isolated Harness/Production
builds and the fresh isolated TraceEvent reader built with 0 warnings/errors.
The sole generated collector capability then failed before decoder admission:
child `capability_provider_failed`, collector exit 1, outer `runtime_exit_1`.
No retry, source repair, trace decode, snapshot access or final diagnostic followed.

Implementation is Harness-only: fixed 24-call snapshot plan, immediately checked
streaming semantic digests, explicit counter settings, owned collector/decoder,
strict nonce/PID/start/end marker binding, bounded trace/output/deadline controls,
and module-bound leaf-to-root exclusive rules with separate inclusive context.
The existing sample diagnostic's measured ABBA calls now check after each pass.
No production parser algorithm, resource policy or activation behavior changed.

Prepared RunIds: `task154-c01-primary-01`, `task154-c01-adjacent-01`,
`task154-c01-capability-01`. Preparation consumed 109.1081101s of 1800s;
primary 1/3, adjacent 1/1, capability 1/1. Each admitted budget was 600s.
Final snapshot attempt 0/1; all 24 snapshot Provider calls NOT RUN. These remaining
numerical allowances do not authorize a replacement capability or continuation.

Capability raw trace is 556346 bytes, retained without conversion or stack/marker
analysis. Started target PID 47208, collector PID 48332 and outer PID 10840
(expected identities in their original receipts); exact closure is recorded by
`process-closure.json`. Persistent environment receipts say unchanged. Source,
prior administrative evidence and unrelated dirty state preservation are recorded
separately; raw sample identities deliberately remain NOT VERIFIED because they
may only be read inside the unstarted final budget window.

Static candidate cause: generated capability payload omitted `%TAG !u!
tag:unity3d.com,2011:` while emitting `--- !u!74`. The normal positive fixture
contains this directive. The failure receipt retained only a generic acceptance
assertion, not the Provider's original FailureCode/FailureMessage. Therefore the
underlying parse error is unconfirmed; no new parse was run to recover it.
Follow-up proposal: repair the generated capability fixture and retain the original
Provider failure fields before requesting a fresh bounded capability grant. This
is not a Unity-resource/parser defect or measured performance regression.

Cost attribution for scan/token/scalar, event construction, validation, candidate
checking, projection, sink and runtime remains UNKNOWN. No performance speedup,
representative corpus, complete Full Rebuild or publication conclusion follows.
Source and evidence are frozen under
`.codex-artifacts/task154-yaml-parser-cost/continuation-01/` and the two named
validation evidence roots. Original first-stop/review remain unchanged. Native
parent model/reasoning inherited without overrides; actual metadata unavailable.

Next actor: already approved read-only Verifier, against the stable continuation
snapshot/result and stopped capability evidence only; no tests, builds, trace
conversion, raw asset reads or new collection.

## F1/F2 repair and final diagnostic result — 2026-10-23

F1/F2 source repair and generated checks PASS: shared valid capability builder
with Unity TAG; original Provider FailureCode/FailureMessage persisted and checked
on a negative fixture. New primary12/12; actual isolated Harness, Production and
reader builds0 warnings/errors. No repeated adjacent suite; prior6/6 remains
bound to its original source. New capability once PASS; old failed attempts remain.

One final snapshot-only attempt completed24/24 in63.0521857s outer /
62.6006147s snapshot window, budget600s. Full conformance and every immediate
semantic/input/terminal check PASS, six strict marker-bound traces decoded;
no retry/extension. Functional PASS for this repaired diagnostic, Evidence PARTIAL,
requested exclusive cost attribution INCONCLUSIVE. This is not a Full Rebuild.

Untraced A/B means ms:1456.7673/1410.5164,1441.33055/1421.2486,
1164.1803/1072.55095. Descriptive reductions3.17%,1.39%,7.87% coexist with
material within-block drift. Allocation means remain effectively identical;
parser/Scalar counts equal despite98.8%–99.5% suppressed reference projection.
No stable speedup or candidate-policy overhead conclusion follows.

Coverage limitation: TraceEvent reports managed module paths as ManagedModule;
module-qualified rules therefore classify all exclusive costs unresolved_other,
recognized method identities0. No post-run category repair or re-decode. Event
Scalar+token Scalar sampled type weights39.94%–41.58% nominate allocation work,
not exact CPU/per-method cost. Whole-trace lost3593–3702 per final trace and
unresolved/inlined frames are explicit. Decoder identity matching is FOLLOW-UP
outside the F1/F2 grant; scanning/structure/shape-check time splits remain unknown.

Preparation cumulative171.8635064s/1800s, primary total2/3, adjacent1/1;
one new specifically approved capability and original final once. All23 owned
process identities closed; environment unchanged; old563-file continuation
manifest, first-stop4 files and tool63 files verified unchanged. Raw inputs were
verified only within the final budget window. No ZT/Unity/MCP/Full Rebuild or
production change. New evidence root:
`.codex-artifacts/task154-yaml-parser-cost/repair-01/`.

Next actor: approved read-only Verifier for F1/F2 and adjacent declared evidence,
no reruns/raw reads/expanded audit. Inherited model/reasoning, actual metadata
unavailable. Old results/seals remain historical and unchanged.

## Final scoped review closure — 2026-10-23

Independent Verifier CLOSED original F1/F2, no new finding. Functional PASS;
Evidence PARTIAL; cost attribution INCONCLUSIVE. Verified 407 source/683 evidence
hashes and original-finding checks, fixed 24-call sequence and process closure.
Gen1 untraced total 2, Gen2 total 0. ManagedModule classification remains the
declared FOLLOW-UP. Review stopped; no further execution authorized. Verdict:
`.codex-artifacts/task154-yaml-parser-cost/repair-01/independent-review.md`.
Live task status and verdict were appended after the original seal; original
frozen task card and manifests are retained unchanged.
