# TASK-353: Independent review of the ZT Goods Full baseline

## Status

`PASS_BASELINE_REVIEW / CLOSED_FOR_DECLARED_SCOPE` — 2026-11-17.

This is a read-only review of saved TASK-351 evidence. No Unity/Service/MCP call,
resource or configuration change, Full, Recovery, repair or new field attempt occurred.
It closes the baseline review for the installed TASK-319 distribution and Goods scope.

## Reviewed snapshot

- [TASK-351 task and closure](TASK-351-zt-real-full-rebuild-baseline.md).
- [Field report](../../.codex-artifacts/task351-zt-real-full-20261117-102149/Result.md).
- [Independent review and evidence pins](../../.codex-artifacts/task353-goods-baseline-review-20261117/Result.md).
- [Recomputed verification](../../.codex-artifacts/task353-goods-baseline-review-20261117/verification.json).

The source evidence manifest SHA256 is
`6ef6dfedb0a9bbfc605308bc0aabedd081a148e2e56b68a0a81c3cda9b65b70f`;
the reviewed field Result.md SHA256 is
`f77b368b73d0b16183b0b7c001d8d729c75b350fda36d3ade270b941045b3c23`.
All 163 manifest-listed evidence files match length and SHA256. Two independent
reviewers checked publication/query/closure and timing/freshness limits respectively;
the primary reviewer recomputed receipt/database bindings and protection comparisons.

## Accepted baseline

| Item | Accepted evidence and meaning |
| --- | --- |
| Environment | ZT `F:/work/ZT/Client`, Unity 2022.3.47f1, installed TASK-319 package/runtime, `formal_base/v1` |
| Scope | `Assets/GameResources/Art/Scenes/Goods`, no excludes; configured-scope Full |
| Submission | One normal Unity window Full; 300000 ms safety budget, no expiry/cancellation |
| Worker elapsed | 2180 ms from Worker result |
| Coarse wall interval | Claim 10:30:31 to completed 10:30:34 Asia/Shanghai; approximately 3 s, second-resolution timestamps |
| Worker peak Working Set | 86,822,912 bytes = 82.80078125 MiB; excludes other processes |
| Coverage | Manifest/indexed 101; 41/41 supported resources complete, 33 Material + 8 Animation; 60 other-type records excluded |
| Publication | `valid_complete`, published; generation `80bac032-cf3e-45ed-ad4c-89cae481987d` |
| Query | One formal status plus one Material stored search (`limit=1`, `require_fresh=false`); project/instance/config/generation/expected hash match; item BuildEpoch matches |
| Closure | Terminal lifecycle/ack consistent, single launch, Worker absent, request/claim and formal staging empty, two Worker locks released, no new temporary files |
| Protection | 764 saved before/after file hash/length pairs match; 18 historical size/UTC timestamp pairs match; resident Service retained |

The published database hash matches the active pointer and generation manifest.
The lifecycle pins the result and ack hashes; the result pins the active-pointer hash.
These checks support `PASS_REAL_FULL_BASELINE` for the declared snapshot. They are
checks on captured observations, not a new claim about live state after the run.

## Limits and disposition

- **Phase timing: PARTIAL.** The observer treated a running/pending sample as terminal
  and stopped collecting the timeline early. Direct saved terminal records establish
  the successful end state. Button-click-to-retirement and full seal/parse/validate/
  publish/cleanup durations are unavailable; no rerun is needed to close this baseline.
- **Freshness: NOT_PROVEN.** The producer gap was recorded at 10:30:18.2031529,
  before claim at 10:30:31. Post-run reads report `unavailable / observation_gap`.
  Worker `active_observation_failure=null` and successful stored publication/query do
  not prove fresh reads. Retain the gap for a separate diagnosis; do not label it a
  Full failure or infer its cause from elapsed time. No Recovery is requested here.
- **Telemetry limits.** Writer/heartbeat counters overlap total time; cumulative
  Service CPU samples do not isolate Worker CPU. Zero ordinary-reader/provider
  byte/time counters do not mean no I/O: audit records 41 seal and parser source/meta
  reads each. Complete-system memory peak is unknown.
- **Coverage limits.** Complete declared Base coverage does not resolve all semantics:
  result retains 351 diagnostics and 227 deferred entries. One search does not prove
  GetBase payload, dependencies/references, all pages, Animation semantics or controllers.
- **Version and scale limits.** No whole-Assets support, latest-development deployment,
  optimization gain, long-term operation, device support or release readiness claim.
  Goods is a small real-project baseline, not an equivalent replacement for a larger run.
- **Historical state.** Old fast-staging is separately protected by size/time evidence;
  this review does not certify it clean or authorize deletion. Use corrected field
  comparison `26b`, with the superseded false comparison retained unchanged.

There is no actionable Full execution/publication/closure blocker in this snapshot.
TASK-352 is **not triggered**; the snapshot baseline and its review are closed.

## Follow-up order

1. Investigate the captured pre-claim heartbeat gap separately, beginning with saved
   evidence and the installed implementation; root cause and repair are not established
   by this review. A new live diagnosis/Recovery is outside this closure.
2. Before a future broader Full or optimization comparison, explicitly define target
   scope, distribution and run route. Compare matched conditions and record phase timing
   if available; do not present the 2180 ms Goods result as a larger-scope performance answer.
3. AnimationClip capability and AnimatorController support remain separate later work.

No follow-up is executed or delegated to the ZT field chat by this document.
