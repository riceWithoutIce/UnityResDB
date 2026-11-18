# Editor read-only readiness workflow

TASK-358, scoped to the ZT workflow after TASK-357. This does not change the third-party
MCP package, a product contract, or ResDB freshness policy. Historical STOPs remain STOPs.

ZT normally stays in the background while the user works elsewhere. Never activate it
or simulate input to make a cached timestamp pass. Focus is recorded, not required.

## Calls and decisions

1. Establish the five formal ResDB tools, a fresh instance list and exact full instance
   pin, public project info/version and current OS PID identity. No guessed old pin.
2. Read editor/state once. Any real error, mismatched identity, unknown/missing safety
   field, non-idle activity or blocker other than stale_status stops. A sole stale_status
   is an observation requiring a current probe, not permission for mutations.
3. Generate a random per-attempt nonce. Submit probe.cs.txt once through execute_code
   with that nonce. Store the full request/response, caller-issued/completed Unix ms
   and monotonic elapsed ms. It uses public getters only: no private reflection, callback,
   cache re-stamping, ForceUpdate, compilation, refresh, Profiler or focus changes.
4. Caller validates the tool envelope (success=true, no non-null error), exact bound
   target, process creation identity, request-body hash and echoed nonce, then constructs
   the normalized packet below and immediately runs evaluate.py. A null error is not a
   failure; malformed/ambiguous transport or compilation/execution failure stops without
   retry. The classifier does not parse arbitrary MCP envelopes or attest their origin.
   Use finalize_probe.py in the same orchestration that receives the probe: write the
   original execute-raw.json, capture completion.json (completedUnixMs/endTick), and run
   the finalizer immediately, without yielding to another model turn. inputs.json holds
   validated target/binding/state, code, invocation nonce/issuedUnixMs and monotonic
   startTick/frequency. A string tool result is parsed locally, never fetched again.
5. Successful output is only PASS_EDITOR_READ_ONLY_GATE. Continue explicitly scoped
   read-only package/runtime/service/scope/generation checks or stored queries, each
   subject to their own identities and first-error boundary. No live freshness proof is
   inferred. The current-probe result expires after 10 seconds; evaluate before this
   expiry and report the sample time. It does not promise continuous availability.

Budget per attempt: instances=1, pin=1, project/info=1, editor/state=1, execute_code=1.
Probe response/elapsed limit 5 seconds, no retries/reconnects. If the transport call
times out, it may still execute; do not enqueue another command. Remaining read-only
ResDB calls and file checks have a separate explicit bounded budget in the field prompt.
There is no polling or long-lived observation loop.

## Normalized packet

`schema`: unity-editor-readonly-admission/v1.

- `target`: instanceId (fresh full Name@hash), projectRoot (absolute), unityVersion,
  processId (positive integer, confirmed against executable/project/creation identity).
- `binding`: instanceId from successful exact pin; projectRoot and unityVersion from
  the public project/info result. Preserve raw binding evidence beside the packet.
- `state`: the unmodified data object from editor/state, after validated unwrapping.
- `probe`: the unmodified successful return object from probe.cs.txt.
- `invocation`: nonce, success boolean, issuedUnixMs, completedUnixMs, elapsedMs.
  The first two times are host Unix milliseconds around the call; elapsedMs is monotonic.

Run `python evaluate.py packet.json` while the probe is current. Exit 0 means the
**Editor read-only layer only** passed. Exit 1 means STOP; exit 2 means invalid input.
No field accepts truthy substitutes for required true/false or a missing safety value.
State is not edited to remove stale or fabricate readiness.

## Mutation boundary

Every classifier output has mutationAdmission=false and resdbFreshness=not_evaluated.
This helper cannot issue a Full/Recovery GO, even with a fresh cached snapshot.
Current tests and domain-reload-pending state cannot be independently read through the
available public probe APIs. Cached tests=false may also exclude manually launched
Test Runner activity. These limitations are explicit, not silently mapped to false.

Before any future control operation, perform that operation's complete admission and
resolve its current test/reload safeguards through an agreed supported path; this
read-only helper alone is insufficient. Retain all ResDB owner/runtime/profile/scope,
pending-work, protection and freshness requirements. Never lower the five-second
observation-continuity threshold or treat OS Responding/process liveness as fresh proof.
