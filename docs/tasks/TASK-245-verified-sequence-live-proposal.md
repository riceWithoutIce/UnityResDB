# TASK-245: Verified sequence live proposal

## Current execution result

**STOP / attempt consumed.** The user subsequently explicitly authorized this
card with "同意授权". One fresh snapshot/preparation/admission and one stdio
connection were executed; phase 1 and Recovery readiness passed. Guard sampling
failed with WinError 32 at 2026-11-08T14:48:30.730804Z before Recovery completion
was accepted. First-anomaly STOP was applied, user instruction withdrawn, all
seven owned helper Process objects exited and bridge exited 0. No retry,
reconnect or Full occurred. One of four tool calls completed.

The user's later-received "已点击" reply was captured separately; exact click
time is not established. Current product ack is baseline_required and requires
a future Full; it does not resume this stopped attempt or establish freshness.
Full closeout and evidence pointers:
`.codex-artifacts/task244-sequence-launch-wiring/closeout245.md`.

The original proposal below is retained as the pre-execution contract, not the
current status or a grant for another attempt.

## Status and authority

PROPOSED / NOT EXECUTED. TASK-244 local preparation is the parent. This card
records a possible fresh live attempt; no current authority grants its target
reads, helper/bridge launches or actions. A new explicit live decision is needed
before step 1. Previous TASK-242 and earlier quotas remain exhausted/stopped.
TASK-245 was absent from docs/tasks before this card was created.

Execution mode: subagent; Coder resdb.coder.deep; Verifier
resdb.verifier.deep; reasoning inherit main at dispatch. Live coordination is
owned by the active Planner; the card grants no autonomous human UI action.

## Fixed effects and protected state

Target only `G:/RiceProgram/Test/ResdbTest/ResdbTest_0`, in its existing state.
One fresh attempt, one stdio connection, one Recovery, one Full (120 seconds),
four fixed tool calls: phase 1 resdb_status; phase 2 old Material res_get_base
(require_fresh=false); phase 3 resdb_status and Animation res_get_base
(require_fresh=true). Exact GUID/expected data come from pinned TASK-243 query
templates. Initialize/tools-list are protocol setup, not extra tool calls.
Each RPC is bounded by 30 seconds; aggregate tool-call time <=120 seconds.
Overall action deadline is 1200 seconds from configure; each caller also stops
at that deadline. Collector permits 1200 seconds to see the single request and
35 seconds for its receipt after first visibility; product Recovery's 30-second
contract is unchanged. Final driver observation is 30 seconds, inside the
overall deadline. Capture/admission must finish while the sealed snapshot is
<=60 seconds old. No retry, reconnect, second connection, restart, installation,
Retry Service, Pause/Resume, configuration/profile/resource/scope/package/source
change or target cleanup. Preserve active runtime, current and old Base, all
historical evidence, input files and unrelated dirty state. Snapshot reads and
OS identity checks are part of the proposed fresh admission only.

## Exact preparation entry and owned paths

Use `D:/python/python.exe` and the checked PowerShell host. Run at the repository
root only after new live authority. The following commands are proposed, not run
by TASK-244:

```powershell
$wire245='G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task244-sequence-launch-wiring'
$attempt245=Join-Path $wire245 'live-attempt-245'
$reopened245=Join-Path $wire245 'snapshots/task245/reopened/baseline.json'
& D:/python/python.exe -c "import sys;sys.path.insert(0,r'G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task244-sequence-launch-wiring');import launch244;launch244.verify_pins()"
if($LASTEXITCODE -ne 0){throw 'STOP pin check'}
& (Join-Path $wire245 'snapshot245.ps1') -Stage reopened
& D:/python/python.exe (Join-Path $wire245 'launch244.py') prepare --snapshot $reopened245 --snapshot-sha256 (Get-FileHash -LiteralPath $reopened245 -Algorithm SHA256).Hash.ToLowerInvariant() --output-root $attempt245
if($LASTEXITCODE -ne 0){throw 'STOP preparation'}
& (Join-Path $wire245 'admit245.ps1')
$commands245=Get-Content -Raw (Join-Path $attempt245 'launch-commands.json') | ConvertFrom-Json -AsHashtable
function Invoke-Vector245([string]$Name){$v245=$commands245[$Name]; & $v245[0] $v245[1..($v245.Count-1)];if($LASTEXITCODE -ne 0){throw ('STOP '+$Name)}}
```

Every snapshot stage and the attempt root must be new; occupation means STOP,
not deletion or a renamed retry. Preparation creates evidence-publication.lock
before any helper and emits only pinned absolute Python argv. Config/plan pins
include transitive local helpers, templates and installed-runtime receipt hashes;
independent admission verifies the actual target installation and OS identity.
Observer/caller/collector are TASK-243 originals. Driver and guard are necessary
TASK-244 path adapters retaining TASK-243 protocol/STOP/cleanup semantics.
No legacy classifier or observer is emitted; TASK-243 finish is the sequence
classifier, and reports diagnostic evidence only.

