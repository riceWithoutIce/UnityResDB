# TASK-168: ValidationFrameReuse screening

## Status

REVIEW COMPLETE / CAPACITY GATE PARTIAL — 2026-10-26. See appended results.
This task is a bounded Provider/Harness
screening only. It does not authorize Unity, ZT, Full Rebuild, delivery,
production installation, or production retention.

### Recovery authorization and current attempt

The first baseline attempt (`task168-baseline-a`) stopped before any Provider
call at the first compiler error: `Program.cs(311,21)` and `(312,21)` reported
CS0136 because the local names `options` and `paths` conflicted with enclosing
scope names. The wrapper `$stdoutPath` message is retained as a secondary
wrapper error and is not a replacement for the compiler failure.

The authorized repair is limited to renaming those two TASK-168 branch locals
to dedicated names (`frameReuseOptions` and `frameReusePaths`). Do not repair
the wrapper secondary error, change other branches, or broaden the candidate.
The original stop evidence remains preserved. After that repair, use one fresh
RunId (`task168-baseline-b`) for the baseline admission/build gate. This is a
new bounded attempt, not a retry of the stopped RunId; stop again at the first
required failure, scope drift, semantic difference, or budget exhaustion.

Current recovery evidence observed at task-card update time: the local repair
receipt is `.codex-artifacts/task168-validation-frame-reuse/local-repair.json`;
the fresh `task168-baseline-b` contract command completed with exit code 0 in
52.5344232 seconds and reported zero build warnings/errors. This evidence must
still be bound into the Coder's stable snapshot; it does not authorize the
comparison runner or any production/Unity operation by itself.

## Objective

Evaluate whether reusing `UnityYamlValidationState` mapping frames and their
duplicate-key storage reduces temporary allocation without changing Unity YAML
syntax, structure, Material context, Animation candidate, error, or event
semantics.

The current full-rebuild target is an old-result-free complete rebuild within
1200 seconds. The 600-second value remains the final optimization target. This
screening has its own bounded command budget and must not be presented as a
Full Rebuild or representative-project speed result.

## Scope

Production candidate scope is limited to:

`Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/UnityYamlValidationState.cs`

The candidate may add a validation-session-owned idle `MappingFrame` store,
make frame state resettable, and reuse the frame after its mapping has fully
closed. It may add conditional Harness-only counters needed to prove frame
creation/reuse and retained-key capacity.

The candidate must not change `YamlDotNetUnitySyntaxParser` event order,
`UnityYamlReferenceProjection`, `UnityYamlReferenceEventConsumer`,
`ReferenceNormalization`, FactBatch, Bridge, Queue, Writer, concurrency,
resource routing, or publication behavior.

## Required semantics

- Ordinary mapping keys remain unique and duplicate keys still fail.
- Material `m_Colors`, `m_Floats`, and `m_Ints` value subtrees remain
  `ValidateOnly` and retain their contextual repeated `data:` behavior.
- Material `m_TexEnvs` entries retain their contextual repeated `data:` rule.
- Animation `ValueDenseCandidate` remains opt-in and keeps its current
  validation-only payload policy.
- Root mapping checks, document boundaries, anchor/tag checks, merge-key
  rejection, error codes, error precedence, event order, and cancellation
  behavior remain unchanged.
- Reuse is local to one `UnityYamlValidationState` instance. No global pool,
  cross-resource reuse, or cross-thread ownership is allowed.
- A frame is returned only after a successful MappingEnd validates its pending
  value state and pops the validator's mapping/container/context stacks. The
  validator has no Consumer AnalyzeMapping or parent-path responsibility.
- Reuse must reset every mutable field, including pending key, root flag,
  expected-key state, material context and duplicate-key state.
- A large `HashSet` must not remain retained indefinitely by an idle frame.
  The candidate must define and enforce a bounded retention policy before
  comparison; oversized storage is discarded or replaced on return.

## Fixed generated corpus

Use four generated single-document Unity YAML shapes with identical bytes and
expected outputs in baseline and candidate phases:

