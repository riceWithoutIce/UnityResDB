# TASK-159: Conservative YAML G0 screening

## Status

STOPPED / INDEPENDENT REVIEW COMPLETE — 2026-10-24.

Functional FAIL / Evidence PARTIAL / Investment NO_GO_UNDER_THIS_GRANT /
Performance NOT RUN. No production-source BLOCKER. First frozen difference was
retained; no repair/retry or performance admission under this grant.

- Parent task: TASK-156; prerequisite: TASK-158 source compatibility PASS,
  Evidence PARTIAL (its additional administrative closure stop is retained).
- User approved a conservative experiment before deciding further investment.
  User also explicitly approved one Coder and the later read-only Verifier.
  Implementation and checks proceed within this frozen card without another gate.

## Execution Profiles

- Execution mode: subagent.
- Coder: resdb.coder.deep, sole writer; then resdb.verifier.deep, read-only.
- Inherit parent model/reasoning at dispatch, no override. Record actual runtime
  metadata if exposed; otherwise disclose unavailable metadata.
- One approval of these starts covers both declared stages and bounded checks.
  No cross-session dispatch, additional agents or automatic repair/review loop.

## Objective and hypothesis

Decide whether a restricted shared Unity YAML producer warrants more investment.
The <=600s Full Rebuild objective remains separate. Existing allocation evidence
motivates investigation but does not establish CPU shares or end-to-end gains.

Replace scanning/token/event production only in a Harness experiment, retaining
complete owned Scalar strings and the TASK-158 raw-input boundary. Feed the same
validator/projection/reference semantics with equal diagnostic settings. Test
whether generated numeric-dense work becomes materially faster with fewer
managed allocations, without making reference-dense work slower.

This is an early rejection experiment, not G0 grammar completeness, production
coverage, parser replacement or representative ZT speed acceptance. Failure to
finish a small implementation within the cap is also useful cost evidence.

## Scope and isolation

- New G0 producer/control/measurement files under existing provider/service src,
  all guarded by RESDB_PROVIDER_VALIDATION_HARNESS. Minimal new-selector wiring
  in Program.cs, service csproj (only if required), Run-Contract-Tests.ps1.
- A directly needed test-only hook in YamlDotNetUnitySyntaxParser.cs is allowed
  under the same guard; do not refactor the production path or duplicate Provider
  parses just to obtain missing comparison observations.
- Artifacts, fresh isolated builds/cache/temp/logs under
  .codex-artifacts/task159-yaml-g0-screening/ and its validation/ root.
- Capture initial status and exact relevant/protected hashes before edits.
  Preserve TASK-157 draft, wiring, failed evidence, TASK-158 seals and all other
  dirty/local state. Do not invoke or reuse TASK-157 implementation/comparator.
- No dependencies, downloads, lockfile changes, actual resources/samples/traces,
  ZT/Unity/MCP/Service, installation, Full Rebuild, commit/reset/push or manual
  cleanup. Do not query AIServer Memory/Wiki. Do not repair/rerun TASK-158 seal.

## Generated grammar and controls

Freeze generated text, options, expected truths and the support manifest before
the first control invocation; changes after semantic mismatch are forbidden.

Shared generated grammar uses strict UTF8/BOM, LF/CRLF/EOF, canonical YAML 1.1
and Unity TAG directives/envelopes, multiple documents/stripped, comments,
block/flow mappings and sequences (including indentationless sequences), empty
collections/values, single-line plain/single/double-quoted Scalars and required
escaping. Numeric-looking strings stay strings. Root/class and key roles remain
validator-owned. Reuse the existing envelope reader to preserve stripped and
original mark behavior; no global offset/DocumentStart constant correction.

The support manifest must enumerate supported productions and deliberate
omissions; a finite fixture list is not a claim of complete YAML/G0 support.
Do not broaden implementation merely to claim all G0 syntax is complete.

Positive controls cover Material repeated value collections and texture refs;
Animation numeric keyframes with refs before/after, descriptor refs, object curves
and event refs; class/root/nested-name lookalikes; mixed documents; quoting of
#/:/GUID-looking text; Unicode and chunk-boundary cases; all output modes used by
the experiment. Assert independent ordered positive references with full paths,
positions, fileID/type/relation and source/target identity.

