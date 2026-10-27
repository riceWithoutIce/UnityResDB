# TASK-174：Windows CPU诊断停止预算与会话闭合局部修复

日期：2026-10-27。状态：用户已同意设计并继续，准入本会话Coder准备及稳定后的只读Verifier；真实管理员运行仍单独批准。

依据：`docs/analysis/task173-stop-budget-and-session-closure-design-20261027.md`。本卡是TASK-173失败后的限定修复，不改写旧卡或a/b/c失败证据。用户已同意30秒停止请求语义、120秒独立stop预算及本轮归属清理设计；这不构成本轮开始采集或清理任何已有会话的授权。

## 冻结范围

在`.codex-artifacts/task174-windows-cpu-stop-closure/attempt-a/`准备独立诊断副本。RunId为`task174-preparation-a`，未来runtime身份`task174-capability-a`，唯一nonce/instance/runtime-attempt-a与本根绑定。repo-root依实际目录深度解析并静态确认。仅复制明确源码/入口，不复制旧build/workspace/cache。

只改诊断启动器、命令/预算/会话闭合辅助逻辑及必要生成检查；允许抽出小型PowerShell编排函数供实际入口和假时钟/命令替身共用。不得另写一套只供测试通过的状态机。

保留TASK-173 helper、reader、Rules和WPR profile的语义及文件身份，包括单点CS0618兼容、absolute QPC、CPU/sleep各2000ms、方法module与样本阈值、provider/keyword/buffer。生产源码、并发、Unity/Service/MCP、ZT/raw资源、工具安装、符号网络、commit/push/cleanup/外部进程终止均不在范围。

本轮不执行WPR任何真实命令、不提权、不运行CPU/sleep/helper负载、不解码旧或新ETL。允许独立helper/reader构建及reader原9项人工fixture检查。

## 预算与命令

沿用TASK-173准备累计1200秒；此前按外层保守口径已用25.7848957秒，本卡剩余最多1174.2151043秒，不因新任务号重置预算。最多一次guarded准备调用，首次必要失败即停，不自动修复/重试或换RunId继续；保留原始错误与回执。源码编写/行政封存与guarded执行分别计时，不得混作采样或准备执行证据。

准备调用前冻结输入/工具身份、精确结构化command、矩阵、预算及保护清单。从Get-Command解析存在的PowerShell executable，实际执行直接消费同一份冻结对象；不得再手写第二条路径。所有新temp/cache/output限仓库内；无新增包/工具下载，UseSharedCompilation=false。

未来runtime总预算600秒，普通流程不越过540秒，最后60秒预留失败闭合。前置/握手30秒；start与测量至停止请求30秒；唯一stop/rundown/merge独立120秒；目标退出和一次解码合计120秒，均截断于普通流程deadline。内部编排及子命令等待采用单调时钟，UTC用于记录/跨进程身份，不用作父控制器的剩余预算来源。旧helper绝对UTC deadline可作为辅助自退边界保留，不作为父控制器时钟，不扩展helper语义。

30秒仅指最迟发出停止请求，正常测量约4秒即stop；不得声称会话硬性30秒内关闭。记录请求、返回、状态确认和清理时间，实际会话闭合与命令进程退出分开。

## 生命周期与清理准入

正常路径：ready→start成功/自有回执→go→measurement_end→唯一stop→同实例status确认不录制→release→正常退出→一次decode。stop exit0不独自证明闭合。

失败后能力结果固定FAILED，不补录、不重试stop、不解码。仅在未来运行显式CleanupAuthorized且成功start回执、唯一实例/路径/身份绑定完整时，status确认本实例活跃才允许一次同实例cancel，再status确认；归属或状态不明不猜测清理。start结果未知不自动stop/cancel。stop失败但status已关闭无需cancel。cancel失败/仍活跃/状态不明不再cancel，记录准确实例和用户处理状态。

未来入口以独立显式清理授权参数冻结策略；本轮生成fixture可模拟该参数，实际CaptureAuthorized/CleanupAuthorized都不在本轮执行。所有WPR命令串行，固定WPT绝对路径，instancename置最后。默认实例只允许准入前只读status，不得默认stop/cancel，不操作其他会话。

