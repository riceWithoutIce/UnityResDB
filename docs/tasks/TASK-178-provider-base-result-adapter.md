# TASK-178: Provider BaseResult adapter contract

## Status

READY_FOR_REVIEW

- Parent task: `TASK-177`

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch
- Selection reason: bounded Provider adapter work with generated contract evidence; no independent reasoning override is needed.

## Objective

Implement Slice B after TASK-177: add a read-only adapter from the existing Provider lifecycle and reference facts to a `BaseParseResult`/`DeferredSemanticDescriptor` contract. Preserve existing Fact ordering and terminal semantics while making the base/enrichment boundary observable for later Animation and Material strategy work.

## Scope

- Provider adapter/result types under `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/`.
- Focused generated contract cases under `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`.
- Runner selector and bounded evidence validation for the new focused suite.

## Constraints

- Preserve TASK-177 registry behavior and the existing `UnityYamlReferenceProvider` event order, Fact coordinates, profile selector, and `Default` fallback.
- Adapter is read-only and must not change ParserMode routing, database schema, snapshot publication, query APIs, runtime scheduling, Unity, Unity MCP, WPR, or FullBuild.
- Unknown strategy, missing identity, source-hash/epoch/schema drift, cancellation, syntax failure, and provider terminal failure must remain fail-closed; no EnrichmentJob is created by this slice.
- Do not classify Animation numeric payload or Material value collections as complete strategy semantics yet. This slice carries descriptors only; F176-1/F176-2 remain for Slice C.
- Historical evidence cannot fill current BaseFacts or reduce current checks. Use a new RunId and preserve first failures.
- Do not stage, commit, push, delete artifacts, or modify unrelated dirty files.

## Non-goals

- Implementing Animation/Material reference scanning beyond adapting already emitted facts.
- Creating BaseSnapshot, EnrichmentJob, database tables, or query wire fields.
- Enabling production Enrichment or changing FullBuild behavior.
- Representative resource, Unity, runtime, or performance acceptance.

## Acceptance Criteria

- [ ] `BaseParseResult` and `DeferredSemanticDescriptor` have explicit status and identity fields bound to TASK-177 identities.
- [ ] Successful Provider terminal maps to a complete base result only when the adapter has a registered strategy and all required identity fields match.
- [ ] Provider failure, cancellation, unknown strategy, and identity drift map to observable non-committable states without fabricated empty Facts.
- [ ] Existing Fact order, Fact count, coordinates, document identity, and terminal lifecycle remain equivalent for the directly exercised fixtures.
- [ ] Generated focused cases cover complete, incomplete/unsupported, invalid, cancellation, identity drift, and no-enrichment-job behavior.
- [ ] No database, snapshot, query, Unity, or FullBuild behavior changes are present in the diff.

## Gate Classification

- Functional hard gates: fabricated base completeness, changed Fact/lifecycle semantics, identity drift accepted, or failure entering enrichment.
- External prerequisites and scope: Animation/Material semantic policy and real resource validation remain later slices.
- Evidence or operational warnings: generated Provider adapter evidence only; no representative or performance claim.
- Functional verdict: `INCONCLUSIVE`
- Evidence status: `DEFERRED`

## Verification

- Exact command: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-provider-base-result-adapter -HardTimeoutSeconds 300 -RunId <new-run-id>`.
- Expected duration: `<= 10 minutes`.
- Adjacent regression suite: none unless named before the first run.
- In-scope budget and stop condition: one restore/build/focused run; stop on the first necessary failure, preserve the receipt, and request a new RunId before continuation.
- Do not request full regression by default.

## Result

### Attempt A — 2026-10-27 — focused contract passed

- RunId: `task178-attempt-a-20261027T000004Z`
- Execution model: bounded local Coder implementation; no Unity, database, query, snapshot, or FullBuild work.
- Restore: passed.
- Harness build: passed with 0 warnings and 0 errors.
- Production build: passed with 0 warnings and 0 errors.
- Focused adapter cases: `5/5` passed.
- Cases covered: complete result preserving Fact order/content, provider syntax failure, cancellation, unknown strategy, source identity drift, and no enrichment-job creation.
- Environment cleanup: removed; persistent environment unchanged.
- Evidence: `.codex-artifacts/unityresdb-validation/evidence/project-service/task178-attempt-a-20261027T000004Z/result.json` and `build-and-suite-transcript.log`.
- Adjacent suites: not run; this attempt stayed within the task's focused scope.
- Verdict: `PASS` for the Provider BaseResult adapter contract; `WARNING` for all later strategy, snapshot, query, Unity, FullBuild, and performance gates.

## Next

- Actor: User/Planner
- Action: review Attempt A; if an independent review is desired, separately authorize a read-only Verifier limited to this adapter contract. Do not interpret this result as production ParserMode or FullBuild acceptance.
