# Development Lifecycle Workflow v1

Status: accepted process baseline.

This document is the single normative repository workflow for dividing,
dispatching, implementing, testing, reviewing, summarizing, and synchronizing
development tasks. It is a repository process document; it does not change a
runtime contract or authorize a production route by itself.

## 1. Principles

The workflow has four separate concerns:

1. task direction, sizing, and dispatch;
2. bounded implementation and focused evidence production;
3. read-only review and acceptance classification;
4. user decision and follow-up synchronization.

The concerns must not be silently merged. In particular, a reviewer does not
repair code, enlarge a Coding task, or convert an unrun test into an implied
pass.

The default unit of work is one bounded slice with one stable implementation
checkpoint. A new requirement, a new production surface, or a new acceptance
matrix is a new slice unless the user explicitly expands the current one.

No session may execute a Git commit without explicit human authorization for
that exact commit proposal. A dispatch, a continue message, a `next_handoff`,
or a task-state transition is not commit authorization. Authorization is a
separate, auditable decision bound to the task, proposal run, subject, and
complete path set.

## 2. Roles and session boundaries

### Planner session

The Planner session records the user-approved objective, boundaries, decisions,
and final disposition. It organizes, splits, dispatches, maintains task state,
and summarizes evidence. It does not rewrite runtime code, implement tests, or
execute acceptance while an independent Coding task is active. A Planner may
maintain task cards, state indexes, and decision summaries within the workflow
storage boundary described in `.ai/README.md`. The Planner is the sole owner of
the formal task registry: only the Planner may create the registry, allocate a
formal id, append a row, or update an existing row. Those are administrative
operations performed before dispatch or after a recorded user decision.
Planner administrative commits, including report-only persistence and
state/registry updates, also require explicit human authorization for the
declared batch. A report-only batch may contain completed evidence records but
must not contain implementation files.

### Coder session

The Coder session implements only the frozen slice, runs the agreed focused
checks, prepares a commit proposal, and returns a `RESULT` packet. Before
authorization it does not run `git add` or `git commit`. After explicit
authorization for the exact proposal, it revalidates the working-tree
fingerprint and may execute one non-empty implementation commit, then returns
a new source-bound `RESULT` run. It does not enter unrelated projects, start
unapproved large tests, or change protected local state. The Coder writes
implementation files and its own report only; task-state moves remain a
Planner operation. Its write boundary explicitly excludes
`.ai/task-registry.md`, `.ai/status.md`, and every task state directory. If
implementation work appears to require Planner-owned metadata, the Coder
stops at a checkpoint and requests a Planner change or a new task; it does not
edit the metadata as part of the implementation commit.

### Writer ownership and concurrency

A checkout has at most one active Coding writer. Reviewers, other Coding
sessions, and auxiliary agents do not modify or inspect a moving checkout. If
another writer is active or the checkout changes unexpectedly, stop admission
and report `BLOCKED: moving snapshot`.

### Verifier session

The Verifier starts only from the stable Coder handoff packet. Verification is
read-only against the reviewed source, does not modify reviewed source files,
does not commit, and does not send work to the Coder session. It creates one
immutable `VERIFICATION` report for the
reviewed SHA and returns one findings summary to the user. Creating that report
is the only evidence-output write allowed to the Verifier; it does not modify
the reviewed source. Admission includes a changed-path check against the
frozen Coder scope. A commit that changes the registry, status index, task-state
directories, or other Planner-owned metadata without an explicit administrative
checkpoint is `BLOCKED`; the Verifier does not repair or waive that violation.
An `AWAITING_COMMIT_AUTHORIZATION` Result, a missing authorization record, or
an authorization that does not match the proposal identity is also an
admission failure; the Verifier does not review an uncommitted proposal.

### User decision

The user decides whether findings are accepted, fixed, deferred, or stopped.
A `stop` decision closes the current task as `DEFERRED`, records the stop
reason and history, and makes no acceptance claim. A repair task is created
only after that decision.

An independent review session is optional for a release candidate or a high
risk data, lifecycle, security, or publication change. It is not the default
for ordinary slices.

