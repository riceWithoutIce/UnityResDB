# TASK-155: Retained trace method identity

## Status

COMPLETE / REVIEW PASS / EVIDENCE PARTIAL — 2026-10-23. Parent task: TASK-154.
User agreed to the proposed next step: repair method identity recognition and
reanalyze existing traces, with no recollection or Full Rebuild. This is a new
bounded diagnostic slice; TASK-154 and its closed F1/F2 remain historical.

## Execution Profiles

- Subagent workflow, no cross-chat dispatch. Coder resdb.coder.deep is sole writer;
  Verifier resdb.verifier.deep reviews only the subsequent stable snapshot.
- Both inherit parent model/reasoning without overrides; disclose unavailable
  actual runtime metadata. Selection reason: trace identity, sampling semantics
  and source/evidence binding. User agreement authorizes this scoped workflow.
- Return findings once to User/Planner. Do not contact Coder for immediate repairs
  during review; no automatic repair loop after frozen analysis failure.

## Objective

TASK-154 completed 24 semantic-equivalent calls but its six final trace analyses
recognized zero methods because ModuleFilePath was ManagedModule. Correct this
reader limitation, using the already collected data to assess retained scanning,
event/Scalar creation, structure validation and candidate-check contexts.
Complete published Full Rebuild <=600s remains the overall goal, not an acceptance
claim of this offline slice. No production parser optimization is authorized.

## Exact retained inputs

Use TASK-154 repair-01 evidence-manifest.json (SHA256
c0aaa8a0bfee0b40a286e3d6b5b9e356064ac8d287c7ef389b8d338bea2d1710)
to bind these six existing ETLX files in fixed order under
`.codex-artifacts/task154-yaml-parser-cost/repair-01/final-attempt-01/`:

1. trace-0-A.analysis.json.etlx
2. trace-0-B.analysis.json.etlx
3. trace-1-A.analysis.json.etlx
4. trace-1-B.analysis.json.etlx
5. trace-2-A.analysis.json.etlx
6. trace-2-B.analysis.json.etlx

For each, use its exact matching trace-N-P.target.json and old analysis JSON.
Also permitted: exact administrative source/build/tool manifests, result/report,
final-result and dependency receipts required to bind the new interpretation.
Raw nettrace hashes may be referenced from the frozen manifest; do not reopen
nettrace or reconvert it. Do not read any .anim/.meta content, metadata or raw
sample directories; do not recurse/search TASK-153 artifact roots. Old decoded
JSON/method names may be inspected during preparation without a measurement claim.

## Scope and implementation

- Only YamlParserCostRules.cs, YamlParserCostTraceReader.cs and minimal guarded
  Harness controls/runner wiring plus a repository-local offline analysis runner.
  Reuse the existing locked SDK, isolated environment and retained TraceEvent
  3.1.23.0 dependencies. No tools/downloads/symbol server or production dependency.
- Add an explicit read-existing-ETLX mode; preserve old trace-conversion behavior
  and frozen outputs. Open inputs read-only and create fresh task-owned outputs.
- Recognize qualified method/type names when the module is a known placeholder
  or unavailable, retaining the evidence strength/source of identity. Use actual
  assembly metadata if available without new dependency or raw reprocessing.
  Exact known qualified type boundaries are required; never broad Contains,
  unqualified-name matches, arbitrary module mismatch overrides or a rule that
  turns every ManagedModule frame into a known production category.
- Validate known module identities and explicit placeholder/empty-module cases,
  wrong module, similar namespace/type prefixes, unresolved names, and nested/
  generic method spelling actually retained in TASK-154 analysis paths.
- Use nearest recognized frame leaf-to-root with mutually exclusive per-sample
  categories and explicit denominators. Preserve overlapping inclusive context
  separately. Distinguish recognized leaf operations from caller-context fallback:
  an unresolved/System leaf above Parser does not prove Parser self CPU cost.
  Preserve top leaf methods, source of recognition, unresolved leaf/frame counts,
  and caller-context-only coverage. No requirement to force all frames/categories
  resolved or to claim separate costs where inlining/names prevent separation.
- Keep same trace target/nonce/PID/start identity and exact endpoint predicates.
  Verify old/new sample counts, allocation ticks/weights/types, measured endpoints
  and whole-trace loss match before interpreting changed categories. Partition
  sums must equal their sample/weight denominators; preserve missing-stack data.
