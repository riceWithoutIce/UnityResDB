# Lightweight Development Workflow v1

## Purpose

Use a small Markdown task as the shared contract between Planner, Coder, and Verifier. Keep task startup, repository inspection, handoff, and verification proportional to the change.

## Task contract

- Every development task is written to `docs/tasks/TASK-###-short-name.md`.
- Planner and the user align the objective, scope, constraints, and acceptance criteria before the task is written.
- A written task must be ready for Coder to execute without a second planning or challenge round.
- Every task declares `Execution mode: subagent | session` and its Coder and Verifier profiles according to [Session Profile Routing v1](../contracts/session-profile-routing-v1.md).
- New tasks default to `subagent`. Already dispatched tasks retain their existing mode and latest explicit authorization; do not migrate them or rewrite historical attempts automatically.
- Task status is stored inside the file. Do not move files between status directories.
- Use `docs/tasks/TASK-TEMPLATE.md` as the task structure.
- Reuse the governing product contract. Clarify field/state ownership only when this task introduces or changes shared meaning; no mandatory semantic table, coverage document, or extra pre-review stage is required.

## Optimization strategy and tactics — 2026-10-17

- For optimization work, first inspect the end-to-end production path, architecture, stage dependencies, and algorithms; identify the critical path before selecting a local technique. Prioritize evidenced structural constraints. Structural change still needs a justified benefit, correctness boundary, and proportionate implementation cost.
- Strategy defines which work is necessary, how it is organized, and what limits the overall objective. Tactics improve the cost of that work within the chosen structure, such as allocation, copying, buffering, serialization, or transaction batching. Each tactical task names the strategic direction it serves and why it merits priority. Keep unranked opportunities as candidates rather than automatically implementing them.
- Before implementation, record a concise hypothesis in the existing task card: overall objective, suspected constraint and supporting evidence, proposed mechanism and affected cost, uncertainties, and bounded verification/stop conditions. Distinguish confirmed source structure, measured cost, and untested performance hypotheses. A source-level inefficiency alone does not establish critical-path impact.
- Judge priority and acceptance against the overall objective while preserving each result's evidence class. Allocation reduction, fewer copies or commits, and generated-input timing do not establish representative end-to-end speedup. Compare equivalent work and relevant environment conditions, distinguish overlapping/nested measurements, and disclose incomplete traversal or unmeasured finalization; do not linearly extrapolate partial completion.
- Stop pursuing a local technique when its measured contribution is small, its benefit cannot be attributed within the agreed budget, or further validation costs exceed its expected value. Preserve the evidence and return to the strategic assessment. Do not repeat microbenchmarks solely to obtain a favorable verdict; a local result may be accepted with explicitly unproven end-to-end performance.
- After a completed optimization slice, reassess the critical path using adequate existing evidence before choosing the next slice. Constraints may move to storage, the Writer, memory, or finalization. Reassess the strategy when the existing direction no longer has evidence-supported headroom; do not keep selecting work from the previous bottleneck by habit.
- Low-cost tactical changes with a clear contribution may proceed within an authorized task without waiting for a structural rewrite. This rule adds no mandatory profiling run, new review stage, standalone planning document, or historical task rewrite. Existing correctness, stable-snapshot review, protected-state, and operational authorization boundaries remain in force; this section does not authorize new runs or implementation by itself.

## Toolchain environment ownership

- Development build/test/publish tooling and installed ResDB entry points must not
  silently register User/Machine environment variables or append to persistent
  PATH. Installed ResDB locates its packaged Runtime through explicit paths;
  package use does not require SDK/global-tool registration.
- Pass required toolchain/cache/temp settings only to the current or child
  process. Fresh `DOTNET_CLI_HOME` remains allowed for owned validation isolation,
  but every SDK entry must explicitly force `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`
  before even its version probe. `DOTNET_SKIP_FIRST_TIME_EXPERIENCE` alone is not
  a guarantee against persistent PATH registration.
- Shared SDK invocation compares User/Machine persistent environment before and
  after success, failure and cooperative cancellation, and restores process
  variables, including originally absent variables. A persistence-verification
  failure prevents success; if work already failed, keep its initiating error
  authoritative and retain the environment failure separately. Directory cleanup
  alone is not proof that the machine environment was restored. Forced host
  termination cannot guarantee a final check; do not claim it did.
- Historical environment cleanup requires an attributable exact inventory and
  a raw-value/type backup. Remove only authorized entries, preserve unrelated
  values and PATH order, verify the exact delta, and leave inherited environments
  of running applications for a controlled user restart. Never reset all PATH
  entries or automatically overwrite unrelated concurrent changes.

