# TASK-166：Worker输入准备的有限成本归因

状态：用户已于2026-10-26明确批准一名Coder及稳定交付后的只读Verifier，
按本卡执行；不跨会话派发。批准后开始本次限定流程，不含失败后的修复/重跑授权。设计来源：
../analysis/worker-input-preparation-attribution-draft-20261026.md。
TASK-165仍停止；本任务不修复/复用其实验索引、33项通过声明、运行次数或预算。

## 目标与不做项

仅测量当前普通YAML Worker输入准备：resolver、入口指纹、meta投影身份确认、source打开。
目标仍是无旧成果的完整重建；本层只给生成数据的机制证据，不给完整项目收益结论。
不实现共享祖先、attributes-first、跨资源缓存、新Parser、数据库迁移或生产接口重构。
不读取ZT或其他真实资源/工程，不启动Unity/Service/MCP，不安装、不Full Rebuild、不发布、commit/push。

## 角色与修改范围

批准后仅一名Coder；完成稳定快照后才启动一名只读Verifier，不跨会话派发。
沿用主会话模型与推理设置；不另设模型或reasoning override。
Coder首次编辑前保存git status及相关dirty文件hash，并列出准确编辑方法/接点；
在本范围内可自行完成常规接线，不能把原dirty文件当作本任务可覆盖的空白版本。

允许修改，路径均相对Packages/com.rice.unity-resdb/Tools~/project-service-poc：

- src/UnityResDB.ProjectService.Poc/新增WorkerInputPreparationAttribution*.cs，
  全部仅RESDB_PROVIDER_VALIDATION_HARNESS编译；partial IndexWorkerProcess桥接调用实际私有准备/完成方法。
- 同目录IndexWorkerRuntime.cs仅必要的Harness计时/实际分支计数接点，
  包围现有语句，不改变顺序、判断、异常、默认metrics及返回值；不复制生产方法作替身。
- 同目录Program.cs仅新增Harness selector。
- scripts/Run-Contract-Tests.ps1仅新selector的准入、预算、证据环境与终态绑定；不改旧selector。
- 本任务卡、关联分析稿及.codex-artifacts/task166-worker-input-preparation/内本任务行政证据。

不改StableReader/Provider/Aggregator源码、ProjectService.Common.ps1、共用validation设施、锁文件、
FixtureProject、MCP配置及TASK-163/164/165实验文件。
如现有边界无法在此范围内采集所需证据，报告可实施性不足并停止，不扩大修改范围。

## 唯一入口、输出与环境绑定

拟新增selector：focused-worker-input-preparation-attribution；首次调用前必须完成静态接线核对。
唯一RunId：task166-20261026-a。当前该selector尚未实现，以下是实施完成后唯一准入命令：

```powershell
pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-worker-input-preparation-attribution -ValidationRoot .codex-artifacts/task166-worker-input-preparation/validation -RunId task166-20261026-a -HardTimeoutSeconds 600
```

命令仅从repository root调用，不传ProjectRoot。沿用当前SDK/离线feed/lock及生产、Harness双构建。
未修改的共用runner已有4GiB工作区上限及1GiB预留；保留原检查，不新增网络依赖或改锁解决构建失败。
实际创建前核对根路径、ownership/no-reparse、git ignore、RunId不存在；不覆盖历史目录。
本方案准备时已用git check-ignore确认任务artifact相对位置被忽略，执行时仍核对实际解析结果。

runner建立专用输出子目录：Context.EvidenceRoot/worker-input-preparation，
通过完整变量名RESDB_WORKER_INPUT_PREPARATION_EVIDENCE传给helper；helper按完整名称读取，
不再加前缀。结果只写该位置，不自行改写成ProjectServicePaths.RunRoot下的同名文件。
生成项目/语料只在Context.WorkRoot或其既有synthetic project拥有范围；
构建/缓存沿用本ValidationRoot的共用布局，不写盘符根或其他任务目录。
留存source-inputs.json、recipe.json、mechanisms.json、attribution.json、原始stdout/stderr、
runner回执和CODER-REPORT.md；大JSON每份<=2MiB，原始样本有限，不写逐API路径流水。
输出验证必须绑定RunId、source digest、生产/Harness build digest、recipe/input digest及完整组身份，
不能仅凭complete布尔量和固定count接受。源清单不包含生成样本目录。

## 生成输入与次数

