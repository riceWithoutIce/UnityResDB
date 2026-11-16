# TASK-196: Test environment and artifact retirement

## Status

DONE / INDEPENDENT READ-ONLY VERIFIER PASS — 2026-11-05. Parent: TASK-195. User agreed to the concrete cleanup proposal after inventory. External ResdbTest project creation remains solely the user's responsibility.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard; Verifier: resdb.verifier.standard
- Registered model gpt-6.1-sol; inherit main reasoning at dispatch; disclose unavailable actual metadata.
- Coder sole writer until stable Result; separate read-only Verifier afterwards. Planner waits without reviewing changing implementation.

## Objective

Retire FixtureProject's default live connections and generated environment, reclaim positively owned obsolete build/cache outputs, and consolidate the external TASK-186 artifact root. Every retained object must have a concrete reason and retirement condition. No general compatibility/recovery framework.

## Scope

- This card, `.codex/config.toml`, workflow directory/consumer-test rules in `docs/workflows/lightweight-development-workflow-v1.md`, and new `.codex-artifacts/task196-environment-retirement-20261105/` tooling/inventories/receipts.
- Remove only the two FixtureProject MCP blocks `unity_fixture` and `unity_resdb` from workspace config; preserve any unrelated concurrent config. Keep a small pre-edit config backup and exact delta. No user/global or ZT config change.
- Retire only exact currently attributable FixtureProject `mcp-bridge --project-root <workspace>/FixtureProject` child processes and their dedicated PowerShell launcher parents. Require current PID/start/executable/command/parent validation, never infer ownership from names or stale PID. Do not stop Codex host, unrelated processes or ZT. Prefer cooperative closure where an actual supported non-query mechanism exists; otherwise scoped termination of these exact dedicated processes is authorized. Do not disconnect/reconnect or call live tools. If host respawns them, report owner and bounded user/app action; do not enter kill loops.
- Delete FixtureProject generated Library/Temp/obj/Logs only after current no-Unity, no relevant process and no active-use admission. Preserve small Assets/Packages/ProjectSettings/UserSettings/source project files as an explicitly retired, non-launchable historical fixture pending future test-input extraction/disposition; do not migrate any of it into ResdbTest.
- Generated cleanup candidates only: obsolete `.codex-artifacts/local-release/*/generated` build/dependency/cache outputs (not source seals, manifests, logs or proof receipts); positively identified reusable cache/build-output subtrees under historical artifact task roots; `dist` releases with no active consumer/runtime/config/current task requirement; external `G:\RiceProgram\UnityResDB-clean.codex-artifacts` TASK-186 build/cache outputs. Discover exact paths first; do not treat all bin/obj/cache or all old task names as automatically disposable.
- Consolidate retained 19 external TASK-186 directories into one managed repository-internal retained root after safe containment and source hashes. Preserve raw evidence, source backups, recovery manifests and baseline inputs. Record byte-preserving relocation and a path mapping with retention reason/retirement condition. Do not duplicate the whole root as another backup. Repair the single current hardcoded `RESDB_TASK186_SEALED_BASELINE` runner reference in `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1` to the actual retained baseline using repo-relative resolution, preserving every unrelated edit. Historical logs/cards/pins remain historical; record relocations instead of rewriting original evidence. Confirm no other executable current references before removing the old external root; unknown dependencies become retained exceptions, not force deletion.
- Empty positively owned accidental `$root` and `_task022-artifacts` directories may be removed after containment/empty checks.

## Protected scope

- NO writes to `F:\work\ZT\Client`, `G:\RiceProgram\Test\ResdbTest`, other Unity projects, user/global settings or general system environment. No Unity/project creation/start/install/build/query/recovery/Full/MCP connection. No Git stage/commit/push/reset/deletion of source.
- Preserve current TASK-191/192/193/194/195 tools, sources, receipts, failed attempts, source/dependency pins and required archives. Preserve current TASK-191 distribution and any other release actually referenced by consumer manifests, installed runtime pointers, live command lines or current acceptance inputs. Confirm references, not file ages.
- Preserve unrelated dirty source state. Only the narrow runner baseline path reference may change outside workflow/config/card/task outputs. Do not retire other product/test APIs or make all artifact evidence disposable.

## Deletion and resource rules

- Before any mutation freeze an exact manifest: resolved path, bytes/file count, reason, owner/reference result, reparse checks, retained scope, planned action. Absolute targets must be contained in the named roots. Reject reparse traversal; preserve/report intentional symlink/junction test fixtures.
- Use native PowerShell `Remove-Item -LiteralPath` / `Move-Item -LiteralPath` end-to-end for filesystem mutation, not paths enumerated then forwarded to cmd/batch or string-evaluated shell. No deletion of unvalidated computed roots.
- Execute bounded deletions; on sharing/unknown ownership, preserve exact path and first error and continue only independent admitted objects. Do not force external process closure to manufacture admission. No silent catch-all or unbounded retries.
- Receipt includes actual removed bytes, exact skipped/retained objects and actor/action/retirement condition. If deletion only partially succeeds, report actual outcome, not planned bytes. Stop owned helpers and close handles on all exits.