## Task file naming

- A task card filename uses `TASK-###-<slug>.md`. The three-digit number is the canonical task identity; the slug is only a readable description and is never used for routing or status decisions.
- A task number is unique across current and historical repository task paths. Never reuse a number from a removed, reverted, archived, or earlier task namespace.
- The slug contains 2 to 5 lowercase ASCII words separated by single hyphens and uses only `[a-z0-9-]`. Its recommended length is 16 to 24 characters and its hard maximum is 32 characters, excluding `TASK-###-` and `.md`.
- Name the stable action or object. Do not put consumer-specific names, machine paths, dates, task status, session names, Profile IDs, or incidental implementation detail in the slug.
- Do not rename a task after dispatch. Existing dispatched filenames that predate this rule remain immutable historical exceptions and are not batch-renamed.
- Divide one task internally with stable labels such as `S1`, `S2`, `P1-1`, or `P1-2`. A slice that needs independent ownership, status, dispatch, or acceptance receives a new task number and records `Parent task: TASK-###` in its Status metadata.
- A material objective change creates a new task number; changing the slug must not be used to rewrite task history.

## Execution routing

- Use `subagent` for every new task by default, including important, multi-stage and long-running tasks. Use `session` only after the User explicitly requests cross-session routing, a named independent conversation, or sustained observation that the User wants kept in that conversation. Planner must not infer a session from duration, importance, cross-day work or manual waits.
- Task importance does not select execution mode or impose a reasoning level. A critical but bounded task still uses a subagent unless the User explicitly requests a session.
- Planner selects the declared routing Profile once for each participating role. Registered models remain unchanged; `standard` and `deep` no longer encode fixed reasoning levels. Each role defaults to the owning main Planner session's reasoning at its dispatch, following [reasoning resolution](../contracts/session-profile-routing-v1.md#reasoning-resolution--2026-10-17).
- Any separate reasoning setting must be disclosed before dispatch with its affected role, level and reason in the task or current handoff. A current explicit User instruction takes precedence. This disclosure adds no approval round by itself; the task's execution authorization and scope remain required. Results record actual model/reasoning; historical executions are not rewritten and running roles are not retuned automatically.
- In `subagent` mode, the parent Planner starts only participating roles with the frozen task, minimal context, registered model and resolved reasoning. Prefer native reasoning inheritance when it preserves the main-session setting; do not silently substitute a fixed Profile value. If inheritance or the required setting is unavailable, notify the user without a silent fallback. No pre-created session, session-pool lookup or separate Relay/Controller is required.
- A single User/Planner authorization for a task covers its Coder stage, bounded in-scope development self-checks, and the subsequent declared Verifier stage in `subagent` mode. It includes the subagent starts; it does not authorize scope expansion, a new frozen acceptance attempt outside the grant, commit/push, Unity or external operations. When both roles participate, a stable Coder result satisfying the listed review-admission checks triggers a read-only Verifier automatically without another dispatch confirmation. A Verifier-only task uses its declared stable snapshot/evidence directly, without inserting a Coder stage.
- In `session` mode, Planner records the explicit User request, resolves the declared Profile once, and routes only to its exact pre-created session. A missing session requires user creation and binding; no session is created or selected automatically.
- Both modes share one exclusive writer boundary for this checkout. Do not start Verifier against changing Coder sources; Planner does not review or append instructions while Coder is executing.
- Use completion notifications or the provided wait mechanism instead of repeated progress scans or cross-session polling.
- Unavailable tools, model/reasoning settings, or session bindings require a user notification. Do not silently change mode, reduce reasoning, create a fallback session, or duplicate a running writer.
- Runtime agent/session IDs and occupancy remain local. Task cards, Results, Verdicts, and evidence are the durable history; a separate conversation is not a substitute for them. Do not assume automatic recovery after a crash or across days.

## Bounded inspection

- At task start, run only the minimum repository-state check needed for safe work, normally one `git status --short`.
- Do not default to full `git diff`, broad history inspection, full-repository reads, or repeated status checks.
- Read only task files, directly affected implementation files, and necessary direct dependencies.
- Check log or generated-file size before searching or reading it. Prefer bounded matches, head, tail, or selected ranges.
- Preserve declared local-only and generated state. Do not scan, clean, stage, overwrite, or regenerate it unless the task explicitly requires that work.

## AIServer Memory and Wiki boundary