1. sibling mappings with ordinary keys and repeated frame churn;
2. reference-dense mappings with all supported `fileID`/`guid`/`type` orders;
3. a deep nested mapping shape exercising active-frame high water;
4. a wide mapping shape exercising large duplicate-key storage and retention.

The corpus must be generated under the task-owned artifact root, hashed before
baseline, and never read from the ZT project or private Unity Assets.

## Verification plan

### Frozen execution details — 2026-10-26

- Four performance shapes: 512 ordinary sibling mappings; 512 reference sibling
  mappings cycling all six field orders; eight sibling chains each 64 mappings
  deep; four 2048-key sibling mappings followed by 128 small sibling mappings.
  Use GameObject class1/root, source GUID81000000000000000000000000000001,
  target GUID81000000000000000000000000000002, source Assets/FrameReuse.asset,
  attempt task168, batch limits128/1000000. Generated strings are frozen before
  baseline; baseline report contains their exact UTF8 hashes and lengths.
- Two warmups per shape, then three rounds of eight parses per shape: 12 cells,
  96 measured Provider calls per arm. Shape and round order never changes.
  Baseline collection is one preparation invocation; candidate comparison and
  its adjacent checks use the sole primary runner invocation. Neither repeats.
- Candidate actual HashSet capacity retained by an idle frame is at most521;
  larger frames clear key references and are discarded. Ordinary Add/duplicate
  semantics remain unchanged. Frame counts can grow only with active demand.
- Freeze source/helper/corpus/runtime/options identities in both arms. Require
  exact full conformance output and per-parse semantic output equality. Lifecycle
  observations are enabled only in separate conformance parses; timed calls have
  observation disabled, equally in both arms. Do not use a second parse to
  fingerprint any timed call: compare its emitted outputs after timing.
- Allocation signal requires all three paired directions lower and median at
  least1% and1024 bytes/parse lower in both ordinary and dense shapes. Deep and
  wide must have no median allocation increase; any increase yields NO CONTINUE
  SIGNAL. Elapsed is descriptive only; no speed retention decision is made.
- Preserve exact first failure without retry. The cumulative1200-second budget
  is not reset after the parent's temporary pause; prior unclocked preparation
  is conservatively charged180seconds and disclosed as an exact-timing gap.

1. Freeze task-start bytes for the declared production file and all Harness
   inputs before editing.
2. Build and run the existing guarded Harness path for a baseline with the
   current implementation.
3. Apply only the declared candidate change and freeze the candidate source.
4. Run the same fixed corpus and compare complete Provider outputs, counters,
   diagnostics, error precedence and event digests.
5. Record frame creations, reuses, active/idle high water and retained key
   capacity without per-event logging or a second parse.
6. Compare same-thread allocated bytes around the real synchronous Provider
   execution. Elapsed ticks are descriptive unless the cells meet the frozen
   adequacy rule; no CPU, GC, wall-clock or Full Rebuild speedup may be claimed.
7. Run only the immediate ordinary YAML semantic regression subset after the
   primary result has been durably written.

The Coder has a cumulative preparation/command budget of at most 1200 seconds.
The primary comparison has one bounded runner invocation of at most 600
seconds. Stop at the first failed required check, budget exhaustion, scope
drift, semantic difference, or unbounded key-storage condition. Do not retry,
enlarge the corpus, or tune the candidate after a stop. Preserve all first-stop
evidence and use a new RunId for any future attempt.

## Acceptance gates

Functional correctness is a hard gate: every required output, event, diagnostic,
counter, error and lifecycle check must match. Any mismatch is a failed
candidate, regardless of allocation direction.

Evidence is accepted only when baseline/candidate source, build, corpus,
runtime, command and environment identities are bound and the complete fixed
comparison is present. Allocation reduction is diagnostic evidence; it does not
authorize production integration. A useful signal requires a measurable saving
in at least two representative shapes, no unbounded retention, and no clear
increase in the tiny/deep shapes. Otherwise report `INCONCLUSIVE` and stop.

