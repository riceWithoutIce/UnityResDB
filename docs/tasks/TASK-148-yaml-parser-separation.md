# TASK-148: Unity YAML Parser responsibility separation

## Status

SOURCE/GENERATED COMPLETE / INDEPENDENTLY REVIEWED — 2026-10-22.
Functional PASS / Evidence WARNING; 0 findings, 0 BLOCKER. User's "好的 继续"
authorized bounded source/generated implementation and sequential Coder -> stable
Result -> independent read-only Verifier. Both stages are complete. Delivery,
consumer operations and a new real Full Rebuild remain outside this grant.

- Parent task: `TASK-147` (retain frozen runtime evidence).
- One task with two internal slices; no new Codex conversation.

## Execution Profiles

- Execution mode: subagent; sequential Coder -> stable Result -> read-only Verifier.
- Coder: `resdb.coder.deep`, sole implementation writer.
- Verifier: `resdb.verifier.deep`, independent review after stable Coder FINAL.
- Reasoning: native main-session inheritance, no override; report unavailable
  actual model/reasoning metadata as unavailable rather than infer it.
- Selection reason: shared syntax/semantic state, event boundaries, cancellation,
  diagnostic compatibility and ordinary/V4 reuse. No further delegation.
- Dispatch uses native main-session inheritance; no separate reasoning override.

## Objective and hypothesis

Make the existing Unity YAML pipeline's responsibilities and processing modes
explicit without changing accepted input, reference meaning or publication rules.
Separate syntax/Unity structure validation, contextual semantic policy, reference
projection and diagnostic output. Keep ordinary and V4 execution on the same core.

Source facts: production uses YamlDotNet; Parse and ParseReferences share ParseCore.
Material value-only children still receive normalized reference-event callbacks,
but their Consumer already avoids nested reference frames and evidence paths.
UnityYamlReferenceEvent is a readonly record struct, not an assumed per-event heap
allocation. Diagnostic events have a separate richer representation.

TASK-147's expensive ordinary-YAML window does not identify Material files or a
specific function. Earlier value-only suppression may remove ResDB normalization
and callback work; it does not remove YamlDotNet scanning/event/Scalar costs.
Neither a measured regression nor representative speedup has been established.
The strategic product target remains a complete valid Full Rebuild <=600s, but
this small task accepts responsibility separation and equivalent outputs only.

## Scope

- Unity YAML Provider sources: YamlDotNetUnitySyntaxParser.cs,
  UnityYamlMaterialSemantics.cs, UnityYamlReferenceEventConsumer.cs,
  UnityYamlReferenceProvider.cs and UnityYamlSyntaxModels.cs; narrowly necessary
  internal helpers in that same production project are allowed.
- Focused Harness tests in ProjectService.Poc, selector registration in Program.cs,
  production test exclusions in its csproj, and narrow existing guarded runner
  wiring for the new selector. Do not create a parallel validation framework.
- One dated clarification in docs/contracts/external-source-parser-v1.md, this
  task card and Planner's ROADMAP entry. Do not rewrite historical decisions.
- Generated data, baseline copies, SDK/cache/temp and evidence stay under
  .codex-artifacts/task148-yaml-parser-separation/ with task-local ValidationRoot.

## Frozen design and constraints

| Responsibility | Owner | Boundary |
| --- | --- | --- |
| Stable bytes, identity, content hash, decoding and read cancellation | Existing Stable Reader | No second complete read or new filesystem observation |
| YAML syntax and underlying event generation | Existing YamlDotNet engine | No replacement engine or fallback |
| Unity envelope, root/document/container structure and supported node restrictions | Unity validation state | Validation continues independently of reference output |
| Context meaning, duplicate-key policy and value-only classification | Shared Unity semantic policy | One rule source for validation and projection |
| Reference recognition, paths, normalization and Facts | Reference Consumer/Provider | No database, engine-selection or scheduling ownership |
| File/range concurrency, bridge and publication | Existing execution layer | No change in this task |

