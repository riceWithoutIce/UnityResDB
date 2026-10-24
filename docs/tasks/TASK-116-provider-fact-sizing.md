# TASK-116: Provider Fact byte sizing

## Status

DONE — Bounded candidate evaluation and independent scoped review complete, no pending finding. Correctness PASS / Evidence WARNING; retention INCONCLUSIVE, retain=false. Candidate remains Harness-only; production sizing is unchanged.

- Parent task: `none`; follows TASK-115's closed supplemental marker inspection.
- Governing contract: `docs/contracts/fast-full-rebuild-v2.md`, section5.4. Existing exact-codec, immutable ownership and trust boundaries apply without amendment.
- User's "好的 继续" authorizes this bounded implementation/evaluation and subsequent declared stable-result read-only review. No delivery, representative operation or broader optimization is included.
- Preserve TASK-103/105 accepted changes and all TASK-114/115 evidence/verdicts. This is a new task with its own bounded command allowance, not a reset or continuation of TASK-115's measurement attempt.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model/reasoning: native main-session inheritance, no override. Registered model `gpt-6.1-sol`; actual runtime metadata may be unavailable and must not be assumed.
- Selection reason: exact serialization, resource-local ownership, conditional optimization and attributable before/after evidence. One sole writer followed by one independent stable-result reviewer. Reuse existing stopped role agents where available; runtime handles are not durable identity.

## Objective

Strategic direction: reduce per-resource work/allocation before increasing ordinary-route concurrency. Determine whether Provider Fact byte sizing can avoid returning a full temporary UTF-8 array with a material net allocation saving and no clear measured elapsed regression. A rejected or INCONCLUSIVE candidate is a valid completed evaluation; do not tune until it passes.

Source fact: `FactBatch.Builder.Add` calls `ProviderFactJson.SerializeFact(fact).Length`. TASK-103 already removed repeated full-batch encoding and reuses trusted immutable byte evidence. TASK-105 already uses lightweight reference events and deferred paths. Provider camelCase and Aggregator snake_case are DIFFERENT canonical formats. TASK-115 width1 sampled byte-array weights mix several allocation sites and are not the removable cost of this change; width2 attribution is incomplete.

Hypothesis: write the SAME Provider serializer/options into a counter that accepts UTF-8 writes and retains no full output array. Reuse the counter per Builder, not a shared global or per-Fact allocation. Encoding, traversal, escaping and serializer internal buffers remain; lower total allocation, CPU/GC effects and end-to-end benefit are unproved. Priority is bounded implementation cost and exact observable equivalence, not an established bottleneck.

## Scope

- Provider: `ProviderContracts.cs`, `FactBatching.cs`, and one minimal Provider-local counter helper if needed. Preserve existing byte-returning serialization APIs for actual byte consumers and golden references.
- Harness: one conditional `ProviderFactSizingContractTests.cs`; minimal `Program.cs`, project `.csproj`, wrapper/Common wiring and direct existing lifecycle-test access as needed. No new dependency, tooling framework or schema.
- New ignored evidence/scripts under `.codex-artifacts/task116-development/` and existing validation evidence roots with distinct run IDs. Coder appends this card Result; Parent alone appends ROADMAP and returned review after stopped stages.
- Evaluation stage: implement candidate and compare the actual helper with existing byte-returning serialization. Keep production `Builder.Add` on its existing path until retention criteria pass. A Harness-only compile guard may hold the candidate before admission. Preserve the exact candidate helper source/binary binding used in evaluation.
- Retention stage, conditional: if criteria pass, use that SAME evaluated helper in `Builder.Add`, with independent resource-local state. Then build both affected real graphs and run focused integration/adjacent checks once without repeating the performance comparison. If criteria fail/are inconclusive, preserve candidate/evidence as validation-only or ignored artifacts and leave production sizing at baseline. Restore only task-owned narrow edits from captured pre-task bytes, never Git reset/checkout or unrelated dirty changes.

## Constraints

