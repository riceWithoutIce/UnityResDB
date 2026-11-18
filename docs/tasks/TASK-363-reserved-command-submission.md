# TASK-363: Reserved command submission

## Status

PASS (NEW SEAMS) / VERIFIED / ADJACENT FAILURES MATCH HEAD — 2026-11-17. Parent: TASK-360 → TASK-361/362 repository continuation.
Current and all reachable historical `docs/tasks/TASK-363*` paths were absent before creation.

## Execution Profiles

- Execution mode: subagent; sole Coder: `resdb.coder.deep`; Verifier: `resdb.verifier.deep` after stable handoff.
- Registry requests `gpt-6.1-sol`; reasoning inherited at dispatch, no override.
  Actual dispatched model/reasoning metadata is unavailable and is not inferred.
- Selection: bounded product persistence seam with crash/concurrency failure checks.

## Objective

Provide opt-in production reserved-ID Recovery and Full submission with immutable
complete request/hash before a single fixed-slot write attempt, and per-ID historical
terminal observation after fixed acknowledgements are overwritten or removed.

## Scope

- Real shared AtomicFile, formal Recovery, Editor external Store, Service ack writer;
  directly linked managed controls and selector; this card and new evidence.
- Protected: existing dirty work, ENGINEERING_PLAN, prior tasks/evidence, Unity/ZT,
  live Service, installed/published distributions, user desktop focus and input.
- No maintenance coordinator, automatic caller, time/busy authority loop, install,
  publishing or process launch of Unity/real Service. Existing random-ID UI stays.
- Retained project `control/external-v1/submissions-v1/<uuid>/` is owned by the
  project control history, not a temporary cache. `attempt.lock` is a permanent
  admission marker plus a short-lived exclusive OS handle, NOT proof a live owner
  still holds a lock. OS handles release on all managed exits/crash. No tombstone
  cleanup/reclamation is supplied: IDs remain consumed for the control-history
  lifetime; project retirement must retire parent records and prevent old IDs from
  reappearing before history removal. Never delete to permit replay.
- Managed fixtures remain in owned validation/evidence roots for review; runner
  owns fixture/process/environment lifecycle. No external root adoption.

## Authorization envelope

- Source: user continued repository implementation after isolated TASK-361/362 POC.
- Permitted: implementation, necessary direct dependency changes, managed checks,
  debugging and narrow regression repairs. Important external effects: none.
- No decisive user information or additional approval is required for these steps.
- No live attempt is opened; no Unity/ZT read, launch/reconnect, real Service launch,
  front-end focus/input, deployment, installation or publication is authorized.

## Constraints

- Parent selects UUID v4 and durably saves exact canonical prepared request before
  Submit. Preparation has no submission effect. Parent must retain those exact
  original bytes; preparing a second time changes timestamps and is a conflict.
- One-shot API consumes ID before slot write. Once admission marker exists, missing,
  unreadable, partial or conflicting attempt is UNKNOWN/error. Never resend.
- First attempt persists versioned immutable attempt record, then slot write-new.
  Existing record requires exact complete request/hash equality and returns false
  without slot write, even if slot was retired or first attempt crashed before it.
- Full terminal ack is archived per-ID before fixed ack publication/claim retirement;
  archive failure propagates and leaves claim for recovery. Legacy commands lacking
  reservation data retain their existing path. No new scheduling semantics.
- Observe returns only a bound historical terminal record or null (explicit UNKNOWN,
  including pending); exceptions report absent/corrupt/unreadable history. Null must
  never be interpreted as unsent or permission to retry. Current epoch, profile,
  config, manifest and freshness eligibility remain separate existing gates.

## Non-goals

Automatic Recovery/Full invocation, parent state machine integration, actual Unity
reload/pause/time qualification, real Service/worker execution, freshness acceptance,
strong filesystem power-loss or directory-fsync guarantees, general queue framework.

## Acceptance Criteria

- [x] Real Recovery/Full source compiles in managed harness and focused checks pass.
- [x] Complete request+hash is create-new before any slot write, including crash seam.
- [x] Same ID/rebuilt object/concurrent submit never creates a second slot attempt.
- [x] Parameter/binding drift and missing/partial/read failures stop UNKNOWN/error.
- [x] Busy fixed slot is preserved and tombstone prevents later retry.
- [x] Terminal history survives fixed ack retirement, without asserting freshness.
- [x] No automatic UI caller/live launch and existing random-ID paths remain.
- [x] Stable hashes/evidence prepared for independent read-only Verifier.
- [x] Original Verifier finding repaired and closed by focused independent recheck.

## Gate Classification

Functional verdict: PASS for new opt-in seams. Evidence status: WARNING (existing adjacent suites fail identically at HEAD). External prerequisites: none
for fixture checks; actual Unity/reload/time/production acceptance is not delivered.

