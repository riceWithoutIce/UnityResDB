# TASK-013: Representative Stage 4A preflight

## Status

BLOCKED

- Parent task: `TASK-012`

## Execution Profiles

- Coder: none
- Verifier: resdb.verifier.deep
- Selection reason: this is a verification-only task that joins private
  representative-dataset evidence, production identity and settings, resource
  headroom, and several fail-closed contracts. It does not authorize an
  implementation change.

## Objective

Perform one independently bounded, read-only Stage 4A technical preassessment
for one explicitly selected representative Unity project. Determine whether
the project is technically eligible for a later single-run Stage 4 canary,
while preserving a separate human authorization gate for both the large-source
dataset read and the later complete index run.

This task must not start the representative canary, build an index, or claim
that a complete representative-project run has passed.

## Scope

- Use the existing contracts and commands defined by:
  - `resdb-representative-dataset-manifest/v1`;
  - `resdb-representative-project-entry-composition-request/v1`; and
  - `resdb-representative-project-entry/v1`.
- The User supplies the selected project root out of band. Do not discover or
  substitute another project.
- Use only the production route's explicitly reviewed logical roots and
  exclude expressions. Do not broaden, shrink, or tune the dataset to obtain a
  passing result.
- Keep all detailed paths, content identities, dataset identities, manifests,
  entry inputs, and generated reports below the selected project's private
  `Library/ResDB/reports/representative-project-entry-v1/` ownership boundary.
- Write only a sanitized aggregate and stable outcome to this tracked task
  card. Do not record a consumer name, repository name, physical path, source
  path, source hash, machine/user identity, endpoint, PID, run ID, or other
  run-specific identifier.

## Stage A: Bounded Admission

Verifier may perform only bounded, read-only checks that do not enumerate the
project resource tree or open representative source content:

- confirm the explicitly selected project and checkout identity through opaque
  local bindings;
- inspect only the minimum project-local Package, Runtime, Project Control,
  parallel-settings, and active execution-profile state needed to prepare the
  Stage 4A request;
- confirm that the Service is stopped or idle and that no owned Worker, Parser,
  source handle, or staging entry is active;
- capture current memory and disk availability without changing system state;
- confirm that all prospective outputs resolve below the selected checkout and
  cross no reparse point; and
- identify the exact logical roots and production excludes proposed for the
  dataset capture.

Stage A must end with a notice to the User that states the proposed logical
scope, operation type, expected duration, resource impact, output ownership,
and stop behavior. Verifier must then stop. Stage A does not authorize the
dataset capture.

## Stage B: User-Authorized Dataset Capture

Only after the User explicitly authorizes the announced large-source read may
Verifier invoke exactly one `representative-prepare-manifest` operation.

- Source and `.meta` files are opened read-only and are never rewritten,
  copied, split, normalized, imported, or parsed as YAML.
- Capture is sequential, streaming, and limited to one active content stream.
- Strong file identity, pre/post inventory equality, final identity checks,
  cancellation cleanup, containment, and nonreplacement remain mandatory.
- `missing_meta`, `orphan_meta`, and `invalid_meta` records remain visible and
  must not be silently removed or converted into indexed records.
- Failure, cancellation, drift, I/O error, reparse detection, or an existing
  output stops the attempt. Do not retry, replace evidence, change scope, or
  continue into composition using incomplete evidence.

## Stage C: Offline Composition And Preflight

After one successful locked dataset capture:

- verify all manifest, JSONL, aggregate, canonical-order, and integrity
  bindings before composition;
- compose one new entry using reviewed observations and the same production
  settings/profile path used by request-v3 creation;
- retain actual capacity, identity, settings, profile, memory, disk, deadline,
  rollback, and ownership failures without clamping, fallback, or repair;
- compute the size-derived lane estimate from `target_range_bytes`, while
  preserving the immutable 32-lane capacity and the distinction between lane
  count and ordinary Provider concurrency; and
- invoke the strict representative preflight once against that new entry.

The composition request intentionally keeps Stage 4 canary authorization in
`pending` state. The expected machine decision for an otherwise technically
eligible project is therefore:

```text
blocked_before_stage_4_canary
reason: stage_4_authorization_missing
```

This expected authorization result is not a product failure and must not be
rewritten as `ready_for_stage_4_canary`. A fresh, approved authorization,
resource observation, composition, and preflight belong immediately before a
later separately authorized canary run.

