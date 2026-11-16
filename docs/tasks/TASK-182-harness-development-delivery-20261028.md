# TASK-182 Harness 开发交付

日期：2026-10-28。状态：`SOURCE_FROZEN / DEVELOPMENT_CONTROLS_PASS / FORMAL_NOT_RUN`。

本次仅交付执行卡阶段I。开发身份为 `task182-dev-20261028T095218157Z`，累计预算5100秒，
起点 `2034960672506`、频率 `10000000`、绝对截止 `2085960672506`；轮次切换没有重置计时。
开发启动前的草稿基线、母会话核对和各轮源码身份保存在该开发根下。
更早的无效尝试保持原封存，未重写、导入或重新解释为通过。

## 四项开发交付

1. `Task182SealedAnimationComparison.cs` 提供真实入口和生成控制共用的比较器：分别核验生命周期与成功计数，
   比较有序Facts、引用Diagnostics的完整字段和精确Deferred身份/路径清单；首差异保留集合、下标、成员及双方值。
   默认失败或未闭合阻止候选；候选失败保留原始状态。真实入口的独立输入预期与当前RunId准入仍未使用。
2. 同文件的RunControl和ProcessControl实现当前RunId取消文件、根token、每调用linked token，
   调用/全局截止、运行期Working Set护栏、Private Memory峰值记录和PID/创建时间归属清理。
   正常监视停止不会伪造运行取消，强制清理与协作退出分别记账。
3. Evidence写入拒绝覆盖，导出要求当前RunId自有工作根、receipt计数和输出关闭。
   固定PowerShell入口保存源码/锁文件/二进制身份、展开SDK命令、stdout/stderr和退出回执；没有历史fallback。
4. `Task182HarnessContractTests.cs`、Program及脚本接线已完成。生成DTO、替身与自有helper实际调用上述共用机制；
   50行均有raw输入/观察/断言记录，没有以文件存在、源码匹配或直接返回true代替机制证明。

源码修改范围仅为执行卡列出的四个实现文件。Provider/candidate/adapter/registry/lifecycle/parser未编辑；
原有dirty和未跟踪文件未整理、提交或回滚。Production构建仅证明隔离图可编译。

## 开发轮次

| 轮次 | 入口退出码 | 实际控制 executed/passed | helper启动 | 结果 |
| --- | ---: | ---: | ---: | --- |
| r01 | 1 | 43/42 | 0 | M.01首失败：insufficient_run_budget；余7项未执行，原始失败保留 |
| r02 | 0 | 50/50 | 9 | PASS_DEVELOPMENT_CONTROLS_ONLY；闭合核对发现sentinel缺少独立持久终态回执 |
| r03 | 0 | 50/50 | 9 | PASS_DEVELOPMENT_CONTROLS_ONLY；补齐sentinel PID/start/退出/输出关闭证据后冻结 |

r01修复仅把共享observer的固定30秒/15秒开发裁剪预留改为当前policy对应预留；生产570/585/600策略未改变。
r03仅补T.03哨兵回执与该行断言，没有改变50行、9次helper矩阵或生产语义。
三轮Harness/Production均为locked restore和Release build，0警告、0错误。
每轮真实Provider调用=0、封存样本读取=0、imported=0。

r03全suite的替身调用总计default=10/candidate=5；其中C4冻结小计仍为5/3，其余来自C5取消控制，单位没有混加。
9个helper为8个M/T被观察进程加T.03哨兵；suite runner、supervisor和构建进程不计入此9。
T.03受控未响应helper按归属被强制终止，不能表述为Provider正常取消；哨兵正常退出0且两个重定向输出读至EOF。
T.04注入“输出未闭合”观察状态并确认不可准入，因此该负控内部receipt的OutputsClosed=false是预定结果。
内存边界使用注入采样值经过真实进程observer和取消链，不表示实际分配超过4GiB；时间边界使用缩放policy，
不是运行了600秒，也不是性能/设备/真实Provider证据。

## 固定入口及权威证据

每轮使用同一已核对PowerShell绝对路径、同一脚本/selector/900秒准备上限，RunId分别为r01/r02/r03：

```powershell
$env:RESDB_TASK182_MODE='DEVELOPMENT'
$env:RESDB_TASK182_DEVELOPMENT_DEADLINE_TICKS='2085960672506'
& 'C:\Users\admin\.cache\codex-runtimes\codex-primary-runtime\dependencies\native\powershell\pwsh.exe' -NoProfile -File 'Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1' -Selector focused-task182-harness-controls -RunId task182-dev-20261028T095218157Z-r03 -HardTimeoutSeconds 900
```

开发根：`.codex-artifacts/task182-harness-redesign/task182-dev-20261028T095218157Z/`。
其中各round保存plan、命令日志、entry-exit、source-before/at-build/after和round-result；
`frozen-source/`与`frozen-source-manifest.json`保存四个实现文件及执行卡快照，`development-ledger.json`保存累计时间和轮次账本。

最终权威入口证据：`.codex-artifacts/unityresdb-validation/evidence/project-service/task182-dev-20261028T095218157Z-r03/`。
其`result.json`入口耗时56097ms，退出成功；`task182/receipt.json`为50/50、pending空、9helper、imported0。
`task182/detail.json`、50个逐行raw和`cases/`为行为证据，`task182/process-receipt.json`记录suite已退出/输出关闭/CanAdmit。
第9个helper独立回执为`task182/cases/T.03/sentinel/process-receipt.json`。
`sdk-command-ledger.jsonl`含两图各一次locked restore/build的实际展开参数与退出0；SDK为10.0.300。
`source-inputs.json`、`build-outputs.json`、`frozen-build-manifest.json`和`frozen-build/`保存源码与二进制绑定。

最终源码图SHA-256：`0ecb32b97a202cd94d135188d0e75f77de88c8df4dc1a5b560e4c78d318bad06`。
Harness主DLL：`4f2edd9e3f8571c25f9b6180b5974aeeff39099f6e5c68cfe339da5d6695b36c`。
Production主DLL：`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`。
冻结时重核432个源输入均与r03一致；r01到r03的源码图差异仅为比较/控制文件和控制测试文件。
此跨轮检查起点是r01构建时，不冒充开发前全仓基线。

## 保留边界

C3.09仍只独立注入attempt ID；path身份独立负控为已披露FOLLOW-UP，不扩大本矩阵。
默认/候选共用parser/normalizer，比较一致不构成独立语法正确性证明。
四项开发交付就绪不等于阶段II正式验收或阶段III只读Verifier通过。
正式新RunId验收、独立封存副本清点、真实默认/候选单次比较仍须分别准入。
Unity、FullBuild、真实Material、WPR、性能、设备和发布均为NOT_RUN；没有提交或push。
源码冻结后Coder停止写入；后续需要修改必须由母会话按阶段边界决定，不能改写以上历史轮次。