This table defines ownership, not a requirement for a class/interface per row.
Prefer small internal state/helpers over a new framework or plugin system.

1. Explicit invocation purpose distinguishes ReferenceExtraction from
   StructureValidation. Full diagnostic events, fingerprints and retained
   document summaries are separate output options, preserving current defaults
   and entry-point behavior. Keep Parse/ParseReferences compatibility wrappers
   where useful; do not add user-facing settings or wire/protocol fields.
2. Per-subtree policy distinguishes ExtractReferences from ValidateOnly. For the
   existing verified class-ID/root/path Material contexts, ValidateOnly continues
   syntax, Unity structure, contextual constraints and cancellation while omitting
   internal reference projection. It is not raw byte/line skipping or a second
   parse. No complete subtree/event list/Scalar copy is buffered.
3. Move Material-specific decisions behind the shared policy; the generic event
   traversal does not invent its own field-name allowlist. Preserve current
   semantics exactly, including ValueProperties duplicate acceptance and legacy
   m_TexEnvs repeated data occurrences. Do not silently tighten to data-only or
   loosen other contexts. Any unresolved semantic change returns to User/Planner.
4. In reference mode, emit the minimal balanced subtree boundaries needed by the
   Consumer; suppress internal ResDB reference-event normalization/callbacks where
   diagnostics do not require them. Resume correctly at the next sibling and
   document. Do not skip underlying syntax validation, policy state or required
   diagnostic output. StructureValidation produces no reference Facts/callbacks.
5. Diagnostic on/off cannot change Facts, reference diagnostics, acceptance or
   failure codes. Preserve full diagnostic event order, positions and fingerprints
   when requested, including value-only contents. Preserve initiating failure and
   cancellation behavior and Provider provisional rollback/terminal protocol.
6. ordinary_yaml and V4 lane Providers use the same purpose/policy implementation.
   V4 remains document-range execution with its existing coordinate transform,
   summaries, integrity and no-fallback rules, not another Parser engine.
7. MetaYamlAdapter is documented as a distinct semantic parser over YamlDotNet;
   its implementation and accepted semantics are unchanged. Do not force Meta
   through Unity document envelopes or build a generic cross-format framework.
8. Preserve inherited dirty/untracked files, old evidence and consumer state.
   All SDK entries use existing isolated locked tooling with process
   DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false and persistent-environment checks.
   Harness and real Production graphs remain independently buildable.

## Internal slices

- S1: separate validation/policy/projection ownership and explicit invocation
  purpose/options; characterize baseline behavior before edits. No semantic change.
- S2: connect ValidateOnly to early reference-output suppression, preserving
  balanced handoff, full diagnostics and shared ordinary/V4 behavior.
- Both slices form one stable implementation Result and one independent review.

## Non-goals

- No replacement of YamlDotNet or activation of StrictUnityYamlParser POC.
- No duplicate-key policy repair, new value-only fields, broader reference
  recognition or coverage/schema changes.
- No Meta rewrite, threshold/concurrency/queue/Writer tuning, new production
  profiling subsystem, package delivery, installation or real Full Rebuild.
- No Unity/MCP/Service launch, private-resource read, AIServer Memory/Wiki query,
  external process termination, workspace cleanup or Git stage/commit/push.

## Acceptance Criteria

- [x] Responsibilities, explicit purposes/options and per-subtree policy are
  documented and exercised through actual production code, not test substitutes.
- [x] Fixed generated golden fixtures preserve exact ordered Facts/reference
  diagnostics, paths/coordinates, failure codes and file terminal behavior.
  Expected goldens are independent; comparing two modes alone is insufficient.
- [x] ReferenceExtraction and StructureValidation agree on validity/failure for
  valid and invalid documents, with diagnostics on/off and current defaults.
- [x] Value-only suppression resumes at siblings, subsequent documents and
  modern/legacy Material forms. Non-Material/class/path lookalikes do not skip;
  m_TexEnvs references and repeated occurrence indices remain intact.
