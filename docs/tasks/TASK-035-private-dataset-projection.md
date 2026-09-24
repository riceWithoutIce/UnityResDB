# TASK-035: Run one private Dataset projection

## Status

BLOCKED

- Parent task: `TASK-033`
- Depends on: `TASK-020`, `TASK-033`, `TASK-034`
- Roadmap capability: `Rebuild Projection Gate`, private Dataset projection
- Active actor: `User/Planner` (required projection evidence unavailable)
- Active writer: `none`

## Execution Profiles

- Execution mode: `subagent`
- Coder: `none`
- Verifier: `resdb.verifier.deep`
- Selection reason: this operation binds an existing private Dataset to current
  route/settings/source evidence and may become a release decision input. Stage
  A is read-only, but identity, ownership, timeout, and fail-closed behavior
  require deep verification. A Coder participates only if Stage A identifies a
  separately authorized implementation gap.

## Objective

Consume the one technically valid immutable Representative Dataset published by
`TASK-020` exactly once through the accepted `rebuild-projection-execute` entry,
then emit one bounded source-free projection disposition. Do not recapture or
reopen representative project resources.

This task has two gates. Stage A performs a small read-only admission and must
present the exact sanitized operation to the User. Stage B is a separate,
single-use authorization and may start only after Stage A passes and the User
authorizes that exact proposal. The User's current approval authorizes Stage A
preparation only; it does not pre-authorize a proposal that has not yet been
observed.

## Frozen Inputs

- Selected project root: retained out of band; never write it to tracked files,
  task results, console summaries, or validation evidence.
- Dataset: the single atomically published Dataset accepted as technically
  valid by `TASK-020`; retain its logical identity privately and report only
  match/mismatch in this card.
- Capture scope: logical root exactly `Assets`; production exclude exactly
  `**/AIWork/**`; do not enumerate either during Stage A or B.
- Dataset capture outcome: `performance_target_missed` is acceptable as a
  technically valid input; it does not claim that the capture met 600 seconds.
- Source baseline: the accepted TASK-034 projection-execution snapshot
  `16f9231dc574af1e1c63d9005e6124fa30ea4431ad959ba9017e9b5985054cc8`.
  Stage A must establish the current source-bound execution identity rather than
  assuming this historical value is still current.
- Input class: `sanitized_aggregate`; synthetic calibration must never qualify
  this run.
- Output class: one create-new source-free
  `resdb-rebuild-projection-execution-v1` disposition under the positively owned
  Project Service report root for a new bounded local run identity.

## Stage A: Read-Only Admission

Stage A performs one bounded pass without reading the Dataset records JSONL and
without creating the run/output root:

1. Reuse TASK-020's accepted Dataset publication and inspect only the small
   terminal capture receipt and Dataset Manifest needed to bind its logical
   identity, technical outcome, scope, records filename/length/digest, and
   publication state. Do not persist private identities or digests.
2. Check the records JSONL by metadata only: required canonical name, regular
   file, declared byte length, containment, and non-reparse ownership. Do not
   open, stream, hash, parse, or sample it.
3. Confirm the fixed small capture-level artifacts
   `projection-route-evidence.json` and `projection-settings.json` exist, are
   regular contained non-reparse files, remain within their schema byte bounds,
   and strictly bind the accepted records, settings, effective profile/mode,
   and all indexed records. Reading these small artifacts is allowed; never
   print their record bindings or private digests.
4. Confirm the current source snapshot and exact source-bound executable expose
   `rebuild-projection-execute` and match an accepted TASK-034 implementation.
   Do not restore, build, publish, deploy, or silently use a stale binary.
5. Reserve logically, but do not create, one new local run identity and its
   exact owned report root. Confirm the output path, disposition, transient
   projection input, calibration cases, and ownership markers do not already
   exist and no reparse boundary is crossed.
6. Confirm no other projection process owns the selected Dataset/output and
   that the command has a bounded cancellation/timeout path. A CLI without a
   safe way to observe cancellation at the 600-second hard boundary is
   `BLOCKED`; Stage A must not compensate by an unreviewed force-kill.
7. Present a sanitized proposal containing the files/classes read and written,
   estimated duration, `600s` hard bound, stop conditions, and single-use
   behavior. Stage A stops at the User gate and never invokes the command.

