# TASK-379：ResDB Goods 最小产品闭环

## Status

`ROADMAP_ALIGNED / READ_ONLY_PREPARATION / LIVE_ATTEMPT_PENDING`。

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

First produce the fixture/change proposal and query matrix from the current Goods scope.
Then present the exact reversible change and single live sequence for user approval before
touching ZT resources or submitting another Full.
