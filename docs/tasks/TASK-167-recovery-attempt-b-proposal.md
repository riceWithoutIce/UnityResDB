# TASK-167：恢复尝试 b 执行提案

2026-10-26。状态：待用户批准；本文仅准备执行方案，不解除原停止决定。
原任务卡 `TASK-167-paired-path-observation-ab-screening.md` 的候选、机制、范围及结果判定继续适用，
矩阵以用户已批准的72测量单元、24预热单元纠正为准。

## 本次改变与保持

原尝试的首失败和预算缺口完整保留，不补造原命令或失败时快照。
本次若获批准，是新尝试，不宣称沿用已证明的原剩余预算。
唯一拟RunId为 `task167-20261026-b`，批准前不创建其运行目录。

复用当前未验收的五文件实现，先绑定当前源码再静态核对既定接线；
不预先修源码、不新增候选、不处理历史VBCSCompiler进程、不改共用构建设施。
发现实现/接线问题，作为本次首失败停止并汇总给用户决定，不顺手修复。
生产默认仍为A；B仍仅Harness。保持既定的第二次祖先观察窗口差异说明。

六组、三轮、ABBA顺序、输入recipe及后续校验不变；
不得读取ZT、启动Unity/Service/MCP、做Full Rebuild、发布、commit/push或清理既有dirty内容。

## 唯一执行入口

不用单独的dotnet build预检。现有受保护runner的一次调用负责锁定还原、
Harness/Production隔离构建、机制、预热、测量、校验与既有收尾。
两个构建图使用现有独立ArtifactsRoot、UseSharedCompilation=false、
--disable-build-servers、--no-incremental及单MSBuild节点配置；不承诺未执行即通过。

工作目录固定为 `G:\RiceProgram\UnityResDB-clean`；拟定完整调用：

```powershell
pwsh -NoLogo -NoProfile -NonInteractive -File 'G:\RiceProgram\UnityResDB-clean\Packages\com.rice.unity-resdb\Tools~\project-service-poc\scripts\Run-Contract-Tests.ps1' -Selector focused-paired-path-observation-ab -ValidationRoot 'G:\RiceProgram\UnityResDB-clean\.codex-artifacts\task167-paired-path-observation\validation' -RunId task167-20261026-b -HardTimeoutSeconds 600
```

调用前核对RunId目录不存在、绝对路径、ignore/no-reparse及实际输出绑定；
若准入失败，不改路径绕过、不修复、不再次调用。
保存完整参数、退出码、原始stdout/stderr、runner transcript和构建日志。
runner原有源码/锁文件摘要及输出绑定继续使用；不得用五文件观察哈希替代整个构建输入摘要。

## 新尝试预算提案

- 本次Coder总墙钟上限1200秒，从获批后实际开始执行到稳定报告和输出关闭。
- 其中唯一runner调用上限600秒，包含还原、双图构建、机制和固定比较；不是额外600秒纯测量。
- runner之外的准入、静态核对、身份记录、封存与报告累计上限600秒。
- 两段互斥计账，runner时间从总时长中只扣一次；保存单调时钟频率、起止tick及原始差值。
- 授权等待不在尚未开始的尝试内；开始后不自动暂停或重置预算。若需要新决定即停止封存。
- 首个静态/构建/机制/绑定/语义/预算/清理失败停止；不重试、不补跑、不延长。

既有runner按其保护机制收尾；若进程/输出未闭合，报告未闭合状态，
不在预算外继续测试，不终止外部进程，不将超时输出标为完整通过。
Verifier为后续独立只读审核阶段，不追加构建/runner或性能预算。

## 交付与只读复核

执行前后记录五文件SHA-256与Git HEAD/dirty清单，核对本次没有源码改动；
当前观察记录不能追认为原失败构建的快照。
保存实际输入recipe/摘要、完整调用及日志、runner终态、矩阵完整性、计数、计时和预算闭合。
失败也需稳定封存其有限结果；不以缺失证据推定功能或性能通过。

流程拟复用原Coder，提供稳定报告后才启动一名只读Verifier。
若原agent无法复用，不自行另派；先报告流程阻断。
Verifier只核对本次冻结范围、首失败处理、源码/调用绑定、A/B等价与结果/预算证据；
不构建、不重跑、不追加全面审计，不直接要求Coder修复。
Findings一次性交用户；功能、局部性能、预算合规及真实项目验收分别报告。

本轮只形成提案。批准本次Coder与后续只读Verifier及新预算后，才可解除原停止决定并执行。