Negative controls cover ordinary duplicates, alias, data anchor, merge, complex
keys, malformed supported flow/quote syntax, invalid UTF8, missing/invalid Unity
envelope, candidate-shape failure and deterministic cancellation/noncommit.
Reuse established semantic rejection; Material exceptions stay contextual.

Explicit candidate-unsupported controls cover literal/folded, multiline plain or
quoted Scalars, explicit data tags and noncanonical directives outside the
support manifest. Do not call these corrupt/invalid assets. Stop at the detected
unsupported feature, record bounded reason/location, mark the entire candidate
attempt noncommittable, and do not fall back/replay or return partial success.
Malformed unsupported constructs need not be validated further; they cannot be
claimed syntactically valid. Quoted marker text is not an unsupported feature.

## Equal-work functional gate

Baseline A is current YamlDotNet 18.1.0 through TASK-158; candidate B is the new
Harness producer. Each A/B parse uses one stream feeding all required observations.
No whole-input/whole-line split, object event tree/list, hidden second parse,
borrowed scalar, pool, scalar elision, replay, or production routing.

For supported successful controls compare complete ordered raw event/mark/style/
metadata/Scalar fields, validator outputs, diagnostic fields, existing fingerprint
and an independent coordinate digest, references/Facts, summaries and terminal.
Independent hand truth remains required alongside differential comparisons.

For known semantic failures preserve codes and existing layer messages. For a
new-engine syntax error compare the frozen category and bounded location rule,
not YamlDotNet prose. Freeze any intentionally excluded synthetic error-event
details before running; do not invent exclusions after drift. Cancellation and
unsupported outcomes must not complete/commit provisional facts. A production
Provider lifecycle claim requires actual lifecycle exercise, not an invented
boolean in a test result; otherwise report that domain NOT RUN.

Full immutable Scalars remain valid after callback. Cancellation checks include
bounded chunk scanning of long Scalars, not just emitted events. Reader buffers
and container state remain streaming; large Scalar storage is still a known cost.

## Fixed measurement

Only after functional controls pass, freeze candidate/control source hashes.
One screening invocation rechecks controls then performs one fixed measurement
block. Do not change source or calibration parameters to chase a favorable result.

Four generated workloads, each <=16 MiB UTF8 and frozen before measurements:

1. Animation numeric-dense: 16,384 keyframe entries; references outside payload.
2. Animation mixed: 4,096 keyframes plus object-curve/event/descriptor references.
3. Material: 4,096 value entries plus texture references and repeated legacy data.
4. Reference-dense control: 1,024 full reference mappings, no value-skip shortcut.

Report actual byte/event/Scalar/reference counts and any generator-bound stop.
Both A/B receive identical bytes, profile, reference-extraction purpose and
diagnostic options (summary/fingerprint off for the primary measured mode).
Correctness controls separately exercise full diagnostics. Do not compare an
instrumented full-diagnostic A against a reference-only B.

Use pre-generated in-memory inputs to isolate parsing (exclude generator/file IO
and builds). Same thread/runtime/build configuration. Per workload: one untimed
A and B warmup, then exactly two A-B-B-A blocks, each cell eight complete parses.
Consume identical bounded outputs/digests and include common validator/reference
work in both. No hash/JSON/event-retention instrumentation in only one timed arm.
Keep raw cell wall times and synchronous managed allocated bytes using the same
API/domain. No forced GC, adaptive repetitions, trace capture or profiler install.

Show each workload independently; never aggregate away a regression. For each
arm calculate the median of its two block means (each block has two cells per
arm) for elapsed and allocated bytes; also retain both individual block ratios.
Require at least 100ms combined timed baseline
work per workload and <=15% spread between the two A block means; otherwise
classify timing INCONCLUSIVE without increasing repetitions.

Screening signal WORTH_FURTHER_STUDY requires numeric-dense elapsed <=0.80*A
and allocated bytes <=0.75*A in both blocks, and every other workload elapsed
<=1.10*A with interpretable timing. These are investment criteria, not a speed
promise. Otherwise report NO_GO_UNDER_THIS_GRANT or INCONCLUSIVE. An inconclusive
result or missed threshold does not authorize another run or scalar-elision work.
No claim of real-resource coverage or Full Rebuild speedup follows even if passed.

## Verification, development cap and stops

- Development is one Coder slice capped at 30 minutes elapsed from its start,
  excluding guarded-runner wait time. If implementation exceeds this, stop and
  seal COST_LIMIT/NOT RUN rather than completing a full parser rewrite.