- Do not query AIServer Memory or Wiki as a default task-start, planning, implementation, or verification step.
- Query AIServer Memory or Wiki only when the user explicitly requests it for the current task.
- Treat repository source, the current task card, and current runtime evidence as authoritative. AIServer Memory and Wiki may be stale and must not override them.
- When an explicitly requested query is used, identify potentially stale conclusions and verify drift-prone facts against the current workspace before acting.
- AIServer Memory or Wiki content alone is not acceptance evidence.

## Responsibilities and trust

The following three responsibility rules were aligned on 2026-10-10:

1. Coder completes implementation and bounded self-checks within the frozen scope and the task's declared time/run budget. Routine compilation, local wiring and fixture errors may be corrected without a separate approval for each error. Report actual tested implementation/entry points and unrun boundaries in the existing Result; test names, counts or exit codes alone do not prove coverage. No additional coverage document is required.
2. Changes to contract meaning, user behavior, scope or correctness guarantees return to User/Planner. Coder does not add exceptions to evade an unresolved contract. Planner resolves those decisions and does not take over implementation or continuously review changing sources. Genuine unresolved failures at the same boundary may require design alignment; attempt count alone does not.
3. A stable Result goes to an independent Verifier for one consolidated review of frozen acceptance and direct regression risk. Verifier remains read-only, returns findings once, and does not contact or interrupt Coder. User decides repair, deferral or risk acceptance; a repair recheck covers the original finding and immediate regression only. Parent Planner transports results, persists reports and waits for completion without repeating tests or code review.

- These rules do not introduce universal preflight tables, new review stages or new workflow tooling. They apply to subsequent grants; archived failures stay immutable and an existing explicit single-run/first-failure grant is not silently broadened. A documentation revision does not resume a paused task.
- Execution-mode approval does not authorize Unity, private or large-resource reads, destructive operations, expanded verification, commit, or push.
- Do not repeat checks already supported by adequate evidence unless the result is stale, contradictory, or relevant to a newly discovered risk.
- Stop for user input only when requirements are materially ambiguous, protected state would be affected, a destructive action is needed, or an external prerequisite is missing.

## Test and production build boundaries

- Dependency direction is tests to production implementation. Production functionality and normal production execution paths must not depend on test implementations or test-only dependencies; tests must exercise the real production implementation rather than substitute it.
- A shared `Program.cs` is allowed, but Harness-only test classes and their selector registration, dispatch and helper references must use the same compilation boundary. Production builds must exclude those Harness-only entries. Do not remove a test-only guard or enable Harness in production merely to make a production build pass. This rule does not authorize a blanket migration of historical selectors or require a new test project for every bounded repair.
- Validate Harness and production graphs independently through their real dependency references when both are affected. `Release` is a build configuration, not proof of a production graph. A Harness PASS or artifact cannot substitute for a production PASS; preserve the declared graph properties, locks, output isolation and build provenance.

## Development-stage explicit reset

- During unreleased development, ResDB does not promise lossless migration or continued compatibility for old generated state. An explicitly approved operation may discard and recreate confirmed-owned, rebuildable generated state instead of introducing migration, identity aliases or parallel compatibility queues. A task must name the resettable state and the compatibility boundary; this is not permission to clear arbitrary `Library` content.
- For the current project-binding revision, the resettable object is the development import queue and its effective queue/application progress. Keep one fixed active queue. Matching Initialize, normal startup/reopen, queries/MCP connection, Service Retry and capture enablement changes do not automatically clear it. An incompatible binding transition/reset must explicitly declare its destructive queue semantics.
- Reset requires an exact project-local owned target, safe containment without reparse traversal, and no active queue writer, reader, Worker or in-flight index/control operation. Refuse unknown ownership or active use; do not terminate external processes to manufacture admission. Reuse existing ownership/lock primitives rather than adding a general recovery controller.
- Reset covers the complete declared effective state. Do not overwrite only a head while reusing old observations, sequence/application watermarks, acknowledgements, fences or recovery state. Current-format canonical, digest, ownership and publication checks remain mandatory; routine corruption must not trigger a hidden reset.
- User resources, authoritative settings/project identity, installed Runtime, published index/database generations and immutable task/validation history are outside this reset policy. Other resettable generated objects require their own explicit task scope. After discarding unprocessed changes or losing application continuity, report a required baseline/rebuild rather than claiming freshness; do not automatically start Full Rebuild.
- Failure before destructive reset leaves existing state unchanged. Once an authorized reset starts, old queue loss is allowed and lossless rollback is not promised, but partial reset or binding commit failure must expose the initiating reason and never report success/ready/current. Declare and test that boundary; it is not a claim that deletion and a configuration write are one filesystem-atomic operation.
- Policy approval and source/generated validation do not authorize a real-project reset. Operational use requires its own named target/action authorization. A reset-policy revision for an unreleased generated-state candidate may remain in the same task when its objective is unchanged, with a dated contract/acceptance revision and a newly authorized attempt. Previous Results, FAIL verdicts and executed snapshots remain immutable; a new policy does not retroactively pass old evidence.
- This limited development-state rule does not waive the new-task/version boundary for a material objective change or a compatibility change outside this approved reset policy. Released-user compatibility is an explicit future release decision, not an automatic consequence of the development policy.