Stage A target is `<= 5 minutes`; its hard workflow stop is `10 minutes`. Stop
on missing/stale/mismatched evidence, source/executable drift, output conflict,
unsafe cancellation, I/O error, ownership ambiguity, or timeout. Do not repair,
generate route evidence, rebuild, deploy, change scope, or retry.

## Stage B: One Private Dataset Projection

Only after a new explicit User authorization of the complete Stage A proposal,
invoke the exact source-bound entry once with every documented argument:

```text
rebuild-projection-execute
  --project-root <selected-project-root>
  --run-id <new-local-run-identity>
  --dataset <accepted-private-dataset>
  --expected-manifest-sha256 <accepted-private-manifest-binding>
  --route-evidence <capture/projection-route-evidence.json>
  --settings <capture/projection-settings.json>
  --source-snapshot-sha256 <current-accepted-source-snapshot>
  --output-root <new-owned-project-service-report-root>
```

- Files read: terminal capture receipt, Dataset Manifest, records JSONL,
  projection route evidence, and projection settings. The records JSONL is
  streamed once by the strict adapter. Do not enumerate or open `Assets`,
  `Packages`, source files, or `.meta` files, and do not create a replacement
  Dataset.
- Temporary writes: one private `projection-input.json` under the capture
  ownership boundary and generated calibration cases under the new report root.
  Remove only current-invocation-owned temporary data and verify removal.
- Durable write: one source-free `rebuild-projection-execution.json`
  disposition at the create-new owned output. Never persist raw records,
  logical/physical resource paths, GUIDs, source/meta hashes, private Dataset
  identity, record bindings, machine identity, or raw errors in tracked output.
- Run exactly once. No retry, alternate Dataset/output, fallback, calibration
  substitution, scope/profile/settings change, route guessing, Full Rebuild,
  external index, or automatic next stage.
- Hard bound: `600 seconds` from command start. At the boundary, use only the
  Stage A-approved cancellation path; after cancellation observation, no report
  may become eligible. Never force-kill an unrelated process.
- Stop fail-closed on identity/evidence/source drift, malformed or incomplete
  records, missing calibration, cancellation, output/ownership conflict,
  cleanup failure, I/O error, or timeout. A source-free `BLOCKED` or
  `INCONCLUSIVE` disposition is a valid terminal classification, not permission
  to repair or rerun.
- Stop after the projection disposition. Even
  `eligible_for_user_authorization` does not authorize a Full Rebuild.

## Constraints

- Verifier remains read-only with respect to repository source, configuration,
  task history, Dataset inputs, and existing evidence. Parent Planner alone
  appends sanitized Stage A/B results to this card.
- Preserve the private Dataset and TASK-020 evidence. Do not copy, move, rename,
  rewrite, normalize, clean, or rehash the complete records JSONL outside the
  strict single Stage B stream.
- Do not query AIServer Memory or Wiki unless explicitly requested.
- Do not launch, create, close, restart, or reconnect Unity or Unity MCP. Unity
  is not required for either stage; an unexpected dependency is `BLOCKED`.
- Do not restore, build, test, deploy Runtime, start Project Service/Worker
  indexing, run Full Rebuild/Forensic Capture/performance matrices/full
  regression, stage, commit, push, branch, or clean protected state.
- Keep tracked results generic. Private project paths, Dataset/capture/run IDs,
  private content/evidence hashes, endpoints, PIDs, usernames, and raw logs stay
  out of this card and conversation summaries.

## Non-Goals

- No second Dataset capture, source inventory, source/`.meta` read, Dataset
  composition, Stage 4 canary, external index, or real Full Rebuild.
- No performance tuning, route/settings generation, schema change, code fix,
  Runtime deployment, user-facing UI work, or release-wide verification.
- No claim that TASK-020 capture performance or a future Full Rebuild meets the
  600-second product target.

## Acceptance Criteria

- [ ] Stage A binds the one accepted Dataset, required small route/settings
      evidence, current source/executable, absent owned output, and a safe 600s
      stop path without opening records JSONL or project resources.
- [ ] The User receives one exact sanitized Stage B proposal and explicitly
      authorizes it before the single command starts.