## Constraints

- Do not query AIServer Memory or Wiki unless the User explicitly requests it
  for this task.
- Coder and Verifier must not launch Unity, create a Unity project, or start a
  background Unity validation process.
- If a required Unity MCP connection or read-only state is unavailable, notify
  the User; do not attempt to start, reconnect, repair, or reconfigure it.
- Do not run Unity tests, builds, contract suites, full regression, Parser,
  Provider, Aggregator, Project Service, Index Worker, SQLite generation,
  Full Rebuild, automatic maintenance, or query-load tests.
- Do not publish, activate, replace, repair, or delete a Runtime, profile,
  settings file, generation, active pointer, dataset, report, or source input.
- Do not modify source code, contracts, configuration, Package files,
  ProjectSettings, Unity assets, user-level configuration, or VCS state.
- Do not use `git status`, recursive diff, or broad log scans against the
  representative project as an identity substitute. Use bounded identity
  reads only.
- Before reading a potentially large log or generated report, inspect its byte
  size and line count and read only the required bounded section.
- Do not stage, commit, push, create a branch/worktree, or request a commit as a
  prerequisite for completing this task.
- Never retry a failed or interrupted dataset capture without a new User
  decision and a new immutable output identity.

## Non-goals

- Running or timing a complete representative-project index build.
- Parsing any Scene, Prefab, or other large structured resource.
- Measuring cold/warm build performance, query latency, Editor coexistence,
  Watcher maintenance, recovery, cancellation, or publication behavior.
- Changing execution-profile limits, `target_range_bytes`, Parser/Worker
  counts, routing, filters, SQLite, runtime packaging, or fallback behavior.
- Treating a fixture, synthetic corpus, historical run, or partial dataset as
  representative-project acceptance.
- Fixing any implementation or environment issue discovered by preassessment.

## Acceptance Criteria

- [ ] Stage A completes without resource-tree enumeration or representative
  source-content access and stops at the User authorization boundary.
- [ ] The User receives the exact logical capture scope, expected duration,
  resource impact, private output boundary, and stop behavior before any large
  read begins.
- [ ] If authorized, exactly one Dataset Manifest capture either atomically
  publishes the required two-file private dataset or fails without replacing
  an existing result or leaving owned staging/resources.
- [ ] Pre/post source inventory and strong file identities agree; protected
  source and project inputs remain unchanged.
- [ ] All indexed, missing-meta, orphan-meta, and invalid-meta counts are
  explicitly reported, and aggregate counts/bytes/buckets reconcile exactly.
- [ ] Lane estimates, maximum estimated lane count, above-capacity count,
  active profile limits, and memory/disk headroom are derived without clamping,
  fallback, or guessed defaults.
- [ ] Composition and strict preflight consume only the locked private dataset
  and bounded reviewed inputs; they do not access representative source files.
- [ ] A task-level `PASS` is permitted only when every non-authorization check
  passes and the machine reason set is exactly
  `stage_4_authorization_missing`. The report must state
  `technical_preassessment_passed; execution_not_authorized`.
- [ ] Any additional fail-closed reason produces task-level `FAIL`; unavailable
  required evidence produces `BLOCKED`; User refusal or interruption produces
  `DEFERRED`. No outcome starts a canary.
- [ ] The tracked result contains only sanitized aggregates, stable reason
  codes, bounded phase durations, and remaining-risk statements.

## Verification

- Stage A: bounded read-only admission only; no project-wide enumeration.
- Stage B after explicit User authorization:
  `representative-prepare-manifest` with the reviewed logical roots and
  production excludes, invoked exactly once.
- Stage C after a successful Stage B:
  `representative-compose-entry`, followed by exactly one
  `representative-preflight` invocation using pending canary authorization.
- Record admission, dataset capture, composition, and preflight wall times
  separately. Do not combine them with user wait time or infer full-index time.
- Expected duration: Stage A is `<= 10 minutes`. Before Stage B, report if the
  capture may exceed 10 minutes and obtain explicit authorization for the
  stated longer bound. If any unapproved step reaches 10 minutes, stop and
  report; do not start the next step.
- Adjacent regression suite: none. Do not request or run a full regression.

## Result

Verifier appends one concise sanitized result after each authorized stage. An
earlier immutable stage record is never overwritten or silently corrected.

## Next

