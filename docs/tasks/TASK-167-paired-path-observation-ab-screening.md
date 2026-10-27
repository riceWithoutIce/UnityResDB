# TASK-167：Worker配对路径观察 A/B 保守筛选

状态：用户已于2026-10-26批准一名Coder及稳定交付后的只读Verifier，按本卡执行；
新任务失败/重跑需另行授权，不能由本批准自动延伸。
目标是验证“同一资源入口共享source/meta共同祖先遍历”是否保持已声明契约并有可分辨局部收益。
不切生产默认，不访问ZT、不启动Unity/Service/MCP、不做Full Rebuild、不发布、不commit/push。
没有旧成果的完整重建仍是目标；本切片不做跨作业结果复用。

## 固定候选

- A：当前IndexWorkerSourceResolver.Resolve行为，source和meta分别执行现有祖先链检查。
- B：Harness显式候选；root绑定、规范化、物理root范围、逐节点谓词和叶子检查保持一致，
  仅共同祖先链执行一次，再分别检查source/meta叶子。
- A/B均调用后续相同的入口指纹、meta投影身份、source打开、读取完成和独立hash/长度校验。
- B不改变生产默认代码路径；所有候选接线仅`RESDB_PROVIDER_VALIDATION_HARNESS`。
- 不采用attributes-first、跨资源缓存、目录监控、长持有handle、sleep竞态或新的安全规则。

明确接受的语义差异：B不再提供A第二次祖先观察窗口；强文件身份/读取完成不能替代该祖先属性观察。
未声明的结果差异、异常重试、缺失折叠变化或叶子顺序变化均属于首次失败。

## 可修改范围

允许仅修改：

- `project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`：Harness候选选择、
  现有逐节点判定的最小抽取和计数包围；生产分支语义/顺序保持原样。
- 新增`PairedPathObservationScreening*.cs`：生成输入、A/B调用桥、机制矩阵、计时和证据写入；
  必须调用真实resolver/后续准备或同一现有私有方法，不复制完整Provider/读取流程。
- `Program.cs`仅Harness selector；`Run-Contract-Tests.ps1`仅新selector准入/构建/证据绑定。
- 本任务卡及`.codex-artifacts/task167-paired-path-observation/`行政证据。

不得修改StableReader、Provider、Aggregator、共用ValidationWorkspace脚本、锁文件、FixtureProject、
MCP配置或TASK-163/164/165/166文件。若A/B无法在此边界内共用后续校验，停止并报告不可实施。

## 固定输入与比较

生成普通YAML及合法meta，ManifestRecord和MetaProjection由现有Manifest观察产生，不伪造强身份。
固定六组：追加目录深度2/8/16 × 每组32/256资源；实际project-root共同祖先数独立保存。
source/meta均<=4096 bytes，总输入<=8MiB，GUID和内容按recipe固定；不读取真实工程。

每组执行一次warmup及三轮测量。每轮顺序固定A1→B1→B2→A2；A/B使用同一组输入副本，
每个变体各执行一次完整准备/完成检查。共36个变体轮单元，必要资源观测有界保存；
不强制GC、不清OS缓存、不调参、不补跑。

## 机制矩阵

主比较前固定完成：

1. A/B稳定正常路径均返回同一source路径和逻辑结果，后续完成检查一致。
2. source/meta缺失行为保持声明的Exists门槛和后续失败归属。
3. source或meta叶子被标为reparse时，两支均拒绝且结构化Code一致。
4. root范围越界均拒绝；不因B共享祖先而放宽绑定。
5. 可控属性异常/分支注入仅用于确认原谓词短路和异常归属；真实OS权限能力不足则明确UNVERIFIED，
   不用模拟通过冒充真实权限验收。
6. 实际API分支计数独立核对：稳定路径A为6d+4，B为3d+4的理论关系仅作断言参考，
   输出保存实际File.Exists/Directory.Exists/GetAttributes计数和ActualCommonAncestorDepth。
7. A/B后续准备、meta身份、source完成、hash/长度、Dispose/独占重开证据一致。

任何机制失败立即停止，不进入主比较；不扩大为完整异常审计。

## 计时与判定

