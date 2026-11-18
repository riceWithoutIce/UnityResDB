# TASK-358: Background Editor read-only admission

## Scope and status

`COMPLETE_FOR_READ_ONLY_SCOPE / PASS_EDITOR_READ_ONLY_GATE` — 2026-11-17.

The user normally keeps ZT in the background while working elsewhere. Following
TASK-357, this slice implements and verifies an admission workflow that permits
bounded read-only checks when cached MCP readiness is stale but a current public
Editor probe succeeds. No focus takeover, cache patch or third-party upgrade is
needed. This is not a second TASK-351 Full or an observation Recovery.

## Implementation

- [Workflow](../workflows/editor-readiness/README.md) defines fresh identity binding,
  one cached status, one nonce-bound current probe, exact budgets and first-error rules.
- [probe.cs.txt](../workflows/editor-readiness/probe.cs.txt) is a non-imported public
  read-only execute_code body with process identity, current flags/time and nonce.
- [evaluate.py](../workflows/editor-readiness/evaluate.py) classifies validated normalized
  evidence with strict types, target/version/path/PID/nonce checks and time bounds.
  It never writes, calls Unity or controls processes.
- [finalize_probe.py](../workflows/editor-readiness/finalize_probe.py) seals the response
  and evaluates immediately in the caller's same orchestration, without a model yield.
- [test_evaluate.py](../workflows/editor-readiness/test_evaluate.py) contains nine focused
  test groups covering foreground/background, stale/fresh, busy/unknown, identity and
  replay/time failures, missing input and the invariant that no mutation is authorized.

Every output has mutationAdmission=false and resdbFreshness=not_evaluated. A successful
Editor layer does not establish Service readiness, scope or freshness. Old STOP attempts
are not reclassified. Raw responses retain their stale_status flag.

Unity test-framework 1.4.6 exposes the relevant global test-active getter only internally;
Unity/MCP also has no public domain-reload-pending getter. Current tests/reload safeguards
therefore remain explicit unresolved mutation checks. No reflection, private invocation
or callback is introduced to fill them. OS Responding is supplementary only.

## Field envelope

Use a new evidence root and exact current ZT identity. Instances/pin/project/state/probe
budgets are one each, zero retries. Probe response limit is 5 seconds, normalized packet
must be evaluated within 10 seconds of completion. Log actual elapsed time and probe
source hash; caller must validate original successful envelopes and OS creation identity.

Only a PASS_EDITOR_READ_ONLY_GATE permits continuing with one formal resdb_status and
bounded file/process inspection of actual package/runtime/service/profile/scope/current
generation/pending-work state. Preserve raw originals and hashes. A stale-only response
is the fallback subject; any other blocker, error, mismatch, missing field or exceeded
budget stops. No query, protected-resource full hash sweep or long polling is needed
for this read-only slice.

No Full, Recovery, Profiler, refresh/reconnect, process restart, package/config/asset
change or desktop input is authorized by this helper. It does not promise continuous
responsiveness or resolve the original observation gap. Completion is the reviewed
workflow and one bounded current-environment read-only result, including an honest STOP
if the target is genuinely unavailable.

## Local verification

Bundled Python, `-B -m unittest -v test_evaluate.py`: 9/9 focused groups pass. This is
offline classifier evidence, not Unity behavior or real Full acceptance.
An independent focused review found no material issue in the stale-only decision,
strict busy/unknown checks, identity/nonce/time guards or fixed mutation=false result.
[Local verification and source pins](../../.codex-artifacts/task358-background-readonly-admission-20261117/local-verification.json)
bind that result to the five workflow files, including the caller finalizer.

## Editor field result

The [atomic caller check](../../.codex-artifacts/task358-atomic-probe-20261117T081757/Result.md)
passes PASS_EDITOR_READ_ONLY_GATE: exact ZT identity/PID, each Unity call once, nonce
echoed, current public busy flags false. Probe/caller elapsed 3162.0908 ms; evaluation
669 ms after completion. Cached state remains sequence 3 with stale as its sole blocker.
No mutations or continuous freshness are accepted. Focus was not changed; the real
probe reported active=true, so actual background-state field acceptance is not claimed.

Earlier caller failures remain STOP: field-chat duplicate-list/sealing/unsupported
orchestration errors, then root evaluation delayed 23909 ms by a model-round boundary.
The finalizer fixes that local orchestration defect; no failing Unity call was retried
and neither failed attempt advanced to formal status. See the atomic report for both
original evidence roots and the narrow limits of each attempt.

## Formal ResDB status continuation

One separately bounded formal resdb_status call succeeded after the Editor layer
passed. It reports available=true, publication_state=published, stored generation
`80bac032-cf3e-45ed-ad4c-89cae481987d`, Goods scope, Material/Animation and 41/41
coverage. These are existing stored Base facts, not a new Full result or source-to-DB
freshness proof. Formal freshness currently reports unavailable/baseline_required,
with new producer/queue/session identities; it must not be described as the historical
observation_gap sample or used to auto-select a Recovery.

[Raw status and local continuation evidence](../../.codex-artifacts/task358-continuation-20261117-162000/01-resdb-status.json)
are separately bound observations. Current package/runtime/process files were inspected
with no writes; this slice does not establish a complete mutation admission or all
pending-work/Service ownership criteria. Historical recovery request files are not
proof of current pending requests. No query, Full or Recovery was submitted.
[Continuation report](../../.codex-artifacts/task358-continuation-20261117-162000/Result.md)
records TASK-319 package/runtime bindings and a later current Service status of idle,
no command/worker, with owner and pending request/claim verification still unknown.
An observing producer file is not itself a fresh query proof.

The workflow and bounded read-only goal are complete. Any future Full for the current
baseline_required state needs its own complete admission, protection and explicit scope;
the already consumed TASK-351 one-Full authorization is not reused.
