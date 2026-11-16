# TASK-340: Optional package installation and import

## Status

PASS_INSTALL_IMPORT — one authorized install, focused read-only review, and user-assisted Unity import gate completed.
Parent task: TASK-339; candidate `0.1.0-preview.1-task339-optional-installer`.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Model/reasoning: native inheritance from parent; actual backend metadata disclosed if unavailable.
- Selection reason: one sealed optional installation followed by a stable read-only evidence check.

## Objective and authority

User explicitly authorized one backup installation into
`G:\RiceProgram\Test\ResdbTest\ResdbTest_0`, then user reopening Unity for
import/compile/Ready/Validate. Read-only closure and dependency checks precede
installation. This records the existing grant, without adding an approval gate.

## Scope and constraints

- Verify exact target, current Unity 2022.3.62f3/core/MCP/Newtonsoft dependencies,
  target Unity/Service/bridge closure, sealed candidate and safe paths.
- Use the reviewed candidate installer: validate-only, then at most one Apply.
- Fresh evidence/backup under `.codex-artifacts/task340-optional-package-import/`.
- Install only the 22-file optional package and additive manifest dependency.
  Preserve lock raw bytes during installation, core/runtime, resources/meta,
  scope/profile/config, published/retained Base, gap and historical evidence.
- First anomaly after first target write stops this attempt; no retry or rollback.
- No tool enablement, Full, recovery, product queries, resource modification,
  MCP connection/reconfiguration, process termination or automated Unity launch.
- User reopens the target, waits for import/compile, confirms Ready/Formal Base
  and existing five-tool Validate. Normal Unity lock resolution is inspected
  separately from installer lock preservation.
- Installer ownership records manage the installed optional package; durable
  backup and evidence are retained for this installation's reconciliation/history.
  No disposable process or temporary helper is left running.

## Acceptance

- Closure evidence and current byte-bound admission pass; candidate sealed.
- One Apply completes with attributable durable backup and ownership/result.
- Intended package/manifest delta matches; protected files unchanged before reopen.
- Independent read-only focused review binds to saved evidence and installed bytes.
- User import/compile/Ready/Validate result recorded separately; no live tool or
  product/freshness acceptance claimed.

## Result

### Coder stable result — 2026-11-13

`PASS_INSTALL_ONLY`. The exact candidate was verified as 26 files, including the
unchanged sealed 22-file optional package. Unity/core/MCP/Newtonsoft prerequisites
and current target closure passed; the immediately pre-Apply process scan found
no target Unity, Service or bridge. Stale owner/session files were preserved.

The candidate installer was invoked once in validate-only mode (exit 0, zero
target writes), then once with `-Apply` (exit 0, `completed`), operation
`task340-optional-install-01`. Durable backup is at
`.codex-artifacts/task340-optional-package-import/backup-install-01/`.
It holds original manifest/lock bytes, backup-ready, replacement backup and
completion records. Installed ownership reservation/result hash bindings match.

Post-install verification confirms the 22 installed files match their exact
seal; manifest content differs semantically only by the optional local dependency.
Manifest whitespace was reserialized by the reviewed installer. Lock SHA256
remains `4cb995217bea1956794d9bd1bd91f133741e3dcf7a5d8ba2dbd6ac98594f2e11`.
All 3,071 protected files match before/after, with no additions in protected
trees: Assets/meta, ProjectSettings, existing Packages/lock, project Codex config,
all existing ResDB runtime/control/service/Base/history files and external core
package. No helper process is left running; no rollback, cleanup, tool enabling,
Full, recovery, product query, resource edit or Unity launch was performed.

Evidence: `.codex-artifacts/task340-optional-package-import/verification.json`,
before/after-protection snapshots, closure records, admission, dependency record,
validate/apply stdout/stderr/exit and durable backup/ownership records.
The evidence script is task-local caller inspection, not a change to the frozen
installer or optional package. Native model/reasoning inheritance was requested;
exact backend execution metadata is not available to this role.

Stable handoff: focused read-only verification of this installed snapshot and
saved evidence, followed by user reopening Unity 2022.3.62f3 for normal
import/compile/Ready/Formal Base/existing five-tool Validate. Unity lock resolution
on reopening is a separate normal import effect. Live-tool visibility/enablement/product/freshness acceptance remains outside this task.

User import gate completed: Unity 2022.3.62f3 reopened successfully with no C#
compile errors; user confirmed ResDB Ready, Active profile=Formal Base, and the
existing MCP Validate succeeded. This is human UI evidence. Optional tool
enablement, product queries, Full/Recovery and freshness remain outside this task.