### Session isolation

A checkout has at most one active Coder writer. The Planner and Verifier may
read the stable checkout, but neither may inspect or modify a moving checkout.
The user is the decision owner; a Verifier finding does not itself authorize
repair work or scope expansion.

## 3. Packet protocol and state flow

The workflow uses four directional packet types. Their durable fields and
storage paths are defined by `.ai/README.md` and its templates.

### Formal task identity and source binding

The Planner allocates formal ids once through `.ai/task-registry.md`. A formal
id matches `TASK-<positive decimal>` and is never reused. Bootstrap, pre-work,
admission, handoff, and review labels are activity labels outside the formal
task namespace. Corrections and new scope receive a new id; historical cards
and reports are not renamed or rewritten.

#### Registry ownership and bootstrap provenance

The Planner alone may create, allocate, append, or update the formal task
registry, including its card-path and current-state metadata. The initial
registry bootstrap is a one-time historical exception recorded in the registry
provenance: it was established before this ownership rule was explicit. That
exception is retained for audit and is not a Coder precedent, permission, or
repeatable bootstrap path. Every later allocation and every registry update
must be a Planner-owned administrative change made outside the Coder
implementation commit.

The Planner verifies id uniqueness and registry/card consistency before sending
a dispatch. A Coder or Verifier may read the registry for admission evidence,
but may not write it. A requested registry, status-index, or task-state change
is a checkpoint: the current slice pauses, and the Planner either performs the
authorized administrative update or creates a separately scoped task. A
Verifier fails closed when the implementation commit contains such a change
without that checkpoint or when the registry binding is missing or
contradictory.

All packet types use the same source fields: `source_base_sha` is the immutable
implementation ancestry selected for the task; `dispatch_sha` is the Planner
snapshot containing the frozen card; `head_sha` is the Coder's non-empty
implementation commit after authorization; and `reviewed_sha` is the Verifier's
exact stable commit. A proposal-only Result retains `source_base_sha` and
`dispatch_sha` but sets `commit` and `head_sha` to `none`; the ancestry check
against `head_sha` is deferred until the authorized continuation. For a stable
Result, admission requires `source_base_sha` ancestor of `dispatch_sha`,
`dispatch_sha` ancestor of `head_sha`, and `reviewed_sha == head_sha`. Missing
fields or a substituted current `HEAD` are admission failures.

### TASK

The Planner sends a `TASK` packet to the Coder using a task card. The card
contains the schema, task id, contract revision, `source_base_sha`,
`dispatch_sha`, risk, objective, scope, non-goals, validation scope,
full-regression authorization, allowlisted
commands, text-read scope, timebox, checkpoints, Unity/external boundaries,
protected state, acceptance matrix, and handoff requirements. The task card is
the contract: when its state enters `DOING`, its scope is frozen. A new
requirement, module, project, or acceptance matrix requires a new task.
Before dispatch, the Planner records the registry row, the task-state location,
the actual `dispatch_sha`, and writer ownership. The dispatch does not grant
the Coder permission to alter any of those administrative records.
The TASK packet ends with `next_handoff.owner`, `next_handoff.action`,
`next_handoff.gate`, and `next_handoff.dispatch_status`. `dispatch_status`
records whether the next stage is ready or pending; it does not send a message.

### RESULT

The Coder returns a `RESULT` packet in a task/attempt/run report. The first
phase may be `AWAITING_COMMIT_AUTHORIZATION`: it records
`commit_proposal.proposal_run`, `proposed_subject`, `proposed_files`, and a
`working_tree_fingerprint` (optionally a `diff_fingerprint`), while `commit`
and `head_sha` are explicitly `none`. It does not claim a stable
implementation checkpoint and cannot enter `REVIEW`.

After explicit authorization, the Coder revalidates that fingerprint and the
proposal identity. If either changed, it records a new proposal run and
requests authorization again. If revalidation passes, the Coder creates the
authorized non-empty commit. Only after that commit succeeds does the Coder
write a new immutable source-bound `RESULT` containing the commit and
`head_sha`, `commit_authorization.status: AUTHORIZED`, `authorized_by`,
`authorization_ref`, `execution_actor`, `revalidation: PASS`, and the complete
changed-file list. `PARTIAL` remains a result state, not a task directory: the
task remains in `DOING` and `active_writer` may be `none`. Every RESULT repeats
the source fields and ends with the same four-field `next_handoff` record.