## Gate classification

- Task admission gates determine whether an authorized task can start: the scope and acceptance contract are frozen, the declared roles are available, writer ownership is unambiguous, and any Unity, private-resource, large-resource, or destructive prerequisite has explicit authorization. A missing admission prerequisite is `PENDING` or `BLOCKED_EXTERNAL_PREREQUISITE`; it is not a product implementation failure.
- Functional hard gates cover product correctness and state integrity: incorrect results, data or publication drift, violated fail-closed behavior, task-scoped test failures, or unauthorized changes within the declared protected boundary. These produce `Functional verdict: FAIL` or `BLOCKED`.
- Evidence and operational conditions are not universal product gates. Unknown recommended dependency versions, an unavailable version-control tool, a first-failure stop, an elapsed-time budget stop, omitted full regression, or a non-critical receipt gap produce `Evidence status: WARNING`, `PARTIAL`, `INCONCLUSIVE`, or `DEFERRED` unless the task explicitly declares the condition as a release criterion.
- External dependencies block only the scoped operation. For example, an unavailable Unity MCP blocks a Unity/MCP acceptance, but does not block unrelated ResDB source or contract work.
- Every completed result records both dimensions when applicable:

```text
Functional verdict: PASS | FAIL | BLOCKED | INCONCLUSIVE
Evidence status: COMPLETE | WARNING | PARTIAL | DEFERRED
```

- A recommended tool or package version is advisory by default. Treat it as a hard gate only when the task explicitly targets compatibility or an observed incompatibility prevents a required user path.

## Verification budget

- Coder runs only the affected-module build, directly relevant contract tests, and failed tests needed by the task.
- Verifier checks the acceptance criteria and may add at most one adjacent regression suite by default.
- Full-repository tests, all Unity Test Runner suites, complete index rebuilds, performance matrices, large-source reads, and external-project scans are excluded by default.
- The task `Verification` section must name the exact command, test suite, or menu entry. `Run relevant tests` is not sufficient.
- Keep a coherent development slice. The task's grant distinguishes bounded development self-checks from the named frozen acceptance run and states the allowed time/runs and stop conditions. Routine in-scope compile/wiring/fixture corrections within that allowance need no per-error authorization. Preserve failed-check evidence; do not reset the allowance or expand suites. A default ordinary self-check does not create a new User/Planner decision on its first compiler error. Real-project runs, deployment and destructive operations retain their existing explicit stop/authorization boundaries. Existing tasks that explicitly permit only one run or require first-failure stop still obey that grant until revised.
- When the user has authorized a coherent development slice, compiler errors, local wiring errors and fixture-construction errors discovered before the frozen acceptance result may be corrected within the task's declared cumulative development budget. The Coder may rerun the affected build or focused self-check as needed inside that budget, while preserving each failure receipt and never weakening assertions or expanding scope. This does not authorize a new frozen acceptance attempt, a real-project run, deployment, destructive action, or publication. Once the source is stable and the named frozen acceptance chain begins, its declared first-failure/one-run rule remains strict unless the task explicitly says otherwise. Do not turn routine development errors into separate User/Planner gates; return to User/Planner for semantic conflict, correctness failure, protected-state impact, budget exhaustion, or scope change.
- Never retry indefinitely or rewrite frozen Results. A subsequent authorized corrective chain gets a new immutable Attempt record, but does not erase or retroactively pass an earlier failure.
- Notify the user before expanding verification across unrelated modules or starting a verification step expected to exceed 10 minutes.
- If a running check unexpectedly exceeds 10 minutes, notify the user and do not start further checks until directed. Record the attempt as `PARTIAL` unless the task explicitly defines the elapsed-time target as a release gate. Do not terminate an external process unless instructed.
- A fix recheck covers the original failure and its adjacent regression only; it does not restart a full review.
- Full regression is allowed only for a release task or when the user explicitly authorizes it.

## Repeated-repair design review

