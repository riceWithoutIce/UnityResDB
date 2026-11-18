# TASK-359: ZT current-epoch Goods Full

Status: `CLOSED / PASS_STORED_GOODS_FULL_AND_CLOSURE / FRESHNESS_NOT_RESTORED` — 2026-11-17.

## Goal and boundary

Prepare one new normal Goods Full to establish a baseline for the current observation
epoch, then assess one bounded fresh read. TASK-351 already passed its stored Full
baseline; it is closed and its one submission is not repeated under the old envelope.
The user confirmed the new envelope via `ok 继续`, then confirmed no tests/reload/busy
activity and one manual Full submission. This one operation is now consumed and closed.
Full=1, Recovery=0, no retry or stored fallback.

[New authorized attempt](../../.codex-artifacts/task359-zt-goods-full-20261117-164634/Result.md)
passed stored Goods Full and closure: Worker4579ms/~85.8MiB, claim→completion~6s
(seconds timestamps), manifest101, supported41/41, published generation
`a3affc90-6871-4925-962a-4571d7ec7eca`. Same resident Service idle, Worker exited,
slots/locks/formal staging clear,767 protected hashes unchanged. Formal status matches.
One fresh Material query was rejected with freshness_required; current state is
unavailable/observation_gap, so the current-epoch fresh baseline goal did not pass.
First gap latch preceded claim by~9.916s; callback-entry interval10229ms/resumedtick26ms,
without proven root cause. No Recovery/rerun/Profiler. Full occurred after the original
600s observer window; durable terminal records prove result, no running-phase trace.
Original observer timeout/caller failures retained; saved-only sealing/date comparison
fixes did not repeat live calls or the collector. No further Full authorization remains.

ZT can remain in the background. No desktop input/focus change, Profiler, package/config
change, private request-file write, process restart or automatic Recovery is part of this
preparation. The deferred Profiler hang remains non-blocking.

## Saved preparation

[Result and evidence](../../.codex-artifacts/task359-zt-full-preparation-20261117-163542/Result.md).
At 16:36 Asia/Shanghai the formal Service owner PID 47328/start ticks/executable match
the selected installed TASK-319 runtime, `--formal-base` and exact ZT project. Service
status is idle, no command, no worker phase or last error, not paused/dirty. Current
request/claim directories are empty, no child Worker exists, and both Worker locks can
be opened exclusively for read and released. These are bounded file/process observations.

Current active profile is `formal_base/v1`, activation epoch 1 and configuration SHA
`ed85f7627aac8fd938415ed455066a1e4a321f15593b88c4a4fe7d5031fbd307`, matching its
activation ack. Config roots remain Goods only, excludes empty. Active pointer/status
agree on `80bac032-cf3e-45ed-ad4c-89cae481987d`; actual database bytes/hash match.
Protection preparation covers 767 files: all 764 TASK-351 protected paths unchanged,
plus three files for TASK-351's successor generation. Existing historical fast-staging
is inventoried separately and is not deleted or described as current work.

TASK-358's last formal freshness observation is `unavailable / baseline_required`,
with producer `f4ce98e7-bf70-4d98-ab8e-16f31f1c0d63`, queue
`cd0a7c09-7b5a-40f1-82cc-37873b7b703f` and Editor PID 5528. Saved current producer/head
still match those identities. TASK-359 did not repeat an Editor probe or formal status;
neither the old probe nor these files grant current mutation admission.

## Authorized execution envelope

1. The new one-Full operation is authorized; arrange user manual submission. Before the
   click, user confirms no Test Runner execution, play transition, compile/import or
   domain reload is in progress; public probe supplies the currently available busy
   flags. Tests/reload states without a public getter remain manual safeguards, not
   invented false values. The installed normal Full UI has no focus requirement.
2. Use a new execution evidence root. Refresh exact instance/project/version/PID and
   TASK-358 Editor read-only admission once, then one formal status and the current
   owner/pending/profile/scope/protection checks. Retain all original responses. Only
   `baseline_required` with the same Goods/profile/config/epoch identities selects this
   route. A gap, actual busy condition, mismatch or read error stops; do not add Recovery.
3. Refresh/seal the 767-path protection inventory and detect new/deleted scope files;
   preserve retained generations, old fast-staging and previous evidence. Start a bounded
   read-only observer before asking for the click. An observer failure stops collection
   and is recorded separately from the product command's potentially continuing state.
4. User opens Tools → Unity ResDB → Project Control → Index and submits exactly one
   normal Full Rebuild with 300 s / 300000 ms finite stop budget. No automated focus
   takeover, second click, alternate endpoint, private method or control-file write.
5. Bind command/claim/Worker/result/receipt/active/terminal ack and current observation
   epoch. Capture coverage/counts and exposed timings; distinguish overlapping metrics.
   Confirm Worker exit, claim retirement, idle Service, locks and formal staging cleanup.
6. One post-run formal status and one Material search of Goods, limit 1,
   `require_fresh=true`, no pagination/retry. Validate same generation/project/instance/
   config/expected hash and current epoch receipt/watermark. A failed fresh read is
   preserved as such; no silent stored fallback. A successful stored Full may still be
   reported independently if the evidence supports it. Recheck protection after closure.

Success is one complete published Goods baseline with coherent receipt/closure/protection
and one bounded fresh-read result. It does not prove continuous freshness, whole-project
coverage, performance improvement, latest development-source deployment or release
readiness. Any first anomaly is preserved, not retried in this execution attempt.
