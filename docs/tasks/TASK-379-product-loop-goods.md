# TASK-379：ResDB Goods 最小产品闭环

## Status

`PRODUCT_LOOP_COMPLETE_MATERIAL / QUERY_MATRIX_COMPLETE / FRESHNESS_DEFERRED`。

- Parent / authorized stage: `TASK-370 / M0 product loop reprioritization`
- Current target snapshot: `F:\work\ZT\Client`, Unity `2022.3.47f1`
- Installed route: TASK-319 ResDB distribution, `formal_base/v1`, Goods scope

## Objective

先完成一版用户可用的 ResDB 闭环：确认配置 → 手动 Full → 发布 Base → 查询资源和
关系 → 对受控资源做一次可回退变更 → 重新刷新 → 查询新结果 → 失败时保留旧 Base、
明确提示 freshness/错误并能安全回到可用状态。

产品闭环以人工触发为第一版边界。自动 Recovery、UTF 全入口 fence、Player/native
验收、性能优化和整工程范围不阻挡本任务。

## Environment snapshot and evidence

- ZT project exists at `F:\work\ZT\Client`; Unity Editor candidate PID `20556` uses
  Unity `2022.3.47f1`.
- ResDB package is the TASK-319 local distribution. `.resdb/resdb.toml` scans
  `Assets`/`Packages`, excludes `Library`/`Temp`/`.resdb`, and enables the Unity bridge.
- Current configured scope is `Assets/GameResources/Art/Scenes/Goods`, excludes empty,
  profile `formal_base/v1`; Service status was idle with no pending command in the latest
  read-only snapshot.
- TASK-351 and TASK-359 each completed one Goods Full with 41/41 supported resources and
  coherent publication/closure. Freshness remained `unavailable / observation_gap`.
- The ZT manifest declares UTF `1.1.33`, while lock/cache and Bee evidence resolve UTF
  `1.4.6` through Collections `2.5.7`. This is recorded as a separate version-alignment
  issue; it does not invalidate the installed TASK-319 Goods Full evidence.

## Scope

### Required user flow

1. Read-only admission of the exact ZT instance, project, package/runtime, profile, scope,
   pending state and protection set.
2. One normal manual Goods Full and publication/closure binding.
3. Bounded read-only queries: status, stored Read Base, Search Base for Material and
   Animation, exact Get for one known GUID, direct dependencies and reverse references for
   the same GUID; bind every response to project/config/generation and record
   `target_in_base`/asset-not-found explicitly.
4. Select one small, reversible Goods Material or Animation only after a fresh admission;
   capture source and `.meta` hashes, then change one approved, disposable resource or its
   source-side metadata through a
   reversible controlled step; capture before/after hash and exact intended semantic change.
5. Observe watcher/observation state, then use one supported manual Incremental or Full
   route (automatic watcher observation alone is not a freshness proof); bind new
   command/claim/generation/receipt and confirm old generation remains available until new
   publication is valid.
6. Repeat the same bounded queries and prove the changed result is visible with matching
   generation/epoch; if freshness is unavailable, report that state instead of using a
   stored result as fresh.
7. Restore the controlled resource and `.meta`, verify hashes, then run one final supported
   Incremental or Full and recheck active/terminal/claim/locks/staging/Service idle and the
   same query matrix.

### Non-goals

No automatic Recovery, automatic Full coordinator, UTF/package edits, Player/device/native
connection or reload, whole-project support, performance claim, release publication, broad
asset migration, uncontrolled resource edits, process termination, or desktop control.

## Acceptance criteria

- [ ] One configured-scope Full publishes a coherent queryable generation and closes Worker,
  claim, locks and staging.
- [ ] Status, stored Read Base, Search Base, exact Get, direct dependencies and reverse
  references are exercised or explicitly marked unsupported with evidence.
- [ ] A single reversible resource change is observed before and after refresh; old Base is
  preserved on any failed candidate.
- [ ] Query results bind to the intended generation and distinguish stored from fresh data.
- [ ] The controlled resource is restored, protection hashes are checked, and no task-owned
  process or temporary state remains.

## Authorization boundary

This card is alignment and preparation. It does not authorize a new Full, Recovery, source
asset edit, package change, or desktop action. A live attempt needs a fresh evidence root,
exact target re-admission, one selected disposable resource/change, one bounded refresh
budget, and explicit user authorization for the resource mutation and any Unity UI click.

## Next

The Material change/refresh/restore loop is complete. Remaining work is bounded follow-up:
A separate Unity Query-window pass, freshness recovery, Incremental route repair, and
UTF/package alignment. These items do not invalidate the completed Material
loop; they remain explicit deferred evidence.

### Freshness diagnosis (read-only, 2026-11-18)