## Workflow and boundaries

- One Coder owns task-scoped edits and evidence writes.
- Parent does not add repair requests while the Coder is active.
- A read-only Verifier is admitted only after a stable Coder snapshot.
- Verifier checks only this task's declared finding/evidence and immediate
  regression; it does not rerun SDK, builds, benchmarks, Unity, or Full Rebuild.
- Preserve unrelated dirty/untracked files, FixtureProject state, old evidence,
  protected settings and external processes. Never use reset/checkout/clean or
  terminate external processes.
- Any production candidate remains local to this task until a later explicit
  User/Planner retention decision.

## Expected deliverables

- task-scoped source/build/input inventories and hashes;
- baseline and candidate reports with raw commands, exits, timings and stop
  receipts;
- semantic comparison and frame lifecycle counters;
- allocation comparison with its adequacy limits;
- stable Coder snapshot suitable for read-only Verifier admission;
- no claim of Full Rebuild completion, representative speedup, or production
  integration.

## Result and independent read-only review — 2026-10-26

Original attempt `task168-baseline-a` stopped at CS0136 in the new Program
branch. Compiler output and the secondary wrapper error were preserved. The
user authorized a local variable rename and new baseline admission; subsequent
unified authorization covered the candidate comparison and read-only Verifier.

`task168-baseline-b` completed baseline collection; `task168-compare-c`
completed the single candidate comparison. Candidate command exit 0, 58.285 s;
build transcript reports zero warnings/errors. Each arm contains 12 measurement
cells and 96 measured Provider calls. Fifteen conformance records and nine
adjacent regressions pass. The helper identity is unchanged across arms;
423-entry source manifests and frozen builds bind the observations.

| Generated shape | Median allocation saved per parse | Relative reduction |
| --- | ---: | ---: |
| ordinary | 114,368 B | 9.4095% |
| dense | 114,399 B | 5.3567% |
| deep | 98,152 B | 19.4537% |
| wide | 28,352 B | 0.4867% |

The frozen allocation signals pass. These are generated synchronous Provider
allocation results, not live/peak memory, CPU, elapsed speedup, representative
ZT, or complete Full Rebuild acceptance. Elapsed remains descriptive.

Independent read-only Verifier returned the following consolidated findings:

- F1 (P2, capacity acceptance PARTIAL): the candidate return condition checks
  `Keys.Count <= 521`, whereas the frozen requirement bounds actual HashSet
  capacity. `Keys.Clear()` retains backing storage. The diagnostic
  `frameMaximumIdleCapacity` remains its initialized zero and `frameIdleCleared`
  is not established by inspecting returned frames. Consequently the Harness
  capacity/clear assertions accept default values and cannot establish the
  declared capacity bound. Frame creations/reuses and four wide-frame discards
  are observed; they do not close this gate. This finding does not establish
  unbounded retention, data corruption, or a release blocker.
- F2 (evidence FOLLOW-UP): `coder-stable.md` has a malformed evidence-hash line;
  `baseline-b-stable.json` says `provider_calls=0`, conflicting with the raw
  baseline's 96 measured Provider calls. Original documents are retained;
  raw result hashes and measurement artifacts remain attributable.

No release BLOCKER or P1 was returned. Semantic checks PASS for tested inputs;
capacity acceptance and overall evidence remain PARTIAL; Full Rebuild
performance is INCONCLUSIVE. No post-review source repair, comparison repeat,
production retention, delivery, Unity, ZT, or Full Rebuild is authorized by this
result. User/Planner decides the findings before any repair attempt. Both
Coder and Verifier stop after this bounded result.

Evidence roots:

- `.codex-artifacts/task168-validation-frame-reuse/coder-stable.json`
- `.codex-artifacts/unityresdb-validation/evidence/project-service/task168-baseline-b/`
- `.codex-artifacts/unityresdb-validation/evidence/project-service/task168-compare-c/`

Original seals/reports remain historical; this administrative result is appended
after review and is not part of their original frozen bindings.