## Acceptance

- [x] Exact manifest precedes mutations; only admitted generated/unreferenced items removed, no protected drift.
- [x] FixtureProject default MCP registration retired; exact dedicated children closed or accountable exception; Library reclaimed if admitted. Small retired source fixture has explicit retained owner and removal condition.
- [x] External TASK-186 root consolidated after disposable pruning, retained bytes and baseline access preserved; executable hardcoded absolute reference removed. If any unknown pin/dependency prevents safe consolidation, record a specific bounded blocker instead of breaking it.
- [x] Workflow specifies development output root `.codex-artifacts`, release root `dist`, user-created external test project's sole consumer-test duty, no ambient live target registration, explicit identity binding before calls, and lifecycle/retirement.
- [x] Measured reclaimed bytes and focused config/runner syntax, containment/reference/retained hash checks recorded. Independent Verifier reviews stable receipts and scope; does not rerun cleanup or live operations.

## Verification and budget

Existing Python/PowerShell only; no installs/builds/Unity. One bounded cleanup pass <=30 minutes; report progress for long enumeration/deletion. Necessary implementation/self-check/direct regressions within scope allowed; don't expand into repository-wide audit or test rewrite. Read-only Verifier after stable handoff, no broad tests and no duplication of adequate checks. Missing authoritative ownership means skip with disposition.

## Result

Coder appends exact changed files, actual reclaimed bytes, removed/retained/skipped inventory paths, original errors, focused checks, model metadata limitation and outstanding owned resources. Planner appends returned independent verdict.

### Coder stable result — 2026-11-05

