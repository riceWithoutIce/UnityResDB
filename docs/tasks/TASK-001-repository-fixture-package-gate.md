# TASK-001: Repository Fixture Package Gate

## Status

DONE

## Objective

确认当前 UnityResDB Package 能在仓库自有 `FixtureProject` 中完成加载、编译和普通 Fixture 验收，为后续开发建立可信基线。

## Scope

- 核对 `FixtureProject` 使用当前 checkout 中的本地 Package。
- 通过项目级 Unity MCP 识别并绑定 `FixtureProject` 实例。
- 只读检查 Unity Editor 状态和 Console。
- 执行 `Tools > Unity ResDB > Fixture Tests`。
- 核对测试结果、耗时和生成物归属。
- 失败时只进行有限诊断并保留原始错误。

## Constraints

- 不修改或暂存既有本机保护状态。
- 不修改 Unity MCP 配置。
- 不自动创建 Unity 验证工程。
- 不扫描或清理完整的 `Library/ResDB`。
- 不执行全量回归。
- 不直接修改代码；发现产品缺陷后另行建立 Coder 任务。
- Coder 和 Verifier 不主动启动 Unity、不创建 Unity 工程，也不在后台启动 Unity、BatchMode 或其他 Unity 验证进程。
- 只使用人工已经打开的 `FixtureProject` 和已经可用的项目级 Unity MCP 连接。
- Unity MCP 不可用、断开或无法识别目标工程时，停止 Unity 相关步骤并通知人工；不自行启动、重连、重新配置或探测其他端点。

## Non-goals

- 不读取大型 Scene。
- 不进入外部代表性工程。
- 不执行性能实验或 5+ Parser 验证。
- 不进行首次完整大型项目索引。
- 不处理发布和远端同步。

## Acceptance Criteria

- [ ] Unity 实例准确绑定 `FixtureProject`。
- [ ] 当前本地 Package 成功解析并完成编译。
- [ ] Console 没有与 UnityResDB 相关的编译错误。
- [ ] 普通 Fixture Tests 全部通过且没有 unexpected skip。
- [ ] 生成证据仅位于 `FixtureProject/Library/ResDB`。
- [ ] 源文件及本机保护状态未被测试修改。
- [ ] 记录实际测试耗时和原始异常。

## Verification

- Unity 实例与项目根只读检查。
- Unity Console 前后检查。
- 精确菜单入口：`Tools > Unity ResDB > Fixture Tests`，执行一次普通 Fixture Tests 并检查结果。
- 一次简短 Git 状态检查。
- 相邻回归：无。
- 如果预计单次验证超过 10 分钟，执行前通知用户；如果意外超过 10 分钟，立即报告且不启动后续检查。

## Result

执行后追加 `PASS`、`FAIL` 或 `BLOCKED`，以及耗时、原始错误和剩余风险。

### Verifier run: 2026-09-03

- Verdict: `BLOCKED`
- Reviewed HEAD: `3fd791dffa372d638ab1189e596de98fbb480c5b`
- Local Package reference: `PASS`. `manifest.json` and `packages-lock.json` both resolve `com.rice.unity-resdb` from `file:../../Packages/com.rice.unity-resdb`; the package reports `0.3.0-preview.1` for Unity `2022.3`.
- Target Editor load and script compilation: `PARTIAL`. A target Editor started before the concurrent task-boundary update was observed. Its bounded Editor log reports project load in `68.254s` and script compilation in `18.509s`, with the ResDB Editor, Editor Tests, Capacity Tests, and project assemblies emitted. This does not replace the required MCP Console check.
- Project-level Unity MCP binding: `BLOCKED`. The declared `127.0.0.1:8081` endpoint was not listening, no project handshake existed, and the only MCP-visible Unity instance belonged to a different project.
- Unity Console check: `NOT RUN`. The target project was not reachable through its project-level MCP connection.
- Ordinary Fixture Tests: `NOT RUN`. No menu command or alternative test path was invoked after admission failed.
- Artifact ownership: `NOT RUN`. No new Fixture test run existed to inspect.
- Protected state: `PASS`. Before/after SHA-256 values for the seven pre-existing MCP/Fixture protected paths were identical; no files were staged. Package or Fixture source was not edited by the Gate.
- Unity launch-to-block confirmation: `315s` (`10:31:55` to `10:37:10`, Asia/Shanghai).
- Original validator errors:
  - `Skill install state is missing; the package phase has not been completed.`
  - `Unity package manifest does not contain the pinned MCP package URL.`
  - `Project-scoped bootstrap is unmanaged or unresolved.`
  - `Project-scoped Runtime source is missing.`
  - `Project-scoped Runtime .meta is missing.`
  - `User-level Codex config contains Unity MCP entry: unityMCP`
  - `Unity package lock does not match the pinned package URL.`
  - `Project MCP health check failed: <urlopen error timed out>`
  - `Runtime log does not confirm a running HTTP server and Unity bridge.`
  - `Cannot parse project server handshake ... project-server-handshake.json: [Errno 2] No such file or directory.`
