# TASK-175：attempt-h 单次真实 Provider CPU 采样准入

日期：2026-10-27。状态：用户已批准并完成唯一真实运行及原只读 Verifier；生命周期、Functional、Method mapping PASS，CPU Attribution INCONCLUSIVE，Evidence WARNING，无新增 finding。本卡以下保留冻结范围，实际结果见末节；不自动追加运行。

## 当前准入与冻结入口

当前准入只使用 h 直接产生的20项控制（executed=20、imported=0）及实际部署绑定，不导入历史PASS。准备与管理员入口共用 Assert-Task175HAdmission，在创建 runtime/启动Host/WPR前同时校验部署和当前控制结果。两个原 finding 在准备验收范围关闭，真实Host端到端仍NOT_RUN。

- 根：`.codex-artifacts/task175-generated-provider-oncpu-attribution/attempt-h/`。
- 唯一入口：本根 `Run-Once-Administrator.ps1 -CaptureAuthorized -CleanupAuthorized`。
- PowerShell：`C:\Users\admin\.cache\codex-runtimes\codex-primary-runtime\dependencies\native\powershell\pwsh.exe`；主会话使用结构化参数单次提权、隐藏窗口，UAC由用户确认。
- 入口 SHA-256：`45f4fcfc6c2461fcc9720084ce5d24558e7463b37f8ff9d78ad4fdca6bff12d9`。
- 准备seal SHA-256：`4a16f68fd52998f6462d604a0ab45080379c032562cad1119202a50267a707f1`。
- preparation-receipt SHA-256：`190857b081126006e8939e14eceeb99e897c346691cc1a880642c6a82b074d2b`。
- 当前Verifier报告 SHA-256：`a74b205751db49e9858b1d2988943eabfc85a1e986b3187081386ba5d62609a7`。
- RunId：`task175-provider-h`；nonce：`ac4eed9708644138a1ad725a85090f01`。
- 唯一命名实例：`UnityResDB-task175-provider-h`；唯一输出：h 下 `runtime-capture-h/`，已存在即拒绝，不能清空后重用。
- WPR固定：`C:\Program Files (x86)\Windows Kits\10\Windows Performance Toolkit\wpr.exe`；控制串行、instancename置最后。

真正运行前重新核对上述hash、102项seal、22项冻结输入、45项launch binding与未来输出不存在。任何漂移立即停止，不修改 expected、脚本或hash后继续。保护和封存覆盖明确集合，不递归扩展历史审计。

## 固定负载与判断

使用当前launch明确绑定的c低诊断host/Reader及依赖；不构建或换DLL。实际TASK173_ROOT为h，读取h/input-plan.json（197 bytes，SHA-256 `e50d4a94457df0a12b3dc5783f9d04286fb9bdd78000d2a04f5d2e6fea03392a`）。

单个内存生成Animation：12000数值关键帧、1176116 UTF8 bytes、0 facts，输入SHA-256 `19d6b5514c948a5ac0186952e85dc565502833ed31df02ece3974afa88d9435e`。binary identity为 `95c4e6852799ef64746ca01bfcf67347b7de5d076dfc8d50083fcd0515d1812f`，真实模块重新核对。

窗口外生成/hash、准备严格UTF8 reader、warmup1次；窗口内同一自有进程/同步native TID顺序16次Provider调用，窗口后写结果。仅一个命名WPR实例、单ETL、一次本地decode；不追加轮次、补符号或重解码改善覆盖。

按冻结Reader分别判断Functional、Method mapping、Attribution、Evidence warning与生命周期闭合：必须恢复实际Provider及YamlDotNet方法、窗口≥500样本、leaf分类≥90%、loss=0、必要marker/rundown齐全。否则归因INCONCLUSIVE；不能扩大类型匹配或分摊未知caller强行通过。线程CPU、进程CPU、wall和样本数分开报告，无单热点可得成本分散结论。

## 预算、顺序与首失败

真实runner独立总≤600秒，不重置或掩盖任何既有消耗。ready/握手≤30秒；start至唯一stop请求≤30秒（不是会话关闭期限）；stop/rundown/merge独立≤120秒；release后正常退出与一次decode合计≤120秒。普通流程≤540秒，最后60秒保留闭合，总预算不延长。ETL≤64MiB、runtime总文件≤256MiB。

固定顺序：当前双门槛→默认/本实例状态与采样间隔只读检查→自有Host握手→本实例start并保存归属→go→measurement end→唯一stop→同实例确认CLOSED→release→正常退出→一次本地decode。默认或外部录制存在、状态不明则拒绝，不操作他人会话。

首个必要失败保留FAILED，停止新增测量；不重试负载/start/stop/decode，不改文件或换RunId继续。分别保留原错误、清理错误、进程退出、输出闭合与录制会话状态。

有限清理仅在本轮start成功、归属完整且status确认本实例仍活跃时，最多一次 `-cancel -instancename UnityResDB-task175-provider-h`，随后同实例status确认。归属/状态未知则报告；stop失败但已关闭不cancel；cancel失败或仍活跃不再尝试。不操作其他实例，不终止外部进程。清理status/cancel/status/自有helper协作退出受10/30/10/10秒及总剩余预算截断。

## 封存与范围

启动调用、进程创建身份、admission、命令ledger及stdout/stderr、录制归属、marker/terminal、ETL/ETLX、转换日志、analysis、runtime receipt与closure全部稳定后，单独封存运行输出。旧h准备文件与f/g失败证据不改。随后原只读Verifier只评价这次稳定输出、归属/闭合和既定CPU证据，不重采、不解码或扩大生产审计。

kernel采样可能包含其他进程CPU/进程活动元数据；分析仅针对自有目标，ETL仅本地、不上传、不访问在线符号。不读ZT/raw，不启动Unity/Service/MCP，不做Full Rebuild，不改生产Parser/并发/默认配置，不提交或推送。

本负载不包含生产源流锁定/hash/磁盘/Bridge/Queue/Writer/发布，不能换算成ZT整工程提速或冷Full Rebuild达标证据。h准备约608秒是工具准备耗时，也不能当作Provider耗时。新授权仅用于本卡一次运行及限定复核，不授权后续修复、重试或追加实验。

## 唯一运行实际结果与独立复核

内部runner11.5922996秒、外层12.2208393秒。预热1次＋固定16次完成，stop=1、cancel=0、decode=1；本实例确认关闭，输出闭合，9个精确自有进程身份无残留。原h缺文件阻断未重现，当前部署和管理员端到端在本轮成功；没有重试。

目标TID窗口1798样本，既定分类叶子884个，覆盖率49.1657397%＜90%，因此归因INCONCLUSIVE、无完整主瓶颈结论。样本足量、whole loss=0、Provider与YamlDotNet方法映射PASS不抵消覆盖不足。其余914个未分类窗口样本不能按caller分摊；转换2条WARNING、目标整trace1321个未解析distinct addresses属于不同口径，分别保留。

16次调用QPC窗口1795.6871ms，线程CPU1781.25ms，进程CPU增量1953.125ms；进程累计分配增量1471929856 bytes、GC增量[176,0,0]，不当作驻留或峰值内存。这些都是生成内存负载观测，不能外推ZT冷建。

独立运行证据根为`.codex-artifacts/task175-generated-provider-oncpu-attribution/capture-h-admission/`。execution-seal SHA-256 `181aa573347939ff6e146d87c565cf209dce50bdbaa7fa862ec9a9d13f4f3e92`，54项运行成员、102项原准备成员和153条保护记录独立复核一致。原Verifier仅新增verifier-review.md，无新增finding，未重采、重解码或修改原证据。本轮运行和复核已停止。
