# TASK-170: Frame reuse cold Full Rebuild acceptance

Date: 2026-10-26
Status: CLOSED — BUDGET-CANCELLED RUN; FULL REBUILD ACCEPTANCE NOT PASSED

## Target and intent

Target Unity project: `F:\work\ZT\Client`.
Unity version: 2022.3.47f1.
The acceptance run is a cold Full Rebuild with no old result reuse. The
observation budget is 1200 seconds. 600 seconds remains the final optimization
target, not the preparation budget for this run.

## Prepared candidate

The candidate is the TASK-168 frame reuse implementation reviewed by TASK-169.
Source and production build hashes are sealed in
`.codex-artifacts/task169-frame-reuse-full-rebuild/source-inventory.json` and
`production-build-inventory.json`. The preparation admission is
`.codex-artifacts/task169-frame-reuse-full-rebuild/admission.json`.

The target project exists and the read-only process check found no Unity process
whose command line targets it at preparation time. This is only a readiness
observation; it is not authorization to install or launch.

## Required run controls

Before installation, obtain a fresh confirmation that the target Unity is
closed and will remain closed during installation. Install the reviewed
candidate once, run ValidateOnly and readiness checks, then use the authorized
human-started launcher. Start exactly one Full Rebuild, with no Retry,
re-arm, extension or external process termination. Preserve terminal lifecycle,
progress, publication and failure evidence. Stop at first failure or budget
expiry and close Unity normally before sealing output.

Acceptance must distinguish:

- complete cold rebuild and publication;
- elapsed wall time and progress;
- lifecycle/cleanup state;
- actual project functional result;
- performance against the 1200-second observation budget and the 600-second
  final target.

Do not infer Full Rebuild speed from TASK-168 generated allocations. If the run
fails or times out, preserve the failure and do not retry without a new
authorization. No commit, push, delivery claim or production retention is
implied by this preparation.

## Current gate

Prepared only. Installation, Unity launch and Full Rebuild require separate
explicit authorization and current target-Unity closed-state confirmation.

## Install attempt first stop — 2026-10-26

The one authorized candidate installation stopped before any target write. The
new runtime manifest listed 244 paths but violated the installer’s ordinal
path-order contract in 36 positions; the first mismatch was
`licenses/dotnet-runtime-THIRD-PARTY-NOTICES.txt` followed by
`licenses/Microsoft.Data.Sqlite-LICENSE.txt`. The installer exited at manifest
validation before staging or activation.

Read-only post-check: Packages/manifest.json, packages-lock.json,
active-runtime.json, Start-UnityResDBMcp.ps1 and UnityResDBSettings.json all
match the pre-install hashes. No target Unity process is running. No Unity,
ValidateOnly, Readiness or Full Rebuild operation ran.

The candidate release directory and failed manifest remain preserved. A new
authorization is required for the narrow administrative correction: regenerate
only the candidate runtime manifest with true ordinal ordering, revalidate its
release hash, then run the single installer again. No production source or old
release changes are needed.

## Current authorized run state — 2026-10-26

The user authorized the candidate installation and one cold Full Rebuild acceptance run. The target Unity was confirmed closed for installation and remains unstarted. The sorted-repair installation and ValidateOnly passed once; no second installation or ValidateOnly was performed. The authoritative installation receipt is `install-sort-repair-b/installation-result.json`.

A read-only distribution verification passed against `dist/0.3.0-preview.1-task170-frame-reuse-20261026/runtime/win-x64`; its receipt is `install-sort-repair-b/distribution-verify.json`. It verified the x64 SQLite native library, sidecar/runtime contents, licenses, dependency locks, provider reflection and sidecar `version`, `--help`, and `native-info` checks. The first invocation used a nonexistent path and stopped at the script entry; this is preserved in the receipt and is not a candidate-content failure.

The next gate is the one-use TASK-170 launcher. It must bind the current installed runtime, source digest, target project and Unity process. After launch, wait for human confirmation of clean compilation and Service ready before Readiness, observer setup, and one manual Full Rebuild. The observation budget is 1200 seconds; 600 seconds remains the final optimization target. No retry, extension, re-arm, or Unity force-termination is allowed.

### Launch gate — 2026-10-26

The one-use TASK-170 launcher successfully started the exact target project with Unity PID 131508. Receipt: `launcher-invocation.json`; source digest `2bd020683b5acdf63b7da5dffafff746457713b418fbd02371dd89f60bcbc139`; active runtime `releases/task170-frame-reuse-20261026/win-x64`; active manifest `1cc8d35d68da444695d9aedb4652b867daa629cc2a5af17ec67754986a30683d`. No target Unity process existed before launch and no external process was terminated.