固定次序：(depth2,count32)、(2,256)、(8,32)、(8,256)、(16,32)、(16,256)。
depth指组内追加目录数：各层固定名d；实际从project root起的共同祖先数另记。
文件名r0000.asset等，source为固定小型合法Unity YAML，包含一处确定引用；
每个meta含唯一source GUID，固定无externalObjects的合法内容。source与meta均<=4096 bytes，
共864对独立资源，总语料<=8MiB；如需要project_id，固定合法小写v4 UUID
16600000-0000-4000-8000-000000000001，不改生产校验。
精确字节配方、GUID推导、合法root绑定和预期hash在首次生成前写入recipe。
ManifestRecord及有效MetaProjection从现有生产采集路径取得，不伪造StrongIdentitySha256。
路径长/根限制无法满足即停，不缩短到仓库外目录，也不临时修改系统长路径设置。

每组一次不计入样本的预热，再固定三次测量，组内按文件名ordinal串行。
预热及测量共3456次真实准备/完成，其中2592次为测量样本；每组每轮输出汇总，
18份组轮样本，必要资源级样本在2MiB总输出限制内有界保存。
不强制GC、不清OS缓存、不增加线程、不扩大规模或补跑。
输入写入及Manifest建立排除于局部R/P计时，但包含于唯一runner总预算。

## 生成机制先行

同一次selector内，主采集前完成五项机制核对，均使用生成资源与实际生产调用：

1. 有效投影的普通路由准备与完成成功，GUID/路由/字节/hash/meta来源匹配独立期望。
2. 接受投影后meta身份改变，按现有契约拒绝；不更新预期让其通过。
3. source预期长度不符，按现有契约拒绝，资源/handle均关闭。
4. 实际resolver分支计数与独立目录拓扑期望对应；不能把理论公式写成实测值。
5. 计时接点、嵌套关系、环境输出路径和结果身份一致；非目标文件保护保持。

机制2/3是预期拒绝用例，必须按结构化错误契约断言；意外异常即首次失败。
不额外重跑旧Parser/Manifest大套件或旧实验。两种构建及这五项是本切片必要检查。
没有机制5的输出绑定事实不能进入主采集；不能仅在最终输出时才发现根路径不一致。

## 采集语义与完成

R=实际resolver.Resolve整体；P=实际PrepareYamlRouteAsync整体。
P子段F=入口source/meta指纹，M=meta lease打开/Validate/强身份投影比较，
S=LockedSourceTextSession.Open；分段不重叠，其他准备工作保留在P剩余。
计时同步包围实际调用，记录Stopwatch.Frequency；不改变async行为来获取线程分配数字。
计数接点在实际分支递增，记录诊断记账包含于何段；不在热循环打印/序列化。
无需新增StableReader内部探针：M/S保持整体测量。
不得R+P+F+M+S求和；P剩余不得命名为CPU/等待或第二轮祖先成本。

每次准备后在R/P之外调用实际CompleteOrdinaryIdentity，完成正文消费/hash及meta/配对后验检查，
独立核对生成字节/hash。该函数产出identity供断言，不送Writer，不冒充Provider成功。
所有preparation/lease/session在成功与失败时都Dispose；验证关闭事实，不能仅写true字段。
正常语料不触发meta内容回退/V4；若触发则功能失败停止，不换资源或settings补跑。

## 预算、首失败与证据

准备累计<=1200秒：从Coder开始该任务计，含可实施性/实现/静态接线/构建/机制检查/
最终报告与快照，排除下面单列的主诊断窗口；记录单调起止及明确分段，不能漏掉admin准备。
主诊断窗口<=600秒：从首次生成主语料到最后测量/完成验证/输出关闭，预留10秒收尾。
唯一runner另有整次600秒硬上限，含其构建、机制与主诊断，实际主窗口可用时长受剩余时间约束；
两项时间不相加冒充runner额度，不绕过runner另起未守护构建或诊断。
父会话讨论/等待用户授权不计入Coder准备，禁止用旧文件时间差冒充精确active-work耗时。

首个编译、机制、绑定、输入差异、容量、预算或清理失败立即停止，原始错误优先保存，
不现场修复后重跑，不用原RunId覆盖，不自动启动续跑；修复/新RunId由用户另决。
性能噪声或无明显集中现象是INCONCLUSIVE，不是需要修复重跑的功能失败。
仅使用本次runner记录的自有进程清理；不结束外部Unity或其他任务进程。
按现有runner关闭输出并清理本次自有work/artifacts，保留EvidenceRoot及recipe/回执；
不自动递归清理任务行政证据或共享缓存。缺失清理/关闭证据按实报告，不能标完成。

## 判断与交付

