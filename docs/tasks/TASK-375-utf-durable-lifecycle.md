# TASK-375：UTF 生命周期持久状态与跨进程互斥

Status: `MANAGED_PERSISTENCE_EXCLUSION_VERIFIED / NATIVE_UNITY_RELOAD_UNQUALIFIED / NO_PRODUCT_INTEGRATION`.
Parent: TASK-370 M3. Baseline: TASK-374 repaired managed CLI → EditMode chain, 20/20 independently verified.

## Objective

Replace volatile-only lifecycle ownership with a concrete durable owner/exclusion slice
in new isolated source/evidence roots. Exercise actual filesystem state and operating-system
exclusion across task-owned managed processes, connected to the already compiled actual
UTF admission/terminal/reload/quit hooks. Reload/restart must not silently inherit Idle.

The declared result is managed persistence/exclusion, not native Unity domain reload or
complete project idle. Do not perform another caller-injected policy-only experiment.

## Ownership and effects

Persistent M3 chat `UnityResDB M3 测试生命周期` owns one Coder, frozen-snapshot independent
Verifier and direct in-scope repairs. M0 owns cards/roadmap/summary. Only new
`.codex-artifacts/task375-utf-durable-lifecycle-20261118/` and sibling review/repair roots
may be written. Read prior frozen roots and the verified official UTF 1.1.33 archive;
copy/patch isolated sources and author the minimum persistence implementation and harness.

Use existing offline SDK/runtime only, empty feeds, no new dependency or download.
Real files, locks, contention and reopen checks must be task-local. Task-owned managed
helpers may exit themselves without normal owner disposal to simulate abandonment; this
does not authorize terminating any existing process. Bound child lifetime and identify
every owned child; report a blocked helper rather than broad process killing.

No product/installed UTF/Assets/Packages/ProjectSettings/old evidence/dirty-work changes,
Unity/ZT/MCP/live Service, Recovery/Full, real worker, network, desktop, external process
termination, memory writes or commit/push. PlayMode/remote and native reload behavior
remain out of scope. Never write a real product journal or Service request.

## Required implementation boundaries

- Define and record strict project/instance/config/package/Editor session-process identity,
  coordinator owner, epoch/revision and durable phase. Values supplied by the offline
  harness are explicit fixtures, not proof of a real Editor identity or initial idle.
- Choose a proportionate file/lock transaction implementation autonomously. Prove actual
  single-writer exclusion and durable write-before-admission: no scheduler/test launch or
  maintenance grant can precede the committed matching state. Do not replace the lock or
  storage implementation with a double in qualifying controls.
- Bind the selected implementation to actual API/CLI/managed EditMode hooks. Preserve the
  repaired cleanup behavior and callback-rerun handoff. Persistence errors close admission;
  callbacks from an old epoch cannot overwrite a newer or unknown durable state.
- Reopen/reconstruct after simulated domain/owner loss using real saved bytes. Missing,
  malformed, truncated, mismatched or ambiguous state remains unknown/blocked. A new owner
  must not infer idle from a missing process, an acquired lock, quiet ticks or old idle bytes.
- Reload/quit revokes ongoing authorization durably before a successor may consume it.
  If native reconstruction or actual test-task settlement is unavailable, retain the
  unresolved epoch and blocked state; do not synthesize successful completion.
- Maintenance owner/epoch/deadline and clock identity must be explicit. Expiry, owner loss
  or clock inconsistency revokes permission to continue but must not release exclusion.
  Never admit new tests/new maintenance while an abandoned maintenance writer may exist.
- Real worker/claim/receipt/lock settlement is not implemented here. Any terminal evidence
  used as a fixture must be disclosed and cannot qualify a real orphaned-fence release.
  It is acceptable and required to leave this recovery branch blocked/unqualified.

## Focused verification and closeout

Demonstrate actual child-process contention, interrupted/failed writes, owner abandonment,
reopen of active/finishing/reload/maintenance state, stale identity/revision/epoch callbacks,
expiry/clock contradiction and failure-before-launch. Use the minimum meaningful controls
for these boundaries and the existing twenty regressions where impacted; no unrelated audit.
Explicitly list what is actual official source, actual disk/OS behavior, environment double,
identity/clock fixture or unexecuted path. Do not conflate task-owned subprocess restarts with
real Unity reload, or structural bootstrap with qualified initial idle.