### Commit authorization and batching

Commit authorization is explicit and specific. It must identify the task id,
proposal attempt/run, proposed subject, and complete proposed path set. A
generic dispatch, a continuation request, a `next_handoff`, or a task state
cannot satisfy this requirement. The authorization record names the human
authorizer, the execution actor, and the authorization reference or bounded
decision text. The Coder records those fields only after confirmation.

Before executing the commit, the Coder checks that the approved path set,
subject, base/dispatch binding, and working-tree or diff fingerprint are
unchanged. Any drift invalidates the authorization and requires a new proposal
and new authorization. A commit is non-empty and normally represents one
complete task or one important coherent change. Interim checkpoints,
status-only changes, individual report writes, and empty commits are not
committed separately. Planner report-only persistence may batch multiple
approved reports in one implementation-free administrative commit, with its
own explicit authorization and file list. Verifier never commits.

### VERIFICATION

The Verifier returns a `VERIFICATION` packet only from the exact stable head
SHA. It records read-only commands, an acceptance matrix using the evidence
labels `PASS`, `FAIL`, `BLOCKED`, `DEFERRED`, and `NOT RUN`, ordered findings,
scope limits, and the requested disposition. A missing or contradictory
artifact remains blocked; it is not inferred to pass.
VERIFICATION records the same source binding fields, requires
`reviewed_sha == head_sha`, and ends with `next_handoff` for the User decision.

### DECISION

The user returns a `DECISION` of accept, fix, defer, or stop. The Planner
records the decision and any follow-up task id in the task card and status
index. `PASS_WITH_FOLLOW_UP` is an acceptance disposition, not a task state.
The `stop` decision closes the current task as `DEFERRED`, records `stop` and
its reason in the decision history, and makes no acceptance claim. Only an
explicit decision may close a review, create a repair task, or widen a
validation boundary.
The DECISION stage also ends with `next_handoff.owner/action/gate/
dispatch_status` for the Planner's state update; this records readiness and
does not trigger an automatic notification.

The ordered persistence sequence is: Coder writes a proposal RESULT; User
explicitly authorizes the exact proposal; Coder revalidates the proposal;
Coder creates the authorized non-empty commit; Coder writes a new immutable
source-bound RESULT containing that commit; Planner records the authorized
implementation transition; Verifier writes an immutable VERIFICATION report;
User records the final DECISION; Planner may persist that report and the
administrative task transition in an explicitly authorized,
implementation-free batch. No stage may overwrite an earlier packet or infer
a missing packet from current state.
Registry and status updates are never smuggled into a Coder or Verifier commit;
the only allowed exception is the historical bootstrap already recorded in the
registry provenance.

### State transitions

Task cards occupy exactly one of `TODO`, `DOING`, `REVIEW`, `DONE`, `FAILED`,
`BLOCKED`, or `DEFERRED` directories:

```text
TODO --dispatch--> DOING --authorized stable RESULT--> REVIEW --accept--> DONE
                         |                             |--fix-------> FAILED
                         |                             |--blocked---> BLOCKED
                         |                             `--defer-----> DEFERRED
                         |--proposal/AWAITING----------> DOING
                         `--PARTIAL--------------------> DOING
```

The `DOING` state may also hold an `AWAITING_COMMIT_AUTHORIZATION` Result.
Only a post-authorization, non-empty implementation commit with a complete
source-bound Result permits the `DOING -> REVIEW` transition. A proposal-only
Result never admits Verifier review.

`FAILED`, `BLOCKED`, and `DEFERRED` preserve the current task history. A new
scope or repair starts a new task id; reopening an old task requires an
explicit recorded decision. A `stop` decision from any active state follows
the same `DEFERRED` terminal path. Evidence labels are independent of these
task directories.

