# TASK-152: AnimationClip subtree policy

## Status

SOURCE/GENERATED SELF-CHECK PASS; STABLE CODER RESULT — 2026-10-23.
Parent task: TASK-151. The user agreed to the field-level AnimationClip policy
and generated/source stage. TASK-151's independently reviewed snapshot remains
immutable. This card does not authorize operational delivery or production
activation.

## Execution Profiles

- Execution mode: subagent; no cross-chat dispatch.
- Coder: resdb.coder.standard, sole source writer after approval.
- Verifier: resdb.verifier.standard, read-only after stable Coder Result.
- Reasoning/model: inherit the main session at dispatch; no override. Record
  actual metadata only if available, otherwise state unavailable.
- Selection reason: one bounded semantic-policy change with focused checks.
- The user's current AGENTS.md requires approval before starting agents. Request
  approval for this task's Coder and subsequent stable-snapshot Verifier together.
  Do not interpret earlier TASK-151 review approval as approval for these agents.

## Objective and hypothesis

The overall objective remains a complete published Full Rebuild within 600s.
Byte-heavy AnimationClip samples motivate reducing reference-processing work
inside proven value payloads. Current source fully runs YamlDotNet events and
Unity validation before reference normalization. Introduce an opt-in semantic
policy that suppresses reference normalization/consumer work in bounded numeric
keyframe payloads; it does not reduce scanning, Scalar creation or validation.
The critical-path contribution and end-to-end benefit remain unproven.

## Scope

- Provider's internal AnimationClip policy and bounded per-document context;
  minimal parser/projection/consumer/event metadata wiring as required.
- Explicit `ValueDenseCandidate` only; retain Default and existing production
  callers unchanged. Policy requires class74 and the actual AnimationClip root,
  resets at every document, and must not bleed into mixed/unknown documents.
- Initial candidate paths are the keyframe sequence
  `AnimationClip.<family>[*].curve.m_Curve`, where family is one of
  `m_RotationCurves`, `m_EulerCurves`, `m_PositionCurves`, `m_ScaleCurves`.
  Recognize actual container context, never a dotted-string/prefix match.
- Each candidate is a sequence of keyframe mappings. The reviewed scalar or
  scalar-component fields are `serializedVersion`, `time`, `value`, `inSlope`,
  `outSlope`, `tangentMode`, `weightedMode`, `inWeight`, `outWeight`. Component
  mappings permit only x/y/z/w keys and scalar values. No additional numeric
  range/float-conversion rules. Generic syntax/duplicate rules still apply.
- Candidate payloads use ValidateOnly with complete syntax/structure traversal
  and shape guards. Unknown key/container shape, nested object mapping or
  fileID/guid/type inside the candidate explicitly fails the attempt with a
  bounded policy failure. Do not silently accept and omit a reference; no replay,
  second pass, whole-subtree buffering or engine fallback. Outside candidate
  paths, unknown fields/structures retain normal reference extraction.
- Do not skip the parent family/curve descriptor: path/script/other metadata,
  `m_PPtrCurves`, all `m_Events` and their objectReferenceParameter, and all other
  document fields continue extraction. Float curves and compressed payloads are
  outside this first whitelist.
- Add `focused-animation-subtree-policy` to the existing isolated runner,
  Harness-only Program/csproj wiring and bounded source/build-bound artifact.
- Dated contract/ROADMAP note and this card. Record that the earlier TASK-151
  no-behavior-change result remains true of its frozen stage; this stage adds an
  explicitly selected candidate behavior and stricter candidate-shape rejection.

## Constraints and non-goals

Keep purpose, resource profile and subtree policy separate. Material's current
value collection/texture semantics remain unchanged. Never use the AnimationClip
policy to relax duplicate-key rules. Keep coordinates, indices, success Facts,
reference diagnostics, document summaries, full diagnostic events/fingerprints
and terminal/publication semantics unchanged on the accepted whitelist.

Keep one stream and one traversal; validate even suppressed descendants; no
committable output after a failed/cancelled policy attempt. Default behavior
must still accept its previous inputs. Candidate-only rejection is not silently
reclassified as Default success. Internal explicit selection is not automatic
production activation; class/root guards are required even with a caller-supplied
profile. No new file extensions, dependencies, parser engines, concurrency,
Writer/queue tuning, settings/threshold changes or production routing switches.

No real/private/large resource scan, Unity/MCP launch or use, consumer install,
Full Rebuild, commit/reset/push or evidence cleanup. All new artifacts stay under
this repository. Preserve historical dirty/untracked state. Do not query AIServer
Memory/Wiki. Coder must stop on semantic conflict or protected-state impact;
Verifier remains read-only and returns findings once to the parent/user.

## Acceptance Criteria

- [x] Exact-path opt-in policy with document reset; unknown class/root and
  lookalike nested fields never trigger it. Default and other profiles unchanged.
- [x] Generated whitelist fixtures with independent expected Facts: object
  curves, event parameters, descriptor references, references before/after the
  candidate and next-document references retain positions/indices/identity.