- [x] Syntax/UTF-8/node restrictions, current duplicate rules and cancellation
  inside skipped content remain enforced; provisional work cannot complete after
  failure. Diagnostic event stream/fingerprint and position goldens stay intact.
- [x] Harness-only counters prove zero internal reference delivery for ValidateOnly
  contents and nonzero underlying validation activity, with balanced boundaries
  and bounded state. No assumed per-event allocation or elapsed-speedup claim.
- [x] Generated ordinary Provider and V4 lane/coordinate cases exercise the shared
  implementation, including required document summaries; adjacent suite passes.
- [x] Harness and actual Production graphs build without errors; test helpers and
  selector registrations remain outside Production. Stable source/evidence Result
  declares exact changes, warnings, failed checks and all unrun external gates.

## Gate Classification

- Functional hard gates: semantic equivalence, complete required validation,
  output/state ownership, bounded suppression and focused/adjacent checks.
- Evidence warnings: generated inputs only; unmeasured real workload frequency,
  critical-path impact, allocations and overall performance. These do not become
  source-functional failures or representative performance PASS.
- Current functional verdict: PASS_SOURCE_GENERATED; evidence status: WARNING.

## Verification

- Proposed primary selector to add: focused-yaml-parser-modes, on the existing
  Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 guarded runner under
  Packages/com.rice.unity-resdb/; explicit ValidationRoot/RunId and 600s deadline.
- One named adjacent suite: focused-yaml-event-paths, including existing Material
  controls. Reuse adequate evidence; no full regression or benchmark matrix.
- Authorized implementation grant: at most600s cumulative active SDK/build/self-check
  time for routine compile/wiring/fixture corrections, preserving failure receipts.
  Then one frozen acceptance chain <=600s total for both graph builds and named
  focused/adjacent checks; first failure stops, no automatic frozen retry.
- This source/generated grant authorizes the bounded SDK checks above. A semantic
  conflict, protected-state impact or budget exhaustion returns to User/Planner.
- Stable Result includes genuine pre-edit task-owned baseline copies/hashes,
  exact task delta, source/command/evidence binding and actual gate limitations.
  Verifier starts after stable FINAL, reads only frozen scope and adjacent risk,
  returns findings once; User decides any repairs. No expanded audit.

## Result

2026-10-22: task contract prepared. No implementation, tests, agent dispatch,
consumer operation or performance conclusion.

### Coder stable Result — 2026-10-22

S1/S2 implemented; source/generated functional checks PASS. Independent Verifier
has not run. Coder used native parent model/reasoning inheritance; actual metadata
was unavailable and no override or further delegation was used.

- Validation state now owns the original Unity envelope/container/document and
  supported-node checks. Shared Material semantics owns duplicate acceptance and
  per-subtree processing policy. Explicit ReferenceExtraction/StructureValidation
  purpose is separate from summary/fingerprint/document-retention options.
- Reference projection suppresses internal ValidateOnly reference normalization
  and callbacks before constructing UnityYamlReferenceEvent when diagnostics are
  disabled. Balanced outer boundaries remain; syntax validation and cancellation
  continue. Requested diagnostics retain the complete original event stream.
  Existing Consumer already avoided nested reference frames/paths; no new saving
  of that work is claimed. The event is a struct, not a claimed heap allocation.
- Ordinary and V4 lane use the same parser/Provider. Generated V4 coverage uses
  the actual range reader, Provider, coordinate transform and retained document
  summaries, not a full V4 executor/integrity/performance acceptance. Meta, Stable
  Reader, execution scheduling, Provider terminal protocol and Writer are unchanged.
  Current duplicate rules, including existing value-property duplicates, remain.
- New independent ordered Fact/path/coordinate goldens, both-purpose failure and
  cancellation matrix with diagnostics off/on, strict UTF-8, full diagnostic and
  fingerprint goldens, provisional failure terminal and Material context controls
  pass. Generated fixture observed 133 validation events, 110 value-policy events,
  24 actual reference normalizations/deliveries, zero internal deliveries and
  109 suppressed events; Consumer retained depth <=3 and one closing skip boundary.
