# TASK-332: Native execution stage timing

## Status

PASS_BOUNDED_NATIVE_TIMING_CAPTURE_RETIRED — independent focused field review no material findings. Earlier field-attempt-01 remains STOP; local candidate/wiring PASS remain separate.

- Parent task / authorized stage: TASK-331 pre-copy STOP; E4 native execution latency diagnosis. This does not resume either stopped admission or grant Recovery/Full.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch
- Selection reason: narrow instrumentation of one existing external bridge source, original-behavior preservation and independent read-only review. Actual backend metadata unavailable; do not infer a level from profile.

## Objective

Make the next diagnostic able to attribute native execute_code time, rather than interpreting its whole-operation elapsed as compiler time. Produce an exact-source-bound diagnostic version of the installed MCP ExecuteCode path, with bounded monotonic stage timings and calling-thread/context metadata, while preserving compilation, caching, execution, results, history limits and cleanup semantics. Do not choose a latency fix without evidence.

## Scope

- Primary locations: `.codex-artifacts/task332-native-execution-timing/` and this card; Planner updates the engineering plan after stable review.
- Baseline: TASK-331 archived actual MCP package10.3.1-beta.11 / git e2fd09c71644d1d9fa1ae134526ce913cbf97536. Exact ExecuteCode.cs SHA256 `ecf008395a30283de031610030ae159a29b8696f545db8169d66d64625ac8269` at `.codex-artifacts/task331-material-addition/source-diagnosis/Editor/Tools/ExecuteCode.cs`.
- A diagnostic source copy/patch, exact baseline pins, focused offline checks and a concrete prospective field plan. Reuse original source/dependencies; no new framework, provider, network download, dependency or third-party upgrade.
- Protected: current consumer files/packages/manifest/lock/config/runtime, user assets/meta, old Base/gap/epochs, current Unity/Service/MCP connection, all historical sources/evidence and unrelated work. No product behavior edit in UnityResDB.

## Authorization envelope

- Source: user `继续` after TASK-331 diagnosis asks to continue resolving the synchronous execution boundary. It covers local source diagnosis, instrumentation implementation, ordinary technical decisions, focused self-checks, direct regression repair and independent narrow review.
- No consumer write or Unity invocation is needed for this local stage. Read-only capture of the exact existing MCP source/direct dependency sources and compile reference files is allowed only where necessary to compile/understand this candidate; do not scan other projects or active databases, probe target processes or operate Unity/MCP.
- The TASK-331 Material addition grant remains in effect separately, explicitly excluding restart/Recovery/Full. It does not authorize installing/changing the external MCP bridge. Prepare exact candidate/delta, backup/retirement and any truly necessary reload/connection effects before presenting that additional decision.
- No new local iteration-count approval gate. In-scope Verifier findings route to Coder repair and focused recheck automatically. Source-only bookkeeping errors are autonomous.
- Real installation, target source modification, new live execution or changed observation/guarantee requires its own concrete scope if not already covered; do not infer it from this card or perform it while preparing.

## Constraints

- Preserve the installed execution path as baseline: request/safety checks, source wrapping/compile choice, reference filtering/dedup, actual compiler invocation, bogus-BOM handling, dynamic assembly load, cache key/64-entry eviction/domain-reload behavior, Invoke, original success/error results and disposable cleanup. Do not bypass compilation or substitute a mock as production code. No asynchronous/threading/scheduling change in this diagnostic candidate.
- Existing execute response behavior/data stays identical. Expose additive diagnostic data only through the existing history path or a narrowly justified equivalent; no new MCP tool/server/port/control framework. Normal result and initiating failures remain authoritative. No real probe is automatically run on package load.
- Time with Stopwatch/monotonic ticks, not wall-clock deltas. Record cache hit/miss, calling managed thread ID/thread-pool status/synchronization-context identity, assembly paths resolution and CodeDom filter, actual provider/compiler work, assembly load, user Invoke and result serialization. Distinguish enclosing and nested spans so they are not summed as independent wall time. Keep the old elapsedMs meaning intact. Instrument both already-supported compiler branches enough not to create an unmeasured fallback or false attribution.
- Cache hits report skipped compilation appropriately; compile errors, Invoke error and thrown errors retain partial/final timing with truthful last-stage/failure status. Bounded history owns the data and releases diagnostic references when evicted/cleared. Do not retain assemblies/payloads/paths/exception objects in diagnostics beyond original ownership or create unbounded records/logs.
- Calling-thread/context metadata does not by itself prove Unity main-thread dispatch. Inspect/archive only the directly responsible dispatcher source if needed; otherwise declare the missing attribution. Never guess a Unity API to assert main-thread identity.
- Do not alter the five-second observation fence, create fake heartbeat progress, clear gap, retry CopyAsset, trigger Recovery/Full or claim a compiler-only cause from the original10035.5ms total.
- Coder sole writer until stable Result; Verifier read-only after freeze. No Git/SVN/AIServer, FixtureProject, SDK installation, whole repository build or package publish. Offline compiler subprocesses are allowed and awaited; no Unity Editor/BatchMode/native consumer process is launched.

