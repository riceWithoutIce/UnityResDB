# TASK-177: Resource strategy registry contract

## Status

READY_FOR_REVIEW

- Parent task: `TASK-176`

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch
- Selection reason: this is a bounded source and focused-contract slice; no independent reasoning override is needed.

## Objective

Implement Slice A from the resource strategy implementation sequence: add an explicit resource strategy registry and identity DTOs without changing the existing Provider profile selector, Parser default behavior, database schema, publication flow, or FullBuild.

The registry must distinguish a registered strategy from the existing `Default` profile fallback. Unknown class/root/extension combinations return an explicit `Unsupported` strategy result at the new registry boundary.

## Scope

- Unity YAML Provider strategy/identity source files under `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/`.
- Project-service focused contract harness and its selector wiring under `Packages/com.rice.unity-resdb/Tools~/project-service-poc/`.
- A bounded task evidence directory under `.codex-artifacts/` if required by the existing harness.

## Constraints

- Coder is the sole source writer; Verifier is read-only and reviews only the stable Coder snapshot and this task's focused findings.
- Preserve `UnityYamlResourceProfileSelector` and all existing `Default` fallback behavior. Do not reinterpret existing profiles as the new registry.
- No ParserMode production routing, BaseSnapshot/Enrichment storage, database migration, query API change, runtime scheduling, Unity, Unity MCP, WPR, or FullBuild.
- Unknown registry entries must fail closed as `Unsupported`; they must not fabricate `Complete`, `DefaultRegistered`, or empty dependency facts.
- Identity must include strategy version, base schema version, enrichment schema version, source hash, resource GUID, and BuildEpoch where applicable; drift must be observable and rejectable.
- Do not import historical evidence to skip focused checks. Use a new RunId and preserve any first failure.
- Do not stage, commit, push, delete artifacts, or modify unrelated dirty files.

## Non-goals

- Implementing Animation or Material base parsing.
- Moving `m_Colors/m_Floats/m_Ints` or Animation numeric payloads into production Enrichment.
- Publishing snapshots or creating background EnrichmentJobs.
- Proving representative resource coverage, FullBuild duration, or the 600-second performance target.

## Acceptance Criteria

- [ ] A registry can return a versioned registered strategy descriptor for each explicitly supported class/root/extension tuple.
- [ ] Unknown and ambiguous tuples return `Unsupported` with a stable reason; the existing Provider profile selector remains behaviorally unchanged.
- [ ] Strategy identity DTOs round-trip deterministically and reject source hash, strategy version, schema version, or epoch drift.
- [ ] Generated focused cases cover registered, unknown, ambiguous, source-hash drift, schema drift, cancellation, and duplicate registration.
- [ ] Existing profile and parser semantic-equivalence checks remain green for the directly affected provider harness.
- [ ] No production FullBuild, database, Unity, or query behavior changes are present in the diff.

## Gate Classification

- Functional hard gates: fallback confusion, duplicate registry admission, identity drift accepted, or unknown strategy treated as complete.
- External prerequisites and scope: later BaseResult, snapshot, query, representative-resource, and FullBuild slices remain separate.
- Evidence or operational warnings: focused generated-data/static evidence only; no performance or runtime claim.
- Functional verdict: `INCONCLUSIVE`
- Evidence status: `DEFERRED`

## Verification

- Exact command: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-resource-strategy-registry -HardTimeoutSeconds 300 -RunId <new-run-id>`.
- Expected duration: `<= 10 minutes`.
- Adjacent regression suite: the existing YAML resource profile selector suite only, if the Coder names it before the first run.
- In-scope budget and stop condition: one restore/build/focused run; stop at the first necessary failure, preserve the receipt, and request a new RunId before any continuation.
- Do not request a full regression by default.

## Result

### Attempt A — 2026-10-27 — stopped at build

- RunId: `task177-attempt-a-20261027T000001Z`
- Execution model: local bounded Coder implementation; no Unity, database, query, or FullBuild work.
- Restore: passed.
- Harness/provider/aggregator build: passed.
- Project-service build: failed before focused execution.
- Original error: `ResourceStrategyRegistryContractTests.cs:111` used `.Value` on the non-nullable `UnityYamlResourceStrategyIdentity` returned by `JsonSerializer.Deserialize`.
- Focused registry cases: not run (`0`); Verifier not admitted.
- Evidence: `.codex-artifacts/unityresdb-validation/runs/project-service/task177-attempt-a-20261027T000001Z/`.
- Verdict: `FAIL` at prerequisite build; no retry or automatic repair. A continuation requires a new RunId and explicit approval.

### Attempt B — 2026-10-27 — focused contract stopped

- RunId: `task177-attempt-b-20261027T000002Z`
- Localized repair from Attempt A: removed the invalid `.Value` access in the identity round-trip assertion.
- Restore: passed.
- Harness and Production builds: passed with 0 warnings and 0 errors.
- Focused execution: `registered_and_unknown_are_distinct` passed; `duplicate_registration_is_rejected` stopped.
- Original error: the registry constructor rejected two descriptors sharing one lookup tuple before `Lookup` could return the required `strategy_ambiguous` result. The exact duplicate case was correctly rejected; the ambiguity case exposed an over-broad constructor check.
- Remaining focused cases: not run; Verifier not admitted.
- Evidence: `.codex-artifacts/unityresdb-validation/runs/project-service/task177-attempt-b-20261027T000002Z/`.
- Verdict: `FAIL` at the second focused case; no retry or automatic repair. A continuation requires a new RunId and explicit approval.

### Attempt C — 2026-10-27 — focused contract passed

- RunId: `task177-attempt-c-20261027T000003Z`
- Localized repair: exact descriptor duplicates are rejected; same lookup tuple with different strategy/schema versions is retained and resolves to `strategy_ambiguous`.
- Restore: passed.
- Harness build: passed with 0 warnings and 0 errors.
- Production build: passed with 0 warnings and 0 errors.
- Focused registry cases: `4/4` passed.
- Cases covered: registered/unknown distinction, exact duplicate rejection plus ambiguity, identity round-trip and source/schema/epoch drift, cancellation.
- Environment cleanup: removed; persistent environment unchanged.
- Evidence: `.codex-artifacts/unityresdb-validation/evidence/project-service/task177-attempt-c-20261027T000003Z/result.json` and `build-and-suite-transcript.log`.
- Source snapshot: recorded in the result receipt; no Unity, database, query, or FullBuild work.
- Adjacent full YAML profile suite: not run; the focused registry suite includes a direct assertion that the existing profile selector still returns `Default` for an unknown script-defined asset.
- Verdict: `PASS` for Slice A focused contract; `WARNING` for omitted adjacent suite and all later integration/runtime/performance gates.

## Next

- Actor: User/Planner
- Action: review Attempt C; if an independent review is desired, separately authorize a read-only Verifier limited to this card's registry and identity findings. Do not interpret this Slice A PASS as ParserMode, database, Unity, FullBuild, or performance acceptance.