The current formal observation epoch is latched in `producer.json` as `state=gap`.
The first recorded cause in this epoch is a producer heartbeat/update interval over
the five-second lease (`producer_state_gap` at heartbeat 4138; the paired diagnostic
reports 5331 ms since the previous successful heartbeat). Earlier records show the
same `heartbeat_interval_exceeded` pattern. This confirms an observation continuity
failure and explains the stable `unavailable / observation_gap` and
`freshness_required` query responses. It does not identify `ProfilerDriver` or any
other Editor subsystem as the root cause. See
`.codex-artifacts/task379-preparation-20261118/freshness-diagnosis-20261118.md`.

The smallest next action is a separately authorized observation recovery or a fresh
observation epoch followed by a read-only freshness check. No Recovery, Full,
Incremental, resource mutation, or Unity foreground takeover was performed in this
diagnostic pass.

## 2026-11-18 field attempt

- Evidence: `.codex-artifacts/task379-preparation-20261118/Result.md`.
- Official MCP SDK called the installed TASK-319 `mcp-bridge` against ZT. Status,
  Material Search (33 results), exact Get, direct dependencies (1 shader fact), and incoming
  references (0 facts within covered sources) all succeeded and bound to generation
  `72dad233-2ded-417c-9f1c-5a3697c352b6`, config `6b0374d7...e8101a`.
  These five baseline calls returned `fresh/caught_up` at their capture time; this does not
  prove sustained freshness. Animation Search and a separate Unity Query UI pass remain
  unverified in this attempt.
- The approved candidate was Goods `s_dl_dao/fbx/Materials/dao.mat`, GUID
  `ebafcd78c7797074a8d50dad2fe71576`. Only `m_Name` changed temporarily from `dao` to
  `dao_resdb_loop_probe`; its `.meta` remained unchanged. Formal Base exposes `source_hash`,
  not this scalar name, so the change oracle is hash/generation with stable GUID/path.
- User manual Incremental command `bf74fd3b-fe6d-467f-ad86-f9aba5917182` failed with
  `full_rebuild_stop_budget_not_configured` at 18:54:23 Asia/Shanghai. Lifecycle records
  zero Worker launches, no publication, and terminal convergence. Old active pointer and
  database hash remained unchanged; requests, claims and staging were empty afterward.
- Source diagnosis: installed UI exposes Incremental with no budget; repository
  `ProductionProjectService.cs` wraps external formal index commands in a budget gate
  accepting only `full_rebuild_v1/v2` (with a legacy `full_index` exception).
  The live error matches this rejection. Filling a UI budget does not make Incremental
  pass the allowed-command check. Installed binary internals were not decompiled.
- Original `.mat` SHA256 `8D8061C1BF36FD08D9FA0F4D724002AB8F5DDFAFA5D80B57D24771AAA7AFC2E3`
  was restored. `.meta` SHA256 `4B0D69B622CFCD00F2D5D88834B3E134DAD20F672E40B209DD869F18CAB03A96`
  is unchanged. No retry, Full, Recovery, installation, foreground control or Service restart
  followed. Task-owned query bridge was closed; Service PID 24988 remained running/idle.

### Full after rollback

A user-submitted formal Goods Full with the 300-second budget completed and published
`e5b24388-45ce-4b1c-9767-08446d46e2ea` after the failed Incremental was rolled back. The
post-Full query matrix succeeded and returned 41/41 coverage with the candidate's original
source hash, stable GUID/path, and freshness `unavailable / observation_gap`. This confirms
the restored-state Full route and preservation of the candidate, but does not prove changed
state visibility because the resource was restored before this Full. A new authorized
change plus one Full is still required for the complete change/refresh/restore loop.

### Changed-state Full

After a second authorized temporary `m_Name` change, the user submitted Full command
`b916aa28-b890-4b23-bdc8-5f8988e9091d`, publishing `ff069f9a-ba44-4853-8558-f3c777021349`.
The formal candidate query preserved GUID/path and returned source hash
`a1a6e5db...`, matching the changed file.

### Final restored-state Full

The resource was restored byte-for-byte and the user submitted final Full command
`531b7836-f786-4960-a708-185b9260e8a7`, publishing
`abff3f4e-ea87-4fe9-b701-7455af0f6d35`. Final query returned original source hash
`8d8061c1...`, stable GUID/path, 41/41 coverage, and freshness
`unavailable / observation_gap`. Service was idle with no requests, claims or staging.

### Read-only query completion

Animation Search returned 8 items and Material Search returned 33 against the final generation.
Stored Get/dependencies/references remained bound and queryable. Exact Get, dependencies and
references with `require_fresh=true` each returned the explicit
`freshness_required: Base freshness is not observed` error. Freshness remains deferred; no
foreground Unity Query-window takeover was performed.