- [ ] Stage B streams only the five declared private input artifacts and emits
      one source-free disposition with strict Dataset/source/settings/route and
      calibration bindings.
- [ ] All current-invocation temporary input/calibration data is removed while
      the immutable Dataset and unrelated/historical output remain untouched.
- [ ] The final decision/reason and `600s`/`750s` band are reported without
      triggering a Full Rebuild or another operation.

## Verification

- Stage A: one bounded read-only admission, `<=5 minutes`, hard stop at
  `10 minutes`; records JSONL content `NOT READ`.
- Stage B: one `rebuild-projection-execute` invocation with a `600s` hard bound,
  only after exact User authorization; no retry.
- Post-run: one bounded read of the small disposition and ownership metadata;
  do not reopen records JSONL or private project resources.
- Adjacent regression suite: none. Accepted TASK-033/TASK-034 fixture evidence
  is reused and no build/test rerun is authorized.
- Stop on the first admission, identity, evidence, command, timeout, ownership,
  or cleanup failure and return the original reason to User/Planner.

## Result

Verifier returns one sanitized Stage A proposal and, only if later authorized,
one sanitized Stage B terminal result. Parent Planner appends them without
repeating the inspection. Preserve private identities out of tracked history.

## Next

- Actor: `Verifier`.
- Action: perform Stage A admission only and return the exact sanitized Stage B
  proposal or one stable `BLOCKED` reason. Do not start Stage B.
- Completed: TASK-035 contract and Stage A authorization recorded.
- Next actor: `resdb.verifier.deep`.
- Next action: verify admission without opening records JSONL; return to the
  User authorization gate.
- `next_handoff`: owner `resdb.verifier.deep`; action Stage A admission; gate
  Stage B `NOT AUTHORIZED`; dispatch_status `authorized_for_subagent_spawn`.

### Verifier Stage A Admission Result - 2026-09-17

- Verdict: `BLOCKED`. The bounded admission stopped at the first failed gate;
  no Stage B proposal was formed and the single projection command was not
  authorized or invoked.
- Accepted Dataset binding: the single TASK-020 terminal capture matched. Its
  small terminal status/result and Manifest bindings agree; the technical
  outcome remains `performance_target_missed`; the logical scope remains root
  `Assets` with exclusion `**/AIWork/**`. Private project, capture, Dataset, and
  digest identities remain local and are not persisted here.
- Records metadata: `records-by-path.jsonl` has the canonical filename, is a
  regular contained non-reparse file, and its byte length matches the Manifest
  declaration. Its content was `NOT READ`: it was not opened, streamed, hashed,
  parsed, or sampled.
- Blocking reason: the required capture-level canonical files
  `projection-route-evidence.json` and `projection-settings.json` are absent.
  Without them, the strict adapter cannot bind every accepted record to its
  production route, settings, effective profile, and v4 mode. Stage B must not
  guess or generate those decisions while consuming the Dataset.
- Stop behavior: admission ended immediately at gate 3. Current
  source/executable binding, create-new output paths, projection process
  ownership, and safe `600s` cancellation path were `NOT RUN`; their status is
  unknown rather than failed.
- Writes: none. Verifier did not create output, evidence, placeholders, run
  roots, or staging and did not modify the Dataset, repository, task card, or
  protected state. Planner appends this sanitized result.
- `NOT RUN`: records JSONL content read; project `Assets`, `Packages`, source or
  `.meta`; Stage B; projection command; Unity/MCP/Runtime; build/restore/tests;
  deploy, Index, Full Rebuild, Forensic Capture, cleanup, Git staging, commit,
  or push.
- Completed: TASK-035 Stage A admission through the first failed gate.
- Next actor: `User/Planner`.
- Next action: decide whether to create one independently authorized task that
  produces the two canonical source-bound capture-level artifacts from the
  accepted immutable Dataset without reopening project resources. After those
  artifacts exist, authorize a fresh read-only TASK-035 admission from gate 1;
  no automatic repair, retry, or Stage B dispatch is permitted.
- `next_handoff`:
  - owner: `User/Planner`;
  - action: decide the missing-evidence implementation workflow;
  - gate: Stage A `BLOCKED`, Stage B `NOT AUTHORIZED`;
  - dispatch_status: `returned_to_user_planner`.
