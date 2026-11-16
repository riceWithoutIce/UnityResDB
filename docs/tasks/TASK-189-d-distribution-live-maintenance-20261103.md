# TASK-189 D：分发与窄范围现场维护执行卡

日期：2026-11-03。状态：`D1_INSTALLED / D2_ADMISSION_STOP_PRODUCER_GAP`。
承接 [C2生成host收口](TASK-189-c2-generated-host-lifecycle-20261103.md)。本卡不扩大类型、
scope或产品契约；fresh仅证明本epoch已持久观察到的Unity回调被已发布Base应用。

## D0：当前授权的本地准备

用户继续后，冻结本卡并复用既有Publish/Verify-Distribution生成新的不可变本地开发
候选，核对package源码、runtime manifest、许可证和无Harness。候选只写本仓库dist及
忽略的证据目录；不是上传或正式发布。使用已验证的Task189驱动对实际自包含候选做
14次SDK工具/8次显式fake pipe控制，核对五工具完整v4 wrapper。不能替代正式库或现场。

保全起始源码、锁文件和历史dirty；不修改产品实现。当前版本化改动限本卡、
PROJECT_STATUS、ROADMAP，必要直接修复另据实际失败定位。发布进程600秒预算，
生成SDK控制90秒；失败保留原始attempt，不覆盖旧分发或旧证据。
D0不访问真实消费者、不启动Unity/真实Service/MCP，也不运行真实Index。

## D1：真实安装准入（已授权）

沿用上一阶段已验收的消费者、Unity版本、窄scope、Formal Base profile及原两资源。
具体工程、原资源/GUID、候选路径/摘要和唯一探针路径保存在忽略证据，不写入通用文档。
用户正常退出该Unity；只关闭本次核对PID/start的旧只读bridge，不终止其他工程。

安装前重新只读核对身份、scope/profile/capture开启、原资源字节、已发布代、无待处理
request/claim和无目标进程；既有封存快照只是对照，不能代替当前现场检查。不得扫描
整个Assets。保护文件分为固定与预期可变两组：绑定/profile/原输入/旧generation保持；
active、当前status/owner/session/journal和新任务文件会按阶段改变，不能要求全体控制
文件静止。所有旧不可变任务/代保留，新增和变更逐项解释。

先备份package依赖、runtime指针/launcher、项目MCP注册及原保护文件；安装只新增
一个不可变runtime，切换本组件package依赖、active-runtime及launcher，其他依赖和
TOML表保持。旧包/runtime/数据库不删除，不迁移原库。Unity重开会正常写Library、
Temp、Logs、obj等，不能称为纯只读。用户确认无编译错误、Ready、Formal Base及
五工具注册，必要时只执行本组件Repair/Validate。

## D2–D4：最小实际维护范围（已授权）

需要一次显式完整Full建立本Unity epoch基线，以及两次真实自动Full：

1. D2：旧Base继续可读，新producer在线且baseline_required；用户仅提交一次带120秒
   stop budget的正式Full。发布后，同epoch observed=applied、选中代=applied代，
   require_fresh成功，原两资源facts/diagnostics/deferred/源身份保持。
2. D3：用户Pause，核对ack和paused无在途worker后，agent使用CreateNew将原Material
   已核对的字节复制到原scope内唯一临时mat路径，绝不覆盖已有文件，meta只由Unity正常
   导入创建；必要时用户点击Refresh。不编辑原资源，不更改shader/贴图资产。
   必须先核对目标路径不存在且本轮只新增该mat/meta。等待真实callback持久化，核对
   pending/旧代保持与fresh拒绝；用户Resume，仅允许一次自动Full，成功代覆盖为3个
   支持资源，探针引用与复制源一致。实际callback可多条，不能假定一次导入等于一个水位。
3. D4：用户再次Pause；只通过Unity删除本轮创建并已核对路径/GUID的探针，保留其原文
   到证据。核对真实删除callback和pending，再Resume，仅允许一次自动Full，支持数
   回到原2个，探针查询为空，原两资源字节/facts保持。不得删除其他文件或恢复旧active。

最多3次worker/3个新发布代，显式预算120秒，内部自动预算60秒；每次状态观察最多90秒，
第一异常或超预算停止，不重提Index、不重试/换RunId掩盖现场失败。不得制造坏YAML、
修改原材质/动画、改scope/profile或杀真实进程。若失败时探针仍存在，保留并报告当前
路径/GUID与恢复建议，不在异常后继续Resume或自动清理以掩盖证据。

用户负责上述Unity交互；agent仅写该新探针mat，读取精确文件、控制/观察凭据与进程身份，核对新旧库，
不伪造journal、手写应用确认或代替Unity回调。基线和自动刷新都将真实推进active代，
这一点不同于TASK-188只读验收。资源最终恢复不意味着generation或控制历史回到旧值。

## 固定查询计划与证据

实际消费者stdio协议会话initialize/tools/list各一次，最多12次tools/call，无主动重连、
无重试；单调用30秒，累计调用段300秒（用户交互等待另记，不作性能计时）。分阶段
精确等待文件条件后再调用；查询不充当轮询器：