### Write boundaries

The Planner alone creates or updates `.ai/task-registry.md`, moves task cards
between state directories, and updates `.ai/status.md` or other concise
administrative indexes. The Coder may write only the approved implementation
slice and its Coder report; `.ai/task-registry.md`, `.ai/status.md`, and
`.ai/tasks/{TODO,DOING,REVIEW,DONE,FAILED,BLOCKED,DEFERRED}/` are outside its
write boundary. The Verifier may create only its Verifier report and may not
change any source or administrative metadata. Neither report overwrites an
older record: use `TASK-ID/attempt/run` storage and create a new run for
rechecks or corrections. After a Verifier report is complete, the Planner is
the authorized persistence and commit owner for that immutable report and any
administrative state transition, but only after explicit human authorization
for that exact administrative batch; the Planner must not alter its evidence
or add implementation files. The Verifier never commits. Raw logs, machine
identities, absolute local paths, and temporary evidence remain outside tracked
workflow records.
Protected local state is never staged by any role.

## 4. Task contract before Coding

Before implementation, record the following in the task handoff or
GitProject item:

- objective and expected user-visible or system-visible outcome;
- in-scope files, modules, and contracts;
- explicit non-goals;
- risk level: small, ordinary, or high-risk;
- required tests and their evidence form;
- the slice sizing rationale: one independently verifiable outcome, one primary
  ownership boundary, and the directly related tests and documentation;
- tests that are allowed to be `BLOCKED`, `DEFERRED`, or `NOT RUN`;
- `validation_scope`, which is one of `focused`, `affected`, or `full`;
- `full_regression_authorized`, `allowed_test_commands`, and a separate test
  timebox when `validation_scope` is `full`;
- the default Coding test scope, which is `focused` on the changed surface and
  does not include full regression by implication;
- conditional preflight checks triggered by the changed surface;
- `text_read_scope`, including search roots, globs, and read/output budgets
  when recursive or large evidence may be inspected;
- Unity, external-project, network, process, and long-running-test boundaries;
- the named existing Unity project, if any; automatic creation, copying, or
  initialization of a Unity validation project is prohibited;
- protected local state that must remain untouched and unstaged;
- active Coding timebox, checkpoint points, and the conditions that permit
  scope expansion;
- commit policy: proposal-before-authorization, task/proposal/path binding,
  one coherent non-empty implementation commit, and any Planner-only
  implementation-free report batch;
- commit and synchronization expectations.

The contract is frozen before Coding starts. A discovered but unrelated issue
is recorded as a follow-up candidate, not silently added to the slice.

A slice is too large when it combines independent outcomes, multiple primary
ownership boundaries, architecture with migration or performance work, or a
full regression/Unity acceptance matrix. A slice is too small when it cannot be
independently verified; implementation, directly related focused tests, and
the handoff belong together.

Adding a production module, dependency, package or project configuration,
Unity project, long-running test, or new acceptance matrix is a scope change.
The Coding session completes the current atomic operation, returns a
checkpoint, and waits for a separately approved slice.

### Validation scope and authorization

Every Coding slice declares exactly one validation scope:

- `focused`: checks that directly cover the changed surface;
- `affected`: explicitly named downstream modules or distribution checks;
- `full`: repository-wide regression, a complete acceptance matrix, a soak, or
  equivalent broad validation.

`focused` is the default. `affected` and `full` are never implied by a code
change. `full` requires `full_regression_authorized: true`, named commands, an
explicit project boundary, and a separate timebox; for other scopes the flag
must be `false`. The allowed command list is an allowlist; an unlisted command
does not become authorized by implication.

### Conditional preflight

Every Coding slice performs the lightweight admission check: current HEAD,
staged state, protected state, writer ownership, frozen scope, and declared
validation scope.

Additional preflight is triggered only by the changed surface:

- project, restore, build, publish, or artifact changes require build-graph and
  output-containment checks;
- schema, cancellation, concurrency, persistence, or control-plane changes
  require contract-boundary and deterministic fault-path checks;
- Unity, external projects, large sources, and long-running tests require an
  explicit task boundary and authorization.

