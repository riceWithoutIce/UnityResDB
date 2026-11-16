# TASK-189 E：诊断版候选与窄范围现场观察卡

日期：2026-11-04。状态：`LOCAL_CANDIDATE_PASS / LIVE_SCOPE_PROPOSED`。
承接[首因诊断收口](TASK-189-d-observation-gap-diagnostics-20261104.md)。

## 目的和已授权的本地准备

用户“继续”后，先形成可审阅执行卡和不可变本地诊断候选。复用现有 Publish 和
Verify-Distribution，核对 package、runtime、许可证、无 Harness、源码与历史 dirty
保持；实际候选另做既有 14 次生成 SDK / 8 次显式 fake-pipe 控制。只写本仓库 dist
及忽略证据目录，不安装、不启动真实工程/Service/MCP、不读写真实消费者。
本地 publisher 600秒、生成 SDK 控制90秒预算，首错保留独立 STOP，不覆盖旧候选。
本片不改产品代码；首因实现继续绑定前片 45 项诊断与 31 项既有观察回归证据。

本卡版本化修改限本执行卡、PROJECT_STATUS、ROADMAP；分发/检查工具在忽略证据目录。
通用文档不写具体消费者路径、资源 GUID、发布代和进程身份，具体 pins 存本地证据。

## 待确认的新增真实范围

前轮已封存调用累计4/13，显式 Full 1/1已消耗，自动 Full 0/2、UI 0/2，探针未创建。
这些是封存事实，本片未刷新现场。旧 epoch 和旧失败 attempt 不再续跑。

建议只授权一次诊断版备份安装、一次正常关闭/重开目标 Unity，以及最多一次新的
显式 Full 和四次只读工具调用。该 Full 是新增额度，累计显式 Full 上限改为2，不能
称为重用旧1/1；工具累计最多8/13，保留原13次总上限。一个新 stdio 连接，无重试、
无主动重连；initialize/tools/list 各一次。原 D 的自动维护/探针流程本轮不执行。
本次安装和重开会切换 runtime 并产生新进程/epoch，不能宣称保持原进程身份。

### E1：正常退出、封存与安装

用户正常退出唯一目标 Unity，其他工程保持。agent 只核对精确 PID/start/path 对应
的目标 Unity、Service、bridge 是否退出；不按名称 kill，不强关其他进程。必要时提示
用户退出目标 AI 连接。当前已退出则直接进入核对，无须重复操作。

安装前重新核对目标绑定、scope/profile、原两资源字节及 meta、当前已发布代、历史
不可变任务/数据库和无待处理 request/claim。与前轮最新封存比较，解释 owner/status/
心跳等预期可变项；active 若已有非预期推进则停止，不以旧快照覆盖现场。
只读目标为这些精确文件与本组件控制目录，不扫描整个 Assets。

备份 package manifest/lock、MCP 配置、runtime 指针/launcher、原保护文件和现有诊断。
安装只新增本组件不可变 runtime，切换本组件 package/runtime/launcher；保留其他依赖、
TOML 表、scope/profile、原输入、当前及历史 generation。旧包/库不删除，不迁移旧库，
不手写 journal/applied，不调整五秒阈值。回退也必须静默并使用本轮备份，不能自动
恢复旧 active 或删除本次证据来模拟未发生。

用户重开目标 Unity，确认无编译错误、Ready、Formal Base、原五工具 Validate 有效。
必要时仅 Repair/Validate 本组件注册。确认新 Unity/Service 的 PID/start/path 和新
producer/session/queue epoch，不能把 Ready 视为观察正常或 fresh。

### E2：启动及 Full 前观察

采集 starting→observing、递增心跳、完整 head/链和新 epoch 尚无 applied 的准入。
Ready 后启动准入最多90秒；进入 observing 后连续有界采样10秒，检查新诊断文件。
不要求 starting 必须被采样捕获；若首次采样已 observing，明确启动前段未被覆盖。
若 gap、诊断、身份或摘要异常、原输入变化、意外 worker/代推进，则停止，不提交 Full。
新 epoch 不得沿用旧 applied 作为 fresh 基线；旧已发布 Base 仍应可读。