- Actor: User
- Action: decide whether to create a separate production-entry repair task for
  the unavailable `representative-prepare-manifest` command. Do not retry
  Stage B or enter a representative canary under this task.

## Stage A Result (2026-09-04, append-only)

- State: `Completed`; bounded admission reached the User authorization gate.
  Dataset capture remains not authorized and was not started.
- Proposed production scope: logical roots `Assets`; production excludes
  `**/AIWork/**`. These values were observed from Project Control without
  broadening, shrinking, or tuning.
- Bounded bindings: the opaque selected-checkout binding, product
  commit/Package binding, canonical Project Control configuration, active
  Runtime manifest, reviewed-default automatic parallel settings at epoch 0,
  and registered active production execution profile were available and
  mutually consistent. No private identity or run-specific value is recorded
  here.
- Quiescence: Project Service status was `idle`; the selected Runtime had zero
  matching live processes; Service, Worker-launch, and Worker locks were
  unowned; Worker, Dataset, and entry staging counts were zero. The persisted
  Service owner descriptor was `active` but had no matching live process and
  is retained as stale non-live state; no repair was attempted. Therefore no
  ResDB-owned Worker, Parser, source handle, or staging owner was active.
- Resource observation: available physical memory was `19.45 GiB`; free space
  on the private output volume was `134.30 GiB`. This exceeds the active
  profile's bounded in-capacity envelope of `2.50 GiB` memory and `9.00 GiB`
  disk; Dataset-derived capacity checks remain for the later offline stage.
- Output boundary: create-new private output only at
  `<selected-checkout>/Library/ResDB/reports/representative-project-entry-v1/<new-capture>/dataset/`.
  The existing path chain is contained below the selected checkout and crosses
  no reparse point.
- Proposed operation: exactly one read-only, sequential, streaming
  `representative-prepare-manifest` capture with at most one active
  source/meta content stream. This is not a Full Rebuild, index, composition,
  or preflight operation.
- Duration and impact: Stage A completed within its `<= 10 minutes` bound. The
  future capture is conservatively estimated at `10-60 minutes` because Stage
  A did not enumerate the resource tree; it requires explicit authorization
  for a `60-minute` hard bound. Expected impact is sustained source-volume read
  I/O and SHA-256 CPU work, bounded memory, and private manifest/JSONL writes;
  source and `.meta` files remain read-only and are not copied or rewritten.
- Stop behavior: cancellation, the `60-minute` bound, drift, I/O failure,
  reparse detection, or an existing output stops the single attempt, cleans
  only its owned staging, and returns control to the User. There is no retry,
  replacement, composition, preflight, index, Service/Unity/MCP lifecycle
  action, or scope change.
- Scope guard observed: no representative resource-tree enumeration or
  representative source/`.meta` open/hash occurred; no Dataset Manifest,
  composition, preflight, index, test, Unity/MCP action, configuration/runtime
  mutation, or Git write occurred.
- Next actor=User
- Next action=决定是否授权唯一一次 Dataset Manifest capture

## Stage B Result (2026-09-07, append-only)

- State: `BLOCKED`; the one User-authorized Stage B invocation was consumed at
  command dispatch and did not enter Dataset Manifest capture.
- Operation: `representative-prepare-manifest`, with the frozen production
  scope `Assets` and `**/AIWork/**`, was invoked exactly once against the
  already selected project-local Runtime entry. The Runtime returned the
  original error verbatim: `ArgumentException: Unknown command:
  representative-prepare-manifest` (exit `1`, sub-second dispatch).
- Required entry unavailable: the selected Runtime entry does not expose the
  authorized harness command. Per fail-closed policy, no alternate executable,
  source build, repair, reconnect, scope change, or retry was attempted.
- Capture result: no source or `.meta` content was opened or hashed; no
  manifest, records JSONL, capture directory, or owned staging was published
  or left behind. Worker staging remained empty, the selected Runtime had no
  matching live process, and the private output boundary remained unchanged.
- Stage C: `NOT RUN`; no composition request, entry, or preflight result was
  created because Stage B did not publish a locked two-file dataset. No Unity,
  Service, Worker, Parser, MCP, test, build, index, Full Rebuild, or Git
  operation occurred.
- Stable reason: `representative_prepare_manifest_entry_unavailable`.
- Completed: Stage B stopped fail-closed after the single invocation.
- Next actor=Planner
- Next action=接收 Stage B/C disposition；不得自动进入完整运行
