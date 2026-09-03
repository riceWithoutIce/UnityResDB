# TASK-002: Reconcile Fixture Expected Test Counts

## Status

DONE

## Objective

核实 `TASK-001` 发现的十个普通 Fixture 测试增量，并在归属准确的前提下更新 Fixture Package Gate 的期望计数，使测试数量防漂移合同与当前测试集合一致。

## Scope

- 只读核对 `9e8e4f1` 在 `ProductionExecutionProfileControlTests.cs` 中新增的 8 个普通测试。
- 只读核对 `8ef24f0` 在 `ExternalControlProtocolTests.cs` 中新增的 2 个普通测试。
- 确认 `ProjectRuntimeAndMcpRegistrationTests.cs` 中的 `ServiceStartRequiresPendingIndexOrCompleteGeneration` 到 `ServiceStartRequiresPendingWorkOrCompleteGeneration` 只是重命名，不增加测试数量。
- 默认唯一可修改的实现文件为 `FixtureProject/Assets/Editor/UnityResDBValidationWindow.cs`。
- 将 `ExpectedRegularTestCount` 从 `322` 更新为 `332`；保留 `ExpectedCapacityExclusionCount = 1`，让派生的 `ExpectedDiscoveredTestCount` 自然变为 `333`。

## Constraints

- 不修改新增测试的内容、名称、分类、程序集或筛选规则。
- 不把容量测试计入普通测试；容量排除数量必须仍为 `1`。
- 如果实际归属不是精确的 `8 + 2`，停止修改并向用户报告，不猜测或强行调整计数。
- Coder 和 Verifier 不主动启动 Unity、不创建 Unity 工程，也不在后台启动 Unity、BatchMode 或其他 Unity 验证进程。
- 只使用人工已经打开的工程和已经可用的项目级 Unity MCP；不可用时通知人工，不自行连接或修复。
- 不修改或暂存既有本机保护状态，不扫描或清理完整的 `Library/ResDB`。
- 不执行全量回归，不访问外部工程或大型资源。
- Coder 不主动提交；是否提交由用户决定。

## Non-goals

- 不修改 Fixture runner 的通过条件、报告格式或 unexpected skip 行为。
- 不新增、删除、重命名或重分类测试。
- 不处理 Unity MCP、Package、bootstrap 或项目配置。
- 不执行容量测试、性能测试或完整索引构建。

## Acceptance Criteria

- [ ] 十个新增普通测试精确归属为 `9e8e4f1` 的 8 个和 `8ef24f0` 的 2 个。
- [ ] 测试重命名被确认不影响数量。
- [ ] `ExpectedRegularTestCount` 精确为 `332`。
- [ ] `ExpectedCapacityExclusionCount` 保持 `1`。
- [ ] `ExpectedDiscoveredTestCount` 继续由前两项派生，结果为 `333`，不新增重复硬编码。
- [ ] 除任务卡和期望计数外没有其他代码或测试语义变化。
- [ ] 后续一次普通 Fixture Package Gate 观察到 `332` 个普通测试、`333` 个总发现测试、`0` failed、`0` skipped、`0` inconclusive，并返回 `PASS`。

## Verification

- Coder 静态核对：定点读取上述三个测试文件中的十个新增测试及一个重命名测试。
- Coder 计数检查：`rg -n "ExpectedRegularTestCount|ExpectedCapacityExclusionCount|ExpectedDiscoveredTestCount" FixtureProject/Assets/Editor/UnityResDBValidationWindow.cs`。
- Coder 格式检查：`git diff --check -- FixtureProject/Assets/Editor/UnityResDBValidationWindow.cs docs/tasks/TASK-002-reconcile-fixture-expected-test-counts.md`。
- Verifier 精确入口：在人工已打开且 MCP 可用的 `FixtureProject` 中执行一次普通 `Tools > Unity ResDB > Run Package Tests _F8`。
- 相邻回归：无；Verifier 只复验原计数 finding 和一次普通 Fixture Gate。
- 预计耗时小于 10 分钟；若预计或实际超过 10 分钟，按 workflow 通知用户且不启动后续检查。

## Result

Coder 追加十个测试的归属、实际改动文件、静态检查结果和剩余风险；Verifier 随后追加 focused Gate 的 `PASS`、`FAIL` 或 `BLOCKED` 结果。

### Coder run: 2026-09-03

- Status: `COMPLETE` for the bounded Coder checks; the Unity Fixture Gate remains
  pending Verifier execution.