- Pre-edit baseline: focused-yaml-event-paths 14/14 plus its ordinary adjacent
  9/9, Harness/Production clean, 116468ms. One development failure (t148dev1,
  41918ms) was an incorrect fixture expectation omitting the outer SavedProperties
  end event; preserved, then fixture corrected without relaxing production policy.
  t148dev2 passed primary 8/8 (44830ms). t148dev3 passed primary 8/8 and adjacent
  14/14 + 9/9 (99549ms). Development cumulative: 302765/600000ms.
- One frozen acceptance chain t148accept1: PASS, 91118/600000ms, no retry.
  focused-yaml-parser-modes 8/8 and focused-yaml-event-paths 14/14 + 9/9.
  Both selectors rebuilt Harness and actual Production graphs independently:
  four builds, all zero warnings/errors. Persistent environment, restored process
  variable and 638 prior generated files/file set remained unchanged.
- Exact source snapshot: 396 validation inputs,
  662be51bf449e8fff68785af8673f2d7df5bd71f9a3ef14055cd14f4b4543c12.
  Genuine pre-edit copies/digest, frozen copies, task delta, command/environment
  receipts and SDK/build/source-bound evidence are under
  .codex-artifacts/task148-yaml-parser-separation/. Entry files are
  pre-edit/manifest.json, frozen-source.json, task-delta.json, task-delta.patch,
  stable-result.json, t148accept1/check-result.json and
  validation/evidence/project-service/t148accept1-{0,1}/. Result/card metadata is
  outside the validation source digest; the pre-acceptance card is preserved and
  stable-result.json binds the final card separately. Task-relative whitespace
  checks reported no diagnostics (CR-at-EOL respected); HEAD-relative diff includes
  an inherited runner EOF blank line and is not the task-delta verdict.
- Evidence WARNING: generated inputs only; no representative speedup, allocations,
  real workload frequency or Full Rebuild <=600s claim. NOT RUN: Unity compilation,
  consumer/private-resource validation, real Full Rebuild/performance, package,
  installation and release. No Unity/MCP/Service launch, private-resource read,
  Git publication, ROADMAP edit or unrelated cleanup/termination was performed.

Stable handoff: Coder stops writing after FINAL. Admit independent read-only
Verifier for this frozen requirement set and adjacent regressions only; findings
return once to User/Planner. Delivery and runtime validation remain separate gates.

### Independent read-only Verifier Result — 2026-10-22

Functional PASS / Evidence WARNING; 0 findings, 0 BLOCKER. Verifier confirmed
purpose/policy/projection separation, complete required validation/cancellation,
balanced value-only suppression, retained duplicate rules and diagnostic goldens,
ordinary/V4 shared core, and unchanged Meta/Reader/scheduling/publication behavior.

Independently matched399 current files,399 frozen copies,396 baseline copies,
898 evidence entries and638 protected generated files; actual12-file task delta
and environment records match. Validation source digest independently recomputed
as662be51bf449e8fff68785af8673f2d7df5bd71f9a3ef14055cd14f4b4543c12.
Original stable-result SHA is
92b28e1646a2646d754d958a1a24bf36a08e20b2a2746d0e161660d37b1475a2.
Acceptance8/8 +14/14 +9/9 and four clean builds verified without rerunning.
Review is complete; no expanded audit or repairs. Actual model/reasoning metadata
unavailable; native inheritance, no override. Verifier wrote no files.

Planner persisted the review at
.codex-artifacts/task148-yaml-parser-separation-review.md outside the immutable
Coder evidence root. This later task-card/status update is administrative: the
reviewed original card copy/hashes remain in frozen evidence, not silently rebound.
Generated removed-work evidence is not representative speedup/allocation evidence.
Unity, delivery/install, actual ZT Full Rebuild and <=600s remain NOT RUN.

## Next

- Actor: User/Planner.
- Action: select a separate performance-analysis or delivery/live-validation scope.
  Source/generated work and its independent review are complete; do not install or
  start a real Full Rebuild automatically. No new conversation was created.
