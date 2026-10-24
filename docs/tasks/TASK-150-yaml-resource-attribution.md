# TASK-150: YAML resource attribution

## Status

SOURCE / GENERATED SELF-CHECK PASS; INDEPENDENT REVIEW PENDING — 2026-10-23.

- Parent task: TASK-149 (Attempt4 evidence remains immutable).
- Authorization: User explicitly requested “开始执行归因切片”, then “继续”.
- Current execution: parent session continues the implementation already started
  before context handoff. No new agent or cross-session dispatch is authorized
  or performed by this continuation. Independent review is a separate pending
  gate; do not describe the parent's self-check as independent verification.

## Objective and hypothesis

Identify which completed ordinary-YAML resources account for the byte-heavy,
low-reference-density interval. Existing route totals cannot identify paths,
Unity class IDs or event composition. Add bounded, source-bound opt-in resource
diagnostics before choosing the next parser optimization. This is attribution,
not a speedup implementation or representative performance acceptance.

## Scope

- Optional Provider event/scalar/projected/suppressed/reference-key counters and
  first eight distinct validated class IDs, with explicit truncation.
- Startup receipt v2: union of top 12 Provider-inclusive elapsed resources and
  top 12 source-byte resources, deduplicated by manifest logical path. Ties use
  the other rank, then ordinal logical path, independent of completion order.
- Completed, progress-committed ordinary-YAML resources only. Failed, cancelled,
  inflight and finished-uncommitted resources are not completed samples.
- Per-resource Provider core, underlying source read, Bridge publication and
  identity/meta finalization observations reuse the existing measurement
  boundaries. Distinct start and elapsed fields preserve the route boundary.
- Direct focused and parser-mode regression contracts; stable source manifest
  and result artifacts under `.codex-artifacts/task150-yaml-resource-attribution/`.

## Constraints and non-goals

- Preserve one source stream and one YAML event traversal, accepted input,
  generic duplicate-key safety, Material value-only validation semantics,
  repeated `m_TexEnvs.data`, Facts, failure precedence and publication.
- Counter object/sample collection is opt-in through the existing startup
  diagnostic profile. Default Provider results have no diagnostic snapshot.
- Core excludes nested Bridge callbacks but includes read/decode/hash,
  validation and projection. Source read is nested stream timing, not disk I/O
  or pure parser CPU. Identity/meta time includes its publications. Parallel
  resource totals must not be added as wall time.
- No sparse parser mode, parser engine, concurrency, queue, Writer, threshold,
  budget, settings, real-resource or installed-consumer changes.
- No Unity launch, installation, Full Rebuild, commit, reset, cleanup or push.
  Preserve all prior dirty/untracked state and frozen runtime evidence.
- V1 evidence is not rewritten. V2 is an explicit strict serialization boundary;
  later operational readers must be updated and reviewed before delivery.

## Acceptance and verification

- Focused startup diagnostics: production off/on source/read/Facts and binding,
  bounded deterministic ranks, errors/cancellation, committed-only samples,
  class-ID truncation and nested per-attempt cost accounting.
- Adjacent suite: `focused-yaml-parser-modes` only.
- Both use the existing `Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  entry point and isolated Harness/Production graphs. Routine in-scope fixture
  or compilation repairs are permitted; preserve initial failures/results.
- No fresh operational attempt is authorized by these generated checks.

## Result

- Startup diagnostics: 16/16, exit 0; RunId `20261023T031409018Z`, 54.038 s.
- Parser-mode adjacent regression: 8/8, exit 0; RunId
  `20261023T031603326Z`, 50.829 s. No additional adjacent suite was run.
- Each runner built isolated Harness and Production graphs with 0 warnings and
  0 errors; persistent environment unchanged, owned temporary validation roots
  removed. Evidence remains under the existing validation evidence directory.
- Both tests bound the same source digest:
  `4df944bf10e31f8f765439cf5925b193fc7f27b1d86d5e4c581847a3fb078b41`.
- Earlier missing optional result-constructor argument compilation errors were
  repaired in scope; their original evidence and subsequent 13/13 baseline
  results remain retained, not rewritten.
- The caller already converted the historical `Started` field to elapsed ticks.
  This slice separates start and elapsed storage without changing that boundary;
  no historical elapsed-data corruption or speed improvement is established.
- Functional verdict: PASS (source/generated self-check).
- Evidence status: PARTIAL (independent review pending; no real-resource runtime
  attribution or performance evidence).
- Actual execution: current parent session; no subagent/model override. Runtime
  model/reasoning metadata is unavailable and is not inferred from profile names.
- Stable manifest/result:
  `.codex-artifacts/task150-yaml-resource-attribution/frozen-source.json` and
  `stable-result.json`. Source files remain dirty/untracked; no commit created.

## Next

Independent read-only review of the stable attribution slice, then a separate
decision on delivery/installation and a fresh bounded human-started diagnostic.
No approval for those operational stages is inferred from this implementation.