R_A/R_B只包围实际候选Resolve；P_A/P_B包围相同的实际准备和完成边界，
不把候选对象构造放进P。A/B计时接点、分支计数和序列化记账开销均明确记录，不做常数扣除。
R/P与P内子段不能相加；报告每资源分布、组墙钟、计数、输入/源码/构建绑定。

功能与性能分开：功能需矩阵通过且A/B后续结果等价；性能要求每深度的B相对A方向一致，
且R、组合准备各自有可分辨改善，否则`INCONCLUSIVE/NO CONTINUE SIGNAL`。
不设置可推导真实工程收益的任意阈值；波动大、接点成本不可辨别或只改善串行累计则停止。
不把理论3d调用减少换算为时间减半，不将生成数据结果宣称为ZT或Full Rebuild提速。

## 唯一调用、预算与证据

拟selector：`focused-paired-path-observation-ab`；唯一RunId：`task167-20261026-a`。
ValidationRoot必须由repository root计算绝对路径，不能重复TASK-166相对路径错误。
执行命令（首次接线完成并静态核对后冻结）：

```powershell
$validationRoot = Join-Path (Get-Location).Path '.codex-artifacts\task167-paired-path-observation\validation'
pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-paired-path-observation-ab -ValidationRoot $validationRoot -RunId task167-20261026-a -HardTimeoutSeconds 600
```

上面的PowerShell变量仅为执行时绝对根计算示例；Coder必须在首次调用前把解析后的绝对路径写入invocation，
并核对RunId、ignore、no-reparse、目录不存在和输出变量绑定。不得把此代码块原样作为相对参数传入。

准备累计上限1200秒，包含实现、构建、机制、调用前核对、封存和报告；唯一runner硬上限600秒，
主比较预算包含生成、warmup、36单元、完成校验、输出关闭和清理。首个编译/机制/绑定/预算/清理失败停止，
保留原始证据，不重试、不修复、不扩大矩阵。执行前后保存相关dirty文件hash；Coder稳定后冻结源码。

成功只说明此生成切片功能和局部A/B证据完整；失败或预算证据不完整不代表生产路径故障。
稳定后原Verifier只读复核本卡、原始调用、A/B等价和F1类紧邻证据，不构建、不重跑、不向Coder追加工作。
Findings一次性交用户决定修复、延期或接受风险。

## 用户批准矩阵计数纠正（2026-10-26，实施前）

初始卡及启动问句中的36为父会话算术错误，原记录保留。
Coder在源码编辑、构建和runner调用前发现六组×三测量轮×四次ABBA=72，暂停请求决定。
用户明确批准仅修正总数为72：保留六组、每组三测量轮及A1→B1→B2→A2顺序。
每组一次ABBA预热，共24个预热单元；测量72单元。
864资源×(三轮×四变体)=10368次测量准备，预热3456次，共13824次实际准备/完成。
本文此前36单元相关描述由本纠正覆盖；不得解释为72之外额外重复。
准备累计仍<=1200秒、唯一runner仍<=600秒，无自动延长或重试。
等待用户数量决定期间不实施、不计入活跃准备；已有准备时间保留，续作从新单调锚点计入。
原Coder继续、稳定后只读Verifier按纠正后的矩阵复核；不扩大其他范围。

## 首次构建停止（2026-10-26）

恢复后唯一Harness构建在runner前首失败，未调用runner、未进入机制矩阵或A/B比较。
错误为CS2012：StableReader中间DLL被共享VBCSCompiler PID 51492占用；
build-failure.json保留原始阶段、命令和runner_invocations=0/retry=false。
Coder未终止外部编译器进程，未回滚源码或既有dirty状态；新增helper/Bridge/selector尚未获得构建验证。
当前没有稳定快照，Verifier不准入。清理外部锁后若要新尝试，必须由用户为新RunId单独授权；
本次批准不自动延伸，不能擅自重试或将构建锁当作A/B结果。

## 用户决定停止（2026-10-26）

用户选择暂不继续，保留首失败。TASK-167当前停止于构建准入阶段，
不创建新RunId、不清理/终止外部VBCSCompiler、不回滚本地dirty状态，
不启动只读Verifier。未来若要解除锁后重建，需新的明确授权。