## Authorized F1/F2 narrow repair — 2026-10-26

The user authorized only the original findings and their immediate checks. F1
requires the idle-frame policy to use actual `HashSet` capacity (not
`Count`), record the observed maximum capacity and clearing state, and verify
large-to-small, sibling, deep, and cross-document reset behavior. F2 requires
additive correction files for the malformed `coder-stable.md` hash line and
the stale `provider_calls=0` administrative field in `baseline-b-stable.json`;
the original files remain byte-for-byte preserved. Use fresh RunId
`task168-capacity-repair-d`, one guarded repair selector/phase invocation with
a hard limit of 600 seconds. Do not rerun the baseline, 96-call allocation
matrix, or A/B comparison; do not alter the prior performance conclusion.
Stop at the first required failure and preserve the receipt. Unity, ZT,
Full Rebuild, production delivery, and production retention remain out of
scope.

## Capacity repair read-only review — 2026-10-26

The repair snapshot is sealed and its source, helper, result, and historical
evidence hashes match the recorded inventories. The guarded Repair child
completed 15 conformance entries and 11 semantic/error/cancellation checks,
but produced zero measurement cells and no comparison. The outer wrapper
therefore stopped at its first required gate, `frame_reuse_result_binding`,
because it still requires 12 cells; this is the preserved first-stop result,
not a retry or a repaired acceptance.

The child evidence records actual idle HashSet capacities of 3 (ordinary and
dense), 17 (deep), and 197 (wide), with `IdleCleared=true` and cleared-frame
counts of 514, 514, 514, and 134. Wide discarded frames reached capacity
4049. The implementation observation supports the declared retention policy,
but acceptance remains PARTIAL because the wrapper gate failed and the
dedicated 431/432-key capacity boundary was not run. The nine ordinary
adjacent checks also did not run (`adjacent=null`). The 15/11 child checks
are observed diagnostics and do not substitute for accepted wrapper evidence.

The original baseline and comparison remain historical and unchanged; the
repair did not measure allocation and cannot change the prior generated-input
allocation result. Final classification: semantic checks observed PASS,
capacity repair acceptance PARTIAL (P2), no release BLOCKER/P1, and Full
Rebuild performance INCONCLUSIVE. No further repair, retry, Unity/ZT run,
Full Rebuild, production retention, or delivery is authorized by this result.

## Authorized Repair protocol closure, attempt e — 2026-10-26

User agreed to the proposed narrow closure after reviewing attempt d. Reuse
the task-scoped Coder, then admit the read-only Verifier only after a stable
snapshot. Fresh RunId: `task168-capacity-repair-e`. Preserve all prior seals,
failures, baseline and comparison bytes. This is a fresh bounded closure
attempt; it does not retroactively establish the original cumulative budget.

Scope is limited to the TASK-168 branch of `Run-Contract-Tests.ps1`, the
Repair branch/report of `ValidationFrameReuseScreening.cs`, and new evidence
under the task-owned artifact roots. Do not edit production Provider code or
the CollectBaseline/Accept workloads. Maintain phase/source/build bindings.
Comparison phases still require their original 12 cells. Repair requires
zero measurement cells, null comparison, the original 15 conformance entries
and 11 semantic/error/cancellation checks, two explicit capacity-boundary
records, and nine passing ordinary adjacent checks. Do not merely remove the
12-cell gate; replace it with the phase-specific completeness contract.

Generate two dedicated ordinary mappings with exactly 431 and 432 distinct
keys and subsequent small sibling mappings. Observe actual HashSet capacity,
clearing and reuse/discard through the existing observer. On the current
bound runtime, expect capacity 431 to be retained and the 432-key growth to
919 to be discarded; record raw observations and fail on a policy or fixture
mismatch rather than relaxing expectations. Keep these separate from the
original 15/11 records. Preserve the child primary record before executing
the existing nine ordinary adjacent checks. Assert all boundary/adjacent
records explicitly in the Repair wrapper, retaining identity checks.

