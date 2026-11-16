# TASK-338: Optional package live integration plan

## Status

PLAN_READY — selected independent installer and local candidate completed in TASK-339; live effects pending.

- Parent task / authorized stage: TASK-337 local driver complete; user `继续` after the stated next step to prepare optional package delivery, discovery/enablement and MCP response normalization.

## Objective

Prepare one bounded, reviewable path from the sealed optional package to a real
consumer-project MCP check. Separate local package delivery from live Unity/MCP
effects, and define the exact evidence needed before any Material field attempt.

## Scope

- Read-only local inventory of package, release layout, installer ownership, project
  manifest binding, MCP discovery metadata, enabled-tool state and normalized envelope.
- Prospective sequence: close target Unity; backup and install the exact sealed package;
  reopen the user-selected consumer project; wait for import/compile; validate Ready,
  Formal Base and existing MCP; configure/validate the disabled optional tool; perform
  one bounded tool-discovery/envelope check before any resource mutation.
- Preserve core package, existing runtime, Base/gap/epochs, consumer assets/meta/config,
  prior evidence, and all stopped attempts.
- Produce a concrete live authorization boundary for a later user decision. This card
  does not install, enable, register, launch, reconnect or call Unity/MCP.

## Constraints

- Unity must be closed for backup/package installation and reopened only after the exact
  package/runtime binding is recorded. The user-created external consumer project remains
  the only live target; never substitute FixtureProject or a production project.
- Existing Unity/MCP connection must already be available for live discovery. Do not
  start, restart, reconnect, reconfigure or probe alternate endpoints from this local card.
- `AutoRegister=false` and disabled preference remain the default. Discovery/enablement,
  client visibility and real MCP envelope normalization are separate live evidence.
- No Full, Recovery, Query, resource modification, scope/profile change or fresh claim
  occurs during the first live tool-discovery gate. The first anomaly stops that attempt.
- Installation and live actions require explicit concrete authorization and user UI
  assistance where the workflow requires closing/reopening Unity.

## Acceptance Criteria

- [ ] Exact package/release/installer ownership and protected-state backup checklist recorded.
- [ ] Exact project manifest/package binding and MCP discovery/enablement state transitions recorded.
- [ ] Live phase order distinguishes closed-install, reopened-compile, Validate, discovery,
  normalized envelope and later field effects; no Unity-open prerequisite is requested prematurely.
- [ ] Required user authorization and UI actions are named once, with no hidden installation or
  tool enablement implied by local PASS_LOCAL_ONLY evidence.

## Evidence status

Local planning only. No package installation, Unity process, MCP connection, EditorPrefs,
transport, resource or project state was changed.

Read-only inventory confirms the current optional package source seal passes with 22 members,
but the selected `dist/0.3.0-preview.1-task330-publication-read` release contains only the
core `com.rice.unity-resdb` package; the optional package is absent. Therefore this release
cannot be installed for TASK-337 live integration yet. The exact finding is recorded in
`.codex-artifacts/task338-package-boundary.json`.

The existing publisher and installer cannot consume a combined core-plus-optional release:
they emit and validate one `package` record rooted at `com.rice.unity-resdb`. A separate
bundle/installer contract is therefore required before any consumer write. The proposal
is recorded in `.codex-artifacts/task338-package-boundary/bundle-proposal.json`; it is a
proposal only and does not authorize copying or manifest edits.

The user selected an independent optional-package installer. TASK-339 has now implemented
and locally reviewed that path, with 27/27 sandbox controls and an exact 26-file local
candidate at `dist/0.1.0-preview.1-task339-optional-installer/`. The core release stays
unchanged; the package/installer candidate is ready for a concrete consumer installation
decision. This supersedes the earlier missing delivery prerequisite, not any live verdict.

## Next

Obtain only the missing actual consumer installation/import authority for the concrete
TASK-339 candidate. Confirm target closure, admit exact project/source/backup, install once,
then have the user reopen for import. Live discovery/enabling and envelope normalization
retain their separate evidence boundary. No historical stopped attempt is resumed.
