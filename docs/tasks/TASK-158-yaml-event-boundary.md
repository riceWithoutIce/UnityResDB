# TASK-158: YAML syntax input boundary

## Status

SOURCE COMPATIBILITY PASS / INDEPENDENT REVIEW COMPLETE / EVIDENCE PARTIAL —
2026-10-23. Parent task: TASK-156. One administrative P2 FOLLOW-UP remains for
User disposition; no source BLOCKER. Performance and delivery remain unrun.
After TASK-157's nonconforming stop, the user explicitly said to start executing
the first compatibility-refactor slice. This task implements only the design in
`.codex-artifacts/parser-allocation-screening-20261023/step1-event-boundary.md`.

## Execution Profiles

- Subagent workflow: one sole Coder resdb.coder.deep, then read-only stable-result
  Verifier resdb.verifier.deep. No cross-chat dispatch or additional agents.
- Inherit parent model/reasoning without override; disclose unavailable actual
  runtime metadata. Profile reason: shared parser input compatibility and exact
  pre/post baseline evidence. Current user execution approval covers both roles
  and the declared bounded checks. No additional approval between stages.

## Scope and expected behavior

YamlDotNet 18.1.0 remains the only engine. Introduce an internal readonly ResDB
raw syntax input, marks and styles, with an engine adapter. Make
UnityYamlValidationState and diagnostic construction consume that input rather
than ParsingEvent/NodeEvent subclasses. Keep YamlDotNet parsing and exception
normalization in its engine-facing adapter/orchestration.

Allowed production-source changes: YamlDotNetUnitySyntaxParser.cs,
UnityYamlValidationState.cs and new directly required syntax-input/adapter types.
Minimal generated-control Program/csproj/guarded-runner wiring and dated parser
contract/task notes are allowed. Do not change reference consumer, semantic
policies, Facts, existing syntax/reference/summary models, fingerprints, routing,
queues, settings, dependency/lockfiles or accepted syntax.

Raw input carries event kind (including alias/unsupported), original start/end
marks, node-metadata presence, normalized tag/anchor, owned immutable Scalar text,
and original style representation. Preserve unsupported-event failure identity
where required. Mapping/sequence styles and scalar styles remain distinct.
Validator still derives document index/depth/key role/context; producer hints
cannot bypass duplicate/root/container/policy checks. Envelope SourceLine remains
separate from original parser event marks. No coordinate constant/offset fix.

No new lexer, engine switch, borrowed buffer, scalar elision, string/object pool,
retention handshake or performance experiment. No wrapper object/closure required
per event merely to recover an engine object. Existing strings retain ownership.
One Parser.MoveNext stream supplies validation/reference/diagnostic observations.
No hidden second Provider parse to acquire missing outputs.

## Historical dirty state

Capture initial git status and exact affected source hashes. Preserve TASK-157's
CompactParserPoc.cs, unvalidated snapshots, failed outputs and dirty wiring. Do
not run focused-compact-parser-poc, reuse FixtureProject outputs or copy its draft
parser/comparison as the new oracle. Program/csproj/runner edits needed for the
new selector must preserve and attribute old TASK-157 lines; do not reset or
silently clean them. If that dirty wiring prevents guarded setup, report the
actual prerequisite stop rather than using direct dotnet.

## Fixed comparison sequence

S1 — Implement only Harness observation/capture and guarded selector
`focused-yaml-event-boundary`, before changing the production parse path. Reuse
reviewed generated fixture truth from existing parser-mode/resource-profile/
Animation controls, not TASK-157. Freeze fixture text/options and hand-expected
positive reference/path/coordinate assertions. Produce bounded rolling event,
coordinate, reference, diagnostic and terminal digests plus first-difference
details as needed; do not store unbounded lists. Baseline case records need
actual source/build/input identities and original success/failure fields.

S2 — Capture the baseline once through the guarded runner with actual isolated
Harness and Production builds. Each parse uses one traversal; observation modes
are explicitly named. Bind original diagnostic options/profile/cancellation
settings. Before touching the engine path, seal baseline outputs/fixture manifest
and source/build bindings. Missing baseline evidence is a stop, not permission to
generate old truth from the refactored implementation.

S3 — Perform only the raw input/validator/diagnostic refactor. Freeze the candidate
and run one compatibility comparison against that baseline. Event fields and
coordinates must match independently of the unchanged production fingerprint.
Compare complete ordered reference/Fact identity, field path/relation/fileID/type,
source/target identity, evidence positions/indices; never reduce to target GUID.
Compare document summaries, event/scalar/style/depth counts, diagnostics and
terminal/failure code/message. Include deterministic cancellation checkpoints.
Each expected invalid fixture is a successful control only if both old/new match
its independently stated expected failure; unexpected failure or drift stops.

S4 — Only after S3 passes, run the sole adjacent selector
`focused-yaml-parser-modes` once on the same stable source, then seal for review.

Required generated coverage: Material repeated data and value-only contexts,
Animation candidate guards with positive references before/after payloads, mixed
class/root lookalikes, directives/multiple documents/stripped/comments, flow/block
collections, plain/single/double/literal/folded and empty scalars, original marks,
alias/merge/tag/duplicate/syntax/UTF8 errors, diagnostic option combinations and
cancelled noncommittable terminal. Use the existing supported restrictions; do
not introduce new grammar requirements or relax failure expectations.