Use the existing guarded selector once with phase Repair, timeout <=600s.
Fresh attempt total Coder wall time <=1200s including preparation and report;
record timestamps from admission. Prior exact-timing gaps remain disclosed.
Stop at the first required failure, scope conflict, budget exhaustion or
semantic difference; do not retry or auto-repair after a failed command.
No baseline, warmup/measurement allocation matrix, A/B comparison, SDK-wide
suite, ZT reads, Unity, Full Rebuild, external process termination, production
integration, delivery, commit or push. The wrapper mode fix must not weaken
CollectBaseline/Accept gates. A stable snapshot includes changed-file hashes,
command/exit/transcript, child and wrapper records, boundary/adjacent results,
prior-evidence immutability, and explicit unrun gates. Verifier checks only
the original F1/F2, this phase mismatch, and their immediate regression.

### Attempt e result and limited review

STOPPED_BEFORE_GUARDED_SELECTOR. The administrative launcher converted a
JSON-deserialized UTC DateTime through DateTime.Parse and lost time-zone and
fractional-second information. Its budget rejection was false: raw UTC
timestamps establish 274.8357994s to stop capture, rather than the erroneous
29075.0846489s. No guarded selector, build or child started; all 15/11 checks,
capacity boundaries and nine ordinary adjacent checks are UNRUN for e.
No retry occurred. Capacity acceptance remains PARTIAL; performance remains
INCONCLUSIVE. This does not establish the original cumulative budget PASS.

Read-only Verifier confirmed all 14 sealed entries and 37 historical-evidence
hashes, current source binding, unchanged Provider bytes, and the declared
Repair-only diff. Comparison workloads and their 12-cell requirement remain
intact. No release BLOCKER/P1 or scope/seal finding was returned. Current P2
is the disclosed administrative clock binding; source preparation is unbuilt
and cannot be treated as functional PASS. Stable evidence:
`.codex-artifacts/task168-validation-frame-reuse/capacity-repair-e/`.

### Proposed timestamp-only continuation — NOT AUTHORIZED

Preserve e unchanged. If User approves, reuse the existing Coder and later
read-only Verifier, create fresh RunId `task168-capacity-repair-f`, and change
only the new administrative launcher's timestamp binding: read the JSON UTC
string without PowerShell automatic DateTime conversion (for example via
System.Text.Json.JsonDocument.GetString) and parse once with DateTimeOffset
and invariant culture. Use Stopwatch for this attempt's elapsed budget and
retain UTC strings for evidence. Check the admission timestamp conversion
before the sole guarded invocation. Keep the already-prepared Repair helper,
wrapper and Provider bytes fixed. Fresh-attempt Coder total <=1200s, guarded
runner <=600s, first required failure stops without retry. Historical timing
gaps and failed receipts remain preserved. No allocation matrix, baseline,
A/B, Unity/ZT, Full Rebuild or production delivery is included. Stable results
then receive only the original findings and adjacent read-only review.

### Attempt f authorized — 2026-10-26

User explicitly approved the timestamp-only continuation above. Its status
is now AUTHORIZED for the original Coder and subsequent read-only Verifier,
using fresh RunId `task168-capacity-repair-f`. All declared scope, fixed
source bytes, budgets, first-failure stop and prohibited operations remain
in force. Preserve proposal and historical attempts unchanged as records;
this authorization supersedes only the proposal's pending-approval status.

### Attempt f result — first stop

The timestamp binding fix passed admission, but the one guarded invocation
stopped before build because the new launcher resolved its repository root as
`G:\RiceProgram` rather than `G:\RiceProgram\UnityResDB-clean`. PowerShell
therefore could not find the relative runner script and exited 64. The failure
is preserved under `capacity-repair-f`; no path repair or retry followed.

### Attempt f limited read-only review

Verifier confirmed 11 sealed entries, three fixed core sources, 15 prior-e
source records and 37 historical evidence entries. No source/evidence drift
or release BLOCKER/P1 was returned. Two P2 findings remain:

- F-path: the new launcher changed the repository-root expression outside
  the timestamp-only scope; correct root is three parent levels above its
  task-owned attempt folder. One guarded command was attempted, but the
  selector script was never entered; build/child counts are zero.
- F-budget: the Stopwatch starts after admission parsing, missing the
  61.1733429s admission-to-command interval. Its 0.2100194s measures the
  launcher only, and cannot establish complete Coder wall time or cumulative
  1200s PASS. UTC anchors are preserved, with this limitation disclosed.

All functional checks are UNRUN for f. Capacity acceptance remains PARTIAL;
Full Rebuild performance remains INCONCLUSIVE. Preserve f unchanged.

### Proposed attempt g — pending User authorization

Only repair the new administrative launcher: restore the repository root
to the verified checkout and assert its resolved absolute path and target
runner file before invocation; keep timestamp parsing fixed. Record monotonic
Stopwatch ticks and frequency at Coder admission, before preparation, and
compute the complete attempt elapsed from that same admission anchor through
launch and sealing; retain UTC anchors independently. This replaces the
launcher-only timer and must not reset preparation at invocation.

Use fresh RunId `task168-capacity-repair-g`, original Coder then limited
read-only Verifier, total Coder <=1200s including preparation/report and sole
guarded Repair runner <=600s. Keep e/f helper, wrapper and Provider hashes
fixed. Validate path/timestamp/elapsed bindings before the single invocation;
then perform only the already approved 15/11 checks, two dedicated capacity
boundaries and nine ordinary adjacent checks. First required failure stops
without retry or further repair. Preserve all old seals and budget gaps;
no baseline, allocation matrix, A/B, ZT, Unity, Full Rebuild, integration,
delivery, commit or push. This proposal authorizes no execution by itself.

### Attempt g authorized — 2026-10-26

User explicitly approved the two-finding continuation above. Fresh RunId
`task168-capacity-repair-g` is authorized for the original Coder and then
the limited read-only Verifier. Only the administrative launcher's path and
admission-to-sealing timing may change; all fixed core source hashes, budgets,
one-call/first-failure rules and prohibited operations remain in force. This
supersedes the proposal's pending status only and preserves all old attempts.

### Attempt g result and limited review — 2026-10-26

FUNCTIONAL / EVIDENCE PASS for the narrowly authorized repair. One guarded
Repair invocation exited 0; Harness and Production builds reported zero
warnings/errors. The child passed 15 conformance entries (including 11
semantic/error/cancellation checks), two dedicated capacity boundaries and
nine ordinary adjacent regressions. All 15 Canonical outputs match the
historical baseline. Measurement cells remain zero and comparison is null.

431 distinct keys produced actual capacity 431, retained with Created=3,
Reused=2, ClearedFrames=5 and Discarded=0. The 432-key case produced capacity
919, Discarded=1, safe idle maximum=3, Created=4, Reused=1 and ClearedFrames=5.
Both clearing observations are true; boundary input hashes are bound.
The primary-complete artifact was persisted before adjacent regressions.

Limited independent Verifier closes original F1/F2, Repair phase mismatch,
F-path and F-budget within this slice, with no new findings. Verification
matched 18 sealed entries, 18 raw-evidence entries, 64 historical entries,
source/copy hashes and 142 frozen-build manifest files. The three fixed core
source hashes remain identical to e/f. Path and admission-to-sealing timing
bindings pass: complete elapsed 194.4162992s <=1200s, runner 58.0738068s
<=600s. This does not retroactively certify earlier cumulative budgets.

Stable evidence:
`.codex-artifacts/task168-validation-frame-reuse/capacity-repair-g/stable-snapshot.json`.
This closes the current limited review. Repair allocation benefit is UNMEASURED;
historical allocation results remain attributable only to the pre-repair
candidate. Full Rebuild performance is INCONCLUSIVE. No production retention,
integration, delivery, Unity/ZT run, new comparison, commit or push occurred.

## Authorized post-repair allocation recheck h — 2026-10-26