- Attribution: commit `9e8e4f1` adds exactly eight ordinary `[Test]` methods in
  `ProductionExecutionProfileControlTests.cs`:
  `MissingActiveReturnsBootstrapWithoutCreatingDirectories`,
  `ActiveBindingRoundTripsAsServiceCanonicalBytes`,
  `RegistryHashAndCorruptedActiveStateFailClosed`,
  `ActivationRequestMatchesProjectServiceGoldenFieldOrder`,
  `EnqueueBindsCurrentActiveAndDoesNotWriteIt`,
  `EnqueueAgainstBootstrapDoesNotCreateActiveBinding`,
  `RequestAndClaimSlotsBoundRepeatedEnqueue`, and
  `ActivationAcknowledgementsParseAllTerminalDispositions`. No category marker
  is attached to these additions.
- Attribution: commit `8ef24f0` adds exactly two ordinary `[Test]` methods in
  `ExternalControlProtocolTests.cs`:
  `IndexClaimReadIsCanonicalProjectBoundAndReadOnly` and
  `IndexClaimReadRejectsWrongSlotWithoutChangingBytes`. No category marker is
  attached to these additions.
- Rename check: `ProjectRuntimeAndMcpRegistrationTests.cs` retains five test
  attributes before and after `9e8e4f1`; the existing method was renamed from
  `ServiceStartRequiresPendingIndexOrCompleteGeneration` to
  `ServiceStartRequiresPendingWorkOrCompleteGeneration`, so it contributes no
  additional test case.
- Changed files: `FixtureProject/Assets/Editor/UnityResDBValidationWindow.cs`
  (only `ExpectedRegularTestCount` changed from `322` to `332`) and this task
  card (status/result record). `ExpectedCapacityExclusionCount` remains `1`;
  `ExpectedDiscoveredTestCount` remains the derived sum and is therefore `333`.
- Focused verification: the three commit/file attribution checks above passed;
  the constant query returned `ExpectedRegularTestCount = 332`,
  `ExpectedCapacityExclusionCount = 1`, and the unchanged derived expression;
  `git diff --check` passed for the tracked implementation file, and the
  untracked task card produced no whitespace diagnostics under a no-index check
  (its expected difference exit was `1`).
- Not run by boundary: Unity/MCP, the ordinary Fixture Package Gate, full
  regression, capacity/performance tests, external projects, large resources,
  and any `Library/ResDB` scan or cleanup.
- Remaining risk: the numeric contract is statically reconciled, but the exact
  ordinary Gate result (`332` regular, `333` discovered, zero failed/skipped/
  inconclusive) still requires one separately authorized Verifier run in the
  already-open Fixture environment.

### Verifier recheck: 2026-09-03

- Verdict: `FAIL` for the original count finding; the intended working-tree
  repair was not loaded by the already-open Editor during this one allowed run.
- Reviewed HEAD: `6b4facfb55605aa742e45ed63f01aff9ed26563a`.
- MCP binding: `PASS`. The active instance was
  `FixtureProject@b2b34e7c28dc27fc`; project info reported
  `G:/RiceProgram/UnityResDB-clean/FixtureProject`, Unity `2022.3.47f1`,
  non-BatchMode, and ready-for-tools.
- Test invocation: exactly one ordinary
  `Tools/Unity ResDB/Run Package Tests _F8` menu invocation. No second run,
  capacity test, alternative test path, extra Unity/MCP instance, or full
  regression was started.
- Console: `PASS`. The read-only Error query after the run returned `0`
  entries. The pre-run Error query also returned `0` entries.
- Fixture result: `FAIL`. The new
  `FixtureProject/Library/ResDB/Validation/package-latest.txt` completed from
  `2026-09-03T04:01:33.489Z` to `2026-09-03T04:01:57.979Z`, reporting
  `DURATION_SECONDS=21.1843778`, `RESULT_STATE=Passed`,
  `DISCOVERED_TEST_COUNT=333`, `REGULAR_DISCOVERED_TEST_COUNT=332`,
  `EXECUTION_DISCOVERED_TEST_COUNT=332`, `PASS_COUNT=332`,
  `FAIL_COUNT=0`, `SKIP_COUNT=0`, and `INCONCLUSIVE_COUNT=0`. The capacity
  exclusion remained `1`. However, the runner still recorded
  `EXPECTED_TEST_COUNT=322`, `EXPECTED_DISCOVERED_TEST_COUNT=323`, and
  `VERDICT=FAILED`, so the original finding remains open.
