# Unity Window Control v1 Contract

Status: accepted Integration C-1 control-plane baseline on 2026-07-27; amended
with production execution-profile selection on 2026-08-10.

This contract introduces the visible Unity Window authority required by the
Project Service lifecycle without activating the old AssetDatabase producer or
directly starting a process from the Window. It defines project initialization,
bounded command admission, generated large-file settings, production profile
selection, and read-only status presentation.

The [Development UI Cleanup v1 addendum](development-ui-cleanup-v1.md), accepted
on 2026-10-15, defines the basic development presentation and deferred formal
release UI TODO. It does not change command authority or owning lifecycle and
readiness contracts. Its implementation and Unity acceptance remain pending.

## Visible authority

`Tools/Unity ResDB/Project Control` is the only package surface that may create
the v1 external project configuration, submit manual index-control commands, or
request a registered production execution-profile change.
Installation, package import, Domain Reload, Editor open, MCP connection, and
status polling do not initialize a project or submit an index request.

The Window does not call `UnityResDBEditorBootstrap`, `AssetDatabase`, a shell,
`Process.Start`, a network endpoint, or an MCP tool. A button click performs at
most one bounded atomic control-file write and returns to the Editor immediately.

## Project configuration

Explicit `Initialize Project` creates one canonical project-bound document:

```text
Library/ResDB/control/external-v1/project.json
```

Its schema is `resdb-project-config-v1`. It binds a UUID-v4 project identity,
path-derived instance identity, Package and Unity versions, initialization
time, Roots, Excludes, Providers, and the acceptance-pending limits profile.
The first slice defaults to:

- Root: `Assets`
- Exclude: `**/AIWork/**`
- Providers: meta identity, meta externalObjects, opaque identity, and the
  reviewed Unity YAML reference Provider
- Limits: `acceptance_pending`; this is not a production numeric budget

Initialization is idempotent. An existing valid record keeps its identity and
timestamp. A malformed, foreign, or incompatible record fails closed and is not
silently repaired or replaced.

## Fixed command slots

The Window can submit five command meanings through three fixed files:

| Slot | Commands | File |
| --- | --- | --- |
| Index | `full_index`, `incremental_index` | `requests/index.request.json` |
| Run control | `pause`, `resume` | `requests/run-control.request.json` |
| Cancellation | `cancel` | `requests/cancel.request.json` |

Every `resdb-editor-command-v1` record binds its command ID, whole-second UTC
time, project ID, instance ID, configuration hash, Package version, and
`authority=unity_window`. A slot is create-new and cannot overwrite a pending
request. Repeated clicks therefore retain at most three files, independent of
asset, event, resource, or click count.

Only the project-local Project Service may claim and acknowledge these files.
MCP remains read-only and cannot create them. The Window does not consume a
request or start an Index Worker.

## Production execution profile

The Setup tab's `Build Profile` section observes the package-registered active
tuple from:

```text
Library/ResDB/service/external-v1/execution-profile/active.json
```

When the file is missing, the read-only view uses the registered bootstrap tuple
at epoch zero and creates no directory. Unknown, hash-mismatched, malformed, or
noncanonical active state fails closed and is never repaired by the Window.

The default view shows the active profile and epoch, queued or applying target,
and latest terminal acknowledgement. A default-collapsed `Advanced` section
contains the fixed package-registry popup and the selected capacity summary.
Request submission is disabled for invalid configuration, service-status,
control-slot, or profile state, `running` or `draining` service state, an
occupied request or claim slot, or a selection equal to the active tuple. A
changed selection requires an explicit current-versus-target capacity
confirmation.

One confirmed action creates at most one canonical file:

```text
Library/ResDB/control/external-v1/requests/
  execution-profile-activation.request.json
```

The request binds the complete observed active identity, exact registered
target, current project/configuration identity, Package version, UUID-v4 command
ID, whole-second UTC time, and `authority=unity_window`. Existing request or
claim state cannot be overwritten. The Window never writes, deletes, replaces,
or repairs `active.json`; activation and acknowledgement remain Service-owned.

## Status boundary

The Window reads at most one canonical status document:

```text
Library/ResDB/control/external-v1/status/project-service.json
```

`resdb-project-service-status-v1` binds the same project/configuration identity
and exposes service state, Worker phase, active generation, first-full gate,
pause/dirty state, progress, asset/edge counts, elapsed and CPU time, Working
Set, database bytes, last error, and update time. Reads are capped at 64 KiB,
allow atomic replacement sharing, reject noncanonical or mismatched state, and
never create directories or repair data.

The Window refreshes this small control state no more than twice per second. It
does not enumerate source roots or wait for service progress. Background
Editor-open start remains ineligible until one complete active generation
exists. A valid explicit index request or production-profile activation request
or claim may independently start the Supervisor. A valid project-bound Index
claim also starts the Supervisor so an already persisted terminal Worker result
can finish acknowledgement and status convergence. Damaged, foreign, or
configuration-drifted request/claim state fails closed with a locatable
supervisor error and cannot start the service.

## Legacy separation

The 0.2 AssetDatabase Snapshot Build window and its activation/pause files use
separate types and paths. The 0.3 Project Control window never activates that
producer, and the new configuration does not modify
`ProjectSettings/UnityResDBSettings.json`, Assets, `.meta`, Package/VCS files,
hooks, or user-level Codex configuration.

## Required validation

- missing configuration, command, and status reads create no directories;
- explicit initialization is canonical, project-bound, and idempotent;
- invalid configuration is preserved and fails closed;
- full/incremental and pause/resume share fixed slots;
- cancellation remains independently deliverable;
- repeated command attempts retain at most three request files;
- commands bind the exact active configuration and visible Window authority;
- missing profile state returns bootstrap epoch zero without mutation;
- profile requests use the Service's canonical field order and bind the exact
  active identity, registered target, and project configuration;
- request/claim occupancy, busy lifecycle, invalid state, and unchanged target
  disable or reject profile submission without overwriting control state;
- the Window never writes the Service-owned active profile binding;
- valid profile request/claim state satisfies the bounded Supervisor start gate;
- a valid Index claim independently satisfies the start gate while an invalid or
  mismatched claim fails closed;
- status reads are bounded, read-only, canonical, and project-bound; and
- all generated files remain under the selected project's `Library/ResDB`.

## Out of scope

- production Project Service installation, launch, IPC, and command claiming;
- Editor-open automatic service lifecycle;
- real full, incremental, pause, resume, and cancellation execution;
- MCP configuration and Query Manager connection;
- editable Package/Registry roots and locked numeric limits; and
- repository-fixture and representative-project acceptance beyond this
  control-plane contract.