- Scope deviation: Before the stricter Unity boundary was added to this card, the Verifier started target Unity process `26068` and probed the declared and already-visible MCP ports. An earlier size preflight also recursively enumerated `FixtureProject/Library/ResDB` metadata, contrary to the no-full-scan constraint; it did not read file contents or modify/delete evidence. Both deviations stopped once identified and are not acceptance evidence.
- Remaining risk: Package compilation has only bounded Editor-log evidence. Console cleanliness, ordinary Fixture results, unexpected skips, and new artifact ownership remain unverified. The target Unity process remains running because the current boundary does not authorize Verifier process control.

### Verifier resumed run: 2026-09-03

- Verdict: `FAIL`
- Scope: Only the previously incomplete MCP binding, Console, one ordinary Fixture run, new evidence ownership, and final short Git status were checked. Package manifest/lock, version, and protected-path hashes were not repeated.
- Project-level Unity MCP binding: `PASS`. The available instance `FixtureProject@b2b34e7c28dc27fc` was selected explicitly; MCP reported project root `G:/RiceProgram/UnityResDB-clean/FixtureProject`, Unity `2022.3.47f1`, idle Edit Mode, no compilation, refresh, domain reload, or test already in progress.
- Console before test: `PASS`. Read-only Error query returned `0` entries.
- Menu and run count: `PASS`. `Tools/Unity ResDB/Fixture Tests` was executed once. Because that exact menu opens the Fixture window, its official `Tools/Unity ResDB/Run Package Tests _F8` entry was then invoked once to call the same ordinary-test handler as the window button. No second test run or alternative test path was used.
- Ordinary Fixture Tests: `FAIL`. The runner completed with `RESULT_STATE=Passed`, `332` passed, `0` failed, `0` skipped, and `0` inconclusive; the one capacity test was excluded as designed. The audit contract expected `322` regular tests and `323` total discovered tests, but observed `332` and `333`, so the generated report correctly records `VERDICT=FAILED`.
- Console after test: `PASS`. Read-only Error query returned `0` entries.
- New evidence ownership: `PASS` within the frozen non-recursive check. The pre-existing `FixtureProject/Library/ResDB/Validation/package-latest.txt` changed from SHA-256 `0D7ECA013B08FABA283D159B59AEE1EA1C916764AC76C7E733A9E6A3307F8C8A` to `1B0A68CF99B4CBB46FE9C49A1536ABD1536E616E56FB2C9F1B7C6957A8B070EB` at `11:11:21`; it is under `FixtureProject/Library/ResDB`. No other immediate file in the ResDB root or Validation directory had a run-time timestamp.
- Short Git status: `PASS` for test isolation. Staging remained empty and the test added no package or Fixture source change; the status contained the already-existing protected/local changes, concurrent workflow/template edits, and this TASK-001 record.
- Elapsed: focused validation through evidence capture `234.481s`; runner wall interval `24.845s` (`03:10:56.739Z` to `03:11:21.584Z`); reported test duration `19.4672591s`. The 10-minute threshold was not exceeded.
- Original failure evidence:
  - `VERDICT=FAILED`
  - `EXPECTED_TEST_COUNT=322`, `REGULAR_DISCOVERED_TEST_COUNT=332`, `EXECUTION_DISCOVERED_TEST_COUNT=332`, `PASS_COUNT=332`
  - `EXPECTED_DISCOVERED_TEST_COUNT=323`, `DISCOVERED_TEST_COUNT=333`
  - `FAIL_COUNT=0`, `SKIP_COUNT=0`, `INCONCLUSIVE_COUNT=0`
  - `UnityResDBValidationWindow.cs` still declares `ExpectedRegularTestCount = 322`; the ten-test count drift prevents the Fixture Package Gate from passing even though every executed test passed.
- Remaining risk: The ten newly discovered regular tests were not audited in this Verifier run beyond their reported Passed states. Whether the expected-count contract should be updated to 332 or discovery should remain at 322 requires a separate user-approved repair decision. No full regression, capacity test, external project, broad `Library/ResDB` scan, Unity process control, or MCP endpoint operation was performed.

## Next

- Actor: Planner
- Action: 以 `TASK-001` 的普通 Fixture Package Gate `PASS` 为基线，对齐下一项任务。

### Planner closure: 2026-09-03

- Final Gate disposition: `PASS`, based on the final focused Verifier recheck
  recorded in `TASK-002`.
- The reloaded Editor reported `VERDICT=PASSED`, `332` ordinary tests passed,
  `333` total tests discovered, one capacity test excluded, and zero failed,
  skipped, or inconclusive tests.
- The earlier stale-assembly failure remains preserved above as historical
  evidence; it is superseded by the fresh run and is not an open finding.
