# TASK-020: Representative Stage 4A observable capture

## Status

DONE

- Active actor: `Planner` and `User`
- Active writer: `none`
- Dispatch: Stage A and the single authorized Stage B capture are complete.
  Final disposition is technically valid `performance_target_missed`; Stage C
  was not authorized or entered.
- Parent tasks: `TASK-018`, `TASK-019`
- Supersedes: `TASK-016` without rewriting its immutable evidence.

## Execution Profiles

- Coder: none
- Verifier: `resdb.verifier.deep`
- Selection reason: Stage A is lightweight, but Stage B is the first real
  representative capture using the new monotonic timing, progress, cancellation,
  and terminal-result contracts. Its evidence controls later performance work.

## Objective

Perform one fresh Stage 4A Dataset Manifest capture attempt against the Runtime
accepted by TASK-019. First complete a bounded admission that does not enumerate
or open representative resources. Only after a new explicit User authorization,
run exactly one production capture and report its technical outcome and
seven-phase performance baseline.

This task ends after Stage B capture evidence is classified. Offline entry
composition and strict preflight are deliberately deferred to a separate task so
that capture correctness and performance can be reviewed first.

## Frozen Bindings

- Selected project root: supplied by the User out of band and never written to
  tracked results.
- Logical root: exactly `Assets`.
- Production exclude: exactly `**/AIWork/**`.
- Runtime source commit:
  `9e471e784754b4adece0c9c0a0f9efbe49ef9820`.
- Installed Runtime Manifest SHA-256:
  `e828e141302e3266f20e302749e76bf613f7eb520622fdff2cf9df55e44da1ce`.
- Runtime deployment authority: TASK-019 `DONE/PASS`.
- Capture entry: exactly `representative-prepare-manifest` through the installed
  production Sidecar.
- Output: one new, non-existing `<capture>/dataset` directory below the existing
  private representative-report ownership root.
- Stage C composition/preflight and Stage 4 canary authority remain pending.

## Evidence Reuse Boundary

TASK-019 already verified all `244` Runtime files, their lengths and SHA-256
values, the production/Harness separation, native SQLite, licenses, dependencies,
and the exact three-command surface. Stage A must trust that accepted result and
must not repeat the complete Runtime traversal, help/version/native-info matrix,
distribution verification, build, restore, publish, or source diff review.

Stage A checks only that the current active pointer still selects the frozen
Runtime Manifest digest and that the selected project is currently quiescent.
Any identity drift is `BLOCKED`; it is not repaired inside this task.

## Stage A: Lightweight Admission

Verifier may perform one bounded read-only pass that does not enumerate the
resource tree or open source/`.meta` content:

1. confirm the current active pointer still selects the frozen contained Runtime
   Manifest and production entry;
2. perform one selected-project process check for Unity, Sidecar, Project
   Service, Worker, Parser, and MCP bridge activity;
3. perform one non-creating ownership check for the existing Service,
   Worker-launch, and Worker lease files, then immediately release them;
4. confirm the new private capture output does not exist and that its existing
   parent chain is contained and non-reparse;
5. record current available physical memory and private output-volume free
   space without inventing a new product threshold; and
6. present the exact operation, scope, output class, expected impact,
   10-minute target, 60-minute cooperative deadline, and stop behavior to the
   User.

The User's close confirmation and TASK-019 final zero-process result may be
reused; do not ask the User to close the same project again unless the single
fresh process check detects that it was reopened. Persisted non-live owner or
session descriptors are left untouched when their processes and leases are not
live.

Project Control settings, automatic execution profiles, index capacity,
candidate database estimates, and Stage 4 authorization are outside this
capture-only admission. Do not revalidate them in Stage A.

Stage A target duration is `<= 5 minutes`. Ten minutes is the workflow stop
line: if Stage A has not reached a stable authorization proposal by then, record
`BLOCKED`, report the incomplete check, and stop without starting Stage B.

Stage A must end at the User authorization gate. It does not invoke the capture
command or grant itself Stage B authority.

## Stage B: One Explicitly Authorized Capture

Only after Stage A appends a complete proposal and the User explicitly authorizes
that exact proposal may Verifier invoke the installed Sidecar exactly once:

```text
<installed-sidecar> representative-prepare-manifest
  --project-root <selected-project-root>
  --output <new-private-capture>/dataset
  --root Assets
  --exclude **/AIWork/**
```

- Do not add, remove, reorder, broaden, or shrink the root/exclude set.
- Read every included resource and `.meta` through the production capture route.
  The operation is not YAML-only.
- Use sequential processing with at most one active content stream.
- Open source inputs read-only. Never rewrite, copy, split, normalize, import, or
  parse them as YAML.