- Use the same System.Text.Json type/options/converters. No manual escaping/field-length formula, codec substitution, early truncated serialization, approximate sizes, skipped fields, changed errors, or replacing Aggregator byte evidence with Provider counts.
- Preserve exact fact/batch bytes, array envelope/separator arithmetic, count/byte split points, oversized-Fact rejection, checked numeric range and terminal accounting. Independent/untrusted batch declarations keep full validation and never acquire internal trusted evidence.
- Counter state is Builder-local, resets before each independent count and cannot leak across calls/resources or poison later use after a serialization exception. No shared lock, whole-resource cache, byte retention or unbounded additional buffer. Do not claim zero allocations; measure serializer and helper overhead together. Preserve existing actual-encoding observer meaning or update narrowly and explicitly so it cannot imply byte arrays were still returned.
- Capture task-scoped initial state and preserve all prior dirty/untracked/protected/Fixture/config/old evidence. Do not inspect private Assets/SQL or touch old ledgers/trace files. No Unity/MCP/BatchMode, release/install, commit/push, process-name scans or external process termination. Generated tiny Bridge/Writer validation through existing owned Harness is allowed.
- Every SDK entry, including any version probe, uses existing guards: process-only `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`, `DOTNET_GENERATE_ASPNET_CERTIFICATE=false`, telemetry/no-logo, isolated CLI/cache/temp, process variable restoration and persistent User/Machine environment comparison. No global install/config/PATH/certificate changes or new downloads/dependencies.
- Coder is sole writer; Parent does not inspect changing work or direct repairs. Verifier starts only after stable stopped Result and remains read-only. No further agents/delegation by Coder/Verifier.

## Non-goals

Parser replacement, field/reference DTO redesign, Bridge/Aggregator codec changes, queue/Writer changes, wider concurrency, TASK-115 trace recovery, full profiling/full-index/performance acceptance and target-project operations.

## Acceptance Criteria

- [x] Candidate counts exactly match existing canonical bytes for normal/escaped/Unicode/control/non-BMP fields, null optional fields, relations/document metadata and signed numeric extrema; actual output APIs remain byte-identical.
- [x] Actual Builder exact count/byte/oversize/empty/flush/reset/terminal behavior, immutable handoff and independent-declaration rejection remain valid. Independent Builder instances do not share mutable count state; count recovery is verified on the directly used helper.
- [x] One frozen equal-work comparison retains every cell, fixed inputs/counts/order/source/build/runtime binding and individual elapsed/allocation observations. No production benefit is inferred from a changed test receiver or mixed workload.
- [x] Conditional retention decision follows the frozen rule; rejected/inconclusive candidate leaves production at baseline and is not silently replaced by another implementation.
- [x] Conditional retained-integration gate is not applicable: retain=false, no Accept command or integration. Evaluation built both real graphs with0warnings/errors and checked baseline production Provider -> Bridge -> Writer accounting.
- [x] Stable Result/snapshot, scoped protected-state/environment receipts, command ledger and independent read-only review complete; unrun representative/operational gates remain separate.

## Gate Classification