Functional核对输入、五项机制、18组轮和实际完成结果；Evidence单列绑定/计时/记账限制。
仅在有效样本上报告R/P/F/M/S每资源分布、组墙钟及实际分支数。
不设任意提速阈值，不把warm生成目录归因为冷盘/真实工程代表性，不把串行累计时间当生产关键路径。
结论可为某项局部成本集中、无清晰信号或INCONCLUSIVE；均不自动准入优化实现或ZT测试。

Coder交付稳定快照、准确改动清单、dirty保护、原始构建/调用/终态、预算分段、清理及限制。
之后只读Verifier复核本卡范围、源快照、实际运行绑定和已声明证据；不改源码、不重跑，
不向Coder追加任务。Findings集中交回用户决定修复、延期或风险接受；无finding后停止审核。

## 首次尝试与只读复核结果（2026-10-26）

唯一RunId task166-20261026-a在工作区建立前首失败，原错误
validation_workspace_path_not_absolute；本卡冻结命令的相对ValidationRoot与共用绝对路径要求冲突。
双构建NOT_RUN、机制0/5、主采集0/18；无性能归因结论。未修复或重跑。
原调用/错误/五源完整快照保留于本任务artifact。

只读Verifier集中确认F1/P1入口路径、F2/P2 P包络包含三个Harness参数对象构造、
F3/P2实际共同祖先深度未独立持久化。详见artifact/VERIFIER-REPORT.md；审核已停止。
源码五项hash一致；27项非任务保护记录一致，任务卡有允许的行政更新。
初始dirty的Program/runner仅保存hash，无完整前置副本，保留该证据限制。
保守准备950.4226994/1200秒，主诊断0秒；249.5773006秒余额不自动授权续跑。
若用户选择限修续跑，需要一起处理F1-F3并批准新RunId，
仅复审原finding及其紧邻回归，不扩大审计/测试范围，不读取ZT或启动Unity。

## 首次执行停止（2026-10-26，待只读复核）

唯一RunId task166-20261026-a的冻结调用已执行一次，工作区准入失败：
validation_workspace_path_not_absolute。共用设施要求绝对ValidationRoot，
本文冻结命令传入了相对路径。未修改共用校验，未修复或重跑。
双构建NOT_RUN，机制0/5，主采集0/18；没有性能归因结论。
稳定源码/原始错误/保护与预算报告位于
.codex-artifacts/task166-worker-input-preparation/CODER-REPORT.md及其相邻证据。
本轮源码停止修改，交由已批准的只读Verifier评估；不将剩余预算转为重跑授权。

## 用户批准三项限修与限定继续（2026-10-26）

用户明确批准原Coder处理F1-F3并使用新RunId task166-20261026-b。
仅修复绝对ValidationRoot及新RunId绑定、将三个参数对象构造移至P计时外、
独立保存实际共同祖先深度；保留attempt-a首失败及源码原件。
新调用先从repository root计算绝对ValidationRoot（仍位于本任务validation目录），
共用校验保持不变。只准一次新runner调用<=600秒，原五项机制、六组/18组轮不变。
准备累计仍<=1200秒，封存已用950.4226994秒，至多剩249.5773006秒，
含本次限修/静态接线/构建机制/行政封存，主诊断窗口按原卡单列；不自动延长。
首失败停止、不重试；稳定后原Verifier只验证原F1-F3及其紧邻回归。
不读取ZT、不启动Unity、不进行优化实现或扩大套件。

## attempt-b限定复审闭合（2026-10-26）

唯一新runner task166-20261026-b成功，生产/Harness构建均0warning/error，
机制5/5、六组18组轮、2592测量+864预热，caller退出/输出关闭，cleanup removed。
runner133.917秒，主窗口至caller关闭11.5734204秒。F1-F3经原Verifier限定复审CLOSED。
Functional PASS仅为此生成输入诊断，不代表Provider/Writer/候选或发布验收。

Evidence WARNING / 准备预算合规INCONCLUSIVE：最终保守账1217.9308195/1200秒。
其中续作前锚30秒为保守估计，不能宣称实际精确超17.931秒，也不能删去估计或再扣主窗口以宣布合规。
Coder较早报告预算文字由最终final-budget.json及限定Verifier解释取代；原件保留。
E1/P2预算证据偏差一次性交用户决定，不派修复、不重跑、不倒改计时。
原F1-F3关闭、审核停止。结果仅在披露此限制后用于本生成场景局部归因。
详见../analysis/worker-input-preparation-attribution-results-20261026.md及attempt-b/VERIFIER-REPORT.md。