## Verification

`Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1
-Selector focused-reserved-command-submission -RunId task363-reserved-01
-HardTimeoutSeconds 300`

Shared Toolchain/Common runner protects SDK process settings, explicitly disables
SDK global-tool PATH registration and compares persistent User/Machine environment.
Raw logs/failure evidence: `.codex-artifacts/task363-reserved-submission-20261117/`.

## Result

Actual dispatched model/reasoning metadata is unavailable; requested registered
Profile/model and inherited reasoning are recorded above without guessing.

- APIs: real Recovery `PrepareReservedRequest` / `SubmitReserved` /
  `ObserveReserved`; real Editor Store `PrepareReservedFull` /
  `SubmitReservedFull` / `ObserveReservedFull`. Full preparation requires its
  existing explicit finite stop budget. There is no automatic/UI caller.
- Shared helper is a small additive class in existing AtomicFile. No new package,
  framework, protocol meaning, scheduling loop or cancellation policy is introduced.
- `attempt` format is UTF-8: `resdb-reserved-submission-v1` + LF, lowercase SHA-256
  of complete canonical request + LF, request Base64 + LF. Exclusive create-new
  `attempt.lock` precedes the attempt record and remains as a consumed-ID marker.
  Exact request equality is required on every repeat. An unrecognized directory,
  absent/partial/unreadable attempt or changed request fails closed. The only slot
  attempt is write-new, after the durable complete record. It never fills a retired
  slot on repeat, even after a crash before that first slot write.
- Full Service ack archival is opt-in and precedes fixed ack publication/claim
  retirement. Archive failures propagate while preserving the claim. Existing
  commands lacking reservation data keep their existing ack path. By-ID ack checks
  command/project/instance/config/package. Recovery reuses immutable per-ID history.
  A changed current Recovery journal configuration can conservatively reject
  historical lookup; this does not become a fresh current grant.
- New focused final run `task363-reserved-06`: PASS, 31 Full assertions (including
  real existing random-ID Editor Enqueue → claim → ack → retire) + 12 Recovery
  assertions. Eight genuinely concurrent same-ID calls produced one write and
  seven explicit contention refusals. Crash-before-slot, retired slot, busy original
  slot, parameter/budget drift, marker-only/missing/partial/locked attempt, terminal
  ack retirement, invalid current config with intact historical ack, and archive
  failure preserving claim are covered. Build: 0 warnings / 0 errors.
- Original failures retained: run 01 omitted mandatory Full budget (API fixed to
  require it); 02 refusal fixture did not catch InvalidDataException (test catch
  corrected); 03 ordinary/extended Windows path comparison falsely rejected first
  admission (compare filename within already validated directory). Run 04 passed.
  Run 05 added old lifecycle controls and exposed two existing adjacent failures;
  old oracles were not changed or removed. They are now separately recorded below.
- Existing `focused-lifecycle`: current and isolated HEAD both 7/9, with the same
  `terminal_index_recovery_matrix` and `post_launch_missing_result_fails_closed`
  failing because strict V1 ExternalServiceStatus parsing sees V3 field `command`.
  The other seven existing controls, including fixed claim/ack crash recovery and
  lifecycle ordering/conflict/write-failure cases, pass. No status protocol repair.
- Existing `focused-task189-observation-recovery`: current and isolated HEAD both
  pass 31 observation controls, then fail `formal_base_observation_invalid` in
  historical-config fixture StartProducer → ReadProducer before ordinary-worker
  roundtrip. This is an actual baseline reproduction, not a source-only inference.
  No claim that the complete old Recovery suite passes.
- HEAD baseline: complete tracked package archive plus four required tracked docs,
  781 files hashed individually. Only baseline runner differs from HEAD: one
  ValidateSet entry exposes already existing `focused-lifecycle`; product code,
  manifests, lockfiles, Program and old test oracles are unchanged. Archive SHA-256
  `cf0326022648a895774dd07e379662c950c7b4ad4e2c01ea7b8e726c901c0bc0`.
  `baseline-comparison.json` binds the exact baseline commit and matching errors.
  Initial baseline preparation omitted tracked docs/schema and a parallel baseline
  cache lock timed out; raw logs retained. These are preparation/orchestration
  failures, not product outcomes. Final baseline checks were serialized.
- All SDK calls used the shared controlled runner. Completed runner results record
  persistent User/Machine environment `unchanged` and normal cleanup `removed`.
  No real Service/Unity/ZT operation, UI focus/input, installation or publication.
  Existing managed fixtures may launch only their own workers under runner ownership;
  the old Recovery run failed before its ordinary-worker roundtrip.
