# TASK-199: Minimal consumer Base smoke acceptance

## Status

STOP / BASE PUBLICATION FAILED — 2026-11-05. Parent: TASK-198. The unique user Full was submitted and failed with `formal_base_provider_unsupported / semantic_shape_unsupported`; no generation was published. The three conditional UI queries were NOT RUN. Offline diagnosis isolated both Material keyword arrays as unsupported. The consumer attempt is closed, with no retry, repair, recovery or further index authorized by this card.

## Execution Profiles

- Execution mode: session. Operator prepares/seals ordinary test assets and records bounded evidence; User owns Unity import confirmation, one first index and three query actions.
- No product implementation or Coder/Verifier dispatch. Runtime model/reasoning metadata is not independently verified.

## Objective

Prove the installed release can publish and return the first complete Material/Animation Base in the new independent consumer, using small known references instead of legacy fixture or production content. Keep freshness and MCP acceptance separate.

## Prepared inputs and expected behavior

- Ignored task root: `.codex-artifacts/task199-consumer-base-smoke-20261105/`. `payload/` contains nine new files, 4,578 logical bytes: one directory .meta plus four assets and their .meta files. Destination is the previously absent `Assets/ResdbSmoke` and its sibling .meta in the selected ResdbTest_0 consumer.
- `Smoke.shader` and `White.png`: a self-contained unlit shader and a 1x1 RGBA white texture; supporting targets, excluded from the declared Material/Animation Base type set.
- `SmokeMaterial.mat`: custom shader reference plus _MainTex texture reference; expected two facts at Material.m_Shader and Material.m_SavedProperties.m_TexEnvs[0]._MainTex.m_Texture.
- `SmokeAnimation.anim`: no numeric/object curves; one event's objectReferenceParameter references SmokeMaterial. Expected one fact at AnimationClip.m_Events[0].objectReferenceParameter. The event is not played and requires no MonoBehaviour/script. This is explicit synthetic coverage of the formerly rare event-object case, not evidence that natural projects commonly contain it.
- Expected supported resources: two; Material facts two, Animation facts one. Float/color/int subtrees in Material are deferred, not new enrichment jobs. Null source/prefab/additive pointers remain diagnostics, not outgoing facts. Neither in-Base membership nor Unity import is a claim that stored Base targets are semantically resolved.
- GUIDs, expected pointer types/fileIDs/relations, file hashes, byte lengths and initial diagnostic/deferred expectations are in `expected-and-inventory.json`. The pre-index oracle is frozen from actual imported bytes and this independent intended graph; do not rewrite expected semantics to accommodate an unexpected result.

## Proposed consumer scope and budget

1. Freshly bind the same target project/instance/config/Unity session and installed TASK-191 Package/Runtime, Formal Base profile, Service readiness, no published Base or pending controls. Use only sharing-aware reads, never repeat the original restrictive reader. Inspect at most 64 files / 8 MiB of selected consumer Assets to admit collision-free sample GUIDs, source types and protected originals; stop if the bound is exceeded.
2. Copy the exact nine new files once, with no overwrite of an existing destination, no project/global settings or source changes elsewhere. User allows normal Unity import and reports Console/import status and asset visibility. No script, Editor menu, test framework, source dependency or generator is installed into the consumer. No tool-driven Unity start/restart or MCP.
3. Seal actual imported .mat/.anim and all sample .meta bytes/GUIDs, confirm graph unchanged, and record any importer normalization relative to the payload. Freeze source/meta hashes, complete supported input set, existing originals, selected scope/profile and actual other-type inputs before Index. No scope/profile transition or migration. If unexpected source/reference/import error occurs, stop before Index.
4. After operator admission, User submits exactly one First Full Index (or Full Rebuild if that is the actual label), configured stop budget 120 seconds. Operator retains request/terminal/published generation evidence using a bounded <=150-second read-only publication observation. No automatic Full, resubmission, recovery, Retry Service, process termination or gate weakening. A pre-existing observation gap or refusal is reported, never silently cleared.
5. If publication passes, User performs exactly three Query UI Read Base operations, Require fresh unchecked: status, Material get_base and Animation get_base. Preserve each complete JSON envelope/result. Confirm published availability, a common generation/binding, expected_count=complete_count=2 and declared types/scope; confirm resource/source hashes, exact expected facts/diagnostics/deferred fields and enrichment_job_created=false. This slice does not register or call MCP, execute page queries, claim freshness or test rejection behavior.
6. Final sharing-aware protection/identity check and receipt. No new worker/query/recovery after the fixed actions. Total automated target observation <=180 seconds, including publication, excluding human interaction; expiry stops observation and reports current evidence. Do not terminate an owned project Service/Worker to satisfy the time limit.

## Boundaries and resource ownership

