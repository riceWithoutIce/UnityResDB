# TASK-175：单次生成Provider真实CPU采样准入卡

日期：2026-10-27。状态：用户批准后已执行唯一提权运行，并通过首失败/闭合只读结果复核。实际ready阶段因运行根缺少input-plan.json失败，未进入Provider预热或WPR start；不修复、不重试。本卡以下保留原授权范围与计划，实际结果见末节。

## 目标与证据等级

仅验证当前生产编译形态Provider/YamlDotNet的方法映射及一个值密集、零引用生成Animation的CPU成本。单进程、单同步native TID、一次固定批次、一个命名WPR实例、单ETL、一次本地解码。

当前20项编排准入来自attempt-f直接执行与只读Verifier：executed=20、imported=0。入口实际消费当前receipt/结果/冻结文件/案例身份。a/b/c历史报告不用于填充当前控制计数；c的host/reader仅作为明确的执行产物，由本次launch逐项校验当前实际字节。d/e PASS/READY不作为任何准入来源。

## 固定入口与身份

- 根：`.codex-artifacts/task175-generated-provider-oncpu-attribution/attempt-f/`。
- PowerShell：`C:\Users\admin\.cache\codex-runtimes\codex-primary-runtime\dependencies\native\powershell\pwsh.exe`。
- 冻结入口：`Run-Once-Administrator.ps1 -CaptureAuthorized -CleanupAuthorized`，由主会话PowerShell按结构化命令单次提权启动；需要时用户确认UAC。禁止自动改脚本/hash后重试。
- 入口SHA-256：`382b6898694027603757fe20d916468ddeb222856d172ab65a21ff46733cb023`。
- 准备seal SHA-256：`5ccc8d9dd9686222dee385bb469891efd4addb054aa47aa47538045a90cee053`。
- 独立Verifier报告SHA-256：`bef8f8ab71a54cc8386ba193721fa79e2dd207084317512b558cfc315d38c571`。
- 运行RunId：`task175-provider-f`。
- nonce：`f1750f2ab6f847f1a2c0d9e8b7a6c5d4`。
- 命名instance：`UnityResDB-task175-provider-f`。
- 新输出根：`attempt-f/runtime-capture-f/`。已存在则拒绝，不能复用或清空后继续。
- WPR仅固定WPT路径：`C:\Program Files (x86)\Windows Kits\10\Windows Performance Toolkit\wpr.exe`，控制串行且instancename置最后。

运行前只读核对72项seal成员、15项冻结输入、64项launch绑定及Verifier报告。2026-10-27本轮准备时这些实际文件均匹配，输出根尚不存在；真正运行前再校验，漂移即停止，不生成新hash覆盖旧声明。

## 输入与固定工作

使用冻结launch所指向的低诊断host与reader，不构建、换DLL或切策略：

- host：`attempt-c/graphs/low/bin/Release/net10.0/win-x64/UnityResDB.UnityYamlProvider.Harness.exe`。
- reader：`attempt-c/reader/bin/Release/net10.0/win-x64/Task175.Reader.dll`。
- 输入：既定12000数值关键帧生成Animation，1176116 UTF8 bytes，0 facts。
- 输入SHA-256：`19d6b5514c948a5ac0186952e85dc565502833ed31df02ece3974afa88d9435e`。
- binary identity：`95c4e6852799ef64746ca01bfcf67347b7de5d076dfc8d50083fcd0515d1812f`，运行时实际模块重新核对。

窗口外生成并hash输入、准备独立严格UTF8 reader、执行1次warmup。窗口内固定16次顺序Provider调用，保持正常扫描/解析/Unity校验/投影/批次与有界sink；窗口结束后才写JSON等输出。PID/创建时间/TID/RunId/nonce/input/binary和QPC marker贯穿握手与解码。首次需要真正调用Provider、录制和解码，不冒称这些步骤之前已实测。

## 预算与生命周期

本卡为原定真实runner独立≤600秒，不占用或重置准备累计预算。准备耗时仍保留历史保守登记56.8717499秒的限制，不提升为精确全历史累计；本runner从入口启动采用独立单调计时。

