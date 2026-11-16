# TASK-250: Proposed single successor live attempt

## Status

STOP_BEFORE_SNAPSHOT. The user explicitly authorized this single
TASK-250 attempt on 2026-11-09 and confirmed the requested reopening Ready.
Local frozen-pin verification passed. The first snapshot launch failed because
the frozen absolute PowerShell executable does not exist. No target snapshot,
staging, owner/helper launch or protocol call occurred. No retry was performed.
See `.codex-artifacts/task250-coordinator-stop/report.md`.
TASK-245's single attempt remains consumed. TASK-249 preparation is not live acceptance.
Historical number search on 2026-11-09 found no prior TASK-250 card, only 249's
forward references.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Reasoning: inherit main session at dispatch, no override
- Parent: TASK-249 reviewed owner preparation; live authority must be obtained.

## Proposed scope

One USER-operated reopening of currently closed `ResdbTest_0` with Unity
2022.3.62f3, one fresh sealed reopened snapshot and independent admission, one
Recovery, one Full120, one bridge connection and exactly four calls in the frozen
248 driver: status before Recovery; old Material after recovered proof
(`require_fresh=false`); status and fresh Animation after new published-generation
proof (Animation `require_fresh=true`). Overall window <=1200s from
staging (observer/caller monotonic deadline governs; preparation/reopen must not
be used to resume a stopped attempt). No install, Retry Service, additional
restart, retry, reconnect or remedial target action. First anomaly STOP, withdraw
UI and close only owned helpers. No force-close Unity or Service.

## Exact paths and launch

Repository root is `G:/RiceProgram/UnityResDB-clean`. Reuse frozen
`.codex-artifacts/task248-guard-candidate-wiring` directly. New evidence root must
be its previously unoccupied direct child `live-attempt-250`; fixed snapshot
locations are its `snapshots/task248/{reopened,recovered,postfull,final}`. These
locations have not been opened or target-captured in TASK-249. Any occupied
required field location means STOP, not deletion or alternate attempt naming.

After explicit new live authorization and the one user reopening, coordinator
runs the following once, preserving each complete response and closing owned
processes. No step below has run during TASK-249:

```powershell
$wire250='G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task248-guard-candidate-wiring'
$owner250='G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task249-live-owner-preparation'
$root250=Join-Path $wire250 'live-attempt-250'
$python250='D:/python/python.exe'
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File (Join-Path $wire250 'snapshot248.ps1') -Stage reopened
# Stop on nonzero exit; never continue/retry after a failed preceding step.
$seal250=(Get-FileHash -LiteralPath (Join-Path $wire250 'snapshots/task248/reopened/baseline.json') -Algorithm SHA256).Hash.ToLowerInvariant()
& $python250 (Join-Path $wire250 'launch248.py') prepare --snapshot (Join-Path $wire250 'snapshots/task248/reopened/baseline.json') --snapshot-sha256 $seal250 --output-root $root250
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File (Join-Path $wire250 'admit248.ps1') -AttemptRoot $root250
# Owner start must be within 15s of successful matching admission.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File (Join-Path $owner250 'owner.ps1') -AttemptRoot $root250 -Python $python250
```

Each command is a separate bounded coordinator operation; check its exit code
before advancing. Do not paste the block unattended: PowerShell external-command
nonzero exits do not automatically throw. Keep the actual owner operation active
while a second retained coordinator channel handles user interaction. Before
Recovery/Full UI, use the exact currently printed action/nonce:

```powershell
D:/python/python.exe G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task249-live-owner-preparation/binding.py recheck --root G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task248-guard-candidate-wiring/live-attempt-250 --action recovery --nonce '<current ACTION_READY nonce>'
# Full uses --action full and its different current nonce.
```

Only immediate `INTERACTION_READY_NOW` plus a still-active bounded owner/caller
permits one corresponding user click. Owner retains active wait handles, continues
STOP monitoring every 50ms and withdraws the prompt on exit. No old READY,
synthetic receipt, CLI check-* invocation or already-consumed prompt may authorize
another action. Full must use the existing 120-second setting, not a retry action.
User click assistance is part of the authorized interaction, not renewed scope
approval. If user cannot act before readiness/deadline expires, STOP.

Cancellation: create `owner-cancel.json` in the attempt evidence root. Keep owner
alive through its finally/closure receipt. Owner records first failure separately
from signal/stream/force-close errors; original .NET child handles remain owned
through exit and 2s bounded stream drain. Driver owns/closes its original bridge;
forced driver release is explicitly unresolved, never silently counted as PASS.
No PID search or broad kill, no orphan is accepted as successful closure.

## Evidence limits and STOP

Maintain publication lock 250ms, heartbeat/staleness five-second constraints,
observer nonce/readiness <=1s, recovered epoch receipt and sealed phase proof
requirements. TASK-248's exact pinned guard candidate and dependencies must match;
never rebuild pins to bypass drift. Snapshot/proof phases are owner sequencing,
not hand-created synthetic gates. Diagnostic sequence completion is only tool
sequence evidence; no product freshness, real performance, device, release or
freshness eligibility claim follows from it alone. Preserve complete responses,
primary STOP, all secondary cleanup and original child/stream closure receipts.
A missing receipt, unconfirmed bridge release, abnormal helper exit, timeout,
configuration/pin drift or admission mismatch is STOP. No attempt resumption.

## Acceptance

STOP: first coordinator launch anomaly; no live acceptance result. This attempt
is closed and cannot be resumed. No Recovery or Full instruction was issued.


Scoped owner hardening before re-review: complete canonical config equality is
required before any product helper starts, including executable, target, identity,
paths, epochs, templates and all inherited members. Owner-pins now binds that fix.
If bridge_release_unconfirmed occurs, the parent coordinator must report STOP and
the unresolved release to the user within 30s of receiving the receipt, retain
ownership/evidence and escalate for minimal new scope; no automatic process search,
shutdown, retry/reconnect, new attempt or background cleanup. Maintainer preserves
the failed evidence until release resolution is evidenced. This is not bridge
closure proof from the fake checks.
