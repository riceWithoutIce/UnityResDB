# TASK-200: Material keyword array support

## Status

COMPLETE / LOCAL REPAIR AND INDEPENDENT VERIFIER PASS — 2026-11-05. Parent: TASK-199. User requested `好的 请你修正` after reviewing the isolated Material keyword-array compatibility gap. Original TASK-199 consumer attempt remains closed. No distribution or consumer upgrade was performed.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each role's dispatch; report unavailable actual runtime metadata accurately.
- Selection reason: bounded semantic-validator repair with formal-producer regressions and independent stable-result review.

## Objective

Accept known Material-root `m_ValidKeywords` and `m_InvalidKeywords` keyword arrays, including empty and populated scalar arrays, while retaining rejection of invalid shapes. Prevent the TASK-199 original smoke sample from reaching its next consumer Full with an untested formal-parser shape.

## Scope

- `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/UnityYamlSemanticCandidate.cs`.
- Focused existing semantic-boundary and formal-producer Harness tests under `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/` (one additional focused test/selector only if needed to exercise the real formal producer).
- This card and task-owned `.codex-artifacts/task200-material-keyword-arrays-20261105/` for local scripts, isolated build/test outputs, frozen snapshots, complete results and receipts.
- Read TASK-199 sealed synthetic sources/oracle and diagnostic evidence without modifying them. The earlier sealed kun Material may be read locally for legacy-shape regression if useful; no external source project read.

## Constraints and non-goals

