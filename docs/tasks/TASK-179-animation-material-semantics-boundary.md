# TASK-179: Animation/Material semantic boundary contract

## Status

`PASS / GENERATED_CONTRACT_ONLY` — Attempt B limited review complete; Attempt A remains not accepted.

- Parent tasks: `TASK-176`, `TASK-177`, `TASK-178`
- Proposed slice: Slice C
- Execution mode: generated fixtures and fixed contract cases only

## Objective

Close the implementation evidence gap identified by F176-1 and F176-2. Establish a
resource-specific semantic boundary on top of the generic YAML node stream so that
base dependency facts are complete before any value-dense or detailed semantic work
is deferred to enrichment.

This task is a contract and focused implementation slice. It does not enable the
new strategies in the production Provider route and does not make a FullBuild or
performance claim.

## Scope

### Animation

- Recognize the AnimationClip object boundary only for the registered class/root.
- Keep every `m_PPtrCurves[*].curve[*].value` reference in BaseFacts.
- Keep every `m_Events[*].objectReferenceParameter` reference in BaseFacts.
- Scan all supported curve families and nested containers for PPtr-like nodes before
  classifying a region as value-only.
- Allow numeric payload, binding-path detail, and other proven non-reference fields
  to be described as deferred only after the enclosing region has passed the
  reference scan.
- Return `Incomplete` or `Unsupported` when an unknown nested structure could carry
  a reference; return `Invalid` for malformed syntax or identity damage.

### Material

- Keep `m_Shader` and `m_TexEnvs.data[*].m_Texture` in BaseFacts.
- Validate the minimum legal shape of `m_Colors`, `m_Floats`, and `m_Ints` while
  allowing their complete value payload to be deferred.
- Treat repeated `data:` inside a value collection or legacy texture collection
  according to the resource context.
- Continue rejecting same-level duplicate `m_Colors`, `m_Floats`, `m_Ints`, or
  `m_TexEnvs` through the generic duplicate-key rule.
- Return `Incomplete`/`Unsupported` for unknown containers or PPtr-like structures
  inside a value collection; never silently classify them as scalar values.

## Evidence and history rules

- Use newly generated fixtures with a fixed generator version and a new RunId.
- Historical evidence is `reference-only` by default. It may be reused as a
  current contract input only when source snapshot, dependency lock, parser mode,
  strategy and schema versions, resource/object identity, source hash, build epoch,
  generator and verifier identities all match and the reuse is recorded explicitly.
- A prior PASS, directory name, or visually similar YAML is never sufficient to
  skip a current case or reduce its check count.
- Preserve every first failure; do not import prior PASS results into the current
  BaseFacts or use them as an implicit fallback.

## Non-goals

- No production ParserMode routing or default profile change.
- No database, BaseSnapshot, EnrichmentJob, query, worker, or publication changes.
- No real Unity resource, Unity Editor, Unity MCP, WPR, or FullBuild run.
- No large-YAML `ChunkedBase` admission.
- No performance conclusion from generated fixture timing.

## Fixed generated cases

The focused matrix must include at least:

1. Animation numeric payload with references before and after the payload.
2. Animation `m_PPtrCurves` object references.
3. Animation event object-reference parameters.
4. Animation PPtr-like data inside a supported curve/nested container.
5. Animation unknown nested container that must fail closed.
6. Animation malformed numeric shape and cancellation propagation.
7. Material Shader plus texture references.
8. Material value collections with repeated inner `data:` keys.
9. Material same-level duplicate value/texture fields.
10. Material unknown value container and PPtr-like value lookalike.
11. Registered strategy success with a non-empty deferred descriptor.
12. Identity, source-hash, strategy/schema drift and unknown-strategy rejection.

Each case records ordered BaseFacts, field context, object/document identity,
status/reason, deferred fields, commit eligibility, and whether an enrichment job
was created. A successful case must prove that no required reference moved into a
deferred descriptor.

## Acceptance criteria

- [ ] Animation reference cases preserve exact Fact identity/order and remain
  `Complete` without creating an enrichment job.
