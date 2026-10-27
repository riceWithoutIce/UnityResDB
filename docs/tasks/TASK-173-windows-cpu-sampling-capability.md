# TASK-173：Windows on-CPU采样最小能力验证

日期：2026-10-26。
状态：用户已同意以已知CPU热点与sleep负控进行小型能力验证；本轮先完成准备及独立复核。实际管理员采集在准备稳定后另行准入。

依据：`docs/analysis/windows-cpu-sampling-readonly-preflight-20261026.md`、`docs/analysis/provider-core-low-overhead-attribution-screening-20261026.md`。沿用本会话Coder→稳定快照→只读Verifier，不跨会话。

## 目标与非目标

验证一条本地工具链能否将Windows kernel SampledProfile样本绑定到自有.NET10生成进程、已知方法及测量窗口，并正确区分CPU热点与sleep。成功仅为后续Provider归因提供准入，不是Provider瓶颈结论或Full Rebuild性能结果。

没有真实资源输入；不调用生产Provider，不读ZT或封存raw副本，不启动Unity/Service，不改变Parser、并发或生产配置。TASK-171原失败与b封存保持原样。

## A：本轮准备与只读复核

生成独立helper、最小WPR profile、一次性管理员启动入口、本地离线reader及必要guard。全部源码、临时、缓存和输出置于`.codex-artifacts/task173-windows-cpu-capability/`，不修改生产源码、已封存工具或WPT安装。

用户已同意此最小能力验证方向，先由一名Coder准备，稳定后由一名只读Verifier集中审核。主会话和Coder当前不提权、不开始ETW、不执行CPU/sleep控制工作负载。

### 工具与构建

- 固定使用WPT目录`C:\Program Files (x86)\Windows Kits\10\Windows Performance Toolkit\wpr.exe`，当前文件版本10.0.26100.8249；不要解析PATH上的旧系统WPR替代。冻结工具及直接依赖身份。
- helper与离线reader使用现有.NET10构建路径及10.0.8运行时策略；不安装SDK/工具或新增NuGet依赖。只需独立诊断project，不重建生产全图。
- 优先复用已封存TraceEvent3.1.23.0及必要的本地依赖实现ETL→ETLX/JSON，不使用只支持EventPipe的转换入口。Coder在准备阶段可读取本地API metadata，不能用新增trace验证API。
- WPAExporter为已核对的备选离线入口，但本卡不允许reader失败后动态换工具再试；若选其作为主reader，必须在首次准备调用前冻结选择、表profile及命令。默认选TraceEvent；只有源码/API静态检查发现不可行时，先报告方案冲突，不擅自转向。
- 不设置symbol server，不下载符号；子进程的符号路径、TEMP、DOTNET_CLI_HOME等显式指向仓库内本任务目录。避免隐式自动生成/缓存PDB；具体策略随reader方案冻结。

### 最小profile，固定容量

- Memory模式；system collector：128KB×128 buffers；event collector：128KB×128 buffers，声明总buffer约32MiB。这是配置容量，不是实际内存验收值。
- System keywords限CpuConfig、ProcessThread、Loader、SampledProfile；system stack仅SampledProfile。不采CSwitch、ReadyThread、磁盘、网络、分配tick或heap。
- CLR runtime keyword基于本机CPU.Verbose声明的`0x20098`、Level5；保存时runtime与rundown按`0x20118`捕获，遵守本机profile/XSD。不得把位掩码当作无需验证的API保证。
- CLR和自有窗口EventSource尽可能以固定helper apphost名称过滤；kernel采样/进程映像信息仍有系统范围，不能声称只采该PID。
- 自有marker provider只记录固定phase边界、PID/TID、RunId及nonce，不逐循环发事件。
- 命名instance包含新RunId；所有WPR操作串行，`-instancename`为最后参数。独立recordtempto、merge/temp及ETL输出，关闭本轮成功创建的实例；不执行通用cancel清场。

### 准备检查

首次guarded构建前冻结精确命令、源码/工具身份、profile/reader选择、控制清单及独立输出。一次guarded准备调用内完成独立构建与生成控制，不执行实际CPU/sleep工作负载或采集。

生成检查需覆盖：profile XSD与必要keyword/stack；独立instance与路径/receipt拒绝；PID/创建时间/TID/nonce/RunId/phase漂移拒绝；CPU样本leaf/caller/unknown/missing分区及权重；错误module与placeholder不作为真实身份；loss/缺失rundown降级；target存活与stop顺序；失败/超时只闭合自有归属。可用人工生成事件/回执fixture，不借此启动系统会话。具体控制数量在调用前声明，不能按失败补测。

