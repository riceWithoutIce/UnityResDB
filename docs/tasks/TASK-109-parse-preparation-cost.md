# TASK-109: Parse and preparation cost attribution and optimization

## Status

DONE — source/generated scope only; independent PASS / COMPLETE, no findings.

- Parent task: `none`; follows TASK-108's retained diagnostic measurements.
- User aligned the coherent attribution -> evidence-selected optimization ->
  same-input verification scope on 2026-10-16 ("好的同意"). This authorizes
  preparing this card, not starting Coder, builds, tests or operational work.
- Execution authorization: User explicitly granted "开始执行" on 2026-10-16.
  This covers the declared serial subagent Coder/development-check/Verifier
  chain and its budgets; deployment and real-project runs remain excluded.
- Active actor: none; Coder and independent Verifier have stopped. Next owner:
  User/Planner for separately authorized operational/performance scope.
- Contract: `docs/contracts/fast-full-rebuild-v2.md`, especially sections5.4–5.6;
  current coverage, stability, cancellation and atomic publication remain binding.
- Checkout: `G:\RiceProgram\UnityResDB-clean`. Planning identity was checked as
  `codex/resdb-development`, HEAD `16c5cb09a397abc644d8e54155e346c461d59c69`.
  HEAD is not the uncommitted source identity. Establish actual source/build
  identities at baseline collection and final frozen acceptance; preserve dirty
  state rather than requiring a clean checkout.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: attribution across streaming, syntax/reference processing,
  file observation and meta projection, with controlled before/after evidence.
- Under this explicit execution grant, use exact registered `gpt-6.1-sol/high`
  profiles. One grant covers sole-writer Coder, bounded development self-checks
  and subsequent independent read-only Verifier. Parent waits for terminal
  Coder handoff without inspecting changing code or adding instructions.

## Objective

Identify avoidable costs inside ordinary YAML Provider execution and Manifest
preparation, implement a coherent evidence-supported reduction, and prove
unchanged results and reduced work on fixed generated inputs. Attribution,
optimization and verification stay within one task, without per-patch approvals
for routine in-scope development.

TASK-108 retained Provider core455.431846s and completed preparation157.058752s,
including151.049072s for collection/classification/meta. These are grouped
intervals: Provider core is not isolated parser CPU, preparation is not pure
meta parsing, and nested/parallel timers cannot be summed. TASK-106/TASK-108
partial workloads differ. Neither source inspection nor these totals rank
internal hotspots or prove an overall speedup. TASK-107 source acceptance stays
closed; TASK-106 and TASK-108 incomplete operational Results remain immutable.

## Scope

- S1 attribution and baseline: extend the existing owned Project Service
  validation Harness/runner with fixed generated corpora and bounded aggregate
  evidence. Exercise actual production components; separate reader/strict
  decoding/Unity envelope work, syntax events/validation, and reference/Fact/batch
  construction. Separately examine preparation's file/identity observations,
  meta parsing/projection and resource prefix classification.
- S2 optimization: select avoidable work using S1 evidence within ordinary YAML
  `UnityEnvelopeTextReader`, `YamlDotNetUnitySyntaxParser`,
  `UnityYamlReferenceEventConsumer`, `UnityYamlReferenceProvider`, `FactBatching`
  and their directly necessary reader helpers; preparation's
  `ProductionManifestScanner.Path.cs`, `ProductionProjectService.cs` observation/
  `ReadMeta` helpers and directly invoked Stable Reader/`MetaYamlAdapter` code.
  Change only evidenced paths, not every listed component. No requirement to
  invent an optimization in both areas if evidence supports only one.
- S3 verification: generated expected results, changed-boundary failure checks,
  Harness-only helpers and selector wiring, complete source-input binding,
  bounded baseline/final evidence retention, and this card's immutable Results.
  `IndexWorkerRuntime` may change only for necessary behavior-preserving wiring
  to these components; no new runtime phase/timer or scheduling policy.
- `Program.cs`, affected `.csproj` Harness guards,
  `Run-Contract-Tests.ps1` and `ProjectService.Common.ps1` may change only for the
  declared selector, independent build graphs and evidence/cleanup integration.
  Reuse existing owned validation infrastructure; no new benchmark framework,
  dependency, runner or historical-selector migration.

## Measurement contract

- Freeze the generated input manifest, content SHA-256, deterministic order,
  generation seed/parameters, independent expected outputs and measurement
  protocol before production optimization. Reuse identical bytes and work units
  before/after. Do not read consumer Assets, private Dataset or real resource
  bodies to create the corpus.
- Use seven bounded workload families: reference-sparse flat YAML; nested
  mappings/sequences with escaped/Unicode paths; reference-dense YAML;
  multi-document YAML with long scalars; simple GUID meta; meta with
  `externalObjects`; meta with substantial unknown importer content that still
  requires structural validation. Keep each file within existing ordinary/meta
  limits, at most1MiB; total corpus at most32MiB and512 resource/meta pairs.
  Include generated source prefixes for preparation classification. These are
  diagnostic families, not a claim of representative-project distribution.
