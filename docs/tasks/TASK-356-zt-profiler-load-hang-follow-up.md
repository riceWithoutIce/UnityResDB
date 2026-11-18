# TASK-356: ZT Profiler saved-file load hang follow-up

## Disposition

`RECORDED_NON_BLOCKING / ROOT_CAUSE_DEFERRED` — 2026-11-17.

The user explicitly decided to force-end the unresponsive ZT Unity process, retain
this incident as a record, and investigate further only if a subsequent hang occurs.
**This Profiler-analysis hang is not a current ResDB work blocker.** No product fix,
replay, new recording or isolated reproduction is required to close this slice.

## Observed incident

During analysis of a saved 210-second Editor CPU recording, one
`ProfilerDriver.LoadProfile(input, false)` call was submitted to ZT Unity
2022.3.47f1. The tool returned an unexplained failure after about 30 seconds, while
the native call continued and the Editor remained unresponsive. The recording was
765,811,891 bytes. No second load was submitted.

Two normal native minidumps at 14:11:29 and 14:14:39 +08:00 locate main thread
43048 in Unity's native `LoadProfile → LoadFromFile → frame deserialization →
ProfilerFrameData destruction → allocator deallocation` path. A separate five-second
sample records 5.046875 CPU seconds on that thread. The deserializer is the same
between dumps; the frame objects being released differ. The original call had not
returned to the task's inventory or finally cleanup at those sample times.

This supports sustained CPU work inside the Unity Profiler loading path. It does
not establish infinite looping, recording corruption, an allocator defect or OS
memory exhaustion. It does not establish a ResDB product-code defect. The user
recalls a previous similar hang during sampling; that is a recurrence lead, not a
verified instance of the same native mechanism.

The earlier 4.591-second heartbeat interval was not read from the recording and
remains unexplained. The older 7.777-second callback interval and its freshness
consequences are separate findings under TASK-354. Marking this Profiler hang
non-blocking does not establish fresh state or clear an observation gap.

## Authorized closeout

On explicit user authorization, only the hung ZT Unity PID 48544 was force-ended
at approximately 14:23 +08:00 after checking executable, project command line and
process creation time. Subsequent independent process and CIM checks confirm it
absent. All five other Unity processes present before termination were retained.
No Unity restart, Service stop/restart, Full, Recovery, package/config/resource
change or foreground takeover was performed.

The immediate post-termination CIM query briefly still listed the target; its
original result is preserved, followed by termination-confirmed.json. No second
termination was issued. Because the process was force-ended, the task's finally
completion and Profiler history restoration were never verified; termination is
not recorded as successful graceful cleanup. Unsaved Editor state preservation is
not claimed.

TASK-351/353 Goods Full baseline conclusions remain unchanged. This incident is
recorded as a diagnostic-tool follow-up and does not block the main work. Any
later live test begins with fresh target admission; this decision does not itself
start another Full or Recovery.

## Recurrence handling

If another hang occurs, retain the exact Unity version, stage (record/load/clear),
input identity and a bounded native-stack/CPU sample before deciding next action.
Compare its stack with this incident before claiming a shared cause. Prefer an
isolated environment for saved-recording replay; do not use the ZT working Editor
for another replay as part of this deferred item.

## Evidence

- [Native diagnosis and both minidumps](../../.codex-artifacts/zt-load-hang-diagnosis-20261117-1406/Result.md).
- [Native stack comparison](../../.codex-artifacts/zt-load-hang-diagnosis-20261117-1406/Native-Stack-Findings.md).
- [Termination confirmation](../../.codex-artifacts/zt-load-hang-diagnosis-20261117-1406/termination-confirmed.json).
- [Original load attempt](../../.codex-artifacts/zt-heartbeat-gap-analysis-20261117-043846/Result.md).
- [Additional authorized three-minute observation](../../.codex-artifacts/zt-heartbeat-gap-analysis-20261117-043846/Extra-Wait-Result.md).
