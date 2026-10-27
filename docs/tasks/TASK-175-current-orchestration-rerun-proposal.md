# TASK-175：当前RunId直接编排检查尝试提案

日期：2026-10-27。状态：attempt-f已稳定交付并通过限定只读复核；本次直接S01—S20及入口消费接线PASS，无新增功能finding。不继承prior-control准入，真实管理员采样尚未授权。

## 目标

在新的独立RunId中直接执行TASK-174共用编排的20项假时钟/命令替身检查，让当前入口消费本次实际结果。该尝试只恢复当前入口的直接准入证据，不重跑Provider语义，不执行真实WPR或管理员采样。

## 历史证据边界

attempt-b的43/43结果仅作`REGRESSION_REFERENCE`，用于固定检查矩阵和预期回归；不填充本次`executed`计数，不生成导入PASS，不读取attempt-d/e的READY或PASS。新RunId的20项结果必须由当前执行直接产生，当前入口只消费本次receipt和本次控制结果。

允许只读复制Task174编排、adapter、Common和Generated源码作为实现输入，但必须在新根内冻结并记录hash；运行身份、输出路径和命令ledger全部重新生成。attempt-a/b/c/d/e原证据保持不变。

## 固定范围

- 新根：`.codex-artifacts/task175-generated-provider-oncpu-attribution/attempt-f/`。
- 准备RunId：`task175-preparation-f`；未来运行RunId：`task175-provider-f`，独立nonce、instance和runtime目录。
- 只执行S01—S20各一次，使用与真实入口共用的实际编排函数、假单调时钟、可控命令/目标替身。
- 不执行PS/reader/Provider语义/构建回归；这些已有结果只能作为参考，不能计入本次执行。
- 不启动管理员入口、WPR、ETL/ETLX解码、Provider负载、Unity/Service/MCP；不读ZT/raw，不下载，不终止外部进程。

## 预算口径

历史可证明耗时：a+b+c为48.7048616秒；d第一次首失败在被覆盖前由主会话读取为2.4392047秒，d第二次owner为2.8046209秒；e外层为0.5803994秒。由于d第一次原始owner已被违规重跑覆盖，不能宣称这些组成精确可复核的全历史累计。

本提案采用保守登记值54.5290866秒，并将新尝试预算上限固定为1145秒，不重置1200秒，也不把无效attempt-d从预算中删除。若预算实现无法接受该不确定性，必须在执行前停止，不自行改用更宽松口径。

## 停止与证据

脚本、配置和命令先冻结，之后唯一guarded调用执行S01—S20。首个必要失败立即停止；不修复、不改断言、不重跑、不换同一RunId。保存原始错误、每个已执行案例的ledger、owner、stdout/stderr、closure和稳定快照；后项标记NOT_RUN。

当前receipt必须至少记录：`orchestration_controls_executed=20`、`orchestration_controls_imported=0`、`historical_reference_used=false`、`runtime_entry=READY_WITH_CURRENT_CONTROLS`。通过只表示本次编排控制直接通过，不表示Provider方法映射、WPR能力或CPU归因通过。

## 后续边界

Coder稳定后由原只读Verifier只复核本次20项、当前入口接线、身份、预算和封存保护。通过后，再由用户单独批准一次真实管理员采样；采样仍使用attempt-c已验证的host/Reader/input身份，但必须生成新的运行身份和本次入口回执。

## 本次实际结果

稳定根为`.codex-artifacts/task175-generated-provider-oncpu-attribution/attempt-f/`；seal SHA-256为`5ccc8d9dd9686222dee385bb469891efd4addb054aa47aa47538045a90cee053`。当前20项各执行一次，executed=20/imported=0；guarded与管理员入口消费同一当前receipt校验函数。72项seal、15项冻结输入、64项launch绑定、9项来源hash匹配；自有子进程与caller退出且输出关闭。详见本根`verifier-review.md`。

guarded内部1.5837134秒、外层2.3426633秒，低于1145秒；历史保守登记加本次外层为56.8717499秒，不能宣称精确完整历史累计。authoring前未建立单调预算receipt，目录创建到封存约652.35秒只作文件系统墙钟佐证，不宣称guarded deadline覆盖源码编写全程。真实Provider/WPR/ETL/Unity调用均0；准备通过不代表CPU归因或真实采样通过。