- Each reported baseline/final full-path workload uses one excluded warm-up and
  three measured repetitions in fixed order. Retain every sample, median/range,
  elapsed units, available allocation/work counters and exact measurement scope.
  No retries to obtain a favorable result or selective removal of slow samples.
  Warmed generated-file measurements do not establish cold-disk performance.
- Run baseline collection after Harness wiring stabilizes and before production
  optimization, within the development allowance below. Retain its input,
  protocol, complete source definition/digest and real build identities before
  changing production. Reuse the existing guarded runner/build facilities and
  owned evidence roots. Do not reset sources or introduce a production legacy
  mode to recreate the baseline. Final acceptance consumes the retained baseline
  through an explicit identity link; differing source/build digests are expected
  and must not be relabelled as one snapshot.
- Use whole-layer measurements or bounded test-only profiling, not per-event,
  per-character or per-resource production timers/logs. A layer experiment may
  drain or replace its downstream receiver in Harness only; label the omitted
  work and retain a full production-component path as the correctness and
  before/after comparison. Test simplifications must not become product routes.
- Layer/differential experiments support attribution; their differences are not
  additive or exact production CPU shares. Identify directly measured values,
  overlapping intervals, inferred conclusions and unresolved costs separately.
  Allocation counters must state thread/process scope and cannot stand in for
  continuous process memory peaks. Keep existing production metric meanings.
- Preserve baseline and primary attribution/reduction evidence before running
  adjacent regression. No input/protocol adjustment after baseline without
  returning to User/Planner for a new comparison boundary.

## Constraints

- Keep one Full Rebuild product path, one ordinary source stream and the existing
  single YamlDotNet parse. Preserve strict decoding/BOM behavior, document
  envelopes/coordinates, supported structures, duplicate-key checks,
  alias/merge rejection, descendant reference discovery and failure precedence.
- Preserve exact Facts, Evidence paths/line/column, enabled Diagnostics,
  GUID/local/null reference outcomes, immutable handoffs, canonical byte counts,
  limits, cancellation and buffer/stream ownership. TASK-103/105 work is the
  starting implementation, not a proposed new optimization.
- Meta parsing still validates structure and projects GUID plus external objects.
  Unknown-node traversal is not optional merely because its fields are not
  projected. No GUID text-search substitute or reduced accepted/rejected syntax.
- Keep one Inventory, required independent observation times and read-start
  presence/reparse checks, path/handle identity, content digest and before/after
  stability. Similar checks at different times are not redundant by definition.
  Preserve missing/conflict/overflow exclusions and failure/cancellation behavior.
- Writer policy stays unchanged: consumer32 operations/4MiB declared work,
  queue16 logical messages, producer batching disabled, fill timer0. Preserve
  Bridge/Writer ordering, accounting, rollback, prior active generation,
  validation and atomic publication; no Fact/queue/coverage/result schema change.
- Harness-only implementations/registration/helpers stay behind the same build
  guard. Production must neither reference test implementations nor depend on
  profiling/diagnostic-only computation when disabled. No whole-project content
  cache, whole-document/tree materialization or unbounded retained buffers.
- Preserve unrelated dirty/local/FixtureProject/Codex configuration, all prior
  evidence and installed releases. Owned generated validation directories alone
  may be created/cleaned through existing guarded infrastructure.
- SDK calls, including version probes, explicitly force
  `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` and use existing User/Machine environment
  before/after checks and process-variable restoration. No persistent environment
  or PATH writes.
- No AIServer Memory/Wiki, Unity/MCP/BatchMode launch, new Unity project,
  automated UI actions, private/consumer asset scans, local publish/install,
  real Index/Full Rebuild, reset/recovery, external process termination, Git
  stage/commit/push/reset/clean or remote publication. Source work does not
  require Unity, MCP repair or a clean Git/staging state.

## Non-goals

- Parser replacement, new dependencies, syntax/coverage changes, large-YAML
  activation, parallel parsing, queue/batch/concurrency/memory tuning, fill
  timers, Writer or database-policy changes, UI redesign or broad cleanup.
- A representative total-speedup percentage, linear completion estimate,
  continuous memory-peak proof, complete-index acceptance or <=600s claim.
- Repeating TASK-107 source acceptance or TASK-106/108 operational review.

## Acceptance Criteria

- [ ] Retained baseline and final reports bind identical corpus/order/protocol
  and independently attributable source/build identities. All seven families
  and required repetitions are present; skipped/missing cases are not PASS.
