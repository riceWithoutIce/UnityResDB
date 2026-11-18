# TASK-364: Editor readiness report and read-only gate

Status: PASS (MANAGED SLICE) / VERIFIED / TEST CAPABILITY GAP — 2026-11-17. Parent TASK-360 / TASK-363.
Current and reachable Git historical TASK-364 task paths absent before creation.

Source attribution correction — 2026-11-17: the historical tag-URL response cited below as exact
UTF 1.1.33 (line 204) belonged to a saved package payload declaring 1.3.4. It is not exact-version
evidence. [TASK-366](TASK-366-test-state-adapter-poc.md) verified the official 1.1.33 archive:
the getter remains internal but reads RunData.instance.isRunning near line 150, not m_Runners.
Its independently verified single/joint snapshot POCs still do not establish complete idle.
This corrects source attribution only; the managed slice's testing=unknown behavior and limits remain.
Pre-correction document bytes are retained in the TASK-366 closeout evidence root.

## Execution Profiles

- Subagent; sole Coder `resdb.coder.deep`, requested `gpt-6.1-sol`;
  reasoning inherited. Actual dispatched model/reasoning metadata unavailable.
- Independent `resdb.verifier.deep` after stable Result; no concurrent writer.

## Objective and mechanism

Existing publisher only announces config open/closing, not live busy state.
Add optional versioned readiness evidence and a strict read-only progression gate.
Reuse existing Editor session identity and separately bind existing capture identity;
do not change status, freshness, producer continuity or downtime authority.

## Scope and authority

User's continued repository background pause/resume implementation covers this
bounded implementation, managed self-check and direct repairs. Preserve all prior
dirty work, ENGINEERING_PLAN, old cards/evidence. No Unity/ZT read/launch/MCP,
real Service, install/distribution/publish, desktop focus/input or automatic caller.
No new dependency, asmdef, general scheduler, Recovery or Full scheduling.

## Acceptance

- Versioned strict schema/path, project/config/package/process/session/capture/epoch binding.
- Actual Unity public lifecycle/compile/play event handlers and import flag sampling.
- Unknown test capability fails closed; no claimed production READY without source.
- Reader monotonic progression, bounded TTL, sequence replay refusal, stable window;
  busy/unknown/config/clock changes reset; closing/reload permanently stop identity.
- Real report/gate/publisher compile in managed harness with narrow Unity API stubs;
  negative controls, no command writes, controlled SDK environment and cleanup.
- Source seal, raw logs/hashes, stable Result for independent read-only review.

## Limitations and resources

No actual Unity compile/run or production acceptance. Testing state capability is
unavailable in this dependency-free package; test callbacks registered late cannot
prove initial idle. Pending reload has no claimed public getter; before-reload
terminal event is the observed boundary, not advance prediction. Event/flag evidence
does not establish freshness or actual downtime. A new domain uses a new existing
session identity and a fresh reader/stability window; terminal identity cannot rearm.
Managed runner owns fixture/SDK process/temp lifecycle; evidence root is retained
review material, no active service or persistent runtime registration.

## Result

Coder result: PASS for the bounded optional report/read gate slice; actual automatic
maintenance readiness is NOT established. Requested model/profile and inherited
reasoning are above; actual dispatched model/reasoning remain unavailable.

- Product changes: new shared `Editor/Core/UnityResDBEditorReadiness.cs` includes
  strict report/parser and the Service-linkable read-only gate. Existing publisher
  produces `Library/ResDB/control/editor-readiness-v1/report.json` using its own
  existing session/process identity, with separate capture session/producer/queue.
  Capture getter only reads current in-memory entries; no Get(), producer start,
  heartbeat, journal IO, freshness change or cached MCP state read.
- Public Unity2022 signals: update/isCompiling/isUpdating/isPlayingOrWillChangePlaymode,
  playModeStateChanged, CompilationPipeline start/finish, beforeAssemblyReload,
  quitting, plus four-array AssetPostprocessor.OnPostprocessAllAssets. Compile,
  play and import callbacks increment activity_revision, retained in later idle
  reports: missing a transient busy report cannot preserve the old stable window.
  No focus API or idle-duration claim. Existing session/status meaning unchanged.
- Strict report fields reject extras/missing/duplicates, invalid UUID/hash/count,
  unknown schema/state, capability contradiction and incomplete known capture.
  Path is fixed beneath project Library/ResDB and rejects reparses from project
  root down; reads bounded to 8192 bytes. Exceptions/missing/partial/locked files
  deny eligibility and clear stable evidence. No command write is performed.
