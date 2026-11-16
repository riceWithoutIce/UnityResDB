# TASK-279: Correct recovery receipt owner identity binding

## Status / authority

AUTHORIZED_LOCAL_FIX. Parent TASK278's scoped implementation/diagnosis and direct
tooling regression correction; user approved the bounded goal, then registration
write. TASK278 attempt is permanently STOP after 2 calls, 1 Recovery, 0 Full.
No second live attempt, reconnect, install, target/Unity action or publication is
authorized here. Keep field/helper/release/review evidence immutable.

## Execution Profiles

- Execution mode: subagent; Coder resdb.coder.deep, Verifier resdb.verifier.deep.
- Native inherited model/reasoning, no override; exclusive Coder writer followed
  by stable independent read-only finding review.

## Objective / scope

Actual TASK278 arm-full failed receipt_identity_owner. Offline comparison shows
identity equal and owner differences ONLY heartbeatSequence/heartbeatUtc. The
actual phase_control.receipt compares the whole mutable service-owner snapshot.
Fix the owner identity comparison using the existing governing owner identity
contract, retaining separate lease/heartbeat liveness/freshness obligations.
Correct ordinary advancing heartbeats without tolerating a replaced owner.

Only fresh `.codex-artifacts/task279-owner-receipt-binding` implementation,
focused controls and result/seals. Read immutable TASK278 captured bytes and
TASK277 selected code as needed. Do not modify/reseal revision03 or historical
pins. Prefer deriving a complete new selected phase_control module and narrow
tests over building another entire field bundle in this slice. No hidden field
selection: result must explain future integration/pin work still needed.

## Acceptance / verification

Reproduce the exact stopped comparison with captured raw evidence, then run the
actual corrected receipt path using immutable fixture bytes. Required controls:
same owner with advancing heartbeat accepted; every actual stable owner identity
member drift rejected; missing keys/wrong primitive types, config/epoch/command
mismatch and existing liveness/lease constraints stay rejected through the real
selected functions where applicable. Do not rewrite fixture numbers or use an
allow-all mock instead of receipt/trace validation. Check product schema/producer
source and existing validator before choosing keys. If semantics are inconsistent,
report exact conflict, not a relaxed fallback. No broad tests or real reads.

One consolidated independent review of the stable change and necessary regression;
in-scope repairs/rechecks autonomous. Retain failures, close owned children/files.
Report local verdict separately from NOT RUN live Full/freshness/release. Parent
owns new artifacts until explicit retirement. Stop once necessary checks pass.

## Result — 2026-11-09

PASS_LOCAL_DIRECT_REGRESSION_FIX, independent review no scoped findings. The
complete derived module compares six typed stable owner members while validating
active lease and heartbeat shape/nonregression separately. Original live Caller
and observer age/stall/nonce/deadline/STOP checks remain unchanged. Exact derived
SHA256 `0f4d4dc9700b947026c65c042a2184623b1c5dd024e09122732643cc5e7cdea0`.

Coder and independent focused actual-entry rerun each pass51. Old receipt fails on
captured original owner heartbeat drift; corrected complete receipt passes. The
original pre-STOP latest sample was not retained, so the receipt argument is
explicitly reconstructed from captured producer.raw and command; it is not
misrepresented as continuous/live evidence. Independent report:
`../../.codex-artifacts/task279-owner-receipt-review/REVIEW.md` and
`review-result.json`. Product/source, historical pins and field evidence unchanged;
tests create no children or target effects. Parent retains local fixtures/results.

This task is complete for the local derived repair only. Fresh selected helper /
pin integration remains a separate local step before proposing any new field
attempt. No new attempt, connection, Recovery or Full was executed or authorized.