- Functional hard gates: exact count/codec/bounds/ownership/error/terminal behavior, preserved state/environment and evidence truthfulness. First functional/evidence failure stops frozen acceptance.
- Conditional retention gates: material net allocation saving and adequate elapsed evidence under the rule below. Rejection/INCONCLUSIVE is an honest evaluation outcome, not production acceptance.
- Evidence warnings: generated warm synchronous sizing workload, timer noise, pooled/internal serializer allocations and no attribution to complete Provider or Full Rebuild. End-to-end CPU/GC/speedup remains unproved.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`; Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.

## Verification

- Use existing `Run-Contract-Tests.ps1` with a focused `focused-provider-fact-sizing` selector and explicit Evaluate/Accept phase wiring (argument/environment as minimally required). No default `all` or frozen earlier performance suites. Record exact commands/phase and source/graph bindings in Result.
- Total new-task SDK/build/test/evaluation command allowance600s, expected well below10minutes. Charge setup failures/builds/evaluation/final checks to one new task ledger and pass remaining bounds; never reuse/reset TASK-115 ledger. Stop on budget or frozen functional/evidence failure; preserve errors. Routine setup/compile wiring repairs before frozen evaluation are allowed.
- Fixed comparison: three independent input families: ordinary ASCII Facts; escaped/Unicode/control/non-BMP Facts; long-field Facts. Reuse preconstructed immutable Facts outside timed regions with all required fields and valid relations. Ordinary/escaped input set32 Facts each, long input set8 Facts with8192-character FieldPath. Warm each implementation256 calls per family, then three paired rounds in order old/new, new/old, old/new. Each measured cell does65,536 counts for ordinary/escaped and4,096 for long, cycling its fixed input set. Preserve checksum/total count equality; no enlarged/replaced cell after results.
- Measure synchronous same-thread total allocations around actual old/new count work (including helper setup amortized once per cell), wall time, and raw iteration counts. No asynchronous/thread-local mismatch, forced GC/cache purge, priority/affinity/GC-mode tuning or observer output inside timed loops. Use same process/build/options/facts; diagnostics and receiver costs outside count loops.
- Allocation retention rule: candidate reduces median allocated bytes by at least10% AND64bytes/count in BOTH ordinary and escaped families; all3 paired allocation directions agree for those families, and long family has no allocation increase. Otherwise reject as insufficient benefit.
- Elapsed rule: all old/new cells must be>=0.25s to make an elapsed retention decision; shorter cells yield INCONCLUSIVE, no automatic repeat. For each family, median candidate slowdown must not exceed max(10%, twice the larger within-cell relative range `(max-min)/median`); if noise makes this allowance exceed20%, evidence is INCONCLUSIVE. Any clear regression rejects. Timing/retention rules are frozen before any run; no claim that this proves representative non-regression.
- Actual-path adjacent checks: reuse the existing lifecycle golden Provider codec, exact Provider bounds, immutable/independent declarations, production Bridge/Writer accounting and failure/cancellation checks, plus new counter reset/isolation cases. Expose/reuse only this immediate subset if the old aggregate selector would broaden into unrelated V4/route suites. Do not rerun TASK-114/115 or a full audit.
- Stable admission: sole Coder stopped; task/card/source/helper/build hashes, precise raw inventory, every command/error/exit/time, comparison/decision, focused results and preservation/environment receipts retained. Verifier checks only changed sizing path, conditional decision and immediate regression evidence, no SDK/build/test/benchmark rerun. Return consolidated findings once; no broad re-audit.

## Result

### Coder Result — 2026-10-18

- Functional verdict: `INCONCLUSIVE` for conditional retention; functional correctness checks `PASS`. Evidence status: `WARNING` because frozen elapsed adequacy/noise gates fail, although the fixed evaluation and its raw cells are complete. `retain=false`; no production integration or Accept-phase command. This is a valid completed bounded evaluation, not representative performance acceptance. Same sole Coder with native main-session model/reasoning inheritance, no override; actual runtime metadata unavailable.
- Implemented one Harness-only `ProviderFactByteCounter` candidate using the unchanged `JsonSerializer.Serialize(Stream, fact, ProviderFactJson.Options)` codec. It retains only a checked integer counter and resets before/finally after serialization; helper instances share no mutable state or byte buffer. Serializer encoding, traversal, escaping and internal allocations remain. Actual byte-returning APIs and `Builder.Add` remain byte-for-byte equal to task-start bytes. No production counter, Aggregator/Bridge/Writer/queue/concurrency change.
- New conditional Harness selector `focused-provider-fact-sizing` has explicit Evaluate/Accept wiring, source/helper/build identities and bounded retained reports. Counter observer reports `fact_count`; old `fact`/`batch` still mean actual byte-array-returning encodings. An explicit test verifies that distinction. Candidate source and its exact evaluated Provider assembly are retained as `candidate-helper.cs` and `candidate-provider.dll` in the Evaluate evidence directory; helper source SHA256 `9569f07d0b558db0d756f306cd2b5d1ecc2b198ad8ba60f45418c45b5b216b29`, assembly SHA256 `83da9e6fae78964aacb4a395e88e9428d0ddceb4d9dc2832c3258c80bf4a4ee5`.
- Four new direct check groups passed: canonical count/actual output equality across all72 fixed Facts; independent counter state, reset, throwing serializer recovery, null recovery and checked overflow; actual Builder empty/flush/discard/oversize/reset/isolation; observer truthfulness. Inputs cover all five relations, optional null metadata, document identity, allowed signed numeric extrema, ASCII, escaped Unicode/control/non-BMP fields and8192-character long paths.
- The existing immediate ten-case lifecycle subset passed: Provider golden codec, exact bounds, immutable handoff and independent declaration/lifecycle rejection; Aggregator immutable exact codec/limits and independent declarations; actual Provider -> Bridge -> Writer accounting/persisted results; Bridge identity/sequence/terminal rejection; Writer binding/sequence rejection; failed/cancelled attempt cleanup. No unrelated buffer/V4/route suites or TASK-114/115 tests were invoked. Integration evidence exercises the unchanged production Builder path because retention was not admitted.
- Exactly one completed fixed comparison retained all18 cells: three frozen families,256 old and256 candidate warmups per family, three paired rounds old/new, new/old, old/new; ordinary/escaped32 inputs and65,536 counts per cell, long8 inputs and4,096 counts per cell. Total811,008 measured counts, fixed per-family checksums agree in each pair. Same process/build/runtime/options/preconstructed immutable Facts; same-thread allocated bytes include amortized per-cell counter setup/disposal; no forced GC, tuning or observer output in timed loops. Per-cell elapsed/allocation/checksum/order and input canonical SHA256 are in `provider-fact-sizing.json`.

| Family | Median old allocated bytes | Median candidate allocated bytes | Net bytes saved/count | Allocation reduction | Old/candidate median seconds |
| --- | ---: | ---: | ---: | ---: | ---: |
| ordinary | 52,445,184 | 20,447,264 | 488.2495 | 61.0121% | 0.1231692 / 0.1171047 |
| escaped | 57,688,064 | 20,447,264 | 568.2495 | 64.5555% | 0.1191136 / 0.1434784 |
| long | 36,765,696 | 1,277,984 | 8,663.9922 | 96.5240% | 0.0119462 / 0.0099304 |

- Allocation retention criteria pass: ordinary/escaped exceed10% and64bytes/count, all three paired allocation directions agree, long has no allocation increase. Elapsed retention is `INCONCLUSIVE`: every cell is below0.25s (range0.0096421–0.1923035s), and calculated allowances47.8391%/90.8056%/28.4843% exceed the20% noise gate. Escaped median is descriptively20.4551% slower; these inadequate windows cannot establish a clear regression or non-regression under the frozen rule. No repeated/enlarged/replaced cells, algorithm change, timing acceptance or end-to-end CPU/GC/speedup inference.
- Command chain: initial driver setup failed before any SDK because an empty-ledger pipeline did not create its file; original error retained in `driver-setup-error.log` and new ledger, charged0.4651122s. Corrected only ledger initialization, then ran `.codex-artifacts/task116-development/run-phase.ps1 -Phase Evaluate -RunId task116-evaluate`, invoking existing wrapper with `-Selector focused-provider-fact-sizing -ProviderFactSizingPhase Evaluate -HardTimeoutSeconds 599`. Both actual Harness/Production dependency graphs built with0warnings/errors; wrapper `success`, workspace `removed`, process environment restored, persistent User/Machine environment `unchanged`. SDK10.0.300, measured runtime.NET10.0.8; no new dependency/tool/download or global configuration action.
- New-task cumulative SDK/build/test/evaluation command time42.1225015/600s (Evaluate41.6573893s plus retained setup failure0.4651122s); remaining557.8774985s is not another measurement authorization. Every SDK entry including version probes used existing environment/deadline guards, isolated owned CLI/cache/temp and process-only PATH/certificate/telemetry suppression. No old budget/ledger mutation, Unity/MCP/private Assets/SQL, release/install, commit/push, external process discovery/termination or old trace/matrix work.
- Stable source SHA256 `20c2a9aa5f7c0784d2037d2c0bc1da374707ddabd806531df9adb1d8c39d6340`; Harness graph `9e1de056171a1ca6ac067e35c360223c8eaf79d605276ed076ac5f53496e7800`; Production graph `eabb0e998568a9ecfa8e77259f688c2cefe418aa56e51d4904a4f50b277adef2`. Per-file/graph/report/candidate bindings and all raw completed/failed command evidence are retained under `.codex-artifacts/unityresdb-validation/evidence/project-service/task116-evaluate/` and `.codex-artifacts/task116-development/`. New `stable-snapshot.json` binds the task card, unchanged evaluated source, exact helper/Provider binary, fixed result, protected/environment/time receipts and raw inventory. Parent's task/ROADMAP creation is baseline; Coder did not edit ROADMAP.
- Strategic implication: this candidate has material generated net allocation savings, while elapsed adequacy is insufficient for retention. Keep the candidate validation-only and return to strategic prioritization; further timing work needs a newly aligned scope. Original TASK-115 remains BLOCKED/PARTIAL, original42-case NOT_RUN and cost attribution INCONCLUSIVE.

## Next

- Actor: User / Planner
- Action: Discuss strategic priority using the completed local allocation evidence and unproved elapsed benefit. Both roles stopped; no automatic repeat, production integration or extension to Aggregator.

### Independent scoped review — 2026-10-18

- No new finding. Correctness `PASS`; evidence status `WARNING`; retention `INCONCLUSIVE`, `retain=false`. The bounded evaluation is complete; production optimization acceptance is not granted. Parent appends after both roles stopped; stable snapshot retains the pre-review card binding.
- Candidate uses the original serializer/type/options with an instance-local counting Stream, checked arithmetic and reset before/finally after serialization. No manual length formula, shared counter or retained full output array. Harness `fact_count` observer is distinct from actual-byte `fact`/`batch` observers. Candidate remains conditionally compiled; production ProviderContracts/FactBatching match pre-task bytes, and the different Provider/Aggregator codecs, immutable proofs and independent-declaration validation remain intact.
- Existing4 new check groups and10 direct regression cases support exact codec/bounds, reset/isolation/exception recovery, declaration rejection and actual production Provider -> Bridge -> Writer accounting. All18 cells retain fixed order/iterations and matching pair checksums,811,008 measured counts, no replacement/retest. Independently recomputed allocation reductions61.0121% ordinary,64.5555% escaped,96.5240% long meet the allocation rule.
- All cells are below0.25s; family noise allowances47.84%/90.81%/28.48% exceed20%. Frozen elapsed rule correctly returns INCONCLUSIVE. Escaped median descriptively increases20.4551%; these short/noisy windows establish neither clear elapsed regression nor non-regression. No Accept execution/integration or additional comparison.
- All372 source/30 raw-inventory hashes, candidate source/Provider DLL/card bindings match;8 old TASK-115 bindings remain unchanged. Both build graphs0warnings/errors, wrapper success, workspace removed and process/persistent environment receipts agree. New task command total42.1225015s includes the preserved first setup failure.
- This is generated synchronous count-work allocation evidence only, not complete Provider/Full Rebuild elapsed, CPU or GC improvement. Original TASK-115 stays BLOCKED/PARTIAL and attribution INCONCLUSIVE. Verifier read source/records and checked hashes/arithmetic only, without SDK/build/test/benchmark/trace, edits or Coder contact. Native main-session model/reasoning inheritance, no override; actual runtime metadata unavailable. Review stops here.

Completed: Fixed candidate evaluation and independent scoped review; no pending finding, candidate remains validation-only, production sizing unchanged.
Next actor: User / Planner
Next action: Reassess the strategic route with the retained local allocation evidence. Any further timing work or decision to accept production integration needs a separately aligned scope; do not repeat this frozen comparison or extend it automatically.