Three launcher-only compatibility stops occurred before the successful launch and are preserved as `launcher-failure-a.json`, `launcher-failure-b.json`, and `launcher-failure-c.json`; none started Unity. The consumed placeholder is preserved as `launcher-attempt-failed-c.json`. The successful launch uses `launcher-attempt-b.json` and the final invocation receipt.

The run is now waiting for human confirmation that the Unity Console is clean and the Service is ready. Readiness, observer setup and the single manual cold Full Rebuild have not run.

### Human confirmation, Readiness and observer — 2026-10-26

The human confirmed clean compilation and Service ready. Readiness ran once under PowerShell 7.6.5 and exited 0. The serialized `readiness.json` is authoritative (the OrderedDictionary console projection displayed nulls only). Unity PID 131508 and candidate Service PID 69404 matched process start identities; project/instance/config and profile bindings matched; protected installed files and active manifest remained unchanged; claims and requests were empty. The read-only pipe status succeeded with no generation (`active_generation_missing`), as expected before the cold rebuild; query availability is not claimed.

The single observer was armed under PowerShell 7.6.5, PID 70032, using the new TASK-170 bindings. Evidence: `observer-process.json`, `observer-armed.json`, stdout/stderr logs and `observer-preparation.json`. It waits for one human `full_rebuild_v2` claim with stop budget 1200000 ms. It samples every 30 seconds, at most 48 samples, and observes lifecycle/ack/claim removal and Worker exit. No control mutation or automatic build start occurred. The final optimization target remains 600000 ms.

### Single cold Full Rebuild terminal — 2026-10-26

Command `445272f4-0155-4e4d-9fdf-285bee60b48e`, Worker PID 111372, one successful launch, no retry. The human-started command carried the approved 1200000 ms budget. Authoritative result: `cancelled`, `stop_budget_expired`, initiating stage `parsing_provider`, published=false; active generation was empty before and after. No candidate validation or publication phase was entered. No parser syntax error or memory-pressure stop is asserted by this result.

Result elapsed = 1201.230 seconds; Worker phase total = 1201.3129272 seconds; claim-to-terminal lifecycle wall time = 1208 seconds (timestamps have whole-second precision). These are different timing boundaries; the 1223.3-second final observer sample is observation time, not build duration. Initial manifest phase = 55.2306136 seconds; candidate_build partial = 1146.0017264 seconds. Do not add nested preparation/provider/bridge diagnostics as wall time.

Terminal result counters: 92870 / 133989 processed (69.3117%), 92870 identities, 7382423 facts. These are partial counters from a cancelled run, not complete-index acceptance. Live progress was 61823 (46.14%) from the 490.5-second sample through the last pre-deadline sample at 1193.0 seconds; the terminal count changed during cancellation and must not be interpreted as steady throughput or proof of successfully published assets.

The lifecycle, result, Worker timing, candidate diagnostics, startup-prefix diagnostics, handoff, status and ack were copied into `terminal-evidence/`. SHA-256 bindings among result/lifecycle/timing and ack/lifecycle were verified. `terminal-snapshot.json` records integrity PASS, Worker absent, observer absent, claim absent; observer-completion reports closure_observed=true after 41 samples. The 600-second final performance target and completion within the 1200-second observation budget were not achieved. No Full Rebuild speedup claim is supported.

Final evidence sealing is waiting for the human to close target Unity normally, as required by this execution card. Other Unity projects remain untouched. No commit/push or further build is authorized by this terminal observation.

### Final human-close and evidence sealing — 2026-10-26

The human confirmed normal target-Unity shutdown. Live verification found no target Unity, Service, Worker or observer. Editor session metadata records `closing`; Service owner lease and Service status record `stopped`. No command claim or pending request remains. Other Unity projects are present and were not modified or terminated.

The close-time Service owner PID is 114620, while the run-time Service owner was PID 69404. Both observations are retained separately; this does not establish a second rebuild, and the one-Worker lifecycle remains the authoritative launch-count evidence. The reason for this Service owner transition is not investigated by the sealing operation.

`Seal-TASK170.ps1` verifies the nine terminal-copy hashes, captures close-time metadata, obtains exclusive read handles and hashes the complete evidence tree. The final receipt is `final-seal.json` with its detached digest `final-seal.sha256`. Earlier pending-close receipts and preparation/failed-launch receipts remain historical evidence and are not overwritten. The final receipt records evidence integrity separately from cold-rebuild/performance acceptance.

Final operational outcome: one bounded cold Full Rebuild was cancelled at its 1200-second budget; result elapsed 1201.230 seconds; no generation published; cleanup closed. Full Rebuild acceptance and both the 1200-second completion expectation and the 600-second optimization target remain unachieved. No retry, new Unity launch, source change, commit or push occurred during sealing. Analysis of the prolonged live-progress plateau and terminal-counter discontinuity remains subsequent read-only work.
