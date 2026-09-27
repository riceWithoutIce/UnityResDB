# TASK-060: Editor query reader compatibility gate

## Status

DONE

- Parent task: `TASK-059-scoped-coverage-semantics`
- Active actor: `none`
- Active writer: `none`

## Execution Profiles

- Execution mode: `session`
- Coder: `none`
- Verifier: `resdb.verifier.deep`
- Selection reason: implementation is already present in TASK-059 Attempt 2;
  this task is a focused, read-only Unity Editor compile/EditMode gate that
  requires a user-provided, already-open Editor environment.

## Objective

Prove that the Unity Editor query client can receive and interpret both the
legacy query schema v1 and the scoped `full_rebuild_coverage_v1` query schema
v2 without changing the meaning of v1 or treating scoped completeness as global
graph completeness.

## Scope

- `Packages/com.rice.unity-resdb/Editor/Query/UnityResDBExternalQueryRun.cs`
- `Packages/com.rice.unity-resdb/Tests/Editor/ExternalQueryClientTests.cs`
- The exact Unity Editor package/test assembly compilation and EditMode test
  execution needed to validate those files.

## Constraints

- Verifier is read-only. No source, configuration, task card, evidence or Git
  mutation is authorized by this task.
- Unity must already be open on the intended checkout and its approved MCP or
  Editor test control must already be connected. Verifier must not start,
  reconnect, reconfigure or terminate Unity or any external process.
- If the required Editor/MCP connection or test control is unavailable, stop
  and report `BLOCKED`; do not substitute a copied parser test or a .NET-only
  result.
- Do not run Project Service, Runtime deployment, Dataset capture, Index,
  Full Rebuild, representative/private resource reads, performance tests or
  full regression. Do not query AIServer Memory/Wiki.
- Preserve all existing dirty/protected state and all immutable TASK-059
  Results. No stage, commit or push.
- Do not reinterpret historical query v1 or old generation semantics.

## Non-goals

- Production missing-meta admission (covered by TASK-059 Attempt 2).
- Service-side policy implementation, schema redesign or new product routes.
- Operational Full Rebuild, Runtime acceptance or representative-project
  performance.

## Acceptance Criteria

- [ ] The Unity Editor package/test assembly compiles with zero errors and zero
      warnings attributable to this gate.
- [ ] The actual `ExternalQueryClientTests` EditMode fixture
      `ActualResponseReaderKeepsV1AndValidatesScopedV2Completeness` passes.
- [ ] The fixture proves v1 Search/Get/Dependencies/References retain the v1
      member set and completeness semantics.
- [ ] The fixture proves v2 Search/Get/Dependencies/References validate
      `full_rebuild_coverage_v1`, affected graph queries report incomplete with
      the deferred reason, unaffected queries can report complete, and mixed or
      unknown policy/version responses fail closed.
- [ ] Test cleanup removes its owned temporary root and reports no new Console
      Error attributable to this run.

## Gate Classification

- Functional hard gates: Editor compile, actual response-reader EditMode
  result, v1 compatibility, v2 policy/completeness validation and fail-closed
  mixed/unknown rejection.
- External prerequisites and scope: user-provided open Unity Editor and
  connected test control for the exact checkout.
- Evidence or operational warnings: no Service, Runtime, resource or
  performance acceptance is claimed.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Exact entry: Unity Test Runner, EditMode, fixture
  `ExternalQueryClientTests.ActualResponseReaderKeepsV1AndValidatesScopedV2Completeness`.
- Expected duration: `<= 10 minutes`; if exceeded, notify User/Planner and
  stop the attempt.
- Adjacent regression suite: none.
- Run budget: one compile/test attempt, first failure stop; no retry or second
  attempt under this card.
- Record the Unity version, checkout identity, test result, Console Error
  delta, cleanup result and unavailable prerequisites without exposing local
  usernames or machine-specific paths.

## Result

Verifier returns one immutable read-only result with the exact gate verdict,
evidence binding, original errors, cleanup status, NOT RUN scope and next
handoff. A missing Editor prerequisite is `BLOCKED`, not a product failure.

## Next

- Actor: `resdb.verifier.deep`
- Action: perform the single read-only Editor compatibility gate after the User
  confirms the intended Unity Editor is open and connected.
- Gate: exact Editor test control available; otherwise report `BLOCKED`.
- Dispatch status: `authorized`

## Dispatch - 2026-09-26

- User confirmed `FixtureProject` is open and its existing Unity MCP is
  connected. This confirms the external prerequisite for the single attempt;
  Verifier must still check the exact project binding before testing.
- Only the frozen read-only Editor compilation and named EditMode fixture are
  authorized. No other Unity command, project operation or retry is implied.

## Verifier Result - Attempt 1 - 2026-09-26

- Functional verdict: `BLOCKED` by the external test-control prerequisite;
  this is not a product `FAIL`. Evidence status: `PARTIAL`.