- Routine compile corrections, fixture maintenance, and unrelated defects may use bounded in-scope repair attempts. Attempt count alone does not prove a design defect or authorize broader work.
- Pause repair when evidence exposes contradictory contracts, unclear field/state ownership, or repeated unresolved failure at the same boundary that cannot be closed under the governing requirement. Routine local compile or wiring errors do not by themselves require design review. An incorrect test entry can be fixed within the frozen scope; if fixing it requires changing the required user entry or contract, return to User/Planner. Do not keep adding allowlist entries or special cases without resolving the governing invariant; no fixed attempt count is a design-review trigger.
- Coder and Verifier report observed failures, affected boundaries and existing evidence without expanding their roles. Verifier remains read-only and does not contact or interrupt Coder. Preserve immutable attempt history and the current task's explicit stop conditions.
- Planner performs a bounded, read-only design review using existing evidence: restate the user goal and end-to-end entry, identify field ownership and valid identity/state combinations, locate the first broken boundary, and distinguish a local implementation omission from a contract or architecture problem. Do not rerun tests, inspect private resources, or start Unity as part of this review.
- Present one consolidated decision to the user: continue a specifically bounded repair under the existing contract, revise the contract and task scope, or defer/accept the risk. No option is selected automatically. A material objective or compatibility change outside the explicitly approved unreleased generated-state reset policy requires an explicit version/migration boundary and a new task. The limited reset-policy revision follows the dated contract/new-attempt rule above; preserve prior Results and Verdicts unchanged.
- After the user decides, resume only the authorized path. A local repair recheck covers the resolved finding and immediate regression; a redesigned contract receives its own frozen acceptance criteria before Coder resumes.

## Unity boundary

- Coder and Verifier do not launch Unity, create a Unity project, or start Unity, BatchMode, or other Unity validation processes in the background.
- Unity work may use only a project already opened by the user and an already available project-level Unity MCP connection.
- If Unity MCP is unavailable, disconnected, or cannot identify the required project, stop Unity-related work and notify the user.
- Do not start, restart, reconnect, reconfigure, or probe alternative Unity MCP endpoints. Do not fall back to a locally launched Unity validation process.

## Change-control boundary

- The workflow is version-control neutral. Git, SVN, or another repository tool is optional and is never a universal task admission or functional acceptance gate.
- Task creation and status updates are not mandatory publication points.
- Coder does not perform repository publication automatically. Coder may recommend a commit, check-in, push, or equivalent operation, but the user decides whether to perform it.
- Do not invoke version-control commands merely to prove a task result. Use task-scoped changed-file disclosure, protected-path checks, or content digests only when the task requires that evidence.
- Any add, stage, commit, check-in, push, branch publication, or equivalent repository mutation requires explicit user authorization and must name the exact tool and path scope when applicable.

## Local package and Runtime releases

- Follow the accepted workspace-local layout in
  [Production Project Runtime v1, section 2.1](../contracts/production-project-runtime-v1.md#21-workspace-local-release-layout---2026-10-08).
  Release output belongs under `<workspace>/dist/<version>-<release-id>/`;
  use relative roots in versioned documentation and keep artifacts out of Git.
- Build/verify once in the development workspace, then install the same Package
  snapshot and matching prebuilt Runtime into an explicitly selected consumer.
  Installation does not rebuild the Runtime or depend on the source checkout.
- Keep local release production, consuming-project installation/activation and
  functional acceptance as explicit stages. Source-linked package testing is not
  acceptance of a distributable release. Future Git URL acquisition must use the
  same release binding; remote publication is a separate operation.
- These are accepted workflow requirements pending publisher/installer adaptation.
  They do not automatically switch existing fixture dependencies, deploy Runtime,
  discard project state or start Full Rebuild.

## Handoff

Every completion or block report ends with:

```text
Completed: <what was completed or why work is blocked>
Next actor: <Planner | Coder | Verifier | User>
Next action: <one concrete action>
```

The normal logical path is Planner to Coder, Coder to Verifier, and Verifier to User/Planner. In subagent mode, the parent relays these handoffs automatically; an intermediate transport handoff is not another planning or acceptance round.

Coder appends its Result to the task card. A strictly read-only Verifier returns its report for Planner to append; in session mode, Verifier may append only if the task explicitly permits it. Preserve earlier attempt reports and original errors. Every handoff identifies the next role, one action, and any remaining authorization gate.

Coder may complete routine implementation/self-check corrections under the existing bounded grant. A repair/recheck after frozen acceptance or a Verifier finding follows its specific authorization and budget. A partial Result or finding returns to User/Planner when a new scope, meaning, risk or budget decision is required; it does not trigger an automatic new acceptance attempt. Stop review when the original blocking findings are closed, agreed checks pass, and follow-ups are recorded.