- Preserve strong identity, pre/post inventory equality, final identity
  revalidation, canonical order, containment, nonreplacement, atomic Dataset
  publication, and owned-staging cleanup.
- Preserve `indexed`, `missing_meta`, `orphan_meta`, and `invalid_meta` as
  distinct record states. Do not silently drop or repair a record.
- Run no retry, alternate output, fallback command, scope reduction, automatic
  tuning, composition, preflight, index, or Full Rebuild.

Task creation, Stage A execution, an earlier TASK-016 discussion, and all prior
authorizations do not authorize this Stage B invocation. The authorization is
single-use and is consumed when the production command starts.

## Timing And Cancellation Contract

- Successful-path performance target: `<= 600 seconds`.
- Internal cooperative deadline: `3,600 seconds` from the capture monotonic
  clock boundary.
- Crossing 600 seconds does not cancel the operation and does not invalidate an
  otherwise trustworthy Dataset. The terminal outcome becomes
  `performance_target_missed`.
- At 3,600 seconds the Runtime requests cooperative cancellation once. Do not
  force-kill the process, launch a second process, retry, or change scope.
- Verifier waits on the single command and uses the Runtime's durable progress;
  it must not repeatedly poll the resource tree or generated directories.
- Cancellation is observed before a new source/`.meta` stream, Manifest
  finalization, and Dataset publication. After observation, no new content
  stream or unentered finalization/publication phase begins.
- Cleanup is restricted to positively owned staging. A previously active Dataset
  or unrelated evidence is never removed.

The seven ordered, non-overlapping monotonic phases and initial targets are:

| Phase | Initial target |
| --- | ---: |
| `pre_inventory` | 60 seconds |
| `stable_capture` | 420 seconds |
| `post_inventory` | 60 seconds |
| `identity_revalidation` | 30 seconds |
| `manifest_finalize` | 25 seconds |
| `atomic_publish` | 5 seconds |
| `owned_cleanup` | 120 seconds after cancellation/failure |

`capture_wall_ticks` must equal the checked sum of all seven phase durations.
Operation counters, CPU, memory, I/O, and command overhead are overlapping
diagnostics and must not be added to the phase total.

## Terminal Outcomes

The terminal outcome is exactly one of:

- `technical_pass`;
- `performance_target_missed`;
- `cancelled`;
- `blocked`; or
- `deferred`.

Only `technical_pass` and `performance_target_missed` may make the atomically
published Dataset eligible for a later composition task. Missing, malformed,
incomplete, mismatched, or unbound terminal evidence is `blocked` even if output
files exist. `failed_preserved` remains only a detail under `blocked`.

## Post-Run Review

After the one command terminates, Verifier performs one bounded evidence pass:

- parse the strict terminal capture result and latest status;
- bind Runtime, scope, Dataset schema/identity, Manifest SHA-256, outcome,
  cancellation source, and publication state;
- verify the small canonical Manifest digest and expected output file metadata;
- confirm source inputs were not modified and no positively owned staging or
  long-lived capture process remains, using the Runtime receipts and bounded
  control metadata rather than a second resource traversal;
- report total duration, every phase duration and target comparison, slowest
  phase, processed record/state counts, source/meta bytes read, throughput,
  stable-read attempts, peak memory, and relevant I/O counters; and
- distinguish production-equivalent work from acceptance-strengthening work.

Do not rescan `Assets`, reopen source/`.meta` content, immediately rehash the
complete large JSONL, or treat Stage C validation as part of this review. The
capture's immutable result and internal publication binding are the Stage B
authority; full offline Dataset consumption is deferred to Stage C.

If a technically valid result misses a timing target, preserve it and report the
phase attribution. Do not modify code, tune settings, or rerun the capture under
this task. A later performance task is a separate User decision.

## Constraints

- Keep tracked wording generic. Do not persist a consumer repository, target
  path, logical resource path, source/meta hash, Dataset/capture identity,
  machine/user identity, endpoint, PID, or raw local log excerpt.
- Do not query AIServer Memory or Wiki unless explicitly requested by the User.
- Do not launch, open, close, restart, or reconnect Unity or Unity MCP. If the
  selected project is active, report `BLOCKED` and return it to the User.
- Do not run Service, Worker, Parser/Provider indexing, query load, Full Rebuild,
  Unity tests, build, restore, deployment, or full regression.
- Do not modify source, configuration, package/lock/settings, bootstrap assets,
  protected local state, representative project inputs, or an existing Dataset.