- Stale-load evidence: the current source contains
  `ExpectedRegularTestCount = 332` and the derived sum, but that source is an
  uncommitted working-tree change. Its SHA-256 is
  `EBDC80C64F3A3645F841BD5D38D6581287679E48A4C645D2D6570A4268420D0D`, while
  the `HEAD` blob is `61db686e5010e4bac6409a1bd8a6eff140adf7de`. The loaded
  ResDB Editor and Editor Tests assemblies were last written at
  `10:32:26.977` and `10:32:28.024`, before the source edit at `11:37:42.080`;
  this run therefore cannot validate the uncommitted 332-count repair.
- Result artifact: `package-latest.txt` remains under
  `FixtureProject/Library/ResDB/Validation`; no source file was changed by
  the test. The final short Git check showed an empty staging area and only
  pre-existing local/task changes.
- Elapsed: runner interval `24.490s`; reported test duration `21.1843778s`;
  focused observation remained below the 10-minute limit.
- Original failure evidence: `VERDICT=FAILED` is caused by the stale
  expected-count values `322/323`, despite all `332` executed ordinary tests
  passing. No new implementation finding was introduced.
- Remaining risk: a fresh Editor script reload/compile and one further
  separately authorized ordinary Gate run are required before the 332/333
  repair can be accepted. This recheck did not perform that reload or second
  run.

### Verifier final recheck: 2026-09-03

- Final verdict: `PASS` for the original expected-count finding.
- Reviewed HEAD: `6b4facfb55605aa742e45ed63f01aff9ed26563a`.
- MCP binding: `PASS`. The active MCP instance remained
  `FixtureProject@b2b34e7c28dc27fc`, with project root
  `G:/RiceProgram/UnityResDB-clean/FixtureProject` and a ready, non-BatchMode
  Editor.
- Test invocation: exactly one `Tools/Unity ResDB/Run Package Tests _F8`.
  No second run, capacity test, extra Unity/MCP instance, or expanded
  regression was started.
- Fixture result: `PASS`. The result completed from
  `2026-09-03T04:09:39.736Z` to `2026-09-03T04:10:03.815Z` with reported
  duration `18.5232704s`. It recorded
  `EXPECTED_TEST_COUNT=332`, `EXPECTED_DISCOVERED_TEST_COUNT=333`,
  `DISCOVERED_TEST_COUNT=333`, `REGULAR_DISCOVERED_TEST_COUNT=332`,
  `EXECUTION_DISCOVERED_TEST_COUNT=332`, `PASS_COUNT=332`,
  `FAIL_COUNT=0`, `SKIP_COUNT=0`, and `INCONCLUSIVE_COUNT=0`.
  `EXPECTED_CAPACITY_EXCLUSION_COUNT=1`, `CAPACITY_DISCOVERED_TEST_COUNT=1`,
  and `CAPACITY_TEST_EXCLUDED=true` remained intact. The generated report
  starts with `VERDICT=PASSED`.
- Console after test: `PASS`. The read-only Error query returned `0` entries.
- Result artifact: the run updated
  `FixtureProject/Library/ResDB/Validation/package-latest.txt`; no source
  file was changed and no staging or commit operation was performed.
- Elapsed: runner interval `24.079s`; focused observation stayed below the
  10-minute limit.
- Original finding disposition: `CLOSED`. The prior run's stale
  `322/323` expectation is superseded by this fresh run using the reloaded
  `332/333` contract; all required ordinary-test and exclusion counts now
  match.
- Remaining risk: this was a focused ordinary Fixture Gate only. Capacity,
  full regression, external projects, large resources, and Package/MCP
  configuration validation were intentionally not run or repeated.

## Next

- Actor: Planner
- Action: 记录本次最终 `PASS`，关闭 TASK-002，并保留此前失败复验作为历史证据。
- Gate: 只有结果同时为 `VERDICT=PASSED`、`EXPECTED_TEST_COUNT=332`、`EXPECTED_DISCOVERED_TEST_COUNT=333`、`REGULAR_DISCOVERED_TEST_COUNT=332`、`PASS_COUNT=332`、`FAIL_COUNT=0`、`SKIP_COUNT=0`、`INCONCLUSIVE_COUNT=0` 时，才可关闭原 finding。
- Closure: 已满足上述 Gate；TASK-002 已关闭。
