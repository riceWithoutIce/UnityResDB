# TASK-357: ZT Unity MCP stale-status diagnosis

## Status

`DIAGNOSIS_COMPLETE / READINESS_CACHE_MISMATCH / NO_FIX_DEPLOYED` — 2026-11-17.

The currently installed Unity MCP package has a deterministic path where a responsive,
focused, unchanged idle Editor reports an old snapshot and the server labels it
`stale_status`. Bounded real Editor reads succeeded while the cached sequence and
timestamp remained unchanged. Cached sequence stagnation alone cannot establish that
the Editor update loop stopped. Earlier admission stops were conservatively recorded;
they remain historical STOP attempts, not retroactive passes.

## Source mechanism

Public PackageInfo.FindForAssembly identifies the loaded EditorState assembly's
package as `com.coplaydev.unity-mcp`, resolved to PackageCache entry `e2fd09c716`;
package.json reports `10.3.1-beta.11`. Assembly location is
`Library/ScriptAssemblies/MCPForUnity.Editor.dll`.

- `Editor/Services/EditorStateCache.cs:369-383`: OnUpdate compares scene, focus,
  play/pause, asset updating, tests, compilation edge and activity. If unchanged it
  returns without rebuilding the cache.
- `EditorStateCache.cs:410-411`: only snapshot rebuild increments sequence and
  observed_at_unix_ms. No focused-idle TTL refresh was found.
- `EditorStateCache.cs:548-556`: GetSnapshot clones the cache and only re-stamps
  the timestamp when the Editor is unfocused.
- `Editor/Resources/Editor/EditorState.cs:18`: state requests call GetSnapshot.
- Current local server `services/resources/editor_state.py:178-215`: age over
  2000 ms adds stale_status and makes ready_for_tools=false.
- Server lines 224-232 request get_editor_state from Unity on each resource call;
  this is not merely an old server-only response being replayed.

These rules conflict for stable focused idle. The inspected current server started
after the earliest historical STOP responses, so its process identity is not asserted
to be the server that served every older response. Current source snapshots and loaded
assembly are retained; package resolution is not a reproducible source-to-binary build
attestation.

## Bounded live evidence

Independent diagnostic scope: one instance-list read, one precise pin, two editor/state
reads and two public read-only execute_code calls. stale_status was the observation
subject, not a stop condition for this diagnosis. No retries or private cache updates.

- Fresh target Client@90be129c10814b6e; Application.dataPath confirms ZT Client/Assets;
  Unity 2022.3.47f1. OS process PID 5528 independently reports Responding=true.
- Two public reads complete, about 3.555 seconds apart. Editor timeSinceStartup advances
  by about 3.555 seconds. Both report no compilation, asset updating or play transition,
  and isApplicationActive=true.
- Before/after editor/state retains sequence=3 and observed_at_unix_ms=1794898768297.
  age increases from 2710803 to 2756107 ms; the only blocking reason is stale_status.
- This confirms responsive read execution alongside stale cached readiness, consistent
  with the inspected source mechanism. It does not prove uninterrupted callbacks,
  continued responsiveness after the sample, or ResDB observation freshness.

One returned field named utcNow carried a +08:00 string despite the submitted public
UTC getter; raw output is retained and the evidence report explicitly normalizes it.
No stronger timing/clock claim is made from this diagnostic.

## Disposition and next route

No Unity MCP dependency, server, ResDB product code or runtime configuration was changed.
No refresh, reconnect, ForceUpdate, callback, Profiler, Full or Recovery was executed.
Formal runtime/service/scope/generation admission was not resumed; TASK-351/353 remains
closed for its original Goods Full scope, and the prior observation gap remains unresolved.

Recommended next change is to the admission workflow: treat stale-only cached readiness
as an inconclusive observation and permit a bounded current main-thread state check.
That check must bind the exact target and cover the relevant compilation/reload,
asset refresh, tests and play-transition blockers, not merely check OS Responding.
Other transport errors and actual busy conditions still stop the attempt. All ResDB
owner/binding/queue/coverage/freshness requirements remain separate and unchanged.

This is a candidate workflow adjustment, not an implemented bypass or authorization to
submit another Full. A dependency fix would need a separately maintained version and
proportionate focused-idle/busy-state validation; editing PackageCache in place is not
part of this diagnosis. No additional replay or diagnostic sampling is needed now.

Subsequent authorized work is tracked separately in
[TASK-358](TASK-358-background-editor-readonly-admission.md): a read-only workflow
classifier and nonce-bound public probe, preserving the distinction from mutation
admission. That later implementation does not change the results of this diagnosis
or patch the installed Unity MCP dependency.

## Evidence

- [Bounded live report](../../.codex-artifacts/zt-stale-readonly-diagnosis-20261117154424/Result.md),
  exact bodies, raw responses and nine verified hash entries.
- [Source diagnosis and snapshots](../../.codex-artifacts/zt-stale-status-diagnosis-20261117-1510/Result.md),
  OS/server process snapshots, source files, loaded assembly and SHA256.csv.