Preflight evidence may be reused while its environment fingerprint is
unchanged. Unchanged capabilities and already classified environment blocks
must not be repeatedly probed.

## 5. Coding handoff packet

The Coding session must return one concise, machine-checkable packet containing:

- `source_base_sha`, `dispatch_sha`, `head_sha`, and `reviewed_sha` as
  applicable to the packet stage;
- commit subject and changed-file list;
- semantic changes separated from pure moves or generated outputs;
- commands run, exit status, and result counts;
- `test_scope` and `validation_scope`, `full_regression_authorized`, the exact
  `allowed_test_commands`, the commands actually run, and the tests
  intentionally skipped;
- conditional preflight triggers, results, and the environment fingerprint used
  to reuse prior capability evidence;
- declared and actual large-text search roots, budgets, and bounded results;
- any scope deviation, including the command or search that caused it;
- report paths, report schema, and the commit/source-state binding;
- proposal identity, proposed subject/path set, authorization state and actor,
  and unchanged-state revalidation; proposal-only results use `none` for
  `commit` and `head_sha`;
- known failures, environment blocks, and unrun tests;
- active Coding elapsed time, checkpoint state, and whether the slice is
  complete or partial;
- whether Unity was used, which already-existing project was used, and whether
  a validation project was created; automatic creation must be `No`. Any
  explicitly authorized setup is listed as a separate task;
- final branch, staged-state, and protected-state summary;
- explicit statement of whether a real external project was used and under
  which authorization boundary.

Raw logs are not the handoff format. They remain at their owned evidence path;
the packet carries only bounded excerpts, counts, timestamps, and conclusions.

## 6. Review admission gate

Review begins only after all of these are true:

1. the Coding session is complete;
2. the checkout is no longer moving;
3. the head SHA matches the handoff packet;
4. the staging area and protected local state are understood;
5. the requested evidence paths are readable or explicitly marked blocked.

In addition, the task card must already be in `REVIEW`, a complete Coder
RESULT must exist, and its `source_base_sha`, `dispatch_sha`, and `head_sha`
must satisfy the declared ancestry. The Verifier binds `reviewed_sha` to that
same `head_sha`. The Verifier also checks that the registry row, task card path,
and task id agree and that the Coder commit contains no Planner-owned registry,
status-index, or task-state change unless the task explicitly records an
administrative checkpoint. The Result must be the post-authorization
continuation: it must contain a non-empty commit/head SHA, a matching proposal
identity and complete path set, a named human authorizer and execution actor,
and a successful unchanged-state revalidation. A proposal-only or otherwise
unauthorized Result is `BLOCKED`. If these conditions fail, record an
admission-blocked result and do not start review checks.

If any condition is false, the result is `BLOCKED: moving snapshot` or
`BLOCKED: unavailable evidence`. The reviewer does not continue by inspecting
partial work.

## 7. L0 status review

L0 is a short, read-only admission check:

- current working directory and branch;
- HEAD, base, and commit ancestry;
- `git status` and whitespace/error checks;
- staged files versus the approved slice;
- protected local state;
- report existence and SHA/source-state binding.

L0 answers whether review may proceed. It is not a full source audit.

## 8. Large-text and log preflight

This policy applies to Coding, Review, recovery, and tooling. Every `rg`,
`Get-Content`, JSON load, or equivalent text read begins with a size preflight.
Inspect file metadata first, then choose a bounded operation.

The default working bands are:

| Band | Default indication | Read policy |
| --- | --- | --- |
| Small | at most 512 KiB and roughly 5,000 lines | direct read is allowed |
| Medium | at most 8 MiB or roughly 50,000 lines | targeted search, head/tail samples, and capped output |
| Large | above either medium limit | no full-context read; use named patterns, counts, and local windows |
| Very large | tens or hundreds of MiB | no broad recursive search; use a time-bounded streaming summary only when necessary |

These are workflow defaults, not product behavior limits. Byte size is checked
first. Exact line counting must not itself load the file into memory; use a
bounded sample or a streaming counter whose output is discarded.

