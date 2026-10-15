# TASK-078: Toolchain persistent environment safety

## Status

DONE (bounded environment repair and SDK-entry validation)

- Parent task: TASK-077-rebuild-run-control-closure
- Priority: P1, unwanted persistent User PATH growth
- Execution mode: session; User authorized Planner to carry out local cleanup,
  source repair and bounded verification in sequence.
- Active writer: none
- User restarted Codex; read-only post-restart check completed on 2026-10-09.
- Next actor: User/Planner, TASK-077 generated binding-constructor design review.
- No independent Verifier review is claimed.

## Objective and accepted boundaries

Restore the current attributable local environment before repairing the shared
SDK entry points. ResDB development and installed usage must not require silent
User/Machine environment registration. Keep owned file isolation and reusable
package caches. This task does not resume TASK-077 or implement its remaining
generated binding-constructor consolidation.

The source-supported mechanism was fresh isolated DOTNET_CLI_HOME combined with
missing DOTNET_ADD_GLOBAL_TOOLS_TO_PATH suppression. Existing process-only
environment restoration did not contain child SDK persistent side effects.
Historical registration was not replayed deliberately to prove causation.

## Implementation

- Back up raw User PATH and its registry kind locally, then remove only the eight
  reviewed exact ResDB-generated tools entries. Compare raw values and registry
  kinds to prove all other User/Machine environment entries remain unchanged.
  Broadcast the environment change; do not terminate or restart applications.
- Add shared ToolchainEnvironment.Common.ps1. All six existing SDK entry APIs
  delegate to it; it enforces PATH-registration suppression before version
  probing and execution, restores process environment and working directory,
  and checks persistent User/Machine values without logging their contents.
- Include the same policy in all seven toolchain environment maps, including
  both Project Service generated graphs, so nested children inherit it.
- Preserve the initiating failure/cancellation when environment verification
  also fails, retaining a separate diagnostic. A successful operation with
  environment drift fails. Never automatically restore persistent values that
  may have been changed by another application.
- Extend the Project Service validation wrapper's terminal receipt log with
  persistent-environment verification, including failed/cancelled paths, before
  normal evidence publication and owned-directory cleanup.
- Preserve per-run CLI isolation. No unnecessary CLI-home/cache relocation or
  release/runtime change is introduced by this repair.

## Verification - 2026-10-09

- Cleanup: eight reviewed entries removed; remaining User PATH entries retain
  exact content/order; unrelated User values and all Machine values/kinds are
  unchanged. Local backup and receipts are under the ignored environment-repair
  evidence directory. No filesystem residue was deleted by PATH cleanup.
- PowerShell parse checks of changed scripts pass.
- Test-ToolchainEnvironment.ps1: 11/11 PASS. Includes process policy override,
  success/failure/cooperative-cancellation restoration, simulated persistent
  drift and initiating-error preservation, six real SDK `help` invocations with
  fresh CLI homes and observed first-use sentinels, and a real nonzero SDK exit.
- Real validation left persistent User/Machine environment unchanged. Owned
  probe directories were removed after verifying identity and reparse safety.
- Initial verification failed on null-versus-empty process restoration; fixed
  using PowerShell NullString for originally absent variables. A subsequent
  validation-script variable-name conflict was corrected. Both failed receipts
  remain locally preserved; neither changed persistent environment, and both
  probe directories were removed. The final success is a new run.
- Final wrapper receipt-log changes were checked statically; the full Project
  Service wrapper was not executed, because TASK-077 remains paused.

## NOT RUN and limitations

No restore/build, TASK-077 selector, other suite/full regression, Unity/MCP,
Runtime publish/install, real resources, Dataset capture, Full Rebuild, commit
or push. No global environment was registered as part of the repair. Forced
host termination cannot guarantee finally-based verification. Existing running
processes still have inherited environments until explicitly restarted.

## Handoff

User restarted Codex. The new Process, User and Machine PATH each have zero
ResDB entries. The suppression variable is absent in all three outside an SDK
invocation, as intended for process-scoped configuration. HEAD is unchanged and
staging remains empty. No SDK invocation or TASK-077 validation was performed
for this restart check.

Planner returns to TASK-077's pending binding-fixture
design review with the historical Attempt 4 failure intact. A toolchain safety
PASS is not TASK-077 acceptance, deployed Runtime evidence or a real-index PASS.