## Non-goals

An actual latency fix, background compilation, Roslyn installation/adoption, MCP version migration, external bridge installation, Unity reload/restart, live timing/acceptance, Material addition, or completion of E4/large-project/performance/release gates.

## Acceptance Criteria

- [x] Exact archived source pin and narrow readable candidate delta; source/dependency/compiler provenance recorded.
- [x] Actual diagnostic candidate compiles offline against appropriate existing references/direct source helpers; limited controls are explicit and do not substitute for candidate compile.
- [x] Focused deterministic controls exercise real instrumentation normal/cached/compile-error/invoke-error/thrown-error paths, additive history shape/bounded eviction/clear and original return/error preservation. Actual unchanged candidate source and MCP helpers execute inside a restricted offline Mono host; only Unity native API edges are substituted. No Unity timing claim.
- [x] Stage spans are monotonic/nonnegative, clearly nested, and failure/skip states truthful in actual candidate integration controls; no host timing is presented as Unity timing.
- [x] Minimal concrete prospective application/capture/rollback-or-retirement plan names exact affected source, pins, backup ownership, Unity reload/connection effects and reads/operations, without executing them.
- [x] Stable Result and source manifest support independent narrow review; no current consumer change or new Unity call.

## Gate Classification

- Functional hard gates: lost original behavior/errors/cleanup, wrong stage accounting/cache attribution, unbounded ownership, changed observation guarantee or unauthorized consumer effect.
- Functional verdict: PASS_LOCAL_ONLY; independent focused R2 review closes F1/F2 without remaining direct regression findings.
- Evidence status: local diagnostic candidate only; installed-source hot-path attribution and Unity dispatch remain unmeasured.

## Verification

- Coder records exact task-local compiler and focused-control commands in Result; use existing Unity62 Mono/C# references or already installed runtime as appropriate, no download.
- One coherent affected-path control set, preserving initial failures and correcting local issues proportionately. No whole ResDB suite or broad external bridge suite.
- Expected time/resources are adjustable execution choices, not new permission limits. Stop expanding into a replacement compiler/runner; report missing direct compile prerequisites rather than faking an end-to-end PASS.

## Result

Revision 1 was insufficient: helper-only controls did not validate actual ExecuteCode integration, and the prospective field plan lacked a fixed target and payload budget. Both findings are preserved in .codex-artifacts/task332-native-execution-timing/review-round-01.md; the first result, plan, compile/control reports and card snapshot remain immutable. No acceptance requirement is waived.

Revision 2 keeps candidate source SHA-256 3261e2541e1cae8e9b5b9d904547d3bb04387a8ad8e8b3f4b88e2ee590c82adc unchanged. The actual candidate previously compiled with real Unity references and package helpers (exit 0). The new restricted offline Mono host compiles and executes the exact unchanged baseline/candidate sources and actual MCP helpers; only the Unity attribute, EditorPrefs and Debug native edges are substituted transparently in host-only code. CodeDom/provider, cache, HandleCommand/get_history/replay, Invoke, serialization, diagnostics and cleanup remain real unchanged code.