准备执行累计≤1200秒，最多一次guarded准备调用。首次必要失败即停，不自动修复/重试。保留错误并返回用户；本任务预算独立于TASK-171。

稳定交付：源码副本、完整命令/计时、生成检查、工具/profile/helper/reader身份、启动器与可读运行说明、原证据保护清单和seal。准备验收只可称Build/Generated PASS，实际采样仍NOT RUN。

Verifier仅审稳定源码及声明证据，不构建、不采集、不解码trace、不提权。一次性返回finding；用户决定修复/延期/接受。复审限原finding及紧邻回归，关闭后停止。

## B：实际能力验证，当前不执行

准备与独立复核通过后，由用户确认一次管理员运行，并运行已审阅的一次性入口。当前非管理员的主会话不会自动触发UAC。

### 固定运行矩阵

一次runner、一个命名WPR实例、一个helper进程、一份ETL及一次离线解码。没有重试或备用profile。

helper使用Release编译，固定单控制线程；仅控制方法可用NoInlining保持可识别方法边界，不关闭全局优化、不修改GC模式。固定阶段：

1. 准备/身份握手及少量预热，位于测量窗口外。
2. 一个已知命名CPU热点方法，工作窗口2000ms，结果checksum必须被消费。
3. 一个已知命名sleep方法，Thread.Sleep(2000)，实际窗口与同一线程CPU增量均单独记录。
4. measurement结束后目标保持受控存活；本轮capture-state/rundown与录制stop完成后正常退出。

每阶段记录QPC边界、UTC、PID、创建时间、native TID、nonce和线程CPU增量。用真实窗口裁剪CPU样本，不能用请求的2000ms冒充实际elapsed。启动/预热/停止/rundown/解码单列，不计进热点或sleep窗口。

WPR启动前核对管理员状态、自有输出新鲜性、工具/profile哈希及当前会话。存在无法排除的会话冲突则不启动，不停止用户已有会话。成功启动回执才允许后续stop；失败清理也必须附本轮归属，不能仅凭相同进程名/PID认领。

### 判定与解释

- Functional：身份与阶段完整，checksum/终态符合固定控制，子进程与输出关闭、原输入及环境保护闭合。
- CPU机制信号：热点控制线程CPU增量≥250ms；sleep线程CPU≤max(50ms,热点线程CPU的10%)。不满足即INCONCLUSIVE，不改时长或加轮次。
- 方法映射：热点窗口内至少20个CPU样本栈能绑定正确helper模块及已知命名方法；不得把placeholder module或只有类型前缀识别算作真实映射。leaf与caller分别列明；caller-only通过身份检查不代表获得self CPU。
- 报告两窗口的CPU样本数、权重、真实/占位方法身份、未知比例、loss与可用rundown。首次能力检查不以全栈未知比例承诺后续Provider覆盖率；不得通过阈值补调分类规则。
- 若loss非零、必要metadata/方法绑定缺失或导出失败，保留原始证据，Evidence PARTIAL/FAILED；不将采样结果作为可靠CPU排序。方法身份恢复失败时停止本路线的后续准入，返回用户。
- 即使本卡通过，也只是已知生成方法的能力PASS；生产Provider采样需下一张独立执行卡，不能在本runner里顺带执行。

runner总预算≤600秒，含握手、录制、stop/merge、目标退出、一次解码及证据关闭。一次采集窗口上限30秒；超时只进行有归属的闭合，不追加录制。ETL≤64MiB、含ETLX的生成输出合计≤256MiB，超限停止并保留证据，不以删旧输出让新尝试继续。

进程正常退出是优先闭合方式。不得结束外部进程；若自有归属无法证明或系统会话不能安全停止，应记录需要用户处理的准确身份与状态，不能猜测清场。

## 采集范围说明

本卡采用短时系统kernel CPU事件，可能包含同时运行的其他进程活动元数据；分析输出只针对自有PID+创建时间+线程/窗口。原始ETL保留本地仓库诊断目录，不上传、不访问远程符号服务器。该范围需在实际管理员采集前明确得到用户确认。

当前仅准入A的准备与复核。B的次数/预算已经写出以供审阅，但尚未启动或请求用户现在运行管理员脚本。