- Entry: existing guarded Run-Contract-Tests.ps1 only, explicit owned ValidationRoot,
  fresh RunIds task159-controls-01 (optional -02 only for pre-semantic compile/
  wiring repair), task159-screening-01 and task159-adjacent-01.
- New selectors: focused-yaml-g0-controls and focused-yaml-g0-screening. Wire
  both into actual isolated Harness/Production builds, source/build identities,
  shared deadline and bounded artifact retention before work-root cleanup. Verify
  record schema/identity/count/terminal; raw child exits remain authoritative.
- Each invocation <=600s; cumulative external runner elapsed <=1800s including
  failures. Admit a next invocation only with its declared bound remaining.
- Routine compile/wiring repair: at most two control preparation invocations.
  First unexpected control/semantic/protection/budget/evidence identity failure
  stops the entire attempt; do not fix/retry after that frozen failure. Expected
  negative/unsupported controls are successful controls only if frozen truth matches.
- One frozen screening invocation. Build failure or first mismatch stops; no
  repair/retest or later cells. Preserve first failure and list remaining NOT RUN.
- Sole adjacent: focused-yaml-parser-modes once after completed functional
  screening, even if its investment verdict is NO_GO/INCONCLUSIVE.
- Record exact commands, exits, timings, source/input/build IDs, raw observations,
  protected-state hashes and shared-runner environment/process closure receipts.
  No new broad command-line process matcher or kill helper; no retroactive closure
  PASS. Preserve raw errors; distinguish extra administrative limitations.

## Acceptance and review

Functional PASS means generated supported-subset compatibility and expected
unsupported/rejection/cancellation behavior only. Evidence records coverage and
measurement limitations independently. Investment signal is a third verdict.
Performance NOT RUN remains valid after a stop and is never fabricated from builds.

Coder stops all writes and provides stable source/evidence manifests and a Result.
The approved Verifier then reads only that snapshot and receipts: no builds/tests,
new collection, resource access or Coder repair requests. Return one consolidated
finding set for User disposition; P2 follow-ups do not become source BLOCKERs
without the user's stated blocker criteria. Parent records the later verdict
without rewriting original seals. No automatic integration or next POC.

## Next

The authorized Coder and read-only Verifier have completed and stopped. Preserve
the failed Harness draft and original evidence. User decides any new bounded
repair grant; no automatic retry, integration or expanded audit.

## Result — 2026-10-24

- One guarded task159-controls-01 invocation. Actual isolated Harness/Production
  builds: zero warnings/errors. First styles/provider-full/Raw comparison failed,
  0/60 complete; original child and caller exits 1. External 117.4244628 seconds
  includes preparation/build work and is not a parser performance result.
- The first fixture has 52 raw events, 32 Scalars and two complete independent
  Facts in each arm. Validation/reference/Facts/terminal observations match for
  this fixture; Raw/coordinates/syntax diagnostics/fingerprint do not. Retained
  prefix shows implicit tag '?' vs null and flow MappingStart End-position drift.
- No source/fixture/comparator edits or retries after failure. Remaining 59
  controls, screening, adjacent and all performance measurements NOT RUN.
- Coder sealed Result.md, seal.json, source-manifest.json and
  evidence-manifest.json under .codex-artifacts/task159-yaml-g0-screening/ and
  stopped all writes. Original seals/snapshots remain unchanged.
- Independent reviewer verified six source/31 evidence hashes, input/build
  bindings, 165 protected entries, Harness isolation and runner closure. Runner
  cleanup removed and persistent environment unchanged. No new system PID census.
- Consolidated P2 FOLLOW-UP: unexecuted syntax/unsupported location controls at
  YamlG0ScreeningContractTests.cs:85-86 check message format only, not actual
  input-relative line/column bounds promised in support-manifest.md. It does not
  change the first failure; fix before relying on it in any authorized continuation.
- Functional FAIL / Evidence PARTIAL / NO_GO_UNDER_THIS_GRANT / Performance
  NOT RUN accepted by reviewer. No production-source BLOCKER; direction is not
  disproven by absent performance data. Actual runtime model/reasoning metadata
  unavailable; roles inherited without override.
- Later review record: .codex-artifacts/task159-yaml-g0-screening/independent-review.md.
  No Unity, installation, real-resource coverage, Full Rebuild or release acceptance.