host-r2/baseline/result.json records 23 passing assertions and host-r2/candidate/result.json records 141. host-r2/comparison.json passes 12 comparative checks: normal miss/hit responses, actual compiler error, Invoke error, outer serialization throw, cache eviction, history eviction and Roslyn unavailable. Full execute responses match; the runtime exception comparison normalizes only newly emitted assembly MVIDs and preserves both raw stacks. The cache is explicitly seeded to 64 with an actual compiled snippet to trigger the real next-insertion eviction; history naturally fills 50 via cached executions, then evicts/clears/replays through real handlers. Domain reset and provider temp cleanup pass. No synthetic compiler or production test seam was added.

The revised prospective plan pins ResdbTest_0 and exact installed source, one-file backup/apply/retirement, ordinary compile/domain reload and existing connection assistance, two identical constant-string codedom executions and at most two bounded history reads. Recovery, Full, resource saves, fence changes and extra native payloads are excluded.

Evidence is frozen in result-r2.json and freeze-manifest-r2.json. Actual backend model/reasoning metadata was unavailable; role/profile and reasoning were inherited at dispatch. Offline host timings are not Unity timings or main-thread proof. Successful Roslyn compilation and installed-source hot-path timing remain unmeasured. No consumer write, target process probe, Unity/MCP call, installation, Recovery or Full occurred.

## Next

- Actor: Planner.
- Action: use the measured provider/cache boundary for a local execution-preparation design; this diagnostic and its review are complete. No further installed source change or live sample is implied. Material addition remains unexecuted and separate; no Recovery/Full is proposed. Earlier stage statements above describe their frozen results, not later activity.

## Independent R2 closure

PASS_LOCAL_ONLY: F1 actual-path evidence and F2 concrete-plan findings closed. All60 frozen files and card match; candidate3261e254…c82adc unchanged. Restricted host executes actual baseline/candidate/compiler/cache/history/error paths,23/141 assertions and12 comparisons, with transparent Unity-boundary substitutes. No Unity timing claim. Verifier did not rerun tests or access consumer/Unity/MCP/processes/write files; backend metadata unavailable under native inheritance. [Review](../../.codex-artifacts/task332-native-execution-timing/review-round-02.md), [conclusion](../../.codex-artifacts/task332-native-execution-timing/conclusion.md). Reviewed-card-final.md preserves exact pre-append card.

## Authorized field-attempt-01 — stopped and retired

The user explicitly authorized the one-file temporary diagnostic and exact restoration,
including normal compilation/reload and the bounded two-execution/two-history plan.
Candidate application and compilation succeeded. The normal refresh helper, however,
returned `recovered_from_disconnect=true` with a disconnect/retry recovery message.
The parent stopped capture against the reviewed no-retry/reconnect rule before any
diagnostic execute/history call. This is tooling/plan interaction, not evidence of
ResDB failure or an execution-time cause. No replacement attempt was started.

Authorized retirement completed: exact source bytes/attributes restored, original DLL
hash/no-diagnostic-marker observed, ordinary compilation/reload completed, editor idle/ready.
The Console snapshot contains one undated WebSocket connection error and no C# compilation
error; it is retained without assigning a timestamp/cause. All267 protected files,761 MCP
package members,11 generations,active pointer and18 historical gap records conserved;
Unity/Service/existing MCP process PID/start tuples unchanged, requests/claims empty.
Both reloads changed observation epochs, as allowed; no baseline/freshness claim follows.
Zero diagnostic execute/history,Recovery,Full or resource writes. Temporary source retired;
backup/raw responses/snapshots stay task-owned. Full [field result](../../.codex-artifacts/task332-native-execution-timing/field-attempt-01/conclusion.md).

Local follow-up is to separate compilation submission from readiness observation rather
than using a wait helper that can retry during reload; the restoration request with
`wait_for_ready=false` returned immediately and subsequent readonly readiness checks succeeded.
That observation is not a validated new capture or permission to repeat this one.

Independent readonly field closeout review: no material finding; STOP_CAPTURE_RETIRED supported.
All88 frozen files verified; review accessed workspace evidence only. [Review](../../.codex-artifacts/task332-native-execution-timing/field-attempt-01-review.md).

## Local capture-wiring correction and focused closure