- The Verifier confirmed the fixed checkout and task card, but its callable
  tool registry exposed no Unity Editor MCP project-binding, Console, compile
  status or EditMode test control. MCP resources/templates did not supply a
  Unity binding. The `unity_resdb` query bridge is not a Unity Editor test
  control and was not substituted. The Planner's current tool registry also
  exposes only that query bridge, not Unity Editor test control.
- Because exact project binding could not be proven, the Verifier stopped
  before test execution. Unity version, package/test assembly compile, Console
  Error delta, the named fixture and owned cleanup are `NOT RUN/UNAVAILABLE`.
  No Unity compile or test error was observed; no test output or temporary test
  root was created.
- Verifier did not start, reconnect or reconfigure Unity/MCP, retry, run other
  suites or touch Runtime, Index, Full Rebuild, Dataset, resources or
  performance. No implementation, configuration, evidence or Git mutation;
  staging/commit/push were not performed. TASK-059 Attempt 1 historical `FAIL`
  is not a new finding.
- Next handoff: owner `User/Planner`; action `make the existing Unity Editor
  MCP/test control callable in the intended verifier task, then authorize a
  new bounded attempt`; gate `exact FixtureProject binding first`;
  dispatch status `blocked_external_prerequisite`.

## Attempt 2 authorization - 2026-09-26

- User requested one retry after the external MCP availability changed.
  Attempt 1 `BLOCKED` remains immutable and is not a test failure.
- Planner read-only preflight found `unity_fixture` resources and tools
  available. Its instances resource reports one connected
  `FixtureProject@b2b34e7c28dc27fc`, and project info reports the expected
  checkout's `FixtureProject` root. Verifier must independently check its
  own callable resources and exact project binding before any test call.
- Authorization is limited to one new read-only compile/Console admission
  check and one execution of the named EditMode fixture, within the existing
  ten-minute ceiling. No second retry, other suite, Unity control change,
  Runtime, Index, Full Rebuild, Dataset or Git operation is authorized.
- Next handoff: owner `resdb.verifier.deep`; action `Attempt 2 exact-bound
  Editor gate`; gate `independent MCP binding and compile readiness`;
  dispatch status `authorized_pending_route`.

## Attempt 2 routing note - 2026-09-26

- No test has started. The Planner's Unity MCP preflight succeeded, but the
  Codex background cross-session dispatch API returned unavailable when
  routing Attempt 2 to `resdb.verifier.deep`.
- This is a routing block, not a product or Unity test result. Attempt 2
  authorization remains valid and pending delivery. Do not mark its Editor
  compile or fixture gates as executed, and do not duplicate the attempt.
- Next actor: `User/Planner`. Next action: restore the background session
  route or manually relay the frozen Attempt 2 dispatch to the existing
  Verifier session. No alternate tester or execution mode is implied.

## Attempt 2 dispatch - 2026-09-26

- The existing `resdb.verifier.deep` session accepted the frozen Attempt 2
  handoff; its task state was active at dispatch confirmation. The earlier
  routing failure remains historical. No test result has been reported yet.
- Next actor: `resdb.verifier.deep`. Next action: independently confirm exact
  Unity MCP binding, then perform only the authorized single Editor gate.
  Dispatch status: `delivered`.

## Verifier Result - Attempt 2 - 2026-09-26

- Verifier reported `BLOCKED` before test execution. It attempted to
  initialize the Windows UI automation `cua_repl` twice; both calls returned
  `unsupported Codex auth method: apikey` and no apps. This is the original
  control-path error, not a Unity compile, fixture or `unity_fixture` MCP error.
- The thread record shows no direct `unity_fixture` resource or tool call in
  this attempt. Thus the attempt does not establish that the Unity Editor MCP
  endpoint itself is unavailable. The Planner's separate direct read-only
  `unity_fixture` preflight had reported the correct FixtureProject instance
  and project root; session tool visibility remains unresolved.
- Exact project binding in the Verifier session, Unity compilation, pre/post
  Console Error, the named EditMode fixture and owned cleanup are all `NOT RUN`.
  No test job or temporary test root was created. No product verdict can be
  inferred. Attempt 1 `BLOCKED` remains unchanged.
- No Unity/MCP start, reconnection, reconfiguration or termination; no other
  suite, Runtime, Index, Full Rebuild, Dataset, resources, performance or Git
  mutation. Verifier did not modify source, task card or evidence.
- Next handoff: owner `User/Planner`; action `select an authorized task context
  that exposes direct unity_fixture resources and test tools, then approve one
  fresh bounded Editor gate`; gate `direct tool visibility before dispatch`;
  dispatch status `blocked_session_tool_route`.

## Attempt 3 execution authorization - 2026-09-26

- User explicitly authorized one execution of the named EditMode fixture in
  this Planner task because direct `unity_fixture` resources/tools are visible
  here while the Verifier task could not use them. This is a task-scoped
  executor exception, not a Coder or Verifier role transfer.
- Before the one test call, confirm the exact `FixtureProject` root, Editor
  readiness and pre-run Console Error baseline through direct `unity_fixture`
  resources/tools. Stop if any prerequisite fails.
