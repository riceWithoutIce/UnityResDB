# Producer Runtime Safety Boundary

Status: required preflight contract for package version 0.2.0.

This contract defines when the Unity producer may run, which protocol it may
produce, how it stops before consuming excessive memory, and which recovery
artifacts it may retain. It applies independently to every Unity checkout.

## Activation

Installing `com.rice.unity-resdb` and adding
`ProjectSettings/UnityResDBSettings.json` do not activate the producer. The
main Editor remains dormant until an explicit user action creates the matching
checkout-local activation at:

```text
Library/ResDB/control/producer-activation.json
```

The activation is bound to project ID, checkout instance ID, settings hash,
package version, and Unity version. A missing, malformed, or mismatched
activation never starts scanning. `Tools > Unity ResDB > Snapshot Build` owns
the explicit `Activate & Start`, `Deactivate`, `Pause`, `Resume`, and `Retry`
actions.

The pause gate is persisted at
`Library/ResDB/control/producer-pause.json`. Domain Reload, Editor restart, and
new asset callbacks do not bypass it. Resume must be explicit. Deactivation
removes the activation and pause gates and leaves published read-only data
available until the checkout's `Library/ResDB` is removed.

## Production protocol

Production builds require settings schema 2 with policy
`unity_non_code_refs_v1`, which produces protocol schema 2. Protocol/settings
schema 1 remains readable for compatibility but cannot activate or enter any
snapshot, incremental reconcile, or bulk-recovery producer path.

Schema 2 indexes ordinary non-code resources. A configured `.cs` MonoScript
or `.shader` Shader may additionally exist as an identity-only
`reference_target` so incoming references can answer Shader-to-Material and
MonoScript-to-Prefab queries. Reference targets have no labels and no outgoing
dependency edges. Other source code, Compute Shader, include files,
ShaderGraph, VFX Graph, plugins, and compiled code remain excluded.

The immutable observation queue remains a protocol-v1 transport. A
protocol-v2 AssetPostprocessor callback therefore does not attempt an
incremental v2 delta: any relevant observation persists a sticky bulk dirty
fence and schedules a checkpointed authoritative rebuild after the Editor
becomes quiet. This is a correctness fallback, not a claim of low-cost
single-resource convergence. Efficient v2 incremental updates remain a Phase
5 prerequisite for production use in a large, frequently changing project.

## Resource limits

The producer uses disk-backed staging and bounded external merges. The default
policy is loaded from code unless a valid project-local override exists at
`Library/ResDB/control/resource-policy.json`:

| Boundary | Default |
| --- | ---: |
| Working set, absolute | 8 GiB |
| Private bytes, absolute | 8 GiB |
| Working-set growth from attempt baseline | 1 GiB |
| Private-byte growth from attempt baseline | 1 GiB |
| Managed-memory growth from attempt baseline | 512 MiB |
| Unity allocated-memory growth from attempt baseline | 512 MiB |
| Minimum available system memory | 4 GiB |
| Records per sorted run | 4096 |
| Bytes per sorted run | 8 MiB |
| Merge fan-in | 16 |
| Direct dependencies retained per source batch | 4096 records / 8 MiB |

Limits are checked between bounded units and immediately after each Unity API
dependency call returns. Crossing a limit persists producer phase
`resource_limit` and diagnostics under `Library/ResDB/control`, stops further
work, and remains blocked across Domain Reload and Editor restart. Recovery
requires an explicit `Retry`; an asset callback or idle Editor must not resume
the attempt automatically.

## Staging and checkpoint retention

The active producer generation stages under
`Library/ResDB/staging/producer/<generation>`. During a build or restored
attempt, retention keeps only that generation and at most two checkpoint
attempt directories: the current attempt and one bounded fallback. Restoring
an attempt reapplies this retention before reconstructing the staged kernel,
which closes a crash window between creating the attempt and the first prune.

Within the retained generation, startup removes temporary, orphan, and stale
merge outputs that are not committed by the persistent staged-build state. It
keeps committed runs required to resume the attempt.

After immutable snapshot payload validation and the atomic producer-state
switch to `ready`, cleanup removes the completed generation's producer staging
and all checkpoint attempts. If the Editor exits after the ready-state commit
but before cleanup, the next activated startup recognizes the complete current
active generation, performs only this cleanup, and then remains dormant. It
does not rebuild or replace the active snapshot.

Retention must not delete active snapshots, active deltas, acknowledged watch
evidence, SQLite revisions, runtime distributions, or reports. Cleanup errors
fail closed or surface as diagnostics; they never justify deleting an
unvalidated path or following a reparse point.

## MCP process boundary

One Unity checkout may have only one active Unity ResDB MCP process. That
process owns all five tools, one generation manager, one validated SQLite
session and connection, one database worker, and a queue of at most 32 complete
calls. A second process for the same checkout fails with
`project_mcp_already_running` before opening a SQLite query session. Different
checkout instance IDs remain independent.

This means multiple concurrent Codex tasks cannot each launch their own ResDB
stdio process for the same checkout. A future project broker would require a
separate reviewed contract; it is not part of version 0.2.0.

MCP calls never call Unity or `AssetDatabase`, invoke Editor IPC, wait for the
Unity main thread or a newer generation, trigger build/reconcile/import, or
switch an active generation. While Unity builds a replacement, admitted calls
remain pinned to the old complete immutable generation. A query that requires
fresh data fails with the bounded freshness error instead of waiting for Unity.
Phase 5 must additionally prove that concurrent MCP CPU, memory, and disk use
does not indirectly prevent normal Editor work. See the
[large-project build and query concurrency contract](large-project-build-and-query-concurrency-contract.md).

## Test separation

`Run Package Tests` is the ordinary safety gate. It must discover 282 tests,
pass 284 regular tests, and report the one `[Explicit][Category("Capacity")]`
100,000-asset/500,000-edge producer test as the sole intentional exclusion.
Any other skip is a failure. The capacity test is run only through a separate,
explicit approval because it is intentionally resource intensive.