- Completed one bounded native-PowerShell cleanup pass. Actual removed logical file bytes: **31,553,561,976 (29.3865 GiB)** across all **89/89** admitted targets; no partial deletions, remaining targets or deletion errors. This is summed file length, not a physical disk-allocation measurement. Breakdown: FixtureProject Library/Logs 22,420,197,051 bytes; obsolete isolated local-release dependency/cache outputs 8,611,684,107 bytes; external TASK186 intermediate/cache outputs 521,680,818 bytes. Two named accidental directory trees contained no files/reparses and were removed leaf-first after their separate exact manifest.
- `.codex/config.toml`: removed exactly the `unity_fixture` and `unity_resdb` blocks; preserved comments/other text. Current TOML has no default MCP target. Saved pre-edit config and exact unified delta. No user/global/other-project config operations.
- Validated current PID/start/executable/command/parent identities for four FixtureProject `mcp-bridge` children and their four dedicated PowerShell launchers before mutation, then revalidated immediately before each action. Terminated only the exact four bridges; launcher parents and their Windows console hosts exited naturally. No Codex host, unrelated Unity or ZT process was stopped. Fresh local process inspection found no FixtureProject Unity/bridge/launcher, and there was no respawn or kill loop. No live tool call, disconnect/reconnect, consumer query/build/start, or external project read/write was used.
- First admission error was `launcher_not_dedicated`, before config/process/filesystem mutation. Read-only child inspection showed only each exact bridge plus Windows `system32/conhost.exe 0x4`; corrected admission to allow that console host without terminating it. Preserved original error and explanation in `initial-admission-error.txt`. No deletion/sharing errors occurred.
- Moved all **19** external TASK186 directories into `.codex-artifacts/task196-environment-retirement-20261105/retained-task186/` after pruning. All **1,044 retained files / 152,367,469 bytes** have matching before/after relative-path, length and SHA-256. Source backups, raw evidence, recovery manifests, frozen builds/seals and baseline inputs remain intact; no whole-root backup was made. The old external root is absent. Current executable-source/config search found only the known runner reference before relocation and none afterward; historical records were not rewritten.
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`: exactly one literal replaced with repository-relative `Join-Path` to the retained baseline. Checked whole-file equality against the pre-edit backup with only that substitution, PowerShell syntax, and retained `preflight-baseline/snapshot.json` availability. This preserves pre-existing unrelated runner edits.
- `docs/workflows/lightweight-development-workflow-v1.md`: records `.codex-artifacts`/`dist` ownership, sole external user-created consumer-test project, no ambient live targets, identity-bound explicit calls, connection/resource retirement, and retired FixtureProject policy.
- Retained FixtureProject contains **69 files / 493,862 bytes** of historical source/settings/project files, owned by the repository maintainer until explicit test-input extraction/disposition. It is non-launchable by workflow policy (no default MCP registration or generated environment); source is deliberately preserved and no mechanism physically prevents a user from opening Unity. Nothing was migrated to ResdbTest.
- Preserved every `dist` release because absence of external installed/consumer references cannot be established under the no-external-target-read boundary. Preserved TASK191 distribution and TASK191–195 tools, pins, receipts, failed attempts; all other task evidence/source seals and shared validation state remain. `retained-exceptions.json` names 288 local roots with owner, reason and retirement condition; external mapping gives all 19 retained-root dispositions. Only the exact generated cache paths in deletion receipts were removed; no broad historical-name/bin/obj sweep occurred. Future retirement of retained releases requires a separate exact consumer-reference admission; remaining shared caches require their owner's no-active-validation admission.
- Evidence root: `.codex-artifacts/task196-environment-retirement-20261105/`. Frozen pre-mutation manifests: `deletion-manifest.json`, `external-manifest.json`, `process-retirement-manifest.json`, `relocation-manifest.json`, `empty-directory-manifest.json`. Outcomes: `deletion-receipt.json`, `process-retirement-receipt.json`, `empty-directory-receipt.json`, `summary.json`, `containment-removal-check.json`, `retained-fixture-summary.json`, `retained-exceptions.json`, retained hash lists. Exact config/runner delta: `exact-source-config-delta.diff`; local syntax/admission results: `self-check.json` and executable-reference before/after files. Tooling: `inventory.ps1`, `execute.ps1`, `self-check.ps1`; these are task receipts/tools, not an automatically recurring cleanup service.
- Focused local/static checks passed: exact config delta + TOML syntax/no ambient MCP servers, exact runner substitution + PowerShell parser, 89 targets absent, zero candidate reparses, baseline access, all relocated hashes, no FixtureProject owned process/Library/external-root residue. No Unity, build, live MCP, consumer/runtime/device/performance acceptance claimed. Scope uses only explicit native mutation paths; unrelated dirty source and protected external targets were not modified. No owned helper remains running and no handles were kept open.
- Model metadata: requested/registered `gpt-6.1-sol`, native inherited reasoning dispatch. Actual runtime model/reasoning metadata is not exposed to this Coder, so no unverified actual value is claimed.
- Stable writer handoff: Coder stops writing now. Independent read-only Verifier should review these frozen receipts, scoped source/config/workflow delta and retention exceptions; do not rerun cleanup or live operations. Last acceptance checkbox awaits that independent result.

### Independent read-only verdict — 2026-11-05

- Verifier returned **PASS, no blocking findings**. Manifest timestamps and script ordering support pre-mutation freezing; native PowerShell LiteralPath, containment and reparse admission showed no out-of-scope operations.
- Independently confirmed 89/89 targets absent and **31,553,561,976 logical bytes** consistent between manifest and receipt, with no partial failures or deletion errors. Process receipts identify only four terminated FixtureProject bridges and four naturally exited dedicated launchers; configuration removes exactly the two approved MCP blocks.
- Independently recomputed all **19 directories / 1,044 retained files / 152,367,469 bytes**: relative paths, lengths and SHA-256 match before/after, with no actual retained-file hash differences. Runner full-text comparison confirms exactly the single approved baseline substitution, preserving unrelated edits.
- All 288 retained disposition objects exist; all 51 dist directories are retained. TASK-191 distribution and TASK-191–195 evidence roots remain present and outside the deletion set. Workflow ownership, external user-created consumer project, explicit identity binding and resource retirement rules are recorded.
- Reviewed stable snapshot SHA-256: card before this Planner closure `DF345985739A72555CBE557DD3513FA6EE7AAF124C1EEE93116B91C5DCDA63EC`; deletion manifest `BB6A2287206149E69E061BB31B53199F8045E34EF8EFEC2BA39BC24F30774AE6`; deletion receipt `498C05CD4B1F5CDD24DA339671D193A8FED6820D65A26F26DAC4FFEE3ACC7E4A`; retained hashes after `D372F7479FE61FCC1C04414A67774E0ABEBC60C64029EE60C009C0BCAA21F5B6`.
- Evidence is local static/filesystem and stable process-receipt review. Verifier did not rerun cleanup, builds/tests, Unity, MCP calls or real-target reads. No additional before/after hashes cover all external targets or unrelated dirty files; PASS does not claim that broader preservation proof or live acceptance.
- Requested/registered model `gpt-6.1-sol`, inherited reasoning; actual runtime metadata unavailable to Verifier. Planner records the returned independent verdict and closes TASK-196 without further cleanup.

## Next

Actor: User. Action: manually create the external Unity consumer-test project at `G:\RiceProgram\Test\ResdbTest`. This directory has only the consumer-test responsibility; nothing was initialized, installed or migrated into it by TASK-196. After project creation, align the bounded installation/validation scope before continuing TASK-195; its original STOP and unrun live gates remain unchanged.