- Evidence root: `.codex-artifacts/task363-reserved-submission-20261117/` contains
  original build/check logs, runner JSON/stack evidence, final source copies and
  SHA-256 manifest, baseline comparison and retained baseline source/archive.
  Generated fixtures and baseline snapshots remain owned review evidence until
  this task's evidence-retirement policy authorizes their removal; they are not
  active services or runtime registrations. Runner-owned live handles/processes
  are released; reported fixture cleanup is retained in each completed result.
- Parent integration, automatic policy, actual Unity reload/pause/clock evidence,
  production Service/worker terminal qualification, and freshness acceptance are
  not delivered. No exactly-once execution or power-loss guarantee is asserted.

## Next

This reserved-ID submission and historical-observation slice is complete. Next
repository integration needs trustworthy Editor busy/lifecycle reports and actual
authority/time accounting before a parent coordinator can safely use these APIs.
No automatic caller, installation or field attempt is opened by this completion.

## P2 follow-up — persisted reserved claim binding — 2026-11-17

- Independent read-only Verifier returned NEEDS FIX in
  `.codex-artifacts/task363-verifier-20261117/report.md`: a valid same-ID persisted
  claim parameter change could previously be archived/retired by caller identity
  alone. That original report and all previous evidence remain unchanged.
- Planner resumed the same sole Coder under existing development authorization.
  Requested Profile/model remains `resdb.coder.deep` / `gpt-6.1-sol`, reasoning
  inherited; actual dispatch metadata remains unavailable.
- Narrow fix: `RequireReservedClaim` compares the complete actual reread persisted
  claim canonical bytes with caller bytes AND the immutable reserved request record.
  Publish checks before any prior-ack retirement or ack publication; archive now
  receives and validates the actual persisted claim; RetireClaim checks before ack
  retirement/deletion. CompleteClaim delegates through these protected paths.
  Commands with neither reservation file keep their previous legacy semantics.
- Actual managed controls inject valid canonical same-ID changes to stop budget
  (30000 → 30001), created UTC and command (`full_rebuild_v2` → `full_rebuild_v1`).
  Each rejects PublishClaimAck / CompleteClaim using the original caller, rejects a
  caller carrying the changed request, leaves the original contradictory claim
  untouched and creates no historical ack or change to the existing fixed ack.
  After a legitimate terminal ack, the same mutation also rejects RetireClaim and
  republish, preserving both fixed and historical terminal bytes and the claim.
  Restoring only test-owned injected bytes permits normal repeated publish/retire.
- Executed existing env-isolated runner, selector
  `focused-reserved-command-submission`, run `task363-claim-drift-fix-01`, budget
  300 seconds: PASS, 70 Full + 12 Recovery assertions (82 total, original 43 retained).
  All three injected-field controls print PASS. Build: 0 warnings / 0 errors.
  This is executed negative-path evidence, not a source-only inferred repro.
- Changed product source: ExternalControlAdapter.cs only. Existing focused test
  file extended without removing earlier oracles. No old status protocol/oracle
  repair, baseline rerun, live Unity/ZT/Service/worker, UI/focus, install or publish.
- New immutable follow-up evidence:
  `.codex-artifacts/task363-fix-claim-drift-20261117/`, including raw log, original
  runner result, final source copies, delta and SHA-256 manifests. Runner result
  records persistent User/Machine environment unchanged and fixture cleanup removed.
  New retained evidence has the same review ownership/retirement policy as above;
  no additional live resource or persistent registration is introduced.
- Coder follow-up verdict: PASS / awaiting original Verifier's focused read-only
  recheck. Existing baseline-matched adjacent failures remain disclosed unchanged.
  Coder stops writing after this follow-up seal; no broader audit is requested.

## Final independent recheck

Verdict: **PASS; original P2 closed**. All nine repaired snapshot hashes matched
before and after the independent managed check. Full 70 + Recovery 12 assertions
(82 total, including the original 43) passed, with zero build warnings/errors.
The actual budget/created-time/command drift injections were rejected across the
publish/complete/retire paths while preserving claim and fixed/historical ack bytes.
Normal repeated terminal handling and concurrent same-ID admission also passed.

The shared runner recorded persistent User/Machine environment unchanged and
normal cleanup removed. Requested Verifier profile/model was
`resdb.verifier.deep` / `gpt-6.1-sol`, reasoning inherited; actual dispatch metadata
unavailable. Verifier made no source/task/config/old-evidence changes. Original
NEEDS FIX and all earlier failures remain retained for their original snapshots.

Existing HEAD-matched lifecycle and historical-config Recovery failures remain
open adjacent limitations; the full adjacent suites are not reported as passing.
Historical terminal evidence remains separate from current freshness, and actual
Unity/production acceptance, parent integration and automatic maintenance remain
outside this result. Focused review is closed without further expansion.

[Independent recheck](../../.codex-artifacts/task363-recheck-20261117/report.md)
and [evidence hashes](../../.codex-artifacts/task363-recheck-20261117/evidence-hashes.json).