User agreed to one conservative equal-work allocation comparison after the
functional closure. Reuse original Coder, then limited read-only Verifier.
RunId `task168-allocation-recheck-h`; all new driver sources and evidence stay
under `.codex-artifacts/task168-validation-frame-reuse/allocation-recheck-h/`.
No production source, existing helper/wrapper, or historical evidence edits.

Compare fresh measurements from two immutable frozen Harness builds: A is
`task168-baseline-b`, with no validation frame reuse; B is the repaired and
accepted `task168-capacity-repair-g`. Use each build's existing private
`ValidationFrameReuseScreening.Execute` entry point through a task-owned
measurement driver, avoiding the old Accept phase's stale helper hash and
frame-count assumptions. Resolve and hash all loaded frozen dependencies.
Validate the Execute contract and identical sinks/options/measurement scope;
do not call old Run/Accept or loosen its gates. Driver/runtime/input identities
must match across arms. Preparation may build only the new task-owned driver.

Use the original four sealed YAML inputs and verify bytes/hashes against
both historical corpus records. One bounded orchestrator invocation starts
one fresh child per arm A then B; each uses the same driver, runtime/GC mode,
four diagnostic parses, two warmups per shape, then three rounds of eight
parses per shape (12 cells, 96 measured calls per arm). Resolve methods and
compile strongly typed delegates before measurements; do not include per-call
reflection or Canonical serialization in the allocation/timing scope. Measure
the same synchronous Execute/output-collection call in both arms and record
same-thread bytes/ticks. No forced GC, tuning, extra passes or second parses
to fingerprint outputs. Serialize/check each returned output after measuring.

Require complete canonical output equality for all paired measured calls,
diagnostic shape outputs against the sealed baseline/g conformance records,
corpus/options/runtime identities, and explicit observer-disabled measurement.
Retain the already accepted g functional/adjacent evidence without rerunning
its suite. Compare original thresholds: ordinary AND dense must have all
three allocation directions lower and median savings >=1% and >=1024 B/parse;
deep and wide must not increase median allocation. Report all raw cells and
the per-shape directions even if the continuation signal is false. A false
signal ends this slice without tuning; a semantic/identity failure stops the
run immediately. Elapsed is descriptive, not a Full Rebuild speed claim.

Coder admission-to-sealing <=1200s with monotonic ticks and UTC anchors;
unique comparison orchestrator <=600s total across both arms, with task-owned
child timeout cleanup and no external-process termination. Stop at the first
required failure without repair/retry. Bind driver/source/build/runtime,
commands/exits/output closure and historical/current source immutability.
Do not rerun old baseline/comparison invocations, add shapes, run adjacent or
SDK-wide suites, read ZT, start Unity, perform Full Rebuild, integrate/retain
production, deliver, commit or push. Verifier checks only this measurement
and its equal-work/evidence contract. No actual-project speedup is inferred.

### Allocation recheck h result and limited review

Attempt h stopped at its first required artifact-driver build. The first
diagnostic is `Driver.cs:133` CS1002/CS1513 caused by one extra closing
parenthesis in the cell digest expression; the remaining 24 diagnostics are
compiler cascade errors. No source repair or retry occurred. The orchestrator,
A/B children and Provider calls are zero, so repaired allocation remains
UNMEASURED and Full Rebuild performance remains INCONCLUSIVE.

### Allocation recheck j authorized — 2026-10-26

User authorized the narrow path-binding continuation. Preserve i and all
earlier evidence. Use fresh RunId `task168-allocation-recheck-j`; only
absolute-normalize the two artifact evidence roots at orchestrator entry and
pass those absolute roots to the unchanged child loader. Keep A/B build
selection, order, frozen inputs/dependencies, delegates, measurement scope,
semantic checks and thresholds unchanged. First required failure stops without
repair/retry. Coder admission-to-seal remains <=1200s; the unique A/B
orchestrator remains <=600s. Stable output then receives the limited
read-only Verifier. No production/helper/wrapper edits, old run reruns,
adjacent suite, Unity/ZT, Full Rebuild, integration, delivery, commit or push.