闭合区status/cancel/status/helper输出退出各10/30/10/10秒上限，并截断于总deadline。预算不足时不启动不能有界等待的新操作。原错误与清理错误分开保存，输出未关闭或会话未确认关闭不得报告完成。

## 唯一准备检查矩阵：4＋9＋20

原4项PS检查保留：profile XSD；固定keyword/buffer；命名参数置最后（扩展包含cancel，禁止无实例cancel）；所有新准备/入口PS语法。

原9项reader人工fixture检查清单/阈值保持原样；不执行ETL模式。仅为原F1/F2紧邻保护，不扩展其他套件。

新增20项使用假单调时钟、可控命令/目标替身，驱动实际共用编排。不得执行真实WPR、sleep负载或decoder。每项检查同时约束调用次数/顺序、身份、deadline、结果与清理状态，不能只断言常量字符串。

| ID | 固定场景与判定 |
| --- | --- |
| S01 | 测量约4秒，stop耗时40秒后成功、status关闭，正常release与decode；跨旧30秒不杀客户端，测量边界不扩张 |
| S02 | start成功后测量达到30秒边界，发出唯一stop并保留测量失败，不进入decode |
| S03 | stop120秒超时，status活跃，完整归属和清理授权下cancel一次、status关闭；结果仍FAILED |
| S04 | stop失败但status已关闭，无cancel、无decode |
| S05 | stop exit0但status活跃，不报告闭合/PASS，按授权清理一次，无decode |
| S06 | stop exit0但status未知，不猜测cancel或进入decode，报告人工处理 |
| S07 | start结果未知，不stop/cancel/decode，保留未知状态 |
| S08 | instance绑定漂移，拒绝清理和decode，不向其他实例发命令 |
| S09 | 自有身份/归属回执漂移，拒绝清理和decode |
| S10 | status活跃但清理授权缺失，不cancel，记录人工处理 |
| S11 | cancel失败，最多一次cancel，保留原错误与清理错误，不decode或重试 |
| S12 | cancel返回成功但status仍活跃，不称闭合，不再次cancel |
| S13 | cancel后status未知，不称闭合，不再次cancel |
| S14 | stop失败且status未知，不猜测cancel，不decode |
| S15 | 普通流程到540秒，给闭合留出最多60秒；子命令deadline不越过总600秒 |
| S16 | 清理剩余不足，拒绝不满足边界的新操作，记录未闭合，不悄悄延长deadline |
| S17 | helper在release前退出，失败且不decode；仍按完整归属处理自有会话 |
| S18 | stop客户端已joined/输出关闭但会话仍活跃，不能用客户端闭合字段冒充会话闭合 |
| S19 | 主错误后又发生清理错误，主错误不被覆盖，终态回执保留两者及输出状态 |
| S20 | 存在外部/默认会话的替身，准入拒绝或只操作本轮允许实例；无外部stop/cancel/进程终止 |

若实现发现矩阵/预算/范围冲突，应在执行前停止报告，不自选改变目标或次数。检查失败不得临时增加案例、补跑或修复后重跑。

## 稳定交付与限定复核

保护TASK-173原a/b/c稳定快照、各失败/运行及授权闭合证据、历史TASK-170/TASK-171保护输入、工具和生产aggregate；冻结前后清单，声明实际覆盖范围，不将顶层seal哈希核对冒称递归核对全部旧内容。旧runtime输出不解码、不删除。

稳定交付包含源码副本、精确命令、4+9+20结果、SDK与控制命令ledger、预算、生产/持久环境保护、工具/入口绑定、客户端和输出闭合、稳定manifest与可读报告。所有未运行的真实采样项标NOT_RUN。

Coder静止交付后才进入只读Verifier，限预算边界/本轮命名闭合两个finding及上表紧邻回归、身份/证据绑定。不构建、不运行检查、不采集、不扩展全面审计。Findings一次返回用户决定；关闭且约定检查通过后停止。

准备PASS与独立复核通过后，另行申请一次真实管理员能力验证。本卡不能启动该运行，也不承诺120秒stop必能成功或Provider性能提升。