- Gate is opt-in and not called by the scheduler. Caller must supply independently
  validated expected current project/config/package/Editor session/process/capture
  and epochs, not adopt a report as its own trust anchor. Caller supplies monotonic
  milliseconds; each true result is for that new observation only, never a reusable
  lease. TTL is explicit 1..5000ms; stable duration explicit 1..60000ms, not a
  frozen production default. First/recreated reader needs new progressive samples.
  Exact duplicate bytes/sequence return false/no new grant, preserve stable origin
  within TTL, and never refresh progress. Same-sequence drift/older sequence reset;
  expired progression/busy/unknown/binding/activity/producer-clock change reset.
  Reader clock rollback permanently rejects the tracker. Future UTC artifacts are
  rejected; wall time is only a contradiction guard, not TTL/downtime authority.
  Reload/closing permanently stop the expected identity and publisher; new domain
  gets its existing new session identity and must establish a new stable window.
- Important capability gap: package.json dependencies={} and Editor.asmdef refs=[];
  fixture manifest test-framework1.1.33 does not establish a package-wide API.
  Parent read-only public source verification of
  https://raw.githubusercontent.com/needle-mirror/com.unity.test-framework/1.1.33/UnityEditor.TestRunner/Api/TestRunnerApi.cs
  line 204 found `internal static bool IsRunActive()`, not public. Public run
  callbacks registered late cannot prove initially idle. No internal reflection,
  new dependency, callback scaffold or false idle fallback was introduced.
  Actual publisher always emits testing=unknown/test_provider=unavailable, so it
  CANNOT grant READY. Positive gate tests use explicitly trusted synthetic input
  only; supported testing state source needs a separately evidenced next slice.
- Pending reload has no claimed public getter. before-reload is an observed terminal
  boundary, not advance prediction. This evidence does not establish continuous
  import/compile coverage before initialization, actual downtime, capture freshness,
  safe automatic Recovery/Full, real Unity compile or production field acceptance.
- Final focused selector `focused-editor-readiness`, run task364-readiness-05:
  PASS 66 assertions, real shared report/tracker/capture and actual publisher
  compiled and exercised with narrow Unity API stubs; 0 build warnings/errors.
  Stub execution is managed evidence only, not Unity assembly qualification.
  Covers bindings, busy/unknown, schema/path/reparse/read errors, sequence drift,
  duplicate TTL/new-reader stale file, activity revision, stable window, clocks,
  actual compile/import/play/config/reload callbacks and no command writes.
- Initial run01 failure retained: first report incorrectly called Replace on absent
  destination. Corrected first write to WriteNew, later writes Replace. Run02 PASS58;
  run03 PASS61 added fast-reader/TTL controls; run04 PASS62 added import callback;
  run05 PASS66 retains prior controls and verifies persistent activity revision.
  Preparation-only shell errors are separately recorded, not product outcomes.
- All runs use existing Run-Contract-Tests / Toolchain.Common controlled SDK route,
  with global-tool PATH registration disabled. Each result records persistent
  User/Machine environment unchanged and fixture cleanup removed. No raw dotnet,
  real Service/Unity/ZT process, UI/focus, install, publish, commit or push.
  Reserved submission82 not rerun: its product AtomicFile/Store/Recovery/Service
  adapter dependencies were untouched by this slice; unrelated old failing suites
  were not rerun or altered.
- Evidence: `.codex-artifacts/task364-editor-readiness-20261117/` contains all raw
  runs, original runner result JSONs, final source copies, snapshot manifest and
  SHA-256 hashes. Final runner source seal is
  `6efa1a140381052c767091b431bddb7830c17340daf93de73359b9e8b782df2a`.
  Retained evidence is owned review material; runner resources cleaned, no live
  handle/service/registration left. Existing dirty work and old evidence preserved.
- Coder STOP WRITING after this stable handoff. Independent Verifier should check
  this snapshot and narrow managed selector, especially truthfulness of the
  unavailable testing capability and transient-activity/TTL handling. Automatic
  scheduling and the remaining authority/time/test capability work stay unopened.

## Independent verification and next boundary

Verdict: PASS for the managed report/read-gate slice, no deterministic in-scope
defect found. Independent controlled run passed 66 assertions with zero build
warnings/errors. All 11 frozen file hashes matched before and after verification;
persistent environment was unchanged and runner cleanup succeeded. The first
verification directory was rejected as unowned before building; its preparation
log is preserved separately from the successful owned-root run.

Verifier used `resdb.verifier.deep` / requested `gpt-6.1-sol`, inherited reasoning;
actual dispatch metadata unavailable. No source, task, configuration or earlier
evidence was changed by Verifier. Review is closed for this snapshot.

[Independent report](../../.codex-artifacts/task364-verifier-20261117-independent/verifier-report.md).

This does not complete all trustworthy busy-state capabilities: actual publisher
testing state remains unknown and cannot grant READY. Next work must establish a
supported testing-state source (including trustworthy initial state and lifecycle
coverage), or explicitly revise the product's supported conditions; it must not
translate missing capability into idle. Parent coordinator activation also still
requires actual authority/time accounting and Unity qualification. No live run,
installation or automatic Recovery/Full follows from this local completion.