- Report all six windows separately, A/B descriptive context comparisons, and
  whether each original cost hypothesis is supported, weakened or still unknown.
  Residency shares are not CPU percentages, allocation tick weights are estimates,
  whole-trace loss cannot be assigned to a window, inclusive shares do not sum.
  Do not infer exact policy cost from A/B wall-time subtraction or accepted speedup.

## Controls, budgets and stops

- Use guarded project-service runner, focused-yaml-parser-cost (extend with new
  identity/ETLX controls); build actual isolated Harness and Production graphs and
  isolated reader, no direct dotnet/FixtureProject output reuse.
- At most two primary development invocations, each <=600s and <=1200s cumulative
  executed preparation. Bounded compile/wiring/fixture corrections permitted
  within that allowance with original errors retained. No adjacent/full suite,
  collector capability, target Provider parse, source acquisition or new tracing.
- Freeze source/build/rules/input identities after generated PASS. One offline
  six-file analysis attempt <=600s, no retry/extension/alternate input. Bound
  each output and command using existing guards, fresh RunId and ledger. Hash
  exact retained inputs before/after and preserve old outputs unchanged.
- Stop the fixed analysis on first identity/window/counter drift, missing evidence,
  output cap, exception or deadline; preserve raw error and later NOT RUN entries.
  Partial resolution is an evidence limitation, not authority for extra passes.
- All artifacts/cache/temp under this repository. Preserve dirty state and frozen
  TASK-154 evidence. No Unity/MCP/Service/ZT/Full Rebuild, new measurements, external
  process termination, commit/reset/push, cleanup or AIServer Memory/Wiki queries.

## Review admission and result

Stable source/evidence manifests, exact commands/RunIds/budgets, original errors,
input/output bindings and protected-state/owned-child closure receipts precede
review. Verifier reads only declared stable source, JSON/log/manifests and reports;
no ETLX/nettrace decode, raw asset access, build/test/reanalysis or expanded audit.
Hash-only checking of declared ETLX is permitted. Findings return once and review
stops after original scoped issues and adjacent evidence are resolved/disclosed.

Functional PASS requires correct identity controls and invariant-preserving
offline interpretation; Evidence COMPLETE/WARNING/PARTIAL is separate from how
much attribution remains INCONCLUSIVE. No Unity/performance/release acceptance.

## Next

Actor: User/Planner. Discuss optimization of scan/token and parser/event allocation
paths from the retained evidence; no further implementation or measurements are
authorized. This scoped review is complete and stopped with no new finding.

## Result and independent review — 2026-10-23

Primary 17/17, actual isolated Harness/Production/reader builds zero warnings/errors,
69.8267871s preparation. Single offline analysis 6/6, 8.3271084s reader attempt;
no recollection, raw nettrace conversion, Provider or Unity execution. Six reader
children closed. Each window's 25 old/new invariant fields match (150 total).

Placeholder-module method recognition repaired with exact qualified type rules,
source strength and leaf/caller/unresolved coverage retained. Functional PASS;
Evidence PARTIAL. Allocation tick nearest contexts: scan/token 60.693%-62.338%,
parser/event 26.318%-27.626%, structural validation 10.291%-12.561%. Scan recognized
leaf 49.287%-51.921% of full-window estimated weight. These are sampled allocation
contexts, not CPU shares or exact bytes. About half of residency samples remain
unresolved; phase self CPU and candidate-policy independent cost INCONCLUSIVE.

Independent Verifier returned no new finding and stopped review. Rehashed 62
evidence files and 30 protected inputs/admin files (ETLX hash-only); checked eight
declared live/copy source pairs, the 407-entry source-manifest differences and
original-output closure receipts. Full live source aggregate/other old output
rehashing was not claimed. Production hash retained by frozen binding.

Stable evidence: `.codex-artifacts/task155-trace-method-identity/`; report.md,
analysis.json, stable-snapshot.json, independent-review.md. Manifest SHA256
873fd420d3891de31f851a0ba86b9e51c7d5d37b73ee16ad32bc94211b65f31a.
Review and live card closure are later administrative additions; original seal,
frozen card and manifests remain historical and unchanged. No accepted speedup,
Full Rebuild, Unity or publication result.