- Do not stage, commit, push, branch, clean, or create a worktree.
- Estimate/Admission UI, Diagnostics UI, Stage C composition/preflight, and
  Stage 4 canary execution are non-goals.

## Acceptance Criteria

- [ ] Stage A completes one bounded pass within 5 minutes, or stops by 10
      minutes, without enumerating or opening representative resources.
- [ ] The active pointer still binds the TASK-019 Runtime Manifest exactly; no
      complete Runtime re-verification is repeated.
- [ ] One fresh process/lease check proves capture quiescence, and the selected
      project remains closed.
- [ ] One create-new private output is contained, non-reparse, and absent before
      authorization; no placeholder is created.
- [ ] Stage A reports memory/free-space observations and the exact proposed
      operation, scope, impact, timing, cancellation, and ownership boundaries.
- [ ] Stage A stops and obtains a new explicit User authorization before Stage B.
- [ ] After authorization, the production capture command runs exactly once with
      the frozen arguments and no retry, fallback, or scope change.
- [ ] Source and `.meta` inputs remain read-only and at most one content stream
      is active.
- [ ] Strict status/result evidence accounts for all seven phases and
      `capture_wall_ticks` equals their exact sum.
- [ ] The terminal result and Dataset publication are fully identity-bound, or
      the task fails closed without promoting incomplete output.
- [ ] Post-run reporting separates technical validity from performance targets
      and identifies the slowest phase without summing overlapping metrics.
- [ ] No Stage C, index, Full Rebuild, Unity/MCP, build/test/deploy, source
      modification, automatic tuning, retry, commit, or push occurs.

## Verification

- Stage A: one bounded active-identity, process/lease, output-boundary, memory,
  and free-space pass only.
- Stage B: one installed production Sidecar invocation after explicit User
  authorization.
- Post-run: one bounded status/result/Manifest and control-metadata pass. No
  second representative-source traversal or full regression.
- Preserve original errors and append one immutable result per authorized stage.
  A failed or cancelled Stage B consumes this task's single attempt.

## Result

Verifier appends one concise sanitized Stage A Result and stops at the User gate.
If Stage B is later authorized, Verifier appends one separate sanitized terminal
Result with the phase table and outcome. Earlier Results are never overwritten.

## Next

- Current actor: `Planner`.
- Current action: dispatch Stage A only to `resdb.verifier.deep`.
- After Stage A `PASS`, next actor is the User, who may authorize or decline the
  exact one-time Stage B proposal.
- After a trustworthy Stage B result, next actor is Planner/User to review the
  performance baseline and decide whether to create a separate Stage C task.
- On `BLOCKED`, `cancelled`, or missing terminal evidence, do not retry or create
  Stage C without a new User decision.

### Verifier Stage A Result - 2026-09-08

- Verdict: `PASS`; one bounded Stage A admission pass completed within the
  `<= 5 minute` target and stopped at the User authorization gate. The 10-minute
  workflow stop line was not reached.
- Runtime identity: the existing active pointer was read once and its directly
  selected contained Runtime Manifest matched the frozen TASK-019 identity,
  production `win-x64` entry, and `UnityResDB.Sidecar.exe` production entry
  contract. The complete 244-file Runtime verification, build/restore/publish,
  help/version/native-info matrix, distribution check, and source diff were not
  repeated.
- Selected-project admission: the User's current closed-project confirmation
  was honored. One fresh bounded process snapshot found zero matching Unity,
  Sidecar, Project Service, Worker, Parser/Provider, or MCP bridge processes.
  The three existing Service, Worker-launch, and Worker lease files were opened
  without creation, found available, and immediately released. No persisted
  owner/session descriptor was changed or repaired.
- Output boundary: a new opaque capture slot below the private
  `Library/ResDB/reports/representative-project-entry-v1/<capture>/dataset`
  ownership boundary was checked without creating it. The candidate dataset and
  capture evidence files were absent; the existing parent chain was contained
  below the selected checkout and crossed no reparse point. No placeholder,
  staging directory, manifest, JSONL, status, or result file was written.
- Resource observation: available physical memory was `17.22 GiB`; free space
  on the private output volume was `133.45 GiB`. These are observations only;
  no new product threshold, capacity estimate, or profile decision was made.
- Proposed single Stage B operation: invoke the installed production Sidecar
  exactly once with logical root `Assets`, production exclude `**/AIWork/**`,
  and one new private `<capture>/dataset` output. Processing is sequential with
  at most one active source/meta content stream; inputs are opened read-only and
  are never copied, rewritten, normalized, imported, or parsed as YAML. This is
  a Dataset Manifest capture only, not a Full Rebuild, index, composition, or
  preflight.