|阶段|调用|门槛|
|---|---|---|
|D2 Full前|1 status(false)、2 原Material get(false)|旧Base、baseline_required与原payload|
|D2 Full后|3 status(true)、4 原Animation get(true)|fresh、支持数2、原Animation内容|
|D3 paused|5 status(false)、6 原Material get(true)|pending/旧代、准确freshness_required|
|D3 published|7 探针get(true)、8 探针dependencies(true)|fresh、支持数3、原复制引用保真|
|D4 paused|9 status(false)、10 原Material get(true)|pending/旧代、准确freshness_required|
|D4 published|11 status(true)、12 精确探针路径search(true)|fresh、支持数2、空结果|

计划中的false/true均为require_fresh；搜索limit=50、type=Material，依赖limit=50且
必须无续页。v4成功响应必须保存完整data+freshness，身份/代/范围、证明及原库内容
一致；static coverage仍not_observed。预计10次成功、2次准确拒绝。
各读段前后固定保护文件与本段Unity/Service身份保持；阶段间只接受所列变更。

Unity UI另限最多2次Read Base：D2后的原Material fresh读取、D3后的探针fresh读取，
由用户粘贴完整响应。UI不能由stdio或静态编译替代。当前仓库会话绑定fixture，不能
使用它代替目标工程注册AI验收；如另开目标AI验收，需单独冻结只读调用计划，不重复
维护写入。D卡本轮不要求追加AI会话才能结束协议/UI维护验收。

收尾用户正常退出目标Unity；观察本epochclosing、Service exit与owner stopped、worker
无残留。保留原两资源、旧/新代和所有首失败；原探针mat/meta最终应不存在。退出观察
最多15秒，超时只报告，不按进程名kill。

## 交付与边界

分别报告D0本地候选、D1安装、D2–D4协议、用户UI和退出证据。D0通过后先提交具体
候选摘要、安装影响和上述真实写入范围供用户确认，再进入D1；不逐操作再次申请授权。
本卡未宣称重启恢复、kill crash、离线丢回调、完整Unity导入等价、长期运行、全工程
规模/性能或正式发布通过。5秒观察间断会锁存gap，发生时按首异常停止，不改TTL。

## D0本地准备结果

新的不可变本地候选已完成。150个package文件与源码一致、244个runtime清单项
及额外manifest文件内容校验通过；未混入Harness。730个分发输入无漂移，工作区
历史dirty保持。实际自包含候选另完成14次生成SDK工具调用/8次显式fake pipe响应，
五工具v4完整wrapper及预期拒绝通过。两种证据分开记录，不合并为真实库验收。

安装wrapper和预览已准备，wrapper仅做语法解析，未执行。具体release/manifest摘要、
目录、探针路径及封存旧身份保存在`.codex-artifacts/task189-distribution-20261103/`。
真实现场仅有TASK-188旧证据，本片没有刷新目标文件/进程状态，没有安装、Unity启动、
真实MCP/Service运行或Index。随后用户“同意授权”已批准D1–D4整体范围：真实安装、
唯一探针写入及三次发布。无需逐文件/逐操作再次确认；实际交互与现场增量继续分段记录。

## D1安装及D2首次准入结果

上述“没有安装”是D0完成时的历史边界。授权后已完成安装前保护核对、22项备份及
新package/runtime安装；244个runtime清单项重新核对通过。用户重开Unity后报告无
编译错误、Ready、Formal Base及五工具Validate正常。package-lock语义变更仅涉及
本组件依赖，项目MCP注册保持。

D2首次文件准入发现producer已从observing转为gap：创建到首次心跳约10.53秒，
超过既定5秒连续性阈值；后续心跳仍递增，但gap按当前实现锁存，不能作为正常
baseline_required阶段放行。该证据定位了直接触发条件，尚不能断言主线程延迟的
具体来源。当前运行已停止推进：stdio连接/实际工具调用/Index提交/新增worker均为0，
未创建探针。17个保护文件和320个历史控制文件均保持，原generation不变。

只读取证观察器另在文件枚举与读取之间遇到WinError 2后停止；保留原始错误和已保存
时间线，不把它视为完整持续观察。精确文件再次只读封存支持上述保护与gap结论。
当前Unity保持开启，D2–D4未通过，未重试、热换包、清除gap或调整TTL。

后续应先区分启动期观察激活与运行期连续性，形成窄修复及对应隔离控制；既有运行期
gap拒绝契约继续保留。工具层文件消失竞态也需明确记录而非使整段观察无说明退出。
本段没有修改产品代码，也没有追加真实调用；再次现场尝试须保留本次首失败边界。

用户随后已同意[启动观察窄修复](TASK-189-d-startup-observation-repair-20261103.md)。
starting握手及保留回调、运行期拒绝保持的31项观察控制和既有窄维护/查询控制通过，
Editor静态编译与观察器9项离线竞态控制通过；新的不可变本地候选内容及生成SDK控制
已验证。当前为修复交付与独立现场重试准备，原D2首运行仍为STOP，不改写为PASS。