Use controlled SDK wrappers, numbered raw failures/build/run logs, source/patch/compile
manifests, declared seal coverage, input continuity, environment/working-directory restore
and bounded child/process settlement. Freeze Coder before independent fresh-root reproduction.
Repair concrete in-scope defects in new roots and narrowly recheck; stop once required
checks pass and known gaps are explicit. No new full audit after finding closure.

Final verdict may qualify only the proven managed persistence/lock and hook boundaries.
Native Unity/package/reload, PlayMode/remote, trusted initial idle, real maintenance writer
settlement, product protocol consumption, M2/M4 binding, all-entry idle, READY/M5 and ZT
remain unqualified. Return actual changed files/paths, independent findings/closure,
focused results/hashes, resource settlement and the next concrete missing capability.

## Dispatch

M3 thread `01a1ec91-8fb2-7431-8d00-71175c823b83` started the module task. M0 has no
parallel implementation writer. TASK-374 repair and final-review seal files still match
their recorded hashes; all old evidence roots remain protected.

## Implementation checkpoint

The module reports a real DurableLifecycle store integrated with Coordinator, a zero
warning/error build and 22 current controls (the prior twenty plus initial malformed-state
and real owner-contention/loss controls). This is not final acceptance: the remaining
write-before-admission/write-failure, identity/revision/epoch, reopen, interrupted bytes
and expiry/clock controls are still being implemented or mapped explicitly.

Early TASK-375 commands did not all use the required controlled wrapper/environment
snapshots. Their available commands/raw evidence must be retained and the gap disclosed.
Later controlled rounds establish only their own restoration; they cannot retroactively
qualify earlier runs. Final qualification must rely on the final controlled implementation
round plus independent fresh-root reproduction, with no global environment-cleanliness claim.

## Final result

The managed persistence/exclusion slice is accepted after repair and independent review.
The implementation uses real JSON bytes with `Flush(true)` and same-directory atomic
replacement, a real `FileStream(FileShare.None)` OS lock, and actual compiled UTF API,
CLI, EditMode, cleanup and rerun hooks. The final controlled repair run passes 27/27;
the independent repair review and reflection probe close two findings:

- a successor session/owner cannot treat predecessor Idle bytes as compatible;
- a reused integer epoch cannot accept a predecessor callback, because actual hooks carry
  a `session|owner|epoch` token and reject it without changing durable revision/phase.

The final controlled round has zero build warnings/errors, six naturally exiting children,
restored environment/working directory/eleven process variables and zero bounded task-owned
processes. Early non-wrapper attempts remain historical and are not retroactively qualified.

Evidence:

- [Authoritative final evidence index](../../.codex-artifacts/task375-utf-durable-lifecycle-final-review-20261118/REVIEW.md)
- [Repair result](../../.codex-artifacts/task375-utf-durable-lifecycle-repair-20261118/TASK-375-Repair-Result.md)
- [Repair seal](../../.codex-artifacts/task375-utf-durable-lifecycle-repair-20261118/repair-seal.json)
- [Independent repair review](../../.codex-artifacts/task375-utf-durable-lifecycle-repair-review-20261118/REVIEW.md)

Repair result SHA256: `b17d31634c2bb6a84fa85d295e82cf9639a321b5fa6070ad69f7e28d2c166bfc`.
Repair seal SHA256: `33fae532b508c9fd41b3c66a3197bd6e71879c74ec9ea58b79f55615cf58f95b`.
Independent probe SHA256: `ffc45ea5c4abe87827db292da474b0658874cf0ec40f4f01d76cf8d9c7861e4`.
Final review seal SHA256: `a1cefd20e0ed145e2e0beac2ac3fc3213db94a23fc2ea48efb85e3772ba4f81a`.
Final evidence-index seal SHA256: `3cc4d7793700365c35880fb567492c692c06c375ff1209c3d90d9acfe056cfdf`.

Historical initial REVIEW.md retains its two BLOCKER findings; inherited TASK-374 result/
README/stable-result labels are copied historical inputs. Neither is the final TASK-375
verdict. The new final index resolves precedence without modifying old roots and verifies
both sides' 45 compile inputs, seal coverage and 13/13 input continuity from actual bytes.
Module writers and reviewers stopped after final sealing.

This qualifies only the managed persistence/exclusion slice. Native Unity/package/domain
reload reconstruction, trusted Editor initial Idle, PlayMode/remote, real worker/claim/
receipt settlement, product M2/M4 consumption, all-entry idle, M3 overall, READY, M5 and
ZT remain unqualified. Expiry or owner loss revokes permission but does not release an
unsettled writer fence.
