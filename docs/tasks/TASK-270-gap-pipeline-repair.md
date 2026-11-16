# TASK-270: Repair actual gap pipeline offline

## Status

DONE_LOCAL_VERIFIED. Parent: TASK-258 and stopped TASK-269. No further field attempt is
part of this repair. Historical attempts and receipts remain immutable.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model gpt-6.1-sol, native inherited reasoning with no override

## Objective and authority

Repair the actual selected gap pipeline under existing implementation authority.
TASK-269 passed admission/owner preflight but Monitor rejected the first heartbeat
advance at `need(p==old ...)`. TASK-258's projection tests therefore did not prove
the real intended path. Correct this direct regression and prove actual entry and
Monitor/Caller behavior with offline synthetic inputs, before any more live work.

## Scope and protection

Only affected TASK-256 candidate source, necessary direct wiring/tests and owned
new synthetic evidence. Preserve existing snapshots, STOPs, prior results/pins in
immutable revisions before changing shared current candidate. No consumer reads,
Unity/MCP, installation, restart, real product helper/bridge, deletion, Git or
AIServer operations. Bytecode disabled; close all owned child handles/streams.

## Acceptance

- Execute the selected Monitor against synthetic gap producer bytes whose heartbeat
  changes between actual ticks: baseline -> increment -> increment must pass as
  explicitly unavailable. Remove whole-object equality; compare exact member set
  and stable projection excluding only heartbeat_sequence/updated_utc. Baseline and
  previous tick heartbeat/timestamp regressions reject; integer/UTC types strict.
- Actual Caller must recompute and bind producer stable projection against baseline,
  rather than merely checking a 64-character digest. Reject forged/missing digest,
  modified producer identity/state/head/epoch, unsupported member additions and
  observation-unavailable marker changes. Valid gap heartbeat advancement passes.
- Restored observing heartbeat/Recovery receipt/Full proofs retain 1s/5s/250ms and
  first-anomaly rules. Do not interpret sampling eligibility as product freshness.
- Execute actual bound PowerShell admission heartbeat predicate using synthetic
  ConvertFrom-Json values (Int64, negative, bool, fraction/string, rollback, extra
  fields), and actual Python staging -> binding validate with synthetic snapshot
  adapter and canonical argv. Do not use consumer or old snapshot as test target.
- Tests must assert expected PASS/FAIL values and exit nonzero on failed assertion;
  source-string checks, parse-only checks and labels are insufficient. Preserve
  failing pre-fix reproduction then corrected outputs and exact executed commands.
- Independent review reruns meaningful tests and verifies bound files/roles, no
  self-pin/circular metadata. Do not create another numbered successor live copy.

## Result

PASS local synthetic; independent review pending. Pre-fix actual Monitor failure preserved in `revisions/before-task270/repro.json`. Final `check270.py` 55 checks, `check-stage270.py` 73 checks and actual bound PowerShell JSON predicate 9 checks pass. Exact commands/evidence/limits/model/resources are in bundle TASK-270-RESULT.json; source/pin digests in stable-coder-snapshot-270.json. No new successor/field attempt or target/MCP/helper/bridge/Git/deletion/AIServer action. Sole writer released.

## Next

Independent read-only review PASS_LOCAL_SYNTHETIC. Actual reruns:
`runs/gap-1794205149896748500/results.json` (55 Monitor/Caller),
`runs/1794205151456033000/results.json` (73 staging/binding), and the bound
PowerShell JSON predicate (9). Real JSON integer type was System.Int64. Tests
execute selected Monitor.tick and Caller.readiness with successive heartbeats,
explicit PASS/FAIL assertions and nonzero failure. Admit269 calls the same tested
PowerShell predicate. Snapshot270 SHA256
`307038a79927e3f15f4360fd4cca8b3d50fd52b45cc59e1507de5fa7ac2a314d` and pins
`e4fd464098030bf3eac58bf92ead5c7d300651761dd235e3f89fd999484f24b0`
match with no source mismatch or self-pin.

Phase2/Full regression uses the original proof factory with a current-pin validator
injection; staging uses synthetic admission and relocated owned roots. These are
local regression evidence, not an unmodified live Recovery/Full sequence. Coder
and Verifier: registered gpt-6.1-sol, native inherited reasoning/no override;
actual model telemetry/numeric reasoning unavailable. No target/MCP/bridge access
or new live successor in TASK-270. Both roles released owned resources/writer.

- Actor: Parent
- Action: Prepare a fresh bounded field acceptance of the repaired complete path;
  never reuse stopped TASK-269 or treat offline proof as live freshness.