- Only the selected external test consumer is in scope; exact target/identities and prepared input pins are recorded in ignored evidence before writes. No production target or retired FixtureProject read/write, no reinstall, no package/runtime/settings/profile changes, no full-engine scan, no consumer source build, no remote/Git publication.
- Stop at the first unexpected import/index/query/integrity failure; retain the original error and partial state. No replay/retry/reconnect, automatic recovery, cleanup or new attempt without a separately agreed disposition. Repository-local preparation corrections may occur before operational freeze, with first errors retained; they do not consume or authorize another external action.
- New sample directory and .meta are test inputs owned by the consumer test maintainer, retained until this acceptance's follow-up/review is complete and explicitly retired when no longer referenced. They are not anonymous temporary files. Ordinary project-generated state remains Library/ResDB-owned; published Base and attempted controls remain accountable to this task. Backups, frozen source copies, receipts and hashes stay under the repository task root.
- Close owned read handles and helpers on every exit; report any surviving helper with exact owner/next action. User Unity and the project-owned Service remain under normal Unity shutdown ownership. No unrelated process changes or automatic deletion of assets/history.

## Acceptance and evidence

- [x] Independent tiny payload, unique GUIDs, YAML syntax and expected reference graph prepared locally; no consumer operation yet.
- [x] User authorizes the exact copy/import, one Full/120-second budget and three UI queries.
- [x] Imported inputs sealed, declared identities/protected state admitted, no unexpected asset/reference drift.
- [ ] One complete new Base publication, two supported resources and three expected facts verified.
- [ ] Three complete UI responses match the frozen oracle and one generation; final protected state/lifecycle receipt recorded.

Functional verdict: IMPORT AND INPUT ADMISSION PASS / BASE PUBLICATION FAIL / QUERIES NOT RUN. Final protection check PASS. Evidence status: failed complete smoke slice, with partial successful Animation extraction. This is a tiny synthetic correctness check, not representative-project coverage, performance, natural event prevalence, freshness or release acceptance.

## Local result

- At initial preparation, all seven YAML/meta text files passed syntax with the existing distribution's YamlDotNet; all five asset/folder GUIDs are unique, and the three intended nonempty object pointers match their declared targets. Exact nine-file inventory recorded. Formal ResDB parsing and native Unity compatibility were still unverified at that stage; subsequent results are below.
- First local summary generation hit an OrderedDictionary/Measure-Object property access error after syntax/reference checks. Preserved initial script and error note; corrected only local summary aggregation and verified existing PNG bytes rather than overwriting them. Current local-preparation-result.json is PASS. No target reads/writes, external tools, build or live calls occurred in this preparation.
- Native Unity import is the first compatibility gate; successful local YAML parsing does not establish valid imported objects or package behavior. The immutable payload and oracle are reviewable before authorization.

## Next

Actor: Planner/User. Review the closed failure and agree a separate narrow parser repair if desired. Proposed direction: validate `m_ValidKeywords` / `m_InvalidKeywords` as known keyword collections, with focused valid/invalid-shape regression checks, retaining reference extraction and fail-closed unknown structures. Do not edit the consumer sample to evade the rejection. Local repair does not itself authorize distribution upgrade, restart or a new consumer Full. Unity can remain open; no further action is required for this attempt.

## Authorized copy result — 2026-11-05

- User authorized the complete proposed consumer operation scope. `authorization.json` binds exact target, oracle and operational script hashes before writes. Sharing-aware `check-precopy-state.ps1` reuses the validated TASK-198 identity/protection checks in a new task-owned evidence directory, retaining the original baseline only as historical identity/protection authority and rechecking current processes/records.
- Fresh state/profile/process checks passed; GUID collision check passed against the bounded original asset inventory. Exactly **three original Assets files / 7,649 bytes** were inventoried and hashed, within the 64-file/eight-MiB bound. No pre-existing Material/Animation or sample destination was admitted. Project instance/config, Unity session, installed executable/owner, Formal Base epoch 1, empty controls and absent generation matched current admission.
- Exactly nine manifested new files copied once (folder .meta, four resource .meta files, then four sources) without overwrite. Original three asset hashes remained equal afterward. The copy and embedded current admission took **1.10621 seconds**. No consumer script/test runner/generator was added and no target config/profile/package/runtime was changed by the copy.
- Evidence: `sample-copy-result.json`, `admitted-copy-manifest.json`, `original-assets-before-copy.json`, before-copy settings/profile snapshots, `precopy-profile/` state/process/active/ack records and `precopy-state-output.json`. Shared handles closed normally; no helper or connection remains running. The initialized Unity/Service remain user/project-owned.
- User prompted to confirm all four imported resources plus Console import/Shader/compiler status. Unity import and source/meta normalization are not yet accepted. No Index, Full, query, MCP, restart, recovery or resubmission occurred. Next is imported-input sealing, not another permission request.

## Imported input sealing — 2026-11-05