- [ ] Animation numeric-only regions are deferred only after reference scanning;
  unknown nested or PPtr-like regions fail closed.
- [ ] Material Shader/TexEnv references remain BaseFacts.
- [ ] Material value collections pass minimum shape validation, preserve contextual
  repeated `data:` semantics, and expose a deferred descriptor without false
  references.
- [ ] Same-level duplicate Material fields remain invalid under the generic rule.
- [ ] `Incomplete`, `Unsupported`, `Invalid`, cancellation, and identity drift are
  observable and non-committable; none creates an enrichment job.
- [ ] Existing generic Provider Fact order and lifecycle terminal semantics are
  unchanged for the exercised fixtures.
- [ ] No production route, database, snapshot, query, Unity, or FullBuild behavior
  changes appear in the diff.

## Verification boundary

- One restore/build/focused-run attempt under a new RunId.
- Stop on the first necessary failure and preserve the receipt/transcript.
- No automatic retry, historical evidence import, or expansion into adjacent suites.
- Any continuation, code repair, or Verifier dispatch requires a new explicit
  authorization and a new RunId.
- The Verifier, if separately authorized, is read-only and reviews only this stable
  snapshot, the listed findings, and their immediate regression cases.

## Gate classification

- Functional hard gates: a required reference is omitted/deferred, an unknown
  structure is accepted as value-only, a same-level duplicate is accepted, or a
  failed/cancelled result becomes committable.
- Evidence warnings: generated-only coverage, missing representative resources,
  and unmeasured FullBuild/performance behavior.
- Passing this task authorizes design discussion for Snapshot/Enrichment/Query
  integration; it does not authorize that implementation.

## Decision record

This task deliberately narrows historical evidence and keeps the semantic policy
separate from the generic reader. The generic reader owns event balance, collection
iteration, duplicate-key context and cancellation; the Animation/Material policy
owns resource meaning and completeness. Unknown structure is a boundary failure,
not an enrichment opportunity.

## Attempt A — 2026-10-28 — bounded focused run, task not accepted

- RunId: `task179-attempt-a-20261028T000001Z`.
- Command: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-resource-semantic-boundary -HardTimeoutSeconds 300 -RunId task179-attempt-a-20261028T000001Z`.
- Runner: `success`; elapsed `54.402s`.
- Harness and production graphs: both built with 0 warnings and 0 errors.
- Implemented focused subset: `6/6` passed. This is only the six aggregate cases
  named in the transcript, not the complete frozen matrix above.
- Receipt/transcript and source-input hashes:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task179-attempt-a-20261028T000001Z/`.
- Runner cleanup: owned run removed; persistent environment unchanged.
- No Unity, real resources, WPR, FullBuild, representative or performance acceptance.

### Coder self-check findings — not fixed

- **F179-1 — production behavior boundary violated.** `ValidateValueKey` was added
  to the shared `UnityYamlValidationState` key path without an opt-in strategy
  boundary. It therefore tightens Material value PPtr-like handling for ordinary
  default calls as well. No route selector changed, but this does not satisfy the
  frozen requirement to preserve default behavior. The implementation must not be
  installed or considered production-ready in this state.
- **F179-2 — frozen semantic matrix incomplete.** The six aggregate cases do not
  establish minimum legal Material value shapes/unknown-container rejection,
  complete Animation nested-container classification and reference handling,
  independently bound Fact coordinates/object identities, or every requested
  strategy/schema/epoch/unknown-strategy control. Existing candidate shape guards
  were exercised; a new complete resource strategy was not implemented.
- **F179-3 — detailed semantic evidence not retained.** The new focused suite writes
  its summary under the synthetic run root, but the runner does not export this
  artifact before cleanup. The retained transcript proves six assertions passed;
  it does not retain the requested per-case ordered BaseFacts, identity, deferred
  fields and status records. The runner receipt remains unchanged and is not an
  overall TASK-179 acceptance result.

