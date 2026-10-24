# TASK-151: Unity YAML resource profiles

## Status

SOURCE/GENERATED SELF-CHECK COMPLETE — 2026-10-23. Parent task: TASK-150.
User approved the resource-family discussion and the first contract/fixture
stage. Current parent is the sole writer; no subagent or cross-chat dispatch.
Independent Verifier requires approval under the user's current AGENTS.md and
is not included in the parent's self-check. Actual model/reasoning metadata is
unavailable; no override or inference from a profile name.

## Objective and hypothesis

Establish resource semantics before optimizing low-reference-density YAML.
TASK-150 bounded samples include AnimationClips with millions of events and few
external Facts. This motivates a candidate, not proof that projection dominates
YamlDotNet scanning, Scalar construction, validation or whole-build wall time.
The complete published Full Rebuild target remains <=600s.

## Authorized stage

- Internal profiles: Default, MaterialHybrid, ValueDenseCandidate, GraphReference.
- Stateless per-document classification using reviewed extension plus class/root.
  Unknown classes/roots and script-defined documents retain Default. Extensions
  alone never select optimized semantics; class/root classification is not a
  claim that the document contains no references.
- ValueDenseCandidate initially identifies AnimationClip/class74/.anim only.
  AnimationClip object curves, pointer mappings and animation event object
  parameters may contain references. Never skip the entire clip or assume zero
  Facts. Prefab/Scene can also contain mixed component documents.
- Provider/parser accept an explicit internal profile, defaulting to Default.
  All profiles execute the existing validation/projection unchanged in this
  stage. Production callers do not automatically classify/select profiles.
  Automatic per-document activation is a later slice, including document reset
  and mixed-file/V4 behavior; no file-wide semantic override is activated here.
- Current Material ValidateOnly semantics remain contextual and independent of
  profiles, including repeated collection entries and texture references.
- Six generated family cases: AnimationClip, Material, Prefab, Scene, Controller,
  script-defined asset. Two controls cover selector isolation and failure/UTF-8/
  cancellation preservation. Fixed expected Facts include paths, document
  identity, relation and positions; compare diagnostics, full events/fingerprint
  and Provider terminal protocol across Default/profile.

## Scope and limits

Provider profile helper and optional internal parameters, focused Harness test,
guarded Program/csproj/runner wiring, this card and a dated contract/ROADMAP note.
No dependency/engine change, source routing expansion, new subtree skip,
concurrency/Writer/queue/threshold change, installation or real resource run.
No Unity launch, Full Rebuild, commit/reset/push or deletion of prior evidence.
Retain existing dirty/untracked state. Tests use generated local data only.

The current source extension registry is `.prefab/.unity/.mat/.asset/.anim/
.controller`. `.playable`, physics materials and other examples discussed during
format alignment do not expand supported production coverage in this task.

## Verification and evidence

Primary: focused-yaml-resource-profiles. Adjacent: focused-yaml-parser-modes.
Use the existing isolated guarded Run-Contract-Tests.ps1 runner with explicit
600s maximum per invocation, independent Harness/Production graphs and existing
environment checks. Routine compile/fixture/wiring corrections are in scope;
retain initial failures. Stop on a semantic conflict or protected-state impact.
No performance or independent-review PASS from generated self-checks.

Initial exploratory validation ran before guarded wiring was ready: a direct
Harness build succeeded with zero warnings/errors; six initial profile cases
and eight parser cases passed. The first manual test invocation failed before
suite entry because the synthetic project lacked Assets; a subsequent local
synthetic project corrected the setup. These probes used existing FixtureProject
build output and have no isolated build/environment provenance; they are not
the formal acceptance evidence. No genuine pre-edit task snapshot was captured;
do not mislabel a later manifest as a pre-edit baseline.

## Stable source result — 2026-10-23

Functional verdict: PASS for source/generated self-checks.
Evidence status: PARTIAL; independent review NOT RUN, runtime and Full Rebuild
NOT RUN, performance NOT ESTABLISHED.

Formal isolated runner results, each within its 600s invocation maximum:

- `focused-yaml-resource-profiles`: 8/8, 73.612s, RunId
  `task151-profiles-01`.
- Adjacent `focused-yaml-parser-modes`: 8/8, 54.213s, RunId
  `task151-parser-modes-01`.
- Both runs independently built Harness and Production: four builds total,
  zero warnings/errors. Persistent environment unchanged; owned run roots removed.
- Both runs bind the same 400-input source manifest digest:
  `ea7dba6ad60ab89bb424d19e7b98e5cdf460a7c2ca80c727c13652c9ea43d7c6`.

Formal evidence is retained under
`.codex-artifacts/unityresdb-validation/evidence/project-service/` in the two
RunId directories. The stable result is
`.codex-artifacts/task151-yaml-resource-profiles/stable-result.json`; the frozen
review snapshot and hash inventory are in the adjacent `stable-snapshot/`.
The snapshot captures current source and results, not an edit baseline or a
TASK-151-only Git diff. Existing dirty/untracked history remains outside any
claim of complete pre/post protection comparison.

Only documentation was finalized after formal tests. All test-manifest inputs
must match current source before snapshot sealing; no test rerun is needed for
this documentation-only closure. Independent Verifier remains pending approval.

## Remaining slices

After this stable stage, define/authorize the actual AnimationClip optimization
mechanism and its expected removed work. YamlDotNet traversal/validation is still
full: reference-output suppression alone cannot claim removal of engine costs.
Only then consider equal-input focused cost evidence, separate real-resource
diagnostics and finally another authorized Full Rebuild.