- Expected impact and timing: sustained source-volume read I/O and SHA-256 CPU
  work, bounded memory, and private manifest/JSONL plus status/result writes
  under the ownership boundary. The successful-path target is `<= 600 seconds`;
  the seven phase targets remain `pre_inventory 60s`, `stable_capture 420s`,
  `post_inventory 60s`, `identity_revalidation 30s`, `manifest_finalize 25s`,
  `atomic_publish 5s`, with owned cleanup bounded to `120s` after failure or
  cancellation. The internal monotonic deadline is `3,600 seconds`; it requests
  cooperative cancellation exactly once, never force-kills, retries, changes
  scope, or starts a fallback. After cancellation observation, no new content
  stream, finalization, or publication begins; cleanup is limited to positively
  owned staging.
- Stop and authorization behavior: any active process, occupied lease, identity
  drift, output conflict, containment/reparse failure, I/O failure, or missing
  required state is fail-closed and returns control to the User. Stage A grants
  no capture authority. No Unity/MCP, source or `.meta` content access, Service,
  Worker, Parser/Provider workload, index, Full Rebuild, test, regression,
  configuration/runtime/source change, staging, commit, or push occurred.
- Completed: Stage A bounded admission and proposal only.
- Next actor: `User`.
- Next action: decide whether to authorize this exact one-time Stage B Dataset
  Manifest capture; do not enter Stage B without that new explicit decision.

### Verifier Stage B Terminal Result - 2026-09-08

- Authorization and operation: the User authorized the exact Stage A proposal,
  and that single-use authorization was consumed by one installed production
  Sidecar `representative-prepare-manifest` invocation. The frozen arguments
  were logical root `Assets`, production exclude `**/AIWork/**`, and the one
  Stage A create-new private output. Exit was `0` with terminal publication;
  there was no retry, fallback, alternate output, scope change, or tuning.
- Technical outcome: `performance_target_missed`, reason
  `capture_target_missed`, with terminal detail `none`. The Dataset was
  atomically published and is technically trustworthy: status/result/Manifest
  schemas passed `3/3`; terminal status and result agree; scope, Dataset schema,
  Dataset identity, and the small Manifest SHA-256 are bound; pre/post inventory
  identities agree; strong identity was required; all records were revalidated;
  and aggregate counters reconcile. Cancellation source was `none`; the
  3,600-second cooperative deadline did not fire.
- Timing: capture wall was `3,295.344226 seconds`; the independently measured
  outer command wall was `3,295.693 seconds`, leaving `0.348774 seconds` of
  control/reporting overhead. The `600-second` successful-path target was missed
  by `2,695.344226 seconds`; capture used `549.224%` of that target. It completed
  `304.655774 seconds` before the cooperative deadline. All seven phase ticks
  sum exactly to capture wall ticks.

| Phase | Role | Duration | Target | Result |
| --- | --- | ---: | ---: | --- |
| `pre_inventory` | mixed scope discovery and acceptance sealing | `146.431037s` | `60s` | `MISS` |
| `stable_capture` | production-equivalent candidate | `3,009.984700s` | `420s` | `MISS` |
| `post_inventory` | acceptance-strengthening candidate | `97.932252s` | `60s` | `MISS` |
| `identity_revalidation` | acceptance-strengthening candidate | `40.651542s` | `30s` | `MISS` |
| `manifest_finalize` | production-equivalent candidate | `0.337875s` | `25s` | `PASS` |
| `atomic_publish` | production-equivalent candidate | `0.006819s` | `5s` | `PASS` |
| `owned_cleanup` | production-equivalent on failure | `0.000000s` | `0s` on success | `PASS` |

- Phase attribution: `stable_capture` was the slowest phase and accounted for
  the dominant cost. The production-equivalent successful-path candidates
  (`stable_capture`, `manifest_finalize`, and `atomic_publish`) totaled
  `3,010.329394 seconds`; acceptance-strengthening `post_inventory` plus
  `identity_revalidation` totaled `138.583795 seconds`; mixed
  `pre_inventory` totaled `146.431037 seconds`. These disjoint phase totals are
  not combined with overlapping byte, throughput, or command-overhead metrics.
- Records and states: `135,588` processed records reconciled as `133,432`
  indexed resources, `2,149` `missing_meta`, `0` `orphan_meta`, and `7`
  `invalid_meta`. Provider-bucket file and byte aggregates also reconciled to
  the Manifest totals.