A recursive or large search declares its evidence question, roots, globs,
maximum candidate files, maximum aggregate bytes, maximum matches, and maximum
output bytes before execution. Candidate file count and aggregate size are
checked first. Repository-root searches and recursive generated-evidence-tree
searches are prohibited by default when they are unbounded; a bounded search
with explicit paths or globs and output limits is allowed. An unbounded search
requires an explicit task boundary.

For a bounded search:

- restrict the file set with explicit paths or globs;
- search for known error codes, status fields, schema names, and commit IDs;
- cap matches and context lines;
- return counts and representative windows rather than the whole file;
- stop once the evidence answers the review question.
- stop and return a checkpoint when any declared search budget is exceeded.

Exceeding any declared candidate-file, aggregate-byte, match, output-byte, or
other text-read budget stops the current run immediately after the active tool
operation returns. Preserve the command and observed overrun as evidence. Do
not launch a narrower or replacement scan in the same run to continue the
acceptance path, and do not treat replacement evidence as erasing the original
deviation. The Coder records the overrun in `scope_deviation`, identifies the
blocked evidence in `known_failures_or_blocks`, sets a specific
`next_handoff`, and returns `PARTIAL` when useful work can be preserved or
`BLOCKED` when the required gate cannot be evaluated. That run cannot report
`COMPLETE` or advance to a commit proposal. A later immutable run may execute
a corrected bounded scan only after fresh admission or an explicitly approved
scope change; the earlier overrun remains part of the audit history.

Do not recursively search an entire generated-evidence tree by default. Do not
copy a complete log into the conversation. The same rule applies to large
Markdown, JSON, XML, diff, and source files.

## 9. L1 focused review

L1 is the default implementation review. It checks only the frozen slice:

- semantic changes and their direct production reference paths;
- user-path behavior, data integrity, lifecycle, configuration, and security
  boundaries relevant to the objective;
- contract and documentation consistency;
- generic wording and absence of consumer-specific disclosure;
- evidence binding to the reviewed commit.

Pure moves are verified with rename/blob or equivalent mechanical checks and
are not re-read line by line. Existing issues are reconsidered only when the
slice changed them or they affect the declared user path.

L1 does not become a repository-wide audit because a possible style,
historical, or theoretical concern was noticed.

## 10. L2 expansion triggers

L2 is an explicit expansion, not an automatic next step. It is justified only
when one of these occurs:

- the handoff report and checkout disagree;
- a semantic change touches publication, deletion, corruption recovery,
  process ownership, credentials, or other high-risk boundaries;
- a required evidence artifact is missing, malformed, or contradictory;
- a user explicitly requests deeper acceptance;
- an L1 finding cannot be classified without a focused reproduction.

Before L2, state the reason, added files/tests, expected duration, and new
boundary. Without approval, retain the narrower result and mark the unresolved
item `BLOCKED` or `DEFERRED`.

## 11. Test boundary and evidence classification

Static checks and synthetic contracts are distinct from Unity, consumer,
representative-project, and large-source acceptance. Coding defaults to the
smallest focused checks that cover the changed surface. It must not
automatically run a repository-wide or full regression, performance
soak, or unrelated module matrix. Those are separate, explicitly authorized
acceptance tasks.

Coding must not automatically create, copy, initialize, or reconfigure a Unity
validation project. An existing named project may be used only when the task
contract authorizes it. Unity instance selection, Console/Editor inspection,
process restart, package changes, and MCP configuration changes remain
separate operational boundaries. An explicitly authorized project-setup task
is separate from Coding and does not itself prove implementation acceptance.

The review records each criterion separately:

- `PASS`: the criterion has valid evidence bound to the reviewed snapshot;
- `FAIL`: a reproducible implementation defect is confirmed;
- `BLOCKED`: the environment or an unavailable prerequisite prevented the
  check;
- `DEFERRED`: the criterion is intentionally outside this slice;
- `NOT RUN`: no attempt was made.

An already documented environment block may be recorded once without repeated
reproduction. A focused rerun is allowed only when evidence is missing or
contradictory. Unity, large scenes/prefabs, real external projects, process
restarts, and long-running tests require explicit authorization and a separate
timebox.