The read-only review matched all 11 h sealed entries and 454 immutable input,
source, frozen-build and historical hashes. Complete admission-to-seal time
was 180.8964898s; the comparison budget was not entered. The prepared driver
scope and equal-work controls are recorded but unrun. The accepted g
functional/capacity result remains unchanged.

### Allocation recheck i authorized — 2026-10-26

User authorized the narrow continuation after the h finding. Preserve h and
all prior evidence. Use fresh RunId `task168-allocation-recheck-i` and only
remove the extra `)` at the recorded driver line in a new artifact-owned
copy. Keep the A/B build paths, compiled delegates, matrix/order, measurement
scope, thresholds, immutable input identities and no-reflection-in-timing
controls unchanged. First run one driver build; if it fails, stop without
retry. Only after a successful build may the sole A/B orchestrator run, within
the original <=600s comparison budget and <=1200s Coder admission-to-seal
budget. The original Coder is followed by the limited read-only Verifier.
No production source/helper/wrapper edits, old baseline/comparison rerun,
adjacent suite, Unity/ZT, Full Rebuild, integration, delivery, commit or push.

### Allocation recheck i result and limited review

The corrected driver built successfully with zero warnings/errors. The sole
orchestrator started A, but A stopped before loading its frozen assembly:
the orchestrator passed a relative evidence root, so the child constructed a
relative DLL path and `AssemblyLoadContext.LoadFromAssemblyPath` rejected it.
B and Provider calls were zero; all allocation, paired semantic and threshold
results are UNRUN. Admission-to-seal was 172.0233858s and the old evidence,
production source, h driver and g result remained unchanged. No BLOCKER/P1
was found.

The narrow next repair, if separately authorized, is to absolute-normalize
the two artifact evidence roots (and resulting assembly/build paths) before
starting A/B. Preserve the h/i failures, A/B matrix/order, frozen inputs and
dependencies, measurement scope and thresholds; do not change child loading
semantics or run old baselines/comparisons. Allocation benefit remains
UNMEASURED and Full Rebuild performance remains INCONCLUSIVE.

### Allocation recheck j result and limited review

The artifact-only driver differed from i only by absolute-normalizing the two
 evidence roots. Build passed with zero warnings/errors. One orchestrator ran A
then B in fresh children; both exited zero. Each arm performed four diagnostic
parses, eight warmups and 96 measured calls in 12 cells. Runtime, options,
sinks, inputs, observer-disabled state and compiled delegates matched. All 96
paired Canonical outputs matched; raw cell and digest checks had no issues.

Independent review confirmed each loaded ProjectService, Provider and
YamlDotNet dependency against its frozen manifest and actual file hash. The
allocation signal passes for all shapes: ordinary saved 114,360 B (9.4089%),
dense 114,360 B (5.3549%), deep 98,268 B (19.4743%), and wide 28,345 B
(0.4866%). Admission-to-seal was 167.3561s and the orchestrator was 4.135s.
All 25 j sealed files and 525 immutable inputs matched; h/i failures remain
preserved. No new finding or release BLOCKER/P1 was returned.

This establishes a generated synchronous Provider allocation signal only. It
does not establish CPU, peak memory, actual-project, or Full Rebuild speedup.
The g functional/capacity PASS remains valid; repaired allocation evidence now
passes. Full Rebuild performance remains INCONCLUSIVE and no production
retention, Unity/ZT run, delivery, commit or push occurred.

### Final frozen conclusion and retention review pointer — 2026-10-26

TASK-168 is frozen. Functional/capacity validation and post-repair generated
allocation comparison both pass; the result is limited to synchronous Provider
allocation evidence. It does not establish actual-project or Full Rebuild speed.
The read-only production retention review is recorded in
`docs/tasks/TASK-169-frame-reuse-production-retention-review.md`. No production
retention, Unity/ZT acceptance, delivery, commit or push has occurred.