精确准入后执行下表第1–2调用，核对完整 v4 data+freshness 和两个结果的同 epoch。
status 的 MCP 参数必须为空对象，不向无参数工具传 require_fresh。

### E3：唯一新 Full 及发布后观察

用户设置 Configured stop budget=120秒，只提交一次正式 Full；不重复点击，不 Pause/
Resume，不新建/删除探针、不改原资源。采集 request/claim、worker/result/lifecycle/
ack、fence/prepared/applied、active 和诊断原文。发布观察最多90秒，超过则停止工具
推进；120秒为已提交 worker 的 stop budget，90秒不是主动取消或杀 worker 的授权。

若 gap 首因文件出现，即保存原文与摘要并停止查询/Index；若发生工具层 sampling_gap，
如实记录时间、路径和阶段。沿用修复后的有界采样策略，不把权限、坏 JSON 或身份/
摘要不符忽略成竞态，不补造连续观察证明。诊断文件缺失也不能反推从未发生 gap。

只有发布链精确绑定、原两资源完整内容/覆盖保持、同 epoch applied 到新代并追平，
且未出现首异常，才放行第3–4调用。之后只做30秒有界文件观察，不用查询充当轮询器。
该30秒结束后正常停止本轮 stdio/观察器；Unity 保持开启，结束本卡，不自动开始维护。

## 固定四调用计划

| 顺序 | MCP 调用 | 完整核对 |
| --- | --- | --- |
| 1 Full前 | resdb_status({}) | 旧已发布 Base；新 epoch baseline_required；身份/覆盖保持 |
| 2 Full前 | 原 Material res_get_base(require_fresh=false) | 原 facts/diagnostics/deferred/源身份完整保持；同 epoch |
| 3 Full后 | resdb_status({}) | 新代、fresh/caught_up、observed=applied、证明绑定正确 |
| 4 Full后 | 原 Animation res_get_base(require_fresh=true) | fresh；完整原载荷仅接受文档化 build/generation 变化 |

最多四次 tools/call，单次30秒，查询段合计120秒，用户等待单列；首异常停止，不补调用。
无用户 UI Query，无探针、自动 Full、额外显式 Full或额外 AI 验收。真实 callback 可以
多条，不能要求水位必须为0；必须据精确 head/链及已应用凭据构建本轮预期。

## 证据、停止与结论

保存完整 SDK/text/structured 响应、注册 catalog、固定工具/配置摘要、每阶段准入和
保护清单、明确的 observer sampling_gap、首个 Service 诊断原文及其稳定摘要。
阶段内绑定本轮 PID/start/path/epoch；阶段间只接受本卡列明的安装、启动、Full 变化。
旧 protocol-b、protocol-c、continuation-c-stop 和原 observer STOP 不修改、不复用。

停止后只做精确文件封存及停止自有只读连接/观察器；不清 gap、不自动重启恢复、不
重提 Index，也不改变仍在执行的 worker。若 budget 停止时仍有任务运行，报告其实际
状态，后续操作另对齐。若出现 gap，以诊断记录的分支为首个可证明原因；组合目录级
阶段不扩大为内部精确子文件原因，epoch未知则明确该限制。

无 gap 且四调用通过，仅结论为本次新 epoch 启动/单次 Full 后有界 freshness 观察通过、
原问题未复现；不证明旧问题根治、长期稳定性或 D3/D4 自动维护通过。出现 gap 则以
首因取证 STOP 收口，先诊断行为原因，再讨论修复，不通过放宽阈值满足验收。

本地候选和隔离控制完成后提交具体摘要、安装影响及本卡新增范围，获确认才执行
E1–E3。当前“继续”不作为修改前片禁止真实操作边界的默示确认。

## 本地准备结果