Verdict: bounded build/focused subset `PASS`; TASK-179 functional/scope/evidence
acceptance `NOT MET`. Coder stopped after the delivery self-check. No retry,
rollback, additional suite or code repair was performed. All edits are left as a
stable, uncommitted snapshot for the User/Planner decision and read-only review.

## Attempt B — 2026-10-28 — authorized F179-1/2/3 repair

- Execution proposal: `TASK-179-attempt-b-limited-repair-proposal.md`; authorization
  supplied by User/Planner before implementation.
- RunId: `task179-attempt-b-20261028T000002Z`.
- Unique command: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-resource-semantic-boundary -HardTimeoutSeconds 300 -RunId task179-attempt-b-20261028T000002Z`.
- Runner `success`, `49.547s`; Harness/Production both 0 warnings and 0 errors.
- Fixed matrix declared before execution: 32 case IDs, 58 named subcontrols,
  exactly one parser/Provider invocation per control; `executed=58`, `imported=0`,
  all 58 passed. No retries or additional suites.
- F179-1: removed Attempt A's shared Material key hook and helper. Both shared
  files now have no diff against the existing repository baseline. Candidate
  semantics require an explicit `UnityYamlSemanticCandidate.Execute` call;
  D01/D02 directly exercised current Default/MaterialHybrid behavior and ordinary
  Animation/duplicate-key terminals.
- F179-2: candidate uses the existing YamlDotNet/Unity parser node stream and
  existing reference consumer. It validates registered class/root/extension,
  identity, resource shapes and complete dependency references before returning
  specific document/object/field deferred descriptors. Unknown structures remain
  non-committable. Failed base results expose no publishable Facts or descriptors;
  diagnostic observations retain the complete PPtr seen in unknown Animation
  containers. No EnrichmentJob is created.
- F179-3: each control's fixture text/hash, entry/profile, registry tuple, identity,
  expected/actual ordered Facts including coordinates/object/document, terminal,
  status/reason, deferred fields and commit flag is retained with raw results.
  Runner validated 32/58 completeness, identities, fixture hashes, independent
  expected/actual comparison and raw/detail binding before cleaning synthetic data.
  `semantic-detail-manifest.json` binds all 60 detail files by SHA-256.
- Receipt/source/transcript: `.codex-artifacts/unityresdb-validation/evidence/project-service/task179-attempt-b-20261028T000002Z/`.
- Detail: `semantic-detail/plan.json`, 58 `*.raw.json`, `semantic-detail/detail.json`.
- Runner source snapshot: `0a3a5093d64ecb7a3f3ecaf2e114d8a0cb6b2bfba7bd55cc77a7bd1a096633c5`.
- Cleanup: owned run removed; persistent environment unchanged. Attempt A evidence
  remains intact and is not imported.

Coder verdict: generated contract `PASS / READY_FOR_LIMITED_REVIEW`; independent
Verifier remains pending. This candidate deliberately retains a full diagnostic
node/event representation for the POC, so it provides no memory/throughput benefit
claim or production-readiness claim. Real resources, Unity, FullBuild, publication,
database/query and performance gates remain unrun and separately authorized.

## Attempt B — limited review closure

- Original read-only Verifier completed the authorized F179-1/2/3 and D01/D02 review.
- F179-1/2/3: CLOSED within the fixed generated contract scope; D01/D02 passed.
- At review, 10/10 stable-source files and 60/60 detail artifact hashes matched;
  all 58 detail rows and raw records were retained, executed=58 and imported=0.
- Review: `.codex-artifacts/unityresdb-validation/evidence/project-service/task179-attempt-b-20261028T000002Z/verifier-review.md`.
- Review performed no build, test or repair. Review is closed; no additional audit
  or run is authorized by this result.
- This closure and the proposal status update are administrative edits after the
  reviewed snapshot. The sealed snapshot and manifest remain unchanged; runtime
  sources and runner are not modified by this closure.
- Real resources, production routing, Snapshot/Query, Unity, FullBuild, publication
  and performance remain separate, unrun gates.