- Coder is sole implementation writer. Preserve unrelated dirty state; no Git staging/commit/reset/push, consumer reads/writes, Unity launch/restart, runtime installation, MCP, Index/Full/recovery or changes to an existing distribution.
- Accept only the exact two fields at the real Material body and expected document class/context. Arrays contain scalar keyword strings; empty arrays are valid. Reject mapping/scalar containers, nested collections and pointers in keyword arrays. Do not weaken arbitrary unknown-root collection rejection or bypass reference-shape checks.
- No new dependency, keyword enrichment job/fact/deferred subtree or shader keyword resolution. Preserve legacy scalar `m_ShaderKeywords`, reference facts/positions/identity/diagnostics and existing Material saved-property/Animation behavior.
- Original TASK-199 live STOP remains closed and immutable. In-memory negative/diagnostic variants are local test inputs only. Keep synthetic input and frozen independent oracle unchanged; do not regenerate expected results from implementation output.
- Production must not depend on test implementation; use existing Harness compilation boundaries. Validate production and Harness graphs independently when both are affected. SDK invocations must use existing safe tooling and explicit process-local `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before version/build probes, with persistent environment preservation checks per workflow.
- Do not query AIServer Memory/Wiki. No full regression or repository-wide cleanup/audit.

## Acceptance criteria

- [x] Both keyword arrays accept empty and nonempty scalar keyword sequences, independently and together; invalid containers/elements stay unsupported/noncommittable and wrong contexts remain rejected.
- [x] A focused suite exercises the actual formal producer, not only syntax parsing or the semantic candidate wrapper, with positive and negative cases plus the unchanged synthetic Material/Animation graph.
- [x] Original TASK-199 sealed Material produces Complete, two exact oracle facts, three null diagnostics, three deferred saved-value fields; Animation remains Complete with its event-object reference, four diagnostics and no deferred fields. Identity and source positions remain exact. No consumer operation or publication is implied.
- [x] Existing focused semantic-boundary regressions and relevant production build pass. Capture full results and stable changed-source hashes; preserved first failures, bounded direct repairs and current result are distinguishable.
- [x] Stable Coder result receives one independent read-only Verifier review against these criteria; findings are returned to Planner, without a new full audit.

## Verification and gates

- Reuse `focused-resource-semantic-boundary` and the smallest existing formal-producer check or one narrow added selector. Use repository-owned synthetic test roots, never FixtureProject/external consumer as a build or test harness.
- Expected duration: each local build/test attempt <=10 minutes. Up to three local development iterations with necessary compile/test/direct-regression corrections; retain errors and stop/report unresolved issues or expanded semantics. No live first-stop quota is resumed or inherited.
- Hard gates: keyword shapes, exact original sample semantics through formal producer, fail-closed invalid cases, existing focused regression, production/Harness boundary and stable review.
- Evidence boundaries: local correctness only; distribution, Unity UI/consumer publication, freshness, broad project coverage and performance are unrun.
- Resources: scripts/build/test roots are task-owned evidence retained through review, then explicitly retired by the development maintainer. Close handles/child processes after checks; installed runtime and immutable historical evidence remain protected. Record any surviving resource and named next action.

## Result

Coder self-check PASS; stable Result below. Planner appends independent Verifier findings without duplicating tests/review.

### Local runner continuation — 2026-11-05

The first three local iterations preserved two SDK/locked-restore wiring failures and one test-root admission failure. Both production and Harness builds then passed with zero warnings/errors; the selectors had not entered parser execution because the task-owned synthetic project lacked its ordinary `Assets` directory. Under the user's existing implementation/self-check/direct-regression authorization, Planner grants one additional bounded local runner iteration (<=10 minutes): create only ordinary `Assets`/`Packages`/`ProjectSettings` directories inside this task's synthetic test root, reuse frozen built DLLs, and run the already declared two selectors. Preserve all initiating errors. No new consumer, installation, Unity, MCP, build or unrelated scope is added. This administrative local budget extension does not reopen any live STOP or quota.

## Next

Actor: User/Planner. Local repair and independent review are complete. Any new immutable candidate, consumer installation or new acceptance Full is a separate operational decision; this task does not reopen TASK-199 or request an immediate Unity action.

## Stable Coder Result — 2026-11-05

- Profile: `resdb.coder.standard`, inherited parent execution settings. Actual model/reasoning runtime metadata is not independently exposed by this tool session and is not asserted as a verified value.
- Implementation is eight lines in `UnityYamlSemanticCandidate.Material`: recognize only the two exact Material-body keys, require a sequence, require each entry to be a nonblank scalar, then continue ordinary validation. No keyword references/deferred data/enrichment are created. Known empty arrays and populated flow/block arrays are admitted. Arbitrary root containers, invalid array elements and invalid contexts retain rejection; legacy scalar keywords, saved-property fields, references and Animation behavior are unchanged.
- New `MaterialKeywordArrayContractTests.cs` and the Harness-only `focused-material-keyword-arrays` selector in the existing `Program.cs` invoke `UnityYamlFormalBaseProducer.Execute`, including its real collection budget. The class and selector both use the existing `RESDB_PROVIDER_VALIDATION_HARNESS` guard.
- Focused formal checks: **37/37 generated controls PASS**, including each field alone, both fields, empty/populated flow/block sequences, legacy scalar keywords, wrong containers, nested arrays/maps, pointer containers/elements, partial pointers, empty/whitespace scalars, unknown root collections, wrong nested/Animation/class/root contexts. Each failure must remain noncommittable with no BaseResult facts, no deferred data or enrichment, and FileFailed; successful controls preserve exact independent surrounding shader/reference facts and positions.
- Original TASK-199 sealed Material and Animation: **2/2 PASS through the formal producer**, with unchanged source hashes and pinned oracle SHA-256 `8f518dc0cbb82df5586f6be1b1c13fa81b2da48c3064c8566de5a25f46669c28`. Material exact expected facts=2 / null diagnostics=3 / deferred fields=3; Animation facts=1 / null diagnostics=4 / deferred=0. Complete typed record comparisons include document/field/path/line/column/fileID/type/provider/relation/raw diagnostics, source and strategy identity, and deferred identity/order. No expected values are derived from actual parser output.
- Existing `focused-resource-semantic-boundary`: **82/82 calls PASS**, 37 historical case IDs, zero pending/failed controls. Production and Harness graph builds each PASS with **0 warnings / 0 errors**. Production reflection confirms the new test class is absent and no Harness assembly reference exists. These are local build/formal-producer/semantic checks, not a consumer Full or published-query result.
- First local errors retained: round1 unsupported `dotnet build --locked-mode` switch (before restore/build); round2 provider RID-specific lock mismatch (before build); round3 successful production/Harness builds, then synthetic-directory admission stopped before any parser invocation. Used existing exact locked `restore --runtime win-x64` followed by `build --no-restore`, preserving package locks. Planner authorized one additional local runner continuation; it added only the task-owned required synthetic directories, reused unchanged frozen DLLs and completed the two planned selectors without rebuilding. The continuation took 1.5597899 seconds.
- Commands and complete logs: task evidence `run-local.ps1`, round1/round2/round3 receipts/logs, `continue-local.ps1`, `continuation/receipt.json`, `continuation/focused-material-keyword-arrays.log`, `continuation/semantic-boundary/detail.json`, and complete individual formal payloads under the continuation synthetic run. No broad suite was run.
- Stable sources copied under `stable-sources/`; hashes recorded in `coder-result.json`: validator `b9da7e60b901963987611745ac276721b38c3ac176e2c57b0f2d6d1e1a6059df`; new formal suite `d631ae7af26c7817fe9475f6cf4b982b7c8a55795d0787d4e4215ccd6e4edada`; Program `b368d38fc4d6d244da2eba6f64c32b7bbc6455a8c9e3a13c5915a8362069d1fa`. Harness Service SHA-256 `f0e689ac754b93509d6e183a3e150759f6709c7799c67a98a5e745ee5cbe9498`; production Service `9395cc5c351b284a31e82abb9a64539cabaf6a204f1e71b78a154a95e6f9ae62`. Existing unrelated Program edits are included in the snapshot and preserved.
- SDK operations used the shared persistent-environment guard, forced `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before every SDK probe, task-owned temp/CLI/cache/output paths, disabled build servers/shared compilation and checked User/Machine preservation. All round/continuation environment comparisons PASS; process variables restored by the helper. Owned dotnet/MSBuild/compiler processes remaining=0, handles closed; no helper/connection remains. Task-owned local test/build/evidence directories are retained through review, with explicit retirement by the development maintainer; nothing was placed in the external consumer or retired FixtureProject.
- `git diff --check` for tracked Program edits passed; the already-untracked semantic validator and newly added formal suite also have no trailing whitespace. No consumer reads/writes, Unity operations, MCP, distribution edits, install, Full/retry/recovery or Git publication occurred. TASK-199 original failure/evidence remain unchanged. Functional self-check verdict PASS; evidence complete for the local slice and explicitly excludes distribution/consumer publication/freshness/performance.
- Next actor: independent Verifier; action: read-only review against the stable source/build pins and complete evidence. No additional testing by Coder is required unless an authorized bounded recheck follows a finding.