- ready与握手≤30秒（包括窗口外预热）。
- start至发出唯一stop请求≤30秒；30秒不是会话关闭上限。
- stop/rundown/merge独立≤120秒。
- release后目标正常退出与一次本地decode合计≤120秒。
- 普通流程≤540秒，最后60秒留给有界闭合，不延长总600秒。
- ETL≤64 MiB，runtime总文件≤256 MiB；decoder只运行一次，不补符号/重解码来提高覆盖。

固定顺序：当前准备/身份核对→默认与本instance状态及采样间隔只读检查→启动自有host并握手→本instance start且保存完整归属→go→measurement end→唯一stop→同instance status确认CLOSED→release→正常退出→一次decode。默认/外部录制存在或状态不明时拒绝准入，不操作他人会话。host预热只在真正授权后进行。

## 首失败与有限清理

第一个必要失败后结果保留FAILED，不改脚本/hash、不重试start/stop/负载/decode、不换RunId继续。始终分别保留主错误、清理错误、客户端退出和录制会话闭合状态。

CleanupAuthorized仅允许：本轮start成功且归属完整、status确认本instance活跃时，最多一次`-cancel -instancename UnityResDB-task175-provider-f`，然后同instance status确认。未知归属/状态不猜测cancel；stop失败但status已关闭不cancel；cancel失败或仍活跃只报告，不再次cancel。不默认stop/cancel，不终止外部进程。清理status/cancel/status/自有helper协作退出受10/30/10/10秒及总剩余预算截断。

主会话只等待自有启动进程及本轮回执，不代为结束其他进程。若有残留会话/输出未闭合，准确报告实例和现存证据，不把超时当完成。

## 输出与判断

输出包括启动调用/owner记录、admission、各控制命令与owner/stdout/stderr、recording-owned、started/measurement/terminal、ETL/ETLX、转换日志、analysis和runtime receipt。执行输出完成后封存新清单；原f准备seal、receipt、当前20项结果和历史a/b/c/d/e证据保持不变。

结果分开汇报Functional、Method mapping、Attribution、Evidence warning及会话/进程/输出闭合。粗归因依既定reader：Provider和YamlDotNet真实方法恢复、窗口≥500样本、精确leaf分类≥90%、loss=0、必要marker和rundown完整；不足则INCONCLUSIVE，不能通过扩类型匹配/分摊未知caller/追加16次批次来取得PASS。线程CPU、进程CPU、wall及统计样本不相互替代；其他目标线程另列。无单一热点允许成本分散结论。

这是内存生成输入，不含生产锁定源流/hash/磁盘/Bridge/Queue/Writer/发布，不能转换成ZT整工程加速或Full Rebuild达标证据。

## 范围与后置

kernel采样可能包含其他进程CPU/进程活动元数据，仅分析自有目标；ETL本地保存、不上传、不访问在线符号。不读ZT或raw，不启动Unity/Service/MCP，不做Full Rebuild、不改并发、生产Parser语义或默认配置。

完成后先闭合全部自有输出，再封存并汇报；只读结果复核仅评价这份稳定输出，不重采/补解码或扩成生产全面审计。独立Verifier子agent如需用于真实结果，应与本次运行授权明确一并批准。

## 唯一运行实际结果与复核

FAILED_FIRST_FAILURE_STOP；runtime内部2.226242秒，外层3.7128801秒。管理员入口1次、真实host启动1次、WPR只读status/status/profint共3次；Provider预热/测量0，WPR start/stop/cancel/decode均0。实际TASK173_ROOT为f，host读取f/input-plan.json，但只冻结了c计划路径，f所需文件未部署。20项替身控制不证明真实host文件依赖齐全。

独立execution seal为`capture-f-admission/execution-seal.json`，SHA-256 `8e1c1ba6e4e45e1beb49a0fb0c09d4fde7794ae22b6a10d84eeeada6901dc833`；27成员、f原72成员、138条保护声明均一致。5个精确自有进程身份闭合、输出关闭，无本轮start，不需要cancel。只读结果报告为`capture-f-admission/verifier-review.md`，唯一finding F175-CAPTURE-F-1。无真实方法映射或CPU归因结论。

后续候选仅在新的授权attempt/RunId部署并绑定实际TASK173_ROOT所访问的计划文件；不得向封存f补文件、改回c根或复用既有输出目录。尚未准入新修复/运行。