- [x] Default/candidate accepted-input equivalence for Facts, diagnostics,
  summaries, full diagnostic events/fingerprint and successful terminal.
- [x] Reference injection and unknown shape inside candidates cannot silently
  succeed; unknown branches outside candidates still extract their references.
  Cover flow/block, empty/multiple sequences and document/container reset.
- [x] Generic duplicate/syntax/alias/UTF-8 errors remain failures; cancellation
  while inside suppressed payload retains noncommittable terminal behavior.
- [x] Equal generated input has unchanged parser event/Scalar counts and fewer
  reference normalizations/consumer descendant events. Assert work removal,
  never a wall-time threshold or representative speedup from synthetic data.
- [x] Guarded focused suite and adjacent parser suite pass; each builds isolated
  actual Harness and Production graphs without test-only production coupling.
- [x] Stable source/evidence hash inventory and original failure receipts are
  retained for independent Verifier; never label self-check as independent review.

## Gate Classification

Functional hard gates: omitted/changed accepted references, invalid candidate
silently accepted, Default regression, validation/cancellation/publication drift,
task-scoped test failure or protected-state impact.
Evidence remains PARTIAL for runtime/performance/operational acceptance even on
source/generated PASS. No predeclared performance gain from local work counts.

## Verification

Use only `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
with explicit repository-local `.codex-artifacts/unityresdb-validation` root and
fresh TASK-152 RunIds. Primary selector `focused-animation-subtree-policy`;
one adjacent selector `focused-yaml-parser-modes`. HardTimeoutSeconds 600 per
invocation. Use the existing SDK environment/lock/source/build ledger controls;
do not use direct dotnet builds or existing FixtureProject outputs.

Bounded development self-check allowance: at most three primary invocations and
one adjacent invocation, 1800s cumulative runner elapsed, each <=600s. Routine
compile/wiring/fixture repairs may proceed within that allowance, preserving all
failures and assertions. Do not expand suites/retry frozen acceptance to seek a
favorable outcome. Stop on semantic conflict, protected-state impact or exhausted
budget; report unresolved evidence honestly. No tests expected beyond 10 minutes.
After stable PASS, Verifier reads evidence rather than repeating these checks.

## Result

The user approved this task's Coder and subsequent stable-snapshot Verifier.
Coder `/root/task152_coder` inherited parent model/reasoning without an override;
actual model/reasoning metadata was unavailable. This is a Coder self-check,
not independent review. Parent prepared a pre-edit 400-input source inventory.

- `task152-animation-01`, `focused-animation-subtree-policy`: 8/8, 76.231s.
- `task152-parser-modes-01`, `focused-yaml-parser-modes`: 8/8, 157.338s.
- Both existing isolated runner calls used `HardTimeoutSeconds 600` and the
  repository-local `.codex-artifacts/unityresdb-validation` root. Total runner
  elapsed 233.569s; primary allowance 1/3 used, adjacent allowance 1/1 used.
  No build/test failures or retry attempts occurred; all original evidence is
  retained. Four isolated builds reported zero warnings and zero errors.
- Source digest for both runs:
  `f47fd4573dfd6ea5f3dfa35727e4a3ae462be9bd6f1bdfdc502fb9941d7614f1`.
  All 402 tested inputs match their live hashes after the tests. Only subsequent
  task/contract/ROADMAP result documentation changed.
- Equal generated input retained 2845 parser events and 2059 Scalars. Reference
  normalization and consumer deliveries dropped from 2845 to 29; deep payload
  descendant deliveries dropped from 2560 to 0. Diagnostic capture intentionally
  still normalizes all events to retain its complete stream and fingerprint.
- Independent expected Facts cover four families, descriptor/curve references,
  object curves, event parameters, non-whitelisted float curves, unknown outside
  fields and the next document. Default and Material behavior remain unchanged.
- Candidate shape failure is immediate: an unsupported container can reject
  before a later syntax error. Valid schema prefixes retain generic duplicate,
  syntax, alias and strict UTF-8 failures. Mid-payload cancellation and schema
  failure retain noncommittable terminals even after provisional Fact batches.
- Baseline comparison found exactly seven expected modified existing tested
  files plus two new source files; no baseline input is missing. TASK-151's
  frozen 421-file snapshot was rehashed unchanged. This is scoped protection
  evidence, not an assertion that all historical dirty/untracked state has an
  exhaustive content baseline.

Stable source/evidence inventory and Coder result are under
`.codex-artifacts/task152-animation-subtree-policy/`. Functional source/generated
verdict: PASS. Runtime/performance/operational evidence: PARTIAL / NOT RUN.
No real resource read, Unity/MCP operation, installation, Full Rebuild, production
activation, commit/reset/push or evidence deletion was performed.

## Next

Parent consumes the frozen Coder result and admits the already approved
read-only Verifier. Findings go to the user once; no automatic repair after
independent findings. Do not activate production or enter delivery/runtime gates
without separate authorization.
