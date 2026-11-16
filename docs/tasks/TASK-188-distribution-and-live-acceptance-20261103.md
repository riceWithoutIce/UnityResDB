# TASK-188：本地分发及窄范围现场验收

日期：2026-11-03。当前状态：`BOUNDED_PROTOCOL_UI_REGISTERED_AI_PASS`，按本卡范围收口。
承接[开发执行卡](TASK-188-execution-card-20261103.md)，本卡不改变已冻结产品契约。

## 已完成的本地准备

使用已有 Publish/Verify-Distribution 链路生成新的不可变本地开发分发。714 个输入无漂移，
144 个 package 文件与源码一致，244 个 runtime 清单项内容通过校验，无 Harness；
源锁文件与既有 dirty 状态保持。验证只运行 version/help/native-info，没有目标工程读写、
Unity、Service/worker、Index 或 MCP 调用。具体产物路径、摘要及原始输出保存在忽略的
`.codex-artifacts/task188-distribution-20261103/`。

随后使用同一已验证驱动对实际自包含分发运行 14 次生成 SDK/bridge 控制通过（显式 fake
pipe responder）；源代码和发布载荷无漂移。这是分发运行控制，仍不替代正式数据库或现场验收。

## 已授权的真实工程阶段

用户已授权升级及窄范围只读验收。用户正常关闭目标 Unity 后，只停止核对过身份的旧
只读 MCP bridge，未终止 Unity 或 Service；完成 21 项安装前备份和新版本安装。
17 个保护文件、输入、scope/profile、发布库、generation 与原项目 MCP 配置保持。
安装后由用户重开、确认 Ready 并 Repair/Validate 五工具注册，再执行有界现场计划。

用户已报告新版本无编译错误、Ready/Formal Base 正常，并经 Repair/Validate 将项目配置
写为五工具。实际 stdio 协议新 attempt 已完成下述12次工具调用，全部通过；完整成功载荷、
分页/cursor 及两项精确错误均符合原封存 Base 和新冻结协议。17 个保护文件、320 个控制
文件、当前 Unity/Service 身份及 package/runtime/launcher/注册摘要在查询前后保持。
这是实际消费者 launcher 的协议验收；后续 Unity UI 与注册 AI 阶段另行保留证据。

原 A/B/C 均在预检停止，实际工具调用为0：A 为旧两工具注册尚未更新，B 为驱动控制文件
上限256低于已有320项，C 为驱动Windows路径比较未统一格式。B/C仅修验证驱动，新
attempt 先跑通只读预检，再完成12调用；失败及驱动版本、离线负控均保留，无产品修改。
没有因这些预检停止追加真实协议工具调用或重新 Index。

Unity UI 三项成功操作也已完成：搜索第一页为 Material，Next page 为 Animation 且准确
结束分页；shader GUID 反向查询返回 Material.m_Shader 原 Fact，target_in_base=false。
用户粘贴的三份完整 v3 响应已按全部键、基本类型、数组顺序及 cursor 与协议封存结果
核对一致。另有 Require fresh 勾选时的预期拒绝截图，取消勾选后成功，不属于产品故障。
UI 后再次只读核对17个保护文件、320个控制文件和现场 Unity/Service/配置身份，均保持。
此为用户实际操作及完整响应证据，不宣称自动捕获 UI 或长期稳定性。

只升级上一阶段已验收消费者的新本地开发版本。目标、旧/新 package/runtime 身份、
17 个发布/输入/绑定/profile 保护文件摘要和具体安装脚本均绑定忽略证据，不泛化到其他工程。
执行前由用户正常关闭该工程 Unity；不得终止用户其他工程或自动杀真实 Unity/Service。
若目标进程仍存在或存在待处理 request/claim，停止，不安装。

安装仅新增一个版本 runtime 目录，并替换 package 依赖路径、active-runtime 指针和本组件
launcher；先备份这三项、17 个保护文件与项目 MCP 配置。只变更本组件 package 依赖项，
其他依赖语义保持。保留旧分发和旧 runtime；失败保留原文，不自动重试或清理。
用户重开后通过既有 Repair/Validate 更新本组件 managed 五工具白名单，其他 TOML 表保持。
不改 scope/profile，不重新 Index、不迁移或写入发布数据库、不扩类型。