不可变诊断候选已生成：150个package文件、244个runtime清单项及manifest核对通过，
无Harness；实际候选14次生成SDK工具调用/8次显式fake-pipe响应通过。731个package
输入无漂移，1151个仓库基线文件在分发及开发自检期间保持，历史dirty保持。诊断源码
绑定前片76项隔离检查的四个直接文件，正式Service二进制包含诊断schema。

相对前候选的源码变化限Service诊断、对应控制、Program入口及runner四文件。
Editor分发包完全相同；重建runtime中5个DLL摘要变化，不能声称只变了Service。
其余四依赖的原始方法体（含头和异常段）、托管资源一致；元数据只需规范化模块GUID
及聚合器三个正则生成器私有类型名的64位十六进制种子后即可一致。该比较不验证完整
调试文档，也不证明构建路径对标识的具体影响。初次额外比对误设只允许一个DLL变化
而停止，原差异保留，后续规范化结果独立留证；没有重建、拼装或修改候选。

具体release/manifest摘要、17项保护文件、320项历史控制及7项旧安装pins的封存对照，
保存在本地证据和live-proposal.json；它们不是当前现场核实。本片真实访问/调用/安装/
重启/Index均为0。E1–E3仍待确认，旧4/13调用和原显式Full消耗不改写。

## 授权及 E1 安装增量

用户随后明确同意 E1–E3；本地授权记录绑定上述卡快照和候选摘要。用户正常关闭唯一
目标 Unity 后，精确进程与 request/claim 静默检查通过。28项文件备份完成，诊断版
runtime/package 已安装；17项保护、320项历史控制及最近封存中216项不可变任务/
发布库文件核对通过，原 Base、输入、scope/profile 和注册保持。只切换本组件的
package/runtime/launcher，旧 runtime 与 generation 保留；实际工具调用和新 Full 仍为0。

新只读观察器在请求用户重开前启动；四调用 stdio 客户端已完成定向离线自检。当前
等待用户重开并确认 Ready、Formal Base 和五工具 Validate；不将安装或离线控制
视为 E2/E3、freshness 或真实 AI 注册工具验收通过。旧失败调用累计4/13保持。

## 现场停止与首因取证增量

用户重开时，原观察器已在人工等待期间达到1200秒上限并STOP，未覆盖启动；尚无
E2/E3准入或新增工具/Full。用户再次关闭后，后续观察器又因沿用早期旧epoch基线，
将刚关闭的会话误识别为新producer而拒绝closing；该工具STOP保留。显式基线参数
修正版完成5项仓库离线控制，未再启动现场。

关闭后精确检查另发现诊断版为本次会话持久化的首条Service诊断，分支为
`heartbeat_interval / heartbeat_interval_exceeded`，不是观察器的基线错误。原文和
摘要已封存，17项保护/320项历史控制及安装pins保持，Unity/Service均退出。该记录
证明Service走过心跳间隔超限锁存分支；未记录前次心跳序号和单调计时时间，不能
区分生产者迟到、Service采样迟到或两者共同影响。后续心跳推进不消除同epoch锁存。

本片转为首因取证STOP，不重新启动、Full或查询，不清诊断/gap、不调整五秒阈值。
新增真实调用0，累计仍4/13；新增Full0。下一步先针对该分支分析原因，再讨论修复。

后续只读分析及正式分发DLL隔离探针已完成：生产者及时心跳、Service约6.48秒不
读取时可复现相同首因，生产者保持observing；及时采样对照及生产者自身过期负控
符合预期。现场封存的closing修订号2支持该epoch未曾持久化producer gap，head0
排除了巨大观察链这一诱因。该复现不补齐现场丢失的时序，仍不能断定具体停顿来源。
Service观察失明后的拒绝是现有契约/控制要求，不能直接解除锁存。建议下一片仅补
前次/当前心跳及采样/推进间隔诊断，再做隔离控制；提案未实施，不含真实安装/重开。