- Run only `ExternalQueryClientTests.ActualResponseReaderKeepsV1AndValidatesScopedV2Completeness`
  once in EditMode. Observe its job until terminal within the existing
  ten-minute bound, then record post-run Console Error and owned cleanup.
- No retry, other suite, Unity/MCP configuration or process control, Runtime,
  Index, Full Rebuild, Dataset, resources, performance, source edit or Git
  operation. Verifier receives the stable result for read-only finding-only
  review; prior BLOCKED attempts remain immutable.

## Planner Test Execution - Attempt 3 - 2026-09-26

- Execution verdict: `PASS` for the single authorized EditMode gate; final
  independent Verifier disposition remains pending. Earlier BLOCKED attempts
  remain immutable.
- Binding: direct `unity_fixture` instances resource reported exactly one
  `FixtureProject@b2b34e7c28dc27fc`; project info root was
  `G:/RiceProgram/UnityResDB-clean/FixtureProject`, Unity `2022.3.47f1`.
  Editor state was fresh, idle, not compiling, no domain reload pending, and
  no test running. Pre-run Console Error count was `0`.
- Source identity: branch HEAD
  `7d76d8b31f35aebd2f811fb00d0d96aa8aebcb82`;
  `UnityResDBExternalQueryRun.cs` SHA-256
  `937dc5ed4b16feb1763e28501704793f93132f70d1e31fbd3def60cd356ad540`;
  `ExternalQueryClientTests.cs` SHA-256
  `3ab30021198b4f47ef4585b932c6938a204ebf21faf851236f2a7c1c42774727`.
  Both match TASK-059 Attempt 2 Result. Unity's last domain reload at
  `2026-09-26 12:21:03.586 UTC` was later than both source file modification
  times. No fresh compilation was triggered by this gate; successful test
  discovery/execution establishes the loaded Editor test assembly was usable.
- Exactly one `unity_fixture.run_tests` call: mode `EditMode`, exact full name
  `RiceWithoutIce.UnityResDB.Editor.Tests.ExternalQueryClientTests.ActualResponseReaderKeepsV1AndValidatesScopedV2Completeness`.
  Job `115b1803eae54a688feccceb26b43caf` reached `succeeded`;
  result `Passed`, total `1`, passed `1`, failed/skipped `0`, suite duration
  `0.6799474s`, test duration `0.0365012s`, error/message/stack trace `none`.
  The job started at Unix ms `1790426467259` and finished at
  `1790426470727`. No other test was selected or run.
- Post-run Console Error and Warning counts were both `0`; Editor returned
  to idle with no test running. The fixture's owned parent under
  `FixtureProject/Library/ResDB/external-query-client-tests` existed and had
  no child entries after completion. No cleanup error was observed.
- Original errors: none in the Unity test job or Console. NOT RUN: fresh
  compile command, other suites, Runtime, Index, Full Rebuild, Dataset,
  representative/private resources, performance and full regression. No
  Unity/MCP start/reconnect/reconfiguration, source/config/Git mutation,
  stage/commit/push or AIServer Memory/Wiki query.
- Next handoff: owner `resdb.verifier.deep`; action `read-only finding-only
  review of this fixed execution result, source identity and cleanup`; gate
  `no test rerun or source mutation`; dispatch status `delivered`.

## Verifier Result - Attempt 3 - 2026-09-26

- Verdict: `PASS_WITH_FOLLOW_UP`. The actual Editor query reader execution
  gate is closed; this is not Runtime, Full Rebuild or performance acceptance.
- Verifier independently confirmed both source SHA-256 values match TASK-059
  Attempt 2, the exact FixtureProject binding and Unity version, fresh idle
  Editor admission, one named EditMode result `1/1 Passed`, pre/post Console
  Error `0/0`, post Warning `0`, and empty owned test parent after completion.
- Source/fixture review confirms v1 exact members and legacy completeness,
  v2 exact `full_rebuild_coverage_v1` policy and per-member completeness,
  affected graph deferred reason, unaffected graph completeness, and fail-closed
  mixed/unknown policy. The fixture covers Search, Get, Dependencies and
  References through the actual Editor response parser.
- P2 evidence follow-up: no standalone fresh compile command/zero-warning
  compile receipt was produced. Domain reload followed both source mtimes,
  and successful discovery/execution demonstrates a usable loaded test
  assembly. Do not rerun solely for this receipt under this authorization.
- NOT RUN: fresh compile command, other suites, Runtime, Index, Full Rebuild,
  Dataset, representative/private resources, performance or full regression.
  Verifier made no source, task card, evidence or Git changes. Attempt 1/2
  BLOCKED histories remain unchanged.

## Planner disposition - 2026-09-26

- Accept `PASS_WITH_FOLLOW_UP` and close TASK-060. A separate compile-only
  gate is not required for this narrow reader execution acceptance; retain
  the missing standalone receipt as an explicit evidence follow-up for a
  later broader Unity/package validation, not a product blocker.
- TASK-059 still needs finding-only read-only review of its production
  missing-meta repair before that parent task can be closed. This task does
  not authorize operational Full Rebuild or performance testing.