- User confirmed `能正常看到这些资源 没有报错`. Native resource visibility and absence of import/Shader/compiler errors are user-confirmed evidence, distinct from the independent raw-source oracle.
- `seal-imported-once.ps1` ran once, taking **1.0062161 seconds**, including the current sharing-aware state check. Source/instance/session/Service identity and settings/profile/protected file checks passed. Together with the copy/admission stage, automated target time consumed so far is **2.1124261 seconds** (embedded helper time is not counted twice).
- Exact nine imported files match the prepared payload bytes; no normalization occurred. All five GUIDs match, the whole selected Assets inventory is exactly the original three plus nine new files (12 files), and original asset hashes remain equal. No other supported inputs exist. Independent YAML-node checks confirm the intended three nonempty pointers with their field paths, GUID/fileID/type and source positions; expected diagnostics are seven null pointers, with three Material deferred value subtrees and no Animation deferred fields.
- Sealed oracle is `import-seal/oracle.json`, SHA-256 `8f518dc0cbb82df5586f6be1b1c13fa81b2da48c3064c8566de5a25f46669c28`; byte snapshots and result accompany it. Expected coverage is Material/Animation two complete resources under unchanged Assets root/no exclusions; frozen non-supported sources are the existing scene plus shader/texture (three). Nothing is inferred from successful parsing by the production extractor.
- Producer snapshot state was observing; raw producer/queue/editor capture identity is retained separately from the external control session record. This is a pre-Full snapshot, not continuous observation or freshness. Worker control baseline is empty, no generation/pending controls/worker/error was observed. No new target writes, control actions, queries or MCP calls occurred during sealing.
- User prompted for the single authorized 120-second-budget Full. Publication evidence will be collected from persistent request/result/lifecycle/ack/active/manifest records; no earlier transient-capture coverage or running observer is claimed by this prompt. Automated observation limits and first-anomaly rules remain unchanged.

## Unique Full failure and closeout — 2026-11-05

- User reported `已点击`. Exactly one job was launched: `job-e0b449ab4dda4ae4b91e894ac0282ef6`, command `e0b449ab-4dda-4ae4-b91e-894ac0282ef6`, configured stop budget 120 seconds. Lifecycle successful_launch_count=1 / maximum_concurrent_workers=1; terminal failed at 10:47:12Z. Worker reported 588 ms elapsed; this is worker-reported duration, not total human/acceptance wall time.
- Result v5: `published=false`, `formal_base_provider_unsupported / semantic_shape_unsupported`. Attempted generation `73d152a6-2d70-4a0d-9c05-14cabc2a8fb2` was not published; active_generation_before/after are null. Failed-result coverage.complete_count=2 does not override the failed provider or establish completed publication. No active-generation pointer exists in the final check.
- Animation `69d0a4f6256c41d7be0674095f08d181` completed in the worker with one exact event-object reference to the Material, four null diagnostics, no deferred fields. This establishes synthetic parser/worker coverage of a nonempty event object parameter only; no published/query result exists for it.
- Material `5a91c87dea0c4a638cfdf2cd5fc08b14` failed semantic shape validation. Extraction observed both intended shader/texture references, but BaseResult.CanCommit=false and its committed facts array is empty. Provisional observations do not constitute published facts.
- Offline diagnosis uses the same distribution's packaged semantic implementation (assembly SHA-256 `ecf984e042259a7133366396a6de2bb81c6c3eceb55a5339ebd73dd51b74faca`) and sealed input bytes. Original fails; omitting either `m_ValidKeywords: []` or `m_InvalidKeywords: []` alone still fails; omitting both in memory completes with two facts, three diagnostics and all three deferred value fields, including `m_Ints`. Original Animation also completes offline. Complete five run payloads and input hashes are under `offline-diagnosis/`; no sample, product or consumer file was modified by this diagnosis. This isolates a parser compatibility gap for valid empty keyword arrays, not a missing reference or malformed `m_Ints` collection.
- Persistent request, result, audit, budget, lifecycle, status and failed ack are sealed under `publication/`. The first evidence-helper pathname construction error is preserved in `capture-helper-error.txt`; it occurred before opening that target file, was corrected only in local capture code, and caused no extra Full/query.
- `closeout/result.json`: all 12 Assets hashes/file count, four protected install files, settings/profile and Unity/Service process identities passed; no pending controls or MCP config, no active generation. Original failed-worker PID is absent. Final check took 1.2478535 seconds. These are snapshots, not proof of every transient event or freshness.
- The fixed Full allowance is consumed (1/1); UI queries=0, MCP=0, retries=0, recovery=0. First failure remains authoritative. All read handles closed and no task helper/connection survives. User Unity and its Service remain under ordinary project ownership; no process was terminated.
- Nine sample files remain consumer-test-owned until follow-up review and explicit retirement. Six failed worker control/audit files remain project-Service-owned diagnostic history; sealed copies and offline diagnostic outputs remain TASK-199 evidence, retained until explicit evidence retirement. No cleanup/reset was attempted or silently delegated to the consumer.