### Independent Verifier Result — 2026-11-05

- Verdict: **PASS**, no actionable findings. Verifier remained read-only, checked frozen acceptance/direct regression evidence and did not rerun test suites or access the consumer. Parent persists this report without repeating the review.
- All three current sources/stable copies and three declared build files match their pins. Exact Material-root keyword-array acceptance and invalid-container/element rejection match scope; original unknown-collection rejection remains.
- New tests call the actual formal producer. Full evidence supports 37/37 generated keyword controls, 82/82 existing semantic-boundary controls, and exact original sealed Material/Animation comparisons covering facts, positions, diagnostics, deferred fields and identity. The independent oracle hash is unchanged.
- Production/Harness builds each have zero warnings/errors. Independent reflection confirms no new test type or Harness reference in production, and executed provider hashes match sealed builds. Original local runner failures and authorized continuation are retained; persistent environment comparisons pass.
- Actual model/reasoning runtime metadata was not independently exposed and is not asserted. Detailed report: `.codex-artifacts/task200-material-keyword-arrays-20261105/verifier-report.md`.
- Final functional verdict: **PASS**. Evidence complete for this bounded local repair. Distribution, Unity upgrade, new consumer Full/publication, freshness and performance remain unrun. No owned helper survives per Coder disposition; task evidence remains development-maintainer-owned until explicit retirement.
