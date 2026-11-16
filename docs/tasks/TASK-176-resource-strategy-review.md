# TASK-176: Resource strategy contract review

## Status

REVIEW_READY

- Parent task: `none`

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch
- Selection reason: the task is a bounded documentation and static-evidence review; no independent reasoning override is needed.

## Objective

Review and freeze the resource strategy contract for the FullBuild + Enrichment architecture. The review must establish the minimum base-reference boundary for Animation and Material, keep the existing large-YAML deferred route separate from any future `ChunkedBase` admission, and define the query consistency and identity-version rules needed before production implementation.

## Scope

- `docs/analysis/resource-strategy-contract-table-20261027.md`
- Read-only inspection of the existing Animation, Material, parser-mode, FullBuild, and large-YAML contract tests and implementation references.
- A bounded review note may be added under `docs/analysis/` if the contract table needs an explicit finding record.

## Constraints

- Documentation and static inspection only. Do not modify production Parser/Provider code, database schema, runtime scheduling, or query implementation.
- Do not start Unity, Unity MCP, WPR, administrator capture, or FullBuild.
- Do not read private project resources or use old evidence to skip current checks.
- Historical evidence is `reference-only` unless source snapshot, strategy/parser/schema identity, resource hash, object identity, and toolchain are all attributable and matching; otherwise use a new RunId for any future check.
- Unknown structures and unproven reference boundaries remain `Incomplete`/`Unsupported`; no fallback parser or enrichment recovery is introduced.
- Keep ordinary resource parallelism distinct from same-file range parallelism.
- Preserve the existing working tree state. Do not stage, commit, push, or delete artifacts.

## Non-goals

- Implementing ParserMode or resource strategy registration.
- Enabling Animation value-dense parsing in production.
- Admitting a real large YAML file to `ChunkedBase`.
- Running a new FullBuild or claiming a performance improvement.

## Acceptance Criteria

- [ ] Animation contract explicitly covers `m_PPtrCurves`, `m_Events.objectReferenceParameter`, and PPtr-like nodes discovered inside otherwise deferred curve structures.
- [ ] Material contract distinguishes collection-internal repeated `data:` from same-level duplicate properties and preserves value-collection validation boundaries.
- [ ] Existing `large_yaml_policy_disabled` behavior is recorded as explicit incomplete/deferred legacy behavior, with no automatic EnrichmentJob admission.
- [ ] `BaseOnly`, `AllowPending`, and `RequireEnriched` query semantics are explicit, including base/enrichment failure behavior.
- [ ] Strategy, base schema, and enrichment schema identities are separate and participate in task/result binding.
- [ ] Static references and document consistency checks pass; no production code or operational run is required for this task.

## Gate Classification

- Functional hard gates: contract contradictions, fabricated completeness, unsafe fallback, or ambiguous base/enrichment publication semantics.
- External prerequisites and scope: representative large-YAML candidate and exact wire schema are separate follow-up work.
- Evidence or operational warnings: documentation/static evidence only; no Unity, FullBuild, runtime, or performance evidence.
- Functional verdict: `INCONCLUSIVE`
- Evidence status: `PARTIAL`

## Verification

- Exact command, test suite, or menu entry: read-only `rg`/source inspection plus `git diff --check`; no production test execution.
- Expected duration: `<= 10 minutes`.
- Adjacent regression suite: none.
- In-scope fix/run budget and stop condition: one bounded review pass; stop at the first contract contradiction and preserve the finding.
- Do not request a full regression by default.

## Result

Static review completed. The contract records the Animation reference scan boundary, Material collection semantics, explicit legacy large-YAML deferral, query consistency modes, and the historical evidence reuse gate. The non-production query wire fields and error codes now close F176-4 at the design layer; F176-1, F176-2, and F176-5 still require implementation evidence, and no blocker requires relaxing the base publication gate. Production implementation remains unauthorized.

## Next

- Actor: User/Planner
- Action: use `docs/analysis/resource-strategy-implementation-sequence-20261027.md` to decide whether to open a separately scoped implementation task; do not treat this static review as ParserMode, database, Unity, or FullBuild acceptance.
