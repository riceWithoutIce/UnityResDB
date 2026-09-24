# TASK-016: Representative Stage 4A attempt

## Status

SUPERSEDED

- Parent task: `TASK-015`

## Execution Profiles

- Coder: none
- Verifier: resdb.verifier.deep
- Selection reason: this is a verification-only representative-project entry
  attempt with private dataset, runtime identity, capacity, resource, and
  authorization boundaries. It does not authorize implementation work.

## Objective

Perform one new, independently authorized Stage 4A read-only technical
preassessment against the Runtime accepted by TASK-015. Prepare one stable
private Dataset Manifest, then perform offline composition and strict preflight
without starting a representative index or canary.

TASK-013 remains immutable blocked history. This task uses a new capture
identity, new freshness observations, and a new single-attempt User
authorization. No prior invocation or authorization is reusable.

## Frozen Bindings

- Selected project root: supplied by the User out of band and never written to
  tracked results.
- Logical roots: exactly `Assets`.
- Production excludes: exactly `**/AIWork/**`.
- Runtime source: accepted TASK-014 commit
  `620e77acd11abe8a4e0e977373dc9b7edcfb9bd5`.
- Installed Runtime: accepted TASK-015 schema-v1 Manifest with SHA-256
  `563225176f680752b8f8755065ceb74759a7187d822ab479744d407a0c14fbf3`.
- Production entries: exactly `representative-prepare-manifest`,
  `representative-compose-entry`, and `representative-preflight` through the
  installed Sidecar.
- Stage 4 canary authorization remains `pending`; this task cannot consume or
  create complete-run authority.

## Stage A: Fresh Bounded Admission

Verifier may perform only bounded, read-only checks that do not enumerate the
resource tree or open source/`.meta` content:

- validate the installed active pointer, Runtime Manifest digest, product
  entry, package version, RID, and exact three-command surface against the
  frozen bindings;
- validate current Project Control configuration, automatic parallel settings,
  and active production execution profile through existing project-local
  files only;
- confirm the selected Unity project remains closed and no project-bound
  Runtime, Service, Worker, Parser, or MCP bridge process is active;
- confirm Service, Worker-launch, and Worker leases are unowned and that no
  Dataset, entry, Worker, or publication staging is active;
- capture fresh available memory and output-volume free space;
- reserve one new, non-existing, contained, non-reparse private capture output
  below the representative-entry report ownership boundary; and
- announce the exact logical scope, one-pass operation, expected duration,
  resource impact, output ownership, and stop behavior to the User.

Stage A must stop at the User authorization gate. It does not authorize or
invoke Dataset Manifest preparation.

## Stage B: One User-Authorized Dataset Capture

Only after the User explicitly authorizes this task's announced large-source
read may Verifier invoke the installed production Sidecar command
`representative-prepare-manifest` exactly once.

- Pass the frozen `Assets` root and `**/AIWork/**` exclude without adding,
  removing, broadening, shrinking, or reordering scope to improve a result.
- Use the new capture identity and create-new output selected in Stage A.
- Source and `.meta` content is opened read-only, sequentially, with at most one
  active stream. Content is fully stream-hashed but never rewritten, copied,
  split, normalized, imported, or parsed as YAML.
- Preserve strong file identity, pre/post inventory equality, final identity
  validation, canonical order, state classification, containment,
  nonreplacement, and owned-staging cleanup.
- Preserve `indexed`, `missing_meta`, `orphan_meta`, and `invalid_meta` as
  distinct states. Do not silently drop or repair records.
- The authorized wall-clock limit is not implied by task creation. Verifier
  must state the estimate in Stage A and obtain an explicit User limit before
  invocation.
- Cancellation, time limit, drift, I/O failure, reparse detection, output
  conflict, process/lease change, or other fail-closed condition consumes the
  attempt and stops the task. Do not retry or choose another output/scope.

## Stage C: Offline Composition And Strict Preflight

Stage C is permitted only after Stage B atomically publishes one complete
two-file locked dataset. It must not reopen representative source content.

- Check Dataset Manifest/JSONL shape, digest, canonical order, record-state and
  Provider aggregates before composition.
- Obtain fresh observations whose interval is at most 15 minutes and use the
  same production Project Control/settings/profile route as request-v3.
- Require an independently reviewed positive estimated candidate database
  size. Do not derive it from an undocumented multiplier, invent a default, or
  raise a capacity limit. If no trustworthy estimate exists, record `BLOCKED`
  and stop before composition.
- Compose exactly one new entry and run strict preflight exactly once.
- Preserve actual identity/settings/profile drift, dataset totals, input and
  single-source capacity, `target_range_bytes` lane estimates, immutable
  32-lane limit, candidate database capacity, memory/disk headroom, rollback,
  resource ownership, and freshness outcomes without clamp, fallback, repair,
  or scope reduction.
- Keep canary authorization `pending`. For an otherwise technically eligible
  project, the exact expected machine outcome is:

```text
blocked_before_stage_4_canary
reason: stage_4_authorization_missing
```

This outcome maps to task-level
`technical_preassessment_passed; execution_not_authorized`. Any additional
reason remains an independent `FAIL` or `BLOCKED` result.

## Constraints

- Use generic library wording. Consumer identity, repository name, physical
  paths, logical resource paths, source/meta hashes, dataset/capture identity,
  machine/user identity, endpoints, PIDs, and run-specific values remain local
  private evidence and never enter tracked files or commits.
- Do not query AIServer Memory or Wiki unless explicitly requested by the User.
- Planner and Verifier must not launch, open, close, restart, reconnect,
  reconfigure, or repair Unity or Unity MCP.
- If the selected Unity project is open or a required state is unavailable,
  report `BLOCKED`; do not manipulate the environment.
- Do not restore, build, publish, reinstall, activate, edit, repair, or delete
  Runtime files. Runtime drift blocks the attempt.
- Do not start a Project Service, Worker, Parser/Provider workload, MCP bridge,
  Full Rebuild, full/incremental index, automatic maintenance, query load,
  Unity test, contract suite, or full regression.
- Do not modify Package source, project `Assets`, `.meta`, `Packages`,
  `ProjectSettings`, settings/profile files, user configuration, VCS state,
  existing generations, or existing evidence.
- Keep every generated input/output under the selected project's private
  project-local representative-entry report ownership. Do not commit, attach,
  print, or copy detailed evidence elsewhere.
- Before reading any generated report or log, inspect its byte size and line
  count and read only the required bounded content.
- Do not run target-project Git/SVN status, diff, history, or broad scans as an
  identity substitute.
- Do not stage, commit, push, create a branch/worktree, or request a commit as a
  prerequisite.

## Non-goals

- Retrying TASK-013 or reusing its authorization/output identity.
- Changing TASK-014 or TASK-015 implementation, deployment, or evidence.
- Opening Unity for runtime, Project Control, Console, or MCP acceptance.
- Running or authorizing a Stage 4 canary or any representative index.
- Measuring cold/warm build, query, Editor coexistence, Watcher, recovery,
  cancellation, or index performance.
- Changing roots/excludes, Parser/Worker count, settings, profiles, capacity,
  SQLite, routing, filters, schemas, or fallback behavior.
- Treating a partial capture, historical index, fixture, synthetic corpus, or
  reduced scope as representative acceptance.

## Acceptance Criteria

- [ ] Stage A proves current Runtime/configuration/profile/resource/quiescence
  bindings without resource-tree enumeration or source-content access and
  stops before Stage B.
- [ ] The User receives the exact logical scope, operation type, expected
  duration, resource impact, private output boundary, and stop behavior before
  any large read.
- [ ] After explicit authorization, exactly one production Sidecar Dataset
  Manifest invocation either atomically publishes one complete private dataset
  or fails without replacement, retry, or residual owned staging/resources.
- [ ] Source inputs remain unchanged; pre/post inventory and strong file
  identities agree for a successful capture.
- [ ] Indexed/missing/orphan/invalid states, source/meta byte totals, largest
  source, Provider buckets, and capture telemetry reconcile exactly.
- [ ] The locked dataset meets the contract's representative minimum; a
  below-minimum dataset remains a stable explicit failure, not corruption.
- [ ] Stage C performs no source-content access and uses only the locked dataset,
  current reviewed observations, and one trustworthy candidate database
  estimate.
- [ ] Lane/capacity/profile/resource/rollback/freshness checks retain every
  fail-closed reason without clamping, fallback, repair, or guessed defaults.
- [ ] Task-level `PASS` requires every technical check to pass and the machine
  reason set to contain only `stage_4_authorization_missing`; it must be
  recorded as `technical_preassessment_passed; execution_not_authorized`.
- [ ] Any additional reason produces `FAIL`; missing required evidence produces
  `BLOCKED`; refusal/interruption produces `DEFERRED`. No result starts a canary.
- [ ] Tracked results contain only sanitized aggregate counts/bytes, stable
  reason codes, bounded phase durations, and remaining risks.

## Verification

- Stage A: one bounded read-only admission; no project-wide enumeration.
- Stage B after a new explicit User authorization: one installed production
  Sidecar `representative-prepare-manifest` invocation with the frozen scope and
  new output identity.
- Stage C after successful Stage B and complete reviewed inputs: one
  `representative-compose-entry`, then one `representative-preflight`.
- Record admission, capture, composition, and preflight wall time separately;
  exclude User wait time and do not infer full-index performance.
- Stage A expected duration: `<= 10 minutes`. Stage B requires a separately
  announced and User-approved hard limit. If an unapproved operation reaches
  10 minutes, notify the User and do not begin another check. Do not terminate
  an external process without User instruction unless the authorized Stage B
  limit and cancellation behavior explicitly require it.