- [ ] Attribution covers both Provider and preparation, identifies meaningful
  avoidable work with supporting samples/counters, and labels uncertainty.
  At least one evidence-selected optimization demonstrably reduces the targeted
  work/allocation on the actual changed path; report before/after elapsed
  distributions and any regression, without an arbitrary required speedup ratio.
  If no safe useful change is supported, return the diagnosis as PARTIAL to
  User/Planner rather than manufacturing a change or declaring this task DONE.
- [ ] Full-path generated output matches independent expected Facts/Evidence/
  Diagnostics and meta/Manifest projections/accounting before and after.
  Baseline/final equality alone is insufficient. Include sparse/dense/nested/
  Unicode/multi-document inputs and externalObjects/unknown importer content.
- [ ] Changed boundaries preserve strict invalid UTF-8/BOM/YAML and envelope
  rejection, malformed/duplicate/alias reference outcomes, applicable resource
  limits, failure precedence and success/failure/cancellation ownership release.
  Reuse the existing twelve Manifest observation cases through their shared
  entry when preparation observation code changes, inside this primary suite;
  report applicable exact case names/counts and added changed-boundary checks.
- [ ] Required observation times, exclusions, exact batch byte evidence and
  downstream policy stay unchanged. No production per-node timing/logging or
  test dependency leaks; real caller wiring is exercised.
- [ ] Harness and Production dependency graphs build with zero warnings/errors;
  primary and the one named adjacent suite pass. Evidence/environment/owned
  cleanup outcomes are retained before independent frozen read-only review.

## Gate Classification

- Functional hard gates: changed results/validation/coverage meaning, weakened
  observation/byte evidence, unbounded retention, ownership/cancellation errors,
  incorrect publication or failure behavior, or failed task-scoped tests.
- Admission: later execution authorization, exact profiles and sole-writer
  ownership. Missing baseline attribution/evidence prevents optimization
  acceptance; no fallback real-project measurement is authorized.
- Evidence/operational limits: generated elapsed variation has no fixed ratio
  threshold. Unclear timing benefit must remain explicit; unresolved regression
  or inconclusive attribution returns to User/Planner. Real performance,
  full-index publication and <=600s remain separate unrun gates.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.
- Apply the User's review severity boundary: normal-user-path failure,
  data/configuration damage, external-process termination risk or missing key
  release evidence may be BLOCKER; theoretical hardening/style is FOLLOW-UP.

## Verification

- Add one owned selector `focused-parse-preparation-cost`, including an explicit
  baseline-collection operation within the existing guarded Harness/runner.
  The implementation must label baseline collection versus final acceptance
  and validate their evidence link; it must not optimize then reconstruct a
  supposed pre-optimization baseline. Freeze fixture names/counts and the
  supported baseline invocation in the retained baseline protocol before S2.
- Primary suite: new generated attribution/correctness/changed-boundary cases
  above, reusing required existing Manifest cases through their shared entry.
- One adjacent suite only:
  `IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused`, all nine existing
  ordinary/V4 cases. No Writer matrix, additional historical runner or broad
  regression by default.
- Development allowance:45 cumulative minutes of affected build/focused-check/
  baseline-measurement execution. Routine in-scope compile/wiring/fixture fixes
  and focused reruns fit this allowance; preserve failure receipts/assertions.
  This is not an unattended wall-clock work limit or unlimited benchmarking.