Actual cached Python source establishes that refresh already sends retry_on_reload=false,
regardless of wait_for_ready. A disconnect/timeout/reloading response with compile=request
may produce the recovered/ready message even without a readiness poll. That message does
not prove replay, compile acceptance or readiness; the prior field STOP remains closed,
but shorthand saying a command definitely retried exceeded the evidence.

Eight directly responsible source copies and actual-function AST controls (transparent inert
lower edges) yield25 checks/9 cases PASS. HTTP final dispatch, default execute/history session
waiting, legacy retries, passive bridge reload connection and explicit agent reconnect are
distinguished. Tool-count budgets do not establish on-wire exactly-once. Full outer envelopes
cannot recover inner error/hint fields projected away by wrappers.

Corrected R2 sequence uses single compilation submission, then exact source/member,
baseline/post-write DLL hash/marker, later compile/reload and fresh same-target state/Console
evidence before consuming2 identical execute/2 history requests. An initial mandatory,
unimplemented PDB extraction gate was a P2 finding; R2 makes existing PDB/compiler data optional.
Focused independent re-review closes P2, no remaining finding.16 original/19 R2 frozen files
match; candidate and old field evidence unchanged. No new consumer write or Unity/MCP call.
This establishes a corrected local plan, not live timing/freshness or exactly-once.
[Closure](../../.codex-artifacts/task332-native-execution-timing/capture-revision-closure.md),
[R2 sequence](../../.codex-artifacts/task332-native-execution-timing/capture-revision/proposed-sequence-r2.md).

## Subsequent readonly target admission

After local R2 closure the existing MCP inventory returned only CodedbTest_9, not the
authorized ResdbTest_0. Parallel project/state metadata confirmed that mismatch. Unity
operations stopped without source backup/application, refresh, execute/history or target
filesystem/process scans. No substitute endpoint/project or reconnect was attempted.
Local correction is complete; remaining prerequisite is user assistance making the existing
authorized target connection available. This is not a new approval or product failure.
[Admission record](../../.codex-artifacts/task332-native-execution-timing/field-admission-02/conclusion.md).

## Revised bounded capture, field-attempt-03

User confirmed existing ResdbTest_0 MCP available. Both instances were listed; parent
explicitly pinned the authorized target before further reads/writes. Same exact reviewed
candidate applied once and ordinarily compiled/reloaded; one source changed, baseline to
diagnostic DLL marker/hash and postwrite state supported provenance. History-before empty;
two identical constant codedom requests succeeded; history-after contains exactly2 records.
Cold total2577.4199ms, compile_codedom inclusive2565.6806ms, nested actual provider2543.5748ms
(98.6869% of total), load1.6635ms, Invoke0.1997ms. Hot cache hit total0.2644ms, compilation
skipped, no provider span. Spans are inclusive, not additive. Managed thread1/non-pool/
UnitySynchronizationContext observed; no independent dispatcher main-thread proof claimed.

The sample identifies cold provider cost for this constant, not the prior10s inspect's
unmeasured substage or representative performance. No latency/threading/fence fix performed.
Original source bytes/attributes and prewrite DLL hash restored once; later compile/reload
complete, idle/ready.267 protected files,761 package members,11 generations/active unchanged;
Unity/Service/sharedHTTP owner identity retained, no pending.18 earlier gap records byte-identical;
1 additional old-closing-epoch heartbeat latch at13:20:53 during applyreload, before either
execution, preserved. Reload producer/queue/session transitions do not prove freshness.
Console's same undatedWS error retained; no C# errors in snapshots.2 execute/2 history,
0 retry/replay/agent reconnect/Recovery/Full/resource modification. Source retired, raw data
task-owned.99 frozen field files support focused independent review.
[Field conclusion](../../.codex-artifacts/task332-native-execution-timing/field-attempt-03/conclusion.md).

Independent focused field review PASS_BOUNDED_NATIVE_TIMING_CAPTURE_RETIRED, no material
finding. All99 frozen files verified; reviewer checked workspace evidence only and did not
access consumer/Unity/MCP/processes or run tests. [Review](../../.codex-artifacts/task332-native-execution-timing/field-attempt-03-review.md).