- Adjacent regression suite: none. Do not run a full regression.

## Result

Verifier appends one concise sanitized result after each authorized stage.
Earlier immutable stage records are never overwritten or silently corrected.

## Next

- Actor: resdb.verifier.deep
- Action: perform Stage A fresh bounded admission only, announce the proposed
  one-pass Dataset Manifest operation, and stop before any representative
  source or `.meta` content is opened.

## Stage A Result (2026-09-07, append-only)

- State: `Completed`; fresh bounded admission reached the User authorization
  gate. Stage B remains unauthorized and no Dataset capture was started.
- Frozen scope: logical roots exactly `Assets`; production excludes exactly
  `**/AIWork/**`. No scope discovery, tuning, broadening, or reduction occurred.
- Runtime binding: the active pointer and schema-v1 Manifest matched the frozen
  TASK-015 digest, package version `0.3.0-preview.1`, RID `win-x64`, contained
  Sidecar entry, and single ResDB product executable. Bounded installed help
  exited `0` with exactly the three frozen representative entries and no
  focused/test entry; no representative operation was invoked.
- Control binding: canonical Project Control configuration and service status
  were mutually bound to the selected checkout and frozen scope. Service state
  was `idle`; automatic parallel processing used the reviewed default at epoch
  `0`, and the registered `development_validation/v1` production profile was
  canonical at activation epoch `1`.
- Quiescence: target-associated Unity and Runtime process counts were `0`;
  Service, Worker-launch, and Worker leases were unowned; pending request/claim
  and Worker, publication, Dataset, and entry staging counts were all `0`. The
  persisted Service owner remained `active` but had no matching live process;
  the persisted Editor session remained `closing` but likewise had no matching
  process. Both non-live descriptors were retained without repair.
- Resource observation: available physical memory was `14.68 GiB`; free space
  on the private output volume was `133.46 GiB`. Both exceeded the active
  profile's bounded `2.50 GiB` memory and `9.00 GiB` disk envelope; later
  Dataset-derived capacity checks remain separate.
- Private output boundary: one new create-new output was reserved only as local
  private session state at
  `<selected-checkout>/Library/ResDB/reports/representative-project-entry-v1/<new-capture>/dataset/`.
  Its capture parent and output do not exist, are contained below the report
  ownership root, and the existing parent chain crosses no reparse point. No
  directory or placeholder was created.
- Proposed operation: exactly one production
  `representative-prepare-manifest` invocation with the frozen scope, executed
  sequentially with at most one active source/`.meta` content stream. This is
  not a Full Rebuild, index, composition, or preflight operation.
- Duration and impact: Stage A completed within its `<= 10 minutes` bound. With
  no resource-tree enumeration, the future capture is conservatively estimated
  at `10-60 minutes`; the recommended explicit hard limit is `60 minutes`.
  Expected impact is sustained source-volume read I/O and SHA-256 CPU work,
  bounded memory, and private Manifest/JSONL writes. Source and `.meta` inputs
  remain read-only and are neither copied nor rewritten.
- Stop behavior: cancellation, the authorized hard limit, identity or inventory
  drift, I/O failure, reparse detection, output conflict, or a process/lease
  change consumes the single attempt and stops fail-closed. Only owned staging
  may be cleaned; there is no retry, replacement, fallback entry, scope change,
  composition, preflight, index, or lifecycle action.
- Scope guard: no representative resource tree was enumerated and no source or
  `.meta` content was opened or hashed. No prepare/compose/preflight, Stage B,
  Service, Worker, Parser, Index, Full Rebuild, test, Unity/MCP action,
  restore/build/deploy/repair, configuration mutation, staging, commit, or push
  occurred. Original product/admission errors: none.
- Completed: Stage A Fresh Bounded Admission only.
- Next actor=User
- Next action=决定是否授权 TASK-016 唯一一次 Stage B capture

## Planner Supersession - 2026-09-08

- Decision: `SUPERSEDED`; do not execute TASK-016 Stage B.
- Reason: this task's immutable Stage A admission and proposed capture were
  bound to the Runtime Manifest accepted by TASK-015. A later supported Runtime
  deployment was independently accepted with a different Manifest and Project
  Service identity.
- Evidence preservation: the completed Stage A Result above remains valid
  historical evidence for its original Runtime. It is not rewritten, promoted,
  or treated as admission for the newly active Runtime.
- Authorization boundary: any earlier TASK-016 Stage B discussion or approval is
  consumed by this supersession and does not transfer to another attempt.
- Scope guard: TASK-016 never enumerated or read representative resources or
  `.meta`, and no Dataset capture, composition, preflight, index, or Full Rebuild
  was performed under this task.
- Next actor: `User` and `Planner`.
- Next action: create a new bounded Stage 4A attempt with fresh Stage A evidence
  bound to the newly accepted Runtime identity. Request a separate one-time
  Stage B authorization only after that Stage A passes.