- Once source is stable, one frozen chain:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-parse-preparation-cost -HardTimeoutSeconds 600`.
- Reuse guarded pinned locked restore, serial Release/win-x64 no-restore
  Production/Harness graphs, complete source/lock/build identities, existing
  environment verification and owned cleanup. Final acceptance retains the
  baseline link, current samples and primary evidence before adjacent dispatch.
- Expected individual check <=10 minutes. Notify if exceeded; do not expand
  validation or terminate external processes. Frozen first failure, timeout,
  drift, ownership, evidence or cleanup failure stops PARTIAL; no automatic
  second frozen attempt. Semantic conflicts, protected-state impact, input/
  protocol changes or budget exhaustion return to User/Planner.
- Stable Verifier admission requires stopped sole Coder, attributable baseline
  and final evidence, actual changed files, all required case/graph results,
  reduction findings/limitations and environment/cleanup outcomes. Under a later
  execution grant, admit Verifier automatically when those conditions pass.
  Verifier reviews frozen acceptance/direct regression once without rerunning
  tests, contacting Coder, modifying files or extending to a general audit.

## Result

Coder PASS and independent Verifier PASS / COMPLETE are recorded below. The
frozen source/generated task is complete; operational/performance acceptance
remains separate. Historical baseline and executed Results are immutable.

Coder appends an immutable Result with exact actions/files/commands/exits,
baseline and final input/source/build identities, samples/work reduction,
independent output checks, exact case counts, original failures, gate verdicts,
environment/cleanup, NOT RUN and next_handoff (owner/action/gate/dispatch_status).
Parent appends the independent Verifier's consolidated report; findings return
once to User for repair, deferral or risk acceptance. Recheck only original
findings and immediate regression; preserve earlier task/attempt history.

## Next

- Actor: User/Planner.
- Action: use retained attribution and optimization evidence to align the next
  separately authorized operational/performance step.
- Gate: this source/generated chain is finished. No deployment, real Full
  Rebuild, additional optimization task or Git publication follows automatically.

## Coder Result — frozen chain 1, 2026-10-17 Asia/Shanghai

Coder: `resdb.coder.deep`, `gpt-6.1-sol/high`; sole writer in the declared
checkout. Functional verdict: **PASS**. Evidence status: **COMPLETE** for this
source/generated scope, with timing limitations below. Independent Verifier
verdict remains pending. Review admission: **YES**. All Coder-owned executions
have ended; Coder is stopped after this handoff.

### Changes and scope

- `Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/UnityEnvelopeTextReader.cs`:
  retain the same two pooled 64 Ki-character buffers and original bounded header
  probe; copy ordinary text in spans ending at LF or the source/output buffer
  boundary. Resume the original header probe at each subsequent line start.
  Header parsing, stripped rewriting, line accounting, bare-CR behavior,
  exceptions and ownership stay in the same implementation. Harness-only scalar/
  bulk character counters demonstrate the eliminated scalar-copy work.
- `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ParsePreparationCostContractTests.cs`:
  new guarded suite, seven deterministic families/56 pairs, independent generated
  Facts/Evidence/Diagnostics/external-object expectations, exact canonical batch
  and terminal accounting, Manifest projections/read accounting, whole-layer
  samples, changed-boundary checks and real ordinary Worker golden path.
  Its partial scanner helper only calls the actual source-observation method;
  it exists exclusively in Harness. No observation implementation changed.
- Same Project Service directory's `Program.cs` and `.csproj`: guarded selector
  dispatch and explicit Production exclusion of the new suite.
- `Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`: the one declared
  selector, explicit `CollectBaseline` operation, fixed retained baseline lookup,
  raw-byte baseline hash link, both real build graphs, complete source/lock and
  build-output manifests, bounded artifact retention and shared cleanup.
- `Tools~/project-service-poc/scripts/ProjectService.Common.ps1`: include Sidecar
  graph source files, central package props and SDK pin in source binding.
- This task card: append this Result and update current actor/status only.

All paths above are relative to `Packages/com.rice.unity-resdb/` except this
card. These are the only seven task-owned changed files. Existing uncommitted
TASK-103/105/107 changes are the starting state, not newly claimed work.
Comparing the retained formal baseline's complete source-input list against the
final snapshot shows **only `UnityEnvelopeTextReader.cs` differs** after S1.
No parser/reference/Fact/meta/observation/Writer policy implementation changed.

### Executed commands and budgets

Each command uses the existing runner with pinned SDK `10.0.300`, locked restore,
serial Release/win-x64, no-restore/no-incremental builds, shared-compilation off,
and actual dependency references. Every SDK invocation, including probes, passed
`DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`; persistent environment verification and
process-variable restoration remain the existing shared implementation.

Command prefix in the following table:
`pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`.

| Run | Arguments following prefix | Exit | Runner execution seconds | Purpose |
| --- | --- | --- | --- | --- |
| `task109-dev01` | `-Selector focused-parse-preparation-cost -ParsePreparationOperation CollectBaseline -RunId task109-dev01 -HardTimeoutSeconds 600` | 0 | 41.524 | Harness calibration before formal baseline; retained, not relabelled |
| `task109-baseline` | `-Selector focused-parse-preparation-cost -ParsePreparationOperation CollectBaseline -RunId task109-baseline -HardTimeoutSeconds 600` | 0 | 42.870 | Formal complete baseline before production optimization |
| `task109-dev02` | `-Selector focused-parse-preparation-cost -RunId task109-dev02 -HardTimeoutSeconds 600` | 0 | 47.850 | Bounded optimized development check, baseline-linked, primary plus adjacent |
| `20261016T160046412Z` | `-Selector focused-parse-preparation-cost -HardTimeoutSeconds 600` | 0 | 49.419 | The single exact frozen acceptance chain |

Development execution total: **132.244 seconds / 2700 seconds**. Including the
frozen chain: **181.663 seconds**. No individual check exceeded ten minutes.
Both Harness and Production graphs reported **0 warnings / 0 errors** in every
run. No restore, compilation, fixture, frozen acceptance or cleanup failure
occurred; all receipts have `original_error=none`. No frozen retry occurred.
Read-only investigation included corrected missing-path/Windows wildcard lookups
and two PowerShell reporting-command parser errors (`An empty pipe element is
not allowed`); these were not validation failures and changed no inputs/code.

### Retained identity and evidence

Evidence root, absolute:
`G:\RiceProgram\UnityResDB-clean\.codex-artifacts\unityresdb-validation\evidence\project-service`.
Each run above retains `result.json`, bounded build/suite transcript, SDK logs,
`source-inputs.json` and primary evidence. Formal baseline and optimized runs
also retain complete `build-outputs.json`. Accept runs retain adjacent evidence.
Owned transient runs/artifacts/fixtures were removed by the shared infrastructure;
the evidence and owned shared toolchain caches remain intentionally retained.

Repository identity:
`e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`.
HEAD remains a repository identity only, not the accepted source snapshot.

| Identity | Formal baseline | Frozen final |
| --- | --- | --- |
| Run | `task109-baseline` | `20261016T160046412Z` |
| Source SHA-256 | `33999a55af89920857ab9562e9dbc9f382b8fd314ee1a40fcc6e5898918a0e58` | `f0c11fe1e2483609867f7a5c8110c04c455122012485d89f1392bd1c37a9774c` |
| Harness entry DLL SHA-256 | `fc46404e88d3d46b10bf71f5f8391e1818305f9e7e66ccd9d75bc0d4fe8d6b0d` | `349a9f8112dca4f215d8968c2847d63e880777e896b14946485fd4459bdae8a9` |
| Harness complete graph SHA-256 | `1c3908cfa0453887e7c8f25d9aa0447b3dc58ba47c253cba37a21c31acafd7bf` | `144874496407a1451a83c2963603bfdcbcee9f3de7802427b00b7a584fd787b5` |
| Production complete graph SHA-256 | `d7da79acfc9fc67d83acc5dc4f16975dab1af69015759e7efa6dea8ad9bf9006` | `5498e0c38e9a5b2260a4888829e2e1f25d1cb1fdce7f9c7a9127d508805f9e7e` |
| Primary artifact SHA-256 | `6ff11e2aff94396ef741bc4b033f3db24b08b3c9e0f560dfaa640009931f5f91` | `9346fc12de04373cbdb70a71f82efc0cdcdc871c18b4f924f583c4678420ede1` |

Production entry apphost SHA-256 is
`98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`
in both runs. That unchanged apphost is not the dependency-graph identity; the
table's Production graph hashes bind the actual changed Provider DLL and all
copied DLL/JSON/executable outputs. Each graph manifest retains file paths/hashes
and graph properties; each source manifest retains every source path/hash and
all lock hashes.

Both primary artifacts bind identical input SHA-256
`9bf1f3d27f6d8d1737ce2214603a6f9eeeafe35537c084bce844ffd8e5c007ac`
and protocol SHA-256
`21c18079ee6f5ecc29cb4736e1b806c3d3a3229e8e7ed9cce04fde36e4b26adf`.
Final primary explicitly links the exact retained baseline artifact hash and
baseline source SHA above. Generation uses only deterministic code/parameters;
the retained manifest includes filenames, lengths, source/meta content hashes and
independent expected output values. Total generated corpus: **2,548,024 bytes**,
56 pairs, each file below 1 MiB. Input/order/protocol were not adjusted after
formal baseline. All 108 measured samples per run are retained, plus median/range
distributions; each family/layer has exactly one excluded warmup and three fixed
measured repetitions. No favorable sample selection or timing retry occurred.

### Attribution, reduction and limits

Direct baseline experiments separate strict decoding, strict decoding plus
envelope drain, syntax validation/reference-event drain, reference/Fact drain,
full Provider, and full Manifest observation/projection. Meta experiments also
measure the real meta parser/projection, strong identity acquisition/validation
without content, and actual source fingerprint/prefix observation. Each layer
is a separate synchronous experiment; omitted downstream receivers are recorded
in the frozen protocol. These are overlapping scopes, not additive CPU shares.

The long-scalar baseline directly measured envelope-inclusive median 4.2169 ms
versus strict-decode median 0.9326 ms. All four actual reader drains counted
2,080,712 ordinary scalar-copy characters: 426,280 sparse, 65,696 nested,
147,000 dense and 1,441,736 multi-document long. Final drains count **0 scalar
copies and exactly the same 2,080,712 span-copied characters**. This is the
evidence-selected avoided work. Header probing and semantic YAML traversal
remain required. No allocation reduction is claimed for this copy optimization.

Envelope-inclusive distributions in milliseconds, `min / median / max`:

| Family, eight files | Baseline | Frozen final |
| --- | --- | --- |
| sparse-flat | 1.8109 / 1.8181 / 2.2540 | 1.2546 / 1.3434 / 2.8444 |
| nested-unicode | 0.7271 / 0.7472 / 0.7969 | 0.5681 / 0.7742 / 1.4346 |
| dense | 1.0129 / 1.0541 / 1.1123 | 0.6732 / 0.7355 / 0.8941 |
| multidoc-long | 4.1155 / 4.2169 / 4.2203 | 0.9448 / 0.9550 / 1.4357 |

Full-path distributions in milliseconds, `min / median / max`:

| Layer / family, eight files | Baseline | Frozen final |
| --- | --- | --- |
| Provider / sparse-flat | 25.5005 / 26.0618 / 26.3548 | 19.2490 / 20.0841 / 20.1735 |
| Provider / nested-unicode | 17.4246 / 20.1074 / 20.6770 | 16.7037 / 16.9277 / 17.1538 |
| Provider / dense | 34.9133 / 36.4318 / 39.9701 | 34.9082 / 37.2443 / 38.6459 |
| Provider / multidoc-long | 21.3973 / 22.0796 / 25.4669 | 20.7309 / 21.6332 / 24.0174 |
| Preparation / sparse-flat | 2.2583 / 2.2701 / 2.7954 | 1.9664 / 1.9853 / 2.0558 |
| Preparation / nested-unicode | 2.5333 / 3.1809 / 3.2189 | 1.9857 / 1.9902 / 2.2690 |
| Preparation / dense | 2.2646 / 2.3844 / 2.6046 | 2.3609 / 2.3952 / 2.8425 |
| Preparation / multidoc-long | 2.2364 / 2.2617 / 2.4318 | 2.3600 / 2.3815 / 3.3494 |
| Preparation / meta-simple | 2.2928 / 2.4744 / 2.4745 | 2.3550 / 2.4559 / 3.0849 |
| Preparation / meta-external | 2.4776 / 2.5914 / 2.8333 | 2.6627 / 3.1623 / 3.3701 |
| Preparation / meta-unknown | 49.2337 / 53.6147 / 55.4095 | 39.5330 / 39.9079 / 40.2345 |

Provider full includes strict generated-file decoding, the actual parser,
reference consumer, canonical Fact batching and independent assertions, without
Bridge/Writer. Preparation full is actual `ObservePath` with bounded projection,
identity/stability/presence checks and independent projection/read assertions;
it is not whole-Inventory enumeration/sort/persisted Manifest publication.
The real Worker golden and adjacent suite separately exercise caller wiring.

The nested reader median and dense full-Provider median increased; their sample
ranges overlap, and sparse reference-drain also varied widely. Several unchanged
preparation/meta/identity/prefix measurements moved in either direction. All
samples remain visible; these small warmed experiments do not establish a
repeatable production regression or a whole-Provider/project speedup. The
supported conclusion is removed ordinary reader scalar-copy work and a lower
long-scalar envelope-layer distribution. Timing benefit on short/nested inputs
and representative workloads remains uncertain; no fixed speedup ratio is used.

Preparation attribution: meta-unknown baseline parser/projection median
44.2756 ms and 33,042,176 thread-allocated bytes, versus identity-only median
0.6029 ms and 22,784 bytes and source-prefix median 0.3194 ms and 43,072 bytes.
The substantial structural unknown-node traversal cannot be skipped. Simple and
external meta experiments show different relative costs; this diagnostic corpus
does not identify safe redundant observation work, so no preparation production
optimization was manufactured. Preparation timing improvements above are not
attributed to this reader change.

Allocation samples use `GC.GetAllocatedBytesForCurrentThread` across each
synchronous layer including assertions/receiver work; they exclude generation,
file creation and warmup. Exact per-repetition allocations and distributions for
every layer remain in both primary artifacts. Reader-layer median allocations
baseline -> final: sparse 1,592,352 -> 1,592,192; nested 1,592,128 -> 1,592,256;
dense 1,592,000 -> 1,592,128; long 1,602,816 -> 1,602,944 bytes. Small differences
and GC/tiering effects are not an allocation-saving claim. Test-only counters
are compiled out of Production; elapsed Harness samples are not isolated product
CPU. No continuous process memory peak or cold-disk claim is made.

### Exact checks and boundaries

Primary: **13/13** named groups, seven family groups plus:

- `envelope_mixed_read_peek_fragmented_boundaries`: 12 combinations of LF/CRLF/
  historical bare-CR behavior and 1/7/65535/65536-character fragmented inputs,
  140,000-character scalar, mixed Peek/scalar/span Read, negative/stripped header
  and end-of-stream; exact output bytes after decoding match independent text.
- `envelope_header_failures_precedence`: four marker/header numeric/shape/160-char
  limit failures placed across a buffer boundary, preserving exact codes.
- `syntax_reference_failures`: eight duplicate/alias/merge/malformed YAML/GUID/
  fileID/structured-reference/type failures with exact outcomes.
- `strict_decoding_bom`: three unsupported meta BOMs, malformed meta UTF-8,
  malformed ordinary UTF-8 and valid UTF-8 BOM. Actual ordinary byte/BOM admission
  is also covered by the adjacent strict-encoding case.
- `ownership_success_failure_cancel_io`: actual parser/reader success, syntax
  failure, cancellation and I/O failure; exactly two rents/two clear returns and
  caller-owned reader left open.
- `production_worker_golden`: existing actual ordinary Worker helper checks
  escaped/Unicode Facts/Evidence including coordinates in the published synthetic
  candidate. This is generated validation, not a real-project run.

Each family full Provider compares exact independent Facts and enabled
Diagnostics, including null/local outcomes, document IDs/stripped envelopes,
escaped/Unicode/sequence paths and positions; each batch independently checks
canonical byte length and terminal count/byte accounting. Each preparation sample
checks expected GUID/class/source/meta fingerprints, digest/length/external
projection, one meta read and one bounded source-prefix read. Before/after
equality is additional to, not a substitute for, these independent expectations.

Preparation observation implementation did not change; therefore the conditional
12-case Manifest observation rerun was **not applicable / not run**. No required
observation time was removed or cached. Buffer sizes, limits, Fact representation,
queue16, consumer32 operations/4MiB, producer batching off and fill0 are unchanged.

Adjacent: **9/9**, exactly `RunOrdinaryYamlSingleStreamFocused`:

1. `ordinary_source_prefix_replay_hashes_one_physical_pass`
2. `ordinary_source_encoding_failures_are_strict`
3. `ordinary_worker_publishes_complete_graph_with_exact_read_telemetry`
4. `ordinary_source_and_meta_drift_release_strong_leases`
5. `ordinary_scene_timeout_drains_and_finalizes_before_degradation`
6. `ordinary_non_scene_finalization_timeout_fails_closed`
7. `ordinary_scene_timeout_respects_require_complete`
8. `adjacent_identity_only_and_v4_routes_remain_owned`
9. `v4_admission_rejects_same_fingerprint_source_replacement`

Frozen primary was saved before adjacent dispatch and copied byte-for-byte into
retained evidence. Final adjacent SHA-256:
`ef05f615e30d021b63a62033f6ee123394e9ed6e45806836e64455b4cbf21f29`.
Source/lock drift checks passed. Production excludes the new test file and
selector/helper references behind the same Harness boundary.

### Environment, protected state and handoff

Every run's receipt records `persistent_environment=unchanged`,
`cleanup_outcome=removed`, `cleanup_error=none`. All four shell/runner sessions
returned exit 0; all owned test/worker runs have ended. No external process was
terminated. No persistent environment/PATH write, Unity/MCP/BatchMode/browser,
consumer/private resource scan, local publish/install, real index/rebuild,
AIServer Memory/Wiki, Git staging/commit/push/reset/clean or extra suite occurred.

The following protected hashes were equal before and after execution:

| Protected path | SHA-256 |
| --- | --- |
| `.codex/config.toml` | `2a125ea60b9513a9eaa1ad39e20b1a2f012f7bbf29c70ccd65b3921c7a3e157b` |
| `FixtureProject/Packages/manifest.json` | `72a458250a623637b8984d2a1f97ee6b8ce1a862440e60c8a9ed61bfc2eaceba` |
| `FixtureProject/Packages/packages-lock.json` | `7e0d8f9d504468cec568a026d2198dacbd07648c3b62b0f6bbc25b2416a499a2` |
| `FixtureProject/ProjectSettings/Packages/com.unity.testtools.codecoverage/Settings.json` | `a40f81b0dcc795e422f5ca0881fe7dad4e26cb8fdb33244a70f110835c1a8d44` |
| `FixtureProject/Assets/Editor/ProjectScopedUnityMcpBootstrap.cs` | `fa5b526482fa18274cec99abc1adff1d8333490ead1679fddfc0cbb79f4a4727` |
| `FixtureProject/Assets/Editor/ProjectScopedUnityMcpBootstrap.cs.meta` | `774fe80f160da14c405abf850147d47598ca64bf4818a000edd80c5d6c32c624` |

Previously deleted Fixture bootstrap files remain deleted; unrelated dirty
sources/tasks and all earlier evidence/releases remain preserved.

NOT RUN: representative-project/cold-disk performance, continuous peak memory,
Unity/runtime/device acceptance, operational activation, real Full Rebuild,
complete-index publication and `<=600s`. No delivery/release acceptance follows
from this source/generated Result. TASK-106/108 historical Results and accepted
TASK-107 evidence were not modified or rerun.

`next_handoff`: owner = parent Planner; action = admit exact
`resdb.verifier.deep` / `gpt-6.1-sol/high` read-only Verifier against this stopped
snapshot and retained evidence; gate = frozen requirements/core path/declared
evidence only, no test rerun, Coder contact or broad audit; dispatch_status =
**READY**. Independent findings return once to User/Planner. Coder performs no
further work after handoff.

## Independent Verifier Result — 2026-10-17 Asia/Shanghai

Actual profile: `resdb.verifier.deep` / `gpt-6.1-sol/high`.
Functional verdict: **PASS**. Evidence status: **COMPLETE**, limited to TASK-109's
frozen source/generated scope. Findings: **none**; no BLOCKER or FOLLOW-UP
requiring repair in this task.

### Reviewed identities

- Formal baseline: `task109-baseline`, source SHA-256
  `33999a55af89920857ab9562e9dbc9f382b8fd314ee1a40fcc6e5898918a0e58`.
- Sole frozen final: `20261016T160046412Z`, source SHA-256
  `f0c11fe1e2483609867f7a5c8110c04c455122012485d89f1392bd1c37a9774c`.
- Baseline/final primary raw-byte hashes are respectively
  `6ff11e2aff94396ef741bc4b033f3db24b08b3c9e0f560dfaa640009931f5f91`
  and `9346fc12de04373cbdb70a71f82efc0cdcdc871c18b4f924f583c4678420ede1`.
  Final explicitly links the correct baseline artifact/source;
  `task109-dev01` was not relabelled as the formal baseline.
- Independently recomputed source manifest, input/protocol and both complete
  build-graph digests; all match the card and primary artifacts. Current362
  source inputs and every lock hash match the final inventory. Baseline-to-final
  differs only in `UnityEnvelopeTextReader.cs`, with no missing inventory items.
  HEAD was not substituted for the actual source identity.
- Harness52 and Production90 output entries and entry identities agree;
  Production inventory contains no Harness outputs. The unchanged apphost was
  not substituted for the complete dependency-graph identity.

### Conclusions

- Ordinary spans stop at LF/source/output buffer boundaries, then resume the
  original header probe. Two fixed64Ki-character buffers, header limits,
  stripped rewriting, line tracking, Peek/Read, fragmented boundaries, EOF,
  exceptions and ownership remain consistent. Parser/meta/observation/Writer
  production implementations did not change.
- New suite, selector, scanner profiling helper and reader counters share the
  Harness compilation boundary. Normal Production has no test dependency or
  profiling computation.
- Reviewed independent generated Facts/Evidence/Diagnostics, document identities/
  coordinates, meta externalObjects, Manifest projections/read accounting,
  canonical batch bytes/terminal assertions and actual ordinary Worker golden
  wiring. Acceptance is not only before/after equality.
- Retained evidence supports13/13 primary and9/9 adjacent, including mixed/
  fragmented reads, rejected headers, syntax/reference failures, strict encoding
  and success/failure/cancellation/I/O ownership release. Conditional Manifest12
  is not applicable because observation implementation did not change.
- Baseline/final input and protocol are identical: seven families,56 pairs,
  2,548,024 bytes;108 samples/36 groups per run, exactly three measured samples
  per group and one excluded warmup in source. Every elapsed/allocation
  distribution agrees with the retained raw samples.
- 2,080,712 ordinary characters changed from scalar-copy to equal span-copy,
  establishing reduced targeted work. Long-scalar envelope median4.2169->0.9550ms;
  dense full Provider36.4318->37.2443ms with overlapping ranges is disclosed.
  No unsupported total-speedup, allocation-saving or preparation-speedup claim;
  unknown importer nodes still undergo structural validation.
- All four receipts report success, `original_error=none`, environment unchanged,
  cleanup removed/error none. Both graph logs have zero warnings/errors.
  Development and frozen executions fit the declared budgets.

NOT RUN: Verifier did not rerun build/test/benchmark or perform Unity/browser/
real-index/publish/environment operations. Representative/cold-disk performance,
continuous memory peak, Unity/runtime/device, actual Full Rebuild, complete-index
publication and `<=600s` remain separate unrun gates. This PASS does not establish
delivery/release acceptance.

`next_handoff`: owner = parent Planner; action = archive this consolidated report
and close TASK-109 source/generated scope; gate = later operational/delivery work
requires separate authorization; dispatch_status = **READY**.

Review was strictly read-only: no source/config/card/evidence changes, Coder
contact, subagent dispatch or remaining activity. Verifier has stopped.

## Planner closure — 2026-10-17 Asia/Shanghai

Received the stopped stable Coder Result and independent PASS / COMPLETE report
with no findings. TASK-109 is DONE for frozen source/generated attribution,
evidence-selected reader optimization and same-input verification. No repair or
additional check is required under this task; both roles have stopped.

The supported improvement is removed ordinary reader scalar-copy work and the
long-scalar envelope-layer distribution. Whole-Provider/project speedup remains
unproven; preparation attribution did not justify removing required structural
validation or file observations. Keep Writer configuration unchanged. TASK-107
source acceptance and TASK-106/108 incomplete operational histories stand.

Next owner is User/Planner to align a separately authorized operational scope;
no new task, deployment, Unity action, real rebuild, commit or push follows from
this closure. Parent archived the returned report without repeating tests or
duplicating the independent code/evidence review.