## 现场检查计划

先确认 Ready、Formal Base、五工具注册与同一已发布 generation，再冻结现场保护快照。
复用原 Material/Animation 两资源，Require fresh=false；统一只读 view=stored_base_facts。

一次协议会话仅 initialize/tools/list 一次，最多 12 次 tools/call，无自动重试，单请求
30 秒、会话总预算 300 秒；第一项非预期结果立即停止，保留已取得原始响应：

1. v2 status；v2 Material get_base（2 次，复核原完整载荷）。
2. 路径片段 search，limit=1 第一页及 next_cursor 第二页（2 次）；Material 类型过滤（1 次）。
3. Material 出向 limit=1 第一页及续页（2 次，原 shader/texture 两条 Fact 保真）。
4. shader、texture 两个范围外 GUID 的反查（2 次，来源为原 Material，target_in_base=false）。
5. Animation 出向（1 次，空结果不误报失败）。
6. require_fresh=true 的准确拒绝（1 次）；更换 limit 后复用已得 cursor 的 invalid_cursor 拒绝（1 次）。

分页必须 generation/身份/coverage 一致，顺序、条数、末页及 cursor 完整性准确；反查只在
声明来源覆盖范围内解释，不作全工程引用或可删除结论。会话前后保护文件无漂移、无新
Index/worker/增强任务，现场 Service/Unity 身份在本次查询期间保持。安装前后进程身份
本来会改变，不用旧 PID 代替新会话身份。

Unity UI 由用户在 Query 页完成一次搜索续页和引用查询，并保留操作结果；静态编译或
stdio 协议客户端不能替代真实 UI 和注册 AI 工具证据。真实 AI 工具验收使用实际绑定该
消费者且暴露五工具的会话；本仓库 fixture 绑定不得替代。若分开执行协议/UI/AI，分别
冻结调用预算并保存证据，不无条件重复整套调用。

## 收口边界

不以本地分发成功宣称安装或现场验收成功，不以窄范围结果宣称整工程性能、长期稳定性、
freshness 或正式发布。watermark=not_observed 保持。所有失败和后续 attempt 分开记录。

本次授权的本地升级、12调用协议门槛、三项用户 UI 检查和目标 AI 新五工具真实注册
调用均已按各自范围完成。Unity 在 AI 收尾时保持开启，不为收口要求退出或重新 Index。

真实注册 AI 阶段已另行冻结12调用顺序、30秒单调用及300秒调用段预算，并准备完整响应
对照、首异常停止规则及前后只读保护脚本。具体交接卡保存在本任务忽略证据根的
`target-ai-acceptance-handoff.md`，基线为 `ai-preparation-a/baseline.json`。
当前仓库会话绑定 FixtureProject，未使用该会话发起目标工具调用；实际由目标消费者
工程中新会话核对五工具来源后执行。固定12调用全部符合，无重试、补调用或主动重连。
前10项完整载荷逐字段、基本类型及数组顺序与封存一致，structuredContent 与 text 一致；
后2项精确返回预期 freshness_required 和 invalid_cursor 拒绝。本次 cursor 用于续页和
改变 limit 的负控。前后17个保护文件、320个控制文件、配置与原 Unity/Service 身份
均与同一冻结基线一致。宿主未单独提供 loaded-config provenance 字段，来源证据为
目标 cwd、项目注册文件、实际会话工具目录及响应身份，不补造宿主元数据。

完整原始响应、参数/时序和结论位于本任务证据根 `registered-ai-a/`；主任务仅离线
复核已保存证据，结果为 `registered-ai-evidence-recheck.json`，无新增现场读取或调用。
调用段计时只用于确认预算，不作为性能指标。协议、UI、AI 分阶段验收不合并为一次
统一全量运行；本任务收口不代表 freshness、整工程覆盖/性能、长期稳定性或正式发布。
