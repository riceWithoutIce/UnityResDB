# TASK-305: Cross-runtime mutation clock repair

## Objective and authority

Continue the authorized TASK-304 diagnosis and direct local regression repair.
TASK-304 attempt D remains STOPPED: two successful baseline queries, zero
Material mutations, bridge exited, original Base and protected bytes retained.
Its Service gap is latched; no future attempt may reuse it as a fresh baseline.

Scope: the mutation journal clock, adapter timestamp, Service consumed-window
recency, legacy epoch retirement, focused controls and an offline local candidate.
Local compilation, debugging, packaging and proportionate review are autonomous.
No installation, Unity/MCP operation, recovery, Full, real resource write,
external publication, deletion or new live attempt is included.

## Execution profiles

Execution mode: subagent. Planner is the disclosed sole repair writer continuing
the local diagnosis; resdb.verifier.deep (`task303_review`) performs a separate
read-only focused review. Native Planner model/reasoning is inherited. This is
an in-scope role adjustment, not an additional approval gate.

## Root cause and required behavior

Unity 2022.3.62f3 Mono Stopwatch ticks are process-relative on this Windows host;
.NET 10 Stopwatch uses raw QPC ticks. Equal frequencies do not imply equal
origins. Attempt D's Service rejected the armed window about 69 milliseconds
after opening, with heartbeat age under five seconds. Increasing the wait or
ordinary heartbeat threshold cannot repair this mismatch.

Use shared raw Windows QPC for every mutation wire timestamp and duration check.
Keep ordinary local Stopwatch heartbeats/lock timers, the five-second fence,
30-second maximum, single-use identity and callback requirements unchanged.
Window/admission/action protocol v2 rejects v1 clock records for execution.
Do not migrate or reinterpret v1 ticks. At producer replacement only, retain the
recognized bound canonical v1 epoch and its original bytes; persist a digest-bound
retirement receipt before creating an empty starting epoch. Unknown/corrupt
protocol state remains fail closed. New epoch creation does not prove freshness.

## Verification and ownership

Artifacts: `.codex-artifacts/task305-mutation-clock/`; TASK-305 owns its local
build, fixtures and candidate until supersession. Earlier clock diagnosis/build
files under TASK-304 attempt D are local diagnostics, not additional live calls.
Retain all stopped evidence and existing candidates. No foreign process cleanup.

Required: compile complete Editor against Unity references; compile Service;
exercise actual helper in Mono and .NET in both directions with native-QPC
bracketing and expired/future checks; run TASK-302/303 focused controls including
v1 read rejection and startup/new-epoch isolation with retained bytes; formal
offline publisher/Verify-Distribution and source closure; narrow independent
review of the clock delta and the legacy upgrade finding.

## Result boundary

See `result.json` and `review-final.md` in the artifact root for final source
hashes and evidence. The initial task305-mutation-clock candidate predates the
legacy-retirement correction and is superseded by task305-mutation-clock-final.
Both remain owned local candidates; neither is installed by this task.

Future field preparation must fork the frozen TASK-304 tools into a new owned
version, require admission-v2 (the original driver accepts only v1), carry the
already verified inspection/constructor corrections, and stop promptly on a
Service gap. Do not silently edit old tools or resume attempt D. A future install
and new recovery/Full/Material attempt require their uncovered external effects
to be explicitly authorized; local preparation does not.
