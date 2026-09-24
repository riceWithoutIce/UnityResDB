# TASK-047: Provider lock graph normalization

## Status

DONE

- Parent tasks: `TASK-045`, `TASK-046`
- Final actor: `resdb.verifier.deep`
- Final writer: `planner`

## Objective

Restore the intended separation between the ordinary Unity YAML Provider lock
graph and its dedicated `win-x64` production-runtime lock graph so the
package-owned online publisher can complete locked restore without `NU1004`.

## Scope

- The ordinary Provider `packages.lock.json` and the existing dedicated
  Provider `win-x64` runtime lock file.
- The package-owned `Restore.ps1 -Initial` path used to regenerate the two
  graphs in their supported contexts.
- One subsequent package-owned locked `Restore.ps1` verification.
- Append-only Coder and read-only Verifier results.

## Constraints

- Do not manually invent dependency entries or package versions. Use the
  supported restore path and review the resulting lock-only changes.
- The ordinary Provider graph must not retain a RID-specific target; the
  dedicated runtime lock must retain the `win-x64` graph.
- Do not change C# source, project references, package versions, restore
  scripts, production behavior, TASK-044 fixtures, or Runtime files.
- Do not start Unity, Unity MCP, Project Service, Worker, Index, Dataset
  capture, or Full Rebuild.
- Do not invoke `Publish.ps1` under this task.
- Do not touch the selected project's generated Runtime or old TASK-043
  evidence.
- Stop on the first restore failure. No automatic retry.
- Do not stage, commit, or push.

## Acceptance Criteria

- [ ] The ordinary Provider lock has only its non-RID framework graph.
- [ ] The dedicated Provider runtime lock carries the required `win-x64`
      framework graph.
- [ ] Existing pinned package versions remain unchanged.
- [ ] One package-owned initial lock regeneration completes successfully.
- [ ] One subsequent package-owned locked restore completes successfully.
- [ ] No files outside the expected lock graph and append-only task result are
      modified by this repair.

## Verification

- Run `Restore.ps1 -Initial` once against the selected closed project root.
- Inspect exact affected lock-file changes and dependency/RID groups.
- Run ordinary `Restore.ps1` once in locked mode.
- Do not publish or execute external runtime commands.

## Next

- Actor: Planner
- Action: record PASS/DONE and decide separately whether to authorize a new
  TASK-046 Runtime publication attempt.
- Gate: Provider lock graph normalization accepted; TASK-046 Attempt 1 remains
  immutable.
- Dispatch status: `ready_for_planner`

## Coder Result - 2026-09-19 (attempt-1, validation-complete)

- `changed_files`:
  - `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/packages.lock.json`
  - this append-only TASK-047 Result
- `implementation`: package-owned initial restore normalized the ordinary Provider lock to its non-RID context. The dedicated Fact Aggregator Provider runtime lock remained unchanged and retained its `win-x64` context. No dependency entry or version was manually authored.
- `lock_snapshot`:
  - ordinary Provider lock before SHA-256 `4C435EB14478F5853C9A2BEA0FABDFBDC13105A78CE2938EF911AB0C11442338`; after SHA-256 `5DCF4766B9CD25CBF70E4F021B05C187439D37DA9E21A0D3EA4E1A188E07C38B`; targets after normalization: `net10.0` only.
  - dedicated Provider runtime lock SHA-256 `4C435EB14478F5853C9A2BEA0FABDFBDC13105A78CE2938EF911AB0C11442338` before and after; targets: `net10.0`, `net10.0/win-x64`.
  - package versions in both contexts remained `YamlDotNet 18.1.0`.
- `commands`:
  - package-owned `Restore.ps1 -Initial` against the selected closed project -> exit `0`.
  - exact lock target/version inspection -> ordinary `net10.0`; dedicated `net10.0,net10.0/win-x64`; no version drift.
  - package-owned ordinary locked `Restore.ps1` against the selected closed project -> exit `0`.
  - final lock target/version/digest inspection -> exit `0`; normalized separation remained stable.
- `original_error`: none in this attempt. The parent TASK-046 `NU1004` remains immutable historical evidence and was not reproduced after normalization.
- `NOT RUN`: `Publish.ps1`, production publish, distribution verification, Runtime generation or replacement, Unity, Unity MCP, Unity CLI, BatchMode, Project Service, Worker, Index, Full Rebuild, Dataset/resource reads, TASK-043 live-state operations, and Verifier review.
- `risks`: this result proves only the Provider restore/lock contract. It does not claim successful Runtime publication or representative-project acceptance.
- `next_handoff`: `resdb.verifier.deep` for read-only review of the ordinary/dedicated lock separation and the two restore results. A new TASK-046 publication attempt requires separate authorization after verification. `dispatch_status: handoff_ready`.

## Verifier Result - 2026-09-19 (attempt-1, frozen-scope review)

- `verifier`: `resdb.verifier.deep`
- `verdict`: `PASS`
- `reviewed_branch`: `codex/resdb-development`
- `reviewed_head`: `e745fff0cbb554e3f35775d7982af5ad60662c15`
- `lock_binding`:
  - ordinary Provider lock SHA-256
    `5DCF4766B9CD25CBF70E4F021B05C187439D37DA9E21A0D3EA4E1A188E07C38B`;
    its only target is `net10.0`.
  - dedicated Provider runtime lock SHA-256
    `4C435EB14478F5853C9A2BEA0FABDFBDC13105A78CE2938EF911AB0C11442338`;
    its targets are `net10.0` and `net10.0/win-x64`.
  - both lock graphs retain exact `YamlDotNet` requested/resolved version
    `18.1.0`; both JSON documents parse successfully.
- `change_scope`: PASS. The immutable Coder Result identifies only the ordinary
  Provider lock plus the append-only TASK-047 Result as changed by the repair.
  The dedicated runtime lock retained its before/after digest. Current scoped
  comparison shows no dedicated-lock drift; unrelated pre-existing worktree
  state was not attributed to this task and was not modified.
- `command_evidence`: accepted from the immutable Coder Result: one
  package-owned `Restore.ps1 -Initial` invocation exited `0`, followed by one
  package-owned locked `Restore.ps1` invocation exited `0`. Final target,
  version, and digest inspection also exited `0`; no retry or additional
  restore is reported.
- `findings`: none within the frozen lock-graph normalization scope. The parent
  TASK-046 `NU1004` remains preserved as historical evidence and is not a
  failure of this completed repair.
- `NOT RUN`: Verifier did not rerun restore, build, tests, or publish; did not
  invoke `Publish.ps1`; did not generate, replace, or inspect a selected
  project's Runtime; and did not use Unity, Unity MCP/CLI, Project Service,
  Worker, Index, Dataset/resource reads, Full Rebuild, TASK-043 live state, or
  any VCS write.
- `remaining_risks`: this PASS proves only ordinary/dedicated Provider lock
  separation and the recorded restore contract. Runtime publication,
  distribution integrity, selected-project deployment, and representative
  Full Rebuild acceptance remain unverified and require their own authorized
  stage.
- `next_handoff`: `owner=Planner`; `action=record TASK-047 PASS/DONE and decide
  whether to authorize a new TASK-046 Runtime publication attempt`;
  `gate=Provider lock graph normalized and locked restore accepted`;
  `dispatch_status=ready_for_planner`.