- Read and throughput counters: actual source-content reads were
  `77,262,347,766 bytes` (`71.956 GiB`); actual meta-content reads were
  `670,623,096 bytes` (`639.556 MiB`); combined reads were
  `77,932,970,862 bytes` (`72.581 GiB`). Average receipt-accounted read
  throughput over capture wall was `22.554 MiB/s`, and processed-record
  throughput was `41.145 records/s`. The Dataset represents
  `76,803,031,545` logical source bytes and `167,653,534` logical meta bytes.
- Identity and output counters: stable-hash passes were `402,466`; final
  identity checks were `269,027`; maximum open content streams was exactly `1`.
  The records JSONL metadata reports `61,201,068 bytes` (`58.366 MiB`). It was
  not reopened or rehashed during post-run review; its length and immutable
  digest remain bound through the small Manifest and terminal receipt.
- Peak memory: `Unavailable`. The strict v1 capture status, result, and Manifest
  do not persist a peak-memory counter, and the process had already terminated;
  no value was guessed or reconstructed after exit. This is a post-run reporting
  limitation, not a Dataset-integrity failure or a reason to rewrite the
  terminal outcome.
- Post-run closure: the active pointer still selected the frozen TASK-019
  Runtime Manifest. One bounded control snapshot found zero long-lived capture,
  Sidecar, Project Service, Worker, or MCP bridge processes. The three existing
  Service, Worker-launch, and Worker leases were available and immediately
  released. The capture root contained only terminal status, terminal result,
  and the Dataset; the Dataset contained only the Manifest and records JSONL;
  no positively owned staging remained.
- Original errors: the production capture reported no error and was not
  cancelled. The first verifier-local post-run helper had the path-array error
  `Cannot convert 'System.Object[]' to the type 'System.String' required by
  parameter 'AdditionalChildPath'. Specified method is not supported.` It made
  no state change; explicit array grouping corrected the bounded helper, which
  then passed all consistency and closure checks.
- `NOT RUN`: Stage C composition/preflight; a second capture; a second source
  inventory; any source/`.meta` reopen; complete JSONL read or rehash; complete
  Runtime re-verification; help/version/native-info matrix; build, restore,
  publish, distribution check, source diff, Unity/MCP, Service, Worker,
  Parser/Provider index workload, query load, Full Rebuild, test, regression,
  tuning, repair, commit, or push.
- Completed: the single authorized Stage B capture and one bounded terminal
  evidence/control review. The result preserves technical validity separately
  from the missed performance target and the unavailable peak-memory metric.
- Next actor: `Planner` and `User`.
- Next action: review the trustworthy Dataset, phase-attributed performance
  miss, and peak-memory reporting limitation; then decide whether to create a
  separate Stage C composition/preflight task or a separate performance and
  observability task. Do not enter Stage C under TASK-020.

### Planner Closure - 2026-09-08

- Decision: `DONE` with terminal outcome `performance_target_missed`. The
  Dataset is technically valid and reusable by a separately authorized Stage C
  task; the `<= 600 second` performance target is not accepted as met.
- Baseline: the capture completed once in `3,295.344226 seconds` for
  `72.581 GiB` of receipt-accounted reads and `135,588` records, averaging
  `22.554 MiB/s`. It completed before the `3,600 second` cooperative deadline,
  without cancellation, retry, scope change, residual staging, or process/lease
  ownership.
- Primary attribution: `stable_capture` consumed `3,009.984700 seconds` and is
  the dominant measured cost. The other target misses remain material:
  `pre_inventory` used `146.431037 seconds`, `post_inventory` used
  `97.932252 seconds`, and `identity_revalidation` used `40.651542 seconds`.
  These phase measurements are disjoint and trustworthy; no unmeasured cost is
  inserted into their sum.
- Observability gap: peak memory is unavailable because capture evidence v1 does
  not persist it. This does not invalidate the Dataset, but a later performance
  comparison must not claim memory improvement or regression without adding a
  source-bound counter first.
- Priority recommendation: create a bounded performance/observability analysis
  task before Stage C. It should explain the sequential `stable_capture` cost,
  quantify the required throughput improvement, classify the three additional
  phase misses, and design peak-memory evidence without rerunning the large
  capture. Any implementation and any future real-resource rerun require their
  own tasks and User authorization.
- Stage C remains a valid independent follow-up because it can consume the
  immutable Dataset without reopening representative sources. Deferring it is a
  sequencing decision, not a Dataset-integrity blocker.
- Explicit boundary: no second capture, source traversal, source/`.meta` reopen,
  full JSONL rehash, Stage C, performance tuning, implementation, Unity/MCP,
  index, Full Rebuild, commit, or push is authorized by this closure.
- Next actor: `User` and `Planner`.
- Next action: align whether to prioritize the bounded performance/observability
  analysis or the independent Stage C composition/preflight task.