## Helper ownership and active sequence

The active Planner owns the original Process objects for observer, guard,
collector, driver and bounded action callers, their redirected stdout/stderr
files and each wait. Launch manifest vectors verbatim with ProcessStartInfo,
UseShellExecute=false, CreateNoWindow=true and ArgumentList entries (never join
arguments into shell text); retain every original Process object. Driver alone
owns its one original bridge child. No PID lookup or broad process kill is
permitted. Keep this owner alive through the sequence, including UI waits.

1. After admission PASS, start observer and guard, then collector; record helper
   handle identity and owned logs under the new attempt. Start driver exactly
   once with the emitted `driver` vector; invoke `phase1`. Await matching sealed
   phase-1 gate plus phase-1-PASS (one call). Any failure stops the attempt.
2. Invoke `arm-recovery`, then start emitted `wait-recovery` as an actively
   monitored bounded caller. Before prompting, require its newly printed matching
   ACTION_READY nonce plus current matching observer authority_ready/phase/nonce
   and observation age <=1 second. Recheck at the interaction point. Only then
   ask the user for the one Recovery. Stay active; first STOP immediately
   withdraws the request to click. A historical printed READY is never permission.
   Do not replace the active wait with `check-recovery`. Await ACTION_OBSERVED,
   caller exit, new observer epochs and collector RECOVERY_GATE_PASS.
3. Capture and seal independent phase-2 bytes, then execute the generated proof
   and gate commands:
   `& (Join-Path $wire245 'snapshot245.ps1') -Stage recovered -Prior $reopened245`;
   `Invoke-Vector245 'capture-proof2'`; `Invoke-Vector245 'phase2'`.
   Await driver phase-2-PASS (two cumulative calls). Proof is built from sealed
   native bytes, not copied from a tool response or invented from readiness.
4. Invoke `worker_freeze`. Invoke `arm-full`, start and actively monitor
   `wait-full`; require the same newly matched <=1-second ACTION_READY rule
   before asking for exactly one Full with the existing 120-second budget.
   Stay active and immediately withdraw the UI instruction at STOP. Await
   ACTION_OBSERVED and independently observed new publication/one worker request.
5. Within Full's budget capture:
   `& (Join-Path $wire245 'snapshot245.ps1') -Stage postfull -Prior $reopened245`;
   invoke `capture-proof3`, then `phase3`. The proof factory intentionally admits
   only a canonical empty observation journal: head/high watermarks 0, valid
   applied/prepared/fence hash links, matching producer epochs, old parent/new
   generation, active/manifest/database hashes and independently read DB build
   epoch. Nonempty journals or missing/mismatched bytes mean STOP, never synthetic
   replacement. It reconstructs diagnostic expected wire fields; it does not
   claim the product's complete internal freshness validator was independently
   reimplemented. Await exact four-call PASS and normal bridge exit after the
   30-second final observation. Invoke `worker_compare`, then `finish` while
   observer is still active. Retain phase-sequence-PASS and diagnostic gap flags.
6. On success only, publish an exclusive empty JSON object to
   live-observer-diagnostic/stop.json using TASK-243 publication_lock, await
   STOPPED_ON_REQUEST and normal observer exit; guard must then reach COMPLETE.
   Collector and callers must already have exited. Capture final snapshot with
   `-Stage final -Prior $reopened245` and retain protected-state comparison.
   Record all helper/bridge closure evidence. Sequence PASS is not final until
   owned resources are closed.

## First anomaly and closure

At first anomaly, deadline, cancellation or lost readiness: immediately tell
user STOP and withdraw any pending Recovery/Full instruction; publish cooperative
cancel.json/operator-stop.json/observer stop.json exclusively under the attempt
publication lock; retain the initiating error. Do not write over existing STOP
or result evidence. The owner waits up to 10 seconds for each owned helper;
if needed force-close only that original Process object and wait <=5 seconds,
recording forced closure as STOP. Driver's original child has its unchanged
10-second cooperative closure then bounded original-child force closure.
Never target Unity/Service processes. Dispose streams and Process objects in
finally; no helper/connection may outlive the owner. No retry/reconnect and no
resumption after STOP. Software cannot retract a visible prompt or prevent a
late human click; any late action is separate post-STOP evidence, not continuity.

## Evidence limits and retention

TASK-244 preparation and synthetic adapters prove local wiring only. This future
run would establish diagnostic stdio sequence behavior, not registered-AI MCP,
continuous product freshness, contention cause, scale/performance or release
acceptance. Diagnostic sampling gaps exclude freshness. Snapshot/phase proof
checks are conservative and fail closed; no absence is repaired by assumed bytes.
Repository maintainer owns all retained scripts/manifests, synthetic fixtures,
failed iterations and future evidence for regression/preparation. Retire only
when superseded under separately scoped cleanup; no historical cleanup now.