The declared `allowed_test_commands` list is an execution allowlist. If a
planned command would broaden the declared `validation_scope`, stop before
execution and return a checkpoint for approval. If a command unexpectedly
expands scope after starting, stop it when safe, preserve the evidence, and
record a `scope deviation` in the handoff. A scope deviation is reported
separately from `PASS`, `FAIL`, `BLOCKED`, `DEFERRED`, and `NOT RUN`; it does not
authorize further exploration or convert unapproved evidence into acceptance.

## 12. Findings and decision

Findings are reported once, ordered by severity. Each actionable finding has:

- precise file and location;
- observed behavior and expected behavior;
- impact and affected boundary;
- evidence or reproduction;
- classification and confidence.

Use `BLOCKER` only for a normal user path that is unusable, data/configuration
damage, unsafe external-process interruption, or a key release promise with
no credible evidence. Theoretical hardening, rare races, style work, and
unfrozen requirements are `FOLLOW-UP` unless the task contract says otherwise.

The summary ends with one of these dispositions:

- `PASS`: required gates pass and no blocker exists;
- `PASS_WITH_FOLLOW_UP`: the slice is acceptable and only non-blocking work
  remains;
- `FAIL`: a code defect is confirmed;
- `BLOCKED`: a required decision or test cannot be completed in the current
  environment;
- `DEFERRED`: the slice intentionally does not claim the remaining surface.

`BLOCKED` is not silently converted to `PASS`, and `DEFERRED` is not silently
converted to coverage.

## 13. Remediation and re-review

After the consolidated summary, the user chooses accept, fix, defer, or stop.

If a fix is approved, the new Coding task contains only the accepted findings
and their nearest regression checks. The reviewer then verifies those original
findings and adjacent regressions only. It does not reopen a new full audit.

If the result is accepted or deferred, synchronize the GitProject item and
tracked documentation once, after the decision. Detailed paths, hashes,
machine identities, and raw measurements remain in project-local or external
evidence records rather than tracked summaries.

## 14. Timeboxes and context continuity

Coding and testing use separate time accounting. A normal Coding slice should
fit within 20-30 minutes of active implementation, with a default hard cap of
45 minutes. High-risk slices should use a shorter cap and be split before the
cap is reached. Report at the start, after logical milestones, around 50 percent
of the budget, and around 70 percent if work remains. A long-running test does
not authorize more Coding scope and must be reported as a separate operation.

At the cap, finish the current atomic operation and return a complete or
partial handoff. Do not create a release-style commit solely to hide an
incomplete slice; commit only a coherent non-empty slice.

### Interruption and recovery

On timeout, crash, or environment failure, preserve the working files and
evidence. Do not reset, clean, delete, force-kill, or silently retry. Classify
the result as `PARTIAL`, `BLOCKED`, or `DEFERRED` as appropriate. Resumption
requires a fresh admission check against the current HEAD, status, and
protected state; partial evidence never implies `PASS`.

`AWAITING_COMMIT_AUTHORIZATION` is a deliberate pause rather than a pass or a
failure. It keeps the task in `DOING`, preserves the proposal evidence, and
requires a new authorization whenever the proposal or working tree changes.

Default review budgets are:

- small slice: 10 minutes, normally L0;
- ordinary code slice: 20 minutes, L0 plus L1;
- high-risk or release slice: 30 minutes, with L2 only when triggered.

At roughly 70 percent of the budget, report the current conclusion and the
reason for any remaining work. Do not continue broad exploration silently.

If context is compressed or the session resumes later, continue from the
review checklist and evidence packet. Do not repeat completed status checks,
large-file scans, or already classified blockers.

## 15. Minimal review record

Every final review should be readable in this order:

1. Findings, ordered by severity;
2. acceptance matrix with `PASS`, `FAIL`, `BLOCKED`, `DEFERRED`, and `NOT RUN`;
3. reviewed SHA and scope;
4. final disposition;
5. user decisions still required.

This record is the basis for one GitProject synchronization and for any later
targeted re-review.
