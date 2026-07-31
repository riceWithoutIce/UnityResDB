# Unity Window Control v1 Contract

Status: accepted Integration C-1 control-plane baseline on 2026-07-27.

This contract introduces the visible Unity Window authority required by the
Project Service lifecycle without activating the old AssetDatabase producer or
starting the new Project Service. It defines only project initialization,
bounded command admission, and read-only status presentation.

## Visible authority

`Tools/Unity ResDB/Project Control` is the only package surface that may create
the v1 external project configuration or submit manual index-control commands.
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

Only the future project-local Project Service may claim and acknowledge these
files. MCP remains read-only and cannot create them. This slice intentionally
does not consume requests, start a service, or start an Index Worker.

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
does not enumerate source roots or wait for service progress. Automatic service
start remains ineligible until a matching status reports one complete active
generation.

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
