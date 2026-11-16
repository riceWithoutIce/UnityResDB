# TASK-201: Material keywords release candidate

## Status

RUNTIME INSTALLED / AWAITING UNITY REOPEN — 2026-11-05. Parent: TASK-200.

## Objective

Package the TASK-200 production fix into a new immutable local release candidate, validate its complete package/runtime inventory, then leave any external consumer installation as a separately authorized action.

## Proposed scope

- Run the repository publisher with a new release id derived from TASK-200.
- If required, perform the publisher's online NuGet restore to create the repository-owned offline feed; preserve process-local environment and record the exact feed/build hashes.
- Validate release manifest, runtime manifest, package/runtime file counts and source/build pins against TASK-200.
- Do not install into `G:\RiceProgram\Test\ResdbTest\ResdbTest_0`, start/restart Unity, register MCP, submit Full/Index, query, recover, or change the failed TASK-199 consumer state.

## Current blocker

The offline publisher stopped before creating a release because `.codex-artifacts/local-release/task200-material-keywords-20261105/generated/toolchain/offline-feed` is absent. No existing `dist` release was modified.

## Acceptance

- New release candidate is immutable and has complete manifest/hash evidence.
- TASK-200 source/build pins and production/Harness boundary remain recorded.
- Any download/restore, generated cache and process cleanup are explicitly captured.
- Consumer installation and new Full remain outside this card until separately authorized.

## Result — local candidate

- Reused the existing TASK-191 offline feed by copying it into this task's own generated directory. Feed provenance is recorded in `.codex-artifacts/local-release/task200-material-keywords-20261105/feed-provenance.json`: 42 packages, 122,003,369 bytes. No online restore or network download was used.
- Current dependency inputs were unchanged for the publisher path; the TASK-200 source changes are in the provider/service code and do not alter NuGet configuration or lock files. Offline restore completed successfully.
- Candidate generated: `dist/0.3.0-preview.1-task200-material-keywords-20261105`.
- Release manifest SHA-256: `6b351d414d8ac0cb7f54972aec45b060ad409a2016a9905ae40b5f455e9c325e`.
- Runtime manifest SHA-256: `efc3c15d3f8a59136b0f778a11181fcdfd4b9716d1bcc85dc17a8107ee0ef204`.
- Inventory: package 155 files, runtime 244 files. Publisher's Verify-Distribution gate passed. Key runtime files are present, including provider `UnityResDB.UnityYamlProvider.Poc.dll` (SHA-256 `85aeea31161c41e203ffa27c6d0b223f4c1d383a86ecf509e1e8899c620ced93`) and service `UnityResDB.ProjectService.Poc.dll` (SHA-256 `f79b737e354b3277d1f0b96969a4a266e7867051ba4206b76f1a5205b7fe8716`).
- No consumer installation, Unity operation, MCP, Index/Full, query, recovery or freshness action occurred. Existing TASK-199 failure remains unchanged.

## Next authorization

Install this exact candidate once into `G:\RiceProgram\Test\ResdbTest\ResdbTest_0`, after the user closes that Unity normally; reopen Unity and perform only the explicitly frozen smoke acceptance. The live card must separately specify whether to preserve the failed sample inputs or remove/reimport them, the one Full budget, query count, first-anomaly stop and no retry/reconnect rule.

## Installation result — 2026-11-05

- User reported the target Unity closed. Target process admission found no target Unity/Service process (the checking PowerShell process was excluded by PID).
- Packaged `Install-ClientRuntime.ps1` ran once with `-Activate` and returned `Library/ResDB/runtime/releases/task200-material-keywords-20261105/win-x64` successfully. No install retry occurred.
- Active pointer now names `releases/task200-material-keywords-20261105/win-x64` and its runtime manifest SHA-256 matches the candidate: `efc3c15d3f8a59136b0f778a11181fcdfd4b9716d1bcc85dc17a8107ee0ef204`. The installed runtime contains the expected 245 files including its manifest. The previous `task191-owner-repair-20261105` runtime remains retained under the same owned releases directory.
- The installer does not rewrite `Packages/manifest.json`; the Unity package dependency remains the existing `task191-owner-repair-20261105` file reference. This is expected for this parser-only runtime repair and is recorded explicitly; the active runtime pointer is the changed execution input.
- No Index/Full/query/recovery/MCP operation occurred. Next gate is user reopening Unity 2022.3.62f3 and confirming compilation, Ready and Formal Base before any live action.