## Runner budget and stops

Only existing guarded Run-Contract-Tests.ps1 with explicit repository-owned
validation root and fresh TASK-158 RunIds. No direct SDK/selector/FixtureProject
invocation, no old engine output reuse. Keep raw child exit authoritative even
when subsequent shell reporting succeeds. Every invocation <=600s; cumulative
runner elapsed <=1800s, failed commands included.

Allowance: up to two baseline-primary preparation invocations for routine
compile/wiring repair before any frozen baseline acceptance failure; one frozen
candidate comparison; one adjacent invocation. Candidate compile/build failure
also stops that comparison; do not repair and rerun under the same grant.
No widening selectors, full regression or repeating baseline after candidate.
Stop first unexpected fixture failure, semantic drift, missing identity,
protection impact, runner/budget failure. Preserve initiating error, original
outputs and later NOT RUN cases. Do not weaken comparator, amend fixture truth,
edit source after a frozen comparison failure or continue to another invocation.

All new build/cache/temp/log/evidence under repository-owned roots. No real
resource/sample/nettrace/ETLX/Unity/MCP/Service/ZT/installation/Full Rebuild,
downloads, tool/fork/dependency changes, commit/reset/push, cleanup or AIServer
Memory/Wiki queries. This is source compatibility acceptance only, no speed claim.

## Stable result and review

Coder stops source/evidence writing before declaring stability. Preserve exact
commands, exits, budgets, initial dirty state, baseline/candidate source/build
bindings, generated expected truth, observations, first failures, source delta,
protected-state and owned-process/environment closure. Snapshot declared sources
and immutable evidence with hashes, including original baseline.

Verifier reads only that stable source/admin JSON/log/manifest/report, without
build/test/rerun or new evidence collection. Review frozen scope, exact baseline
equivalence, event ownership, failure/coordinate behavior, dirty preservation and
declared check evidence. Return findings once to user, no direct Coder repair
request or automatic repair loop. Stop review after original scoped issues close
and deferred items are explicit. BLOCKER uses the user's supplied definition.

Functional PASS is compatibility acceptance; Evidence classification must disclose
unrun/incomplete cases and protection limits. Engine/retention POC, performance,
consumer installation, Unity and publication remain separate future gates.

## Next

The authorized read-only Verifier has completed. Consolidated findings/result
return once to User; no repair or retry is inferred. Coder evidence is under
`.codex-artifacts/task158-yaml-event-boundary/report.md`; the later review is
`.codex-artifacts/task158-yaml-event-boundary/independent-review.md`. Original
stable manifests/snapshots remain unchanged; this live task-card update is a
later administrative addition.

## Coder result — 2026-10-23

- S1/S2 froze generated fixture truth and the pre-refactor engine before S3.
  One baseline invocation passed 128/128 observations, with actual isolated
  Harness and Production builds and complete source/build identities.
- S3 introduced readonly raw input/mark/distinct-style types and its YamlDotNet
  adapter. Validator and diagnostic creation consume ResDB input; engine parsing
  and exception normalization stay in orchestration. No semantic policy,
  consumer, Fact, route, output-model or fingerprint change.
- The sole frozen candidate comparison passed 128/128 against that baseline.
  Capture/comparator/fixture source stayed byte-identical. Adjacent parser-modes
  passed 8/8 on the same candidate source digest.
- Every invocation had a 600-second bound; actual external wall totals were
  210.6967688 + 47.7753586 + 44.6486584 = 303.1207858 seconds, below 1800.
  All raw runner exits were 0; no retry, direct SDK/selector run or widened suite.
- Historical dirty state, including TASK-157 draft/wiring and failed evidence,
  was preserved. No ZT/sample/trace/Unity/MCP/Service/install/Full Rebuild access.
- Functional PASS is generated source compatibility only, pending independent
  review. No representative performance or runtime/publication acceptance.
- Coder inherited the parent model/reasoning without override; actual runtime
  model/reasoning metadata is not exposed and is not claimed as verified.
- Final administrative seal script stopped with `task158_closure_incomplete`
  (exit 1). Its broad command-line matcher can include the reporting shell's
  ancestry, and did not serialize its triggering process list before throwing.
  The script was not repaired or rerun. A subsequent read-only snapshot matched
  only its own reporting ancestry; this cannot reconstruct the triggering list.
  All three guarded runner receipts independently show successful run closure,
  cleanup `removed` and persistent environment `unchanged`. Overall evidence is
  PARTIAL for the additional administrative closure check, with Functional PASS
  for the completed generated source checks. This stop goes to Verifier/User.

## Independent review — 2026-10-23

- Functional PASS / Evidence PARTIAL; no source BLOCKER. All four admission
  hashes, ten source live/snapshot entries and ninety evidence entries matched.
  Baseline/candidate build bindings, unchanged capture/truth/comparator,
  128/128 comparison, 8/8 adjacent results and three runner closures were verified
  from existing records. No builds, tests or new collection were performed.
- Single consolidated finding: P2 FOLLOW-UP at seal-result.ps1 lines 42/54.
  Broad process matching can include the reporting shell, and the original
  triggering list was not serialized. The extra administrative closure cannot
  be retroactively passed. It does not overturn the independent runner receipts.
- User disposition of this evidence limitation is pending. No fix, rerun or
  expanded audit was started. Performance, Unity, installation and publication
  remain outside this source compatibility acceptance.
