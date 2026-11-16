# TASK-189 C：正式观察维护与 v4 freshness 执行卡

日期：2026-11-03。状态：`C_CORE_GENERATED_PASS`，核心实现与本卡记录的生成控制收口。
用户在B交付后要求继续，本卡落实[实施契约](../contracts/formal-base-observation-and-freshness-v1.md)，
仅授权范围内的源码实现、生成工程控制与直接回归修复；不安装/读取/修改真实消费者，
不调用真实MCP，不启动Unity，不提交/推送。已有dirty按本片字节基线保留。

## 交付与文件范围

根目录为 `Packages/com.rice.unity-resdb/`，S表示
`Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`。

|工作包|允许实现与直接依赖|
|---|---|
|观察与生产者|新增Editor/Watch/UnityResDBFormalObservationJournal.cs、UnityResDBFormalObservationCapture.cs、UnityResDBFormalObservationHeartbeat.cs及对应.meta；现有Watch ingress/postprocessor/capture必要接线；S/FormalBaseObservation*.cs；project-service csproj共享源码链接|
|发布与调度|S/IndexWorkerFormalBaseBuild.cs、ProductionProjectService.cs、ExternalControlAdapter.cs；新增正式维护策略/凭据接线文件；publisher仅必要的发布前挂点（能在worker完成则不改）|
|v4查询|S/FormalBaseQuery*.cs、FormalBasePage*、FormalResourceBaseQuerySession.cs、ExternalQueryPipeBroker.cs；Tools~/query-transport/ExternalQueryWireProtocol.cs|
|消费者|Tools~/resdb-mcp/src/UnityResDB.Sidecar/ExternalMcpBridge.cs及必要manager；Editor/Control/UnityResDBExternalQueryRunner.cs、UnityResDBProjectWindow.cs；必要Editor/Query直接依赖；Tests/Editor/ExternalQueryClientTests.cs|
|控制与记录|新增Task189观察/查询/消费者/实际worker控制；Program与Run-Contract-Tests直接selector/导出接线；ProjectBindingAdmissionContractTests.cs与CoverageExclusionContractTests.cs中正式capture直接回归；Sidecar必要测试接线；本卡/B契约必要细化、PROJECT_STATUS/ROADMAP|

实现不修改资源类型、数据库/coverage/active/manifest schema、默认profile和原五工具名/参数。
不迁移旧队列、不删除证据、不剪掉存活来源的unresolved引用。不扩大其他类型或做性能优化。
共享源在Editor与普通Service中使用同一canonical/字段规则，不维持两套协议解释。

## 调度与锁顺序

- Service现有owner lease为调度唯一所有者，现有coordinator及worker launcher限制一个worker。
- 主循环先处理显式控制，再观察pending；仅有同epoch有效基线才允许自动合并Full。
  新epoch/gap不能自动建基线；显式Full先捕获fence再scanner。
- 队列写者只拿queue lock；持久记录先写后提交head。心跳同锁快照，不把普通心跳当变化。
- fence/prepared短临界区使用queue lock；长时间scanner/parser/publisher不持有queue lock。
- publisher沿用writer lock，释放后才做应用确认；不在queue lock下获取publisher writer lock。
  Confirm在单Service发布所有权下读取/核对active，队列锁内再次核对关键绑定后写凭据和指针。
- query不获取publisher writer lock，不写任何控制文件；有界读取前后检查稳定身份/修订。
- worker通过job_id关联持久fence，不从构建完成时的head推断本次fence；precommit写prepared。
  没有新观察协议的原Full路径可照常发布，不能生成freshness应用凭据。

## DTO与错误门槛

新增producer/head/observation/fence/prepared/applied字段与v4 wrapper按B契约逐字段严格解析，
未知/重复字段、数字越界、非canonical、断链及错误绑定必须拒绝。新文件名、路径与大小
均限定到当前owned根。新的严格字段细化随实现记录在B契约或源码DTO，不用容错fallback。

freshness状态与reason组合固定；未验证字段为null。query只在A/B选定同G、producer在线、
同epoch无gap、有效基线/应用凭据且observed=applied时放行require_fresh。
v2/v3响应原样且固定拒绝fresh；v4未知版本不重连。数据错误/预算/cursor错误不被freshness
拒绝覆盖。静态coverage仍not_observed，UI明确分开实时证明与数据库字段。

## 验证与停止条件

1. 观察核心控制：新epoch/0基线、写入顺序、通知失败、捕获失败锁存、链/序号/上限、
   普通心跳续期/重复心跳不续期、重载/离线/gap以及错误绑定。
2. 生成源经实际普通worker构建：基线、合并变化、H后新事件、失败/取消旧代保持，
   active切换后未确认恢复、幂等确认与错误代拒绝；输入封存摘要与实际发布字节核对。
3. v4五操作/strict codec、A/B竞争、旧reader、跨页变化；v2/v3针对原契约回归。
4. bridge与Unity adapter生成响应控制；不把静态编译或fake pipe当真实消费者验收。

每个attempt独立RunId，保留首失败；普通worker单次最多60秒，控制外层最多300秒，
最多24次worker/控制运行，输出4096文件/256MiB。超预算准确停止，不自动扩大。
必要检查通过且直接问题关闭后停止扩测。普通构建与harness分别绑定源码快照。

证据根 `.codex-artifacts/task189-c-implementation-20261103/`；起始1127文件字节基线已保存。
最终报告各控制实际完成情况和未完成边界，C实现PASS不替代安装、现场、规模或性能验收。

## 核心交付结果

正式capture改用新journal，新增producer epoch、单调心跳、缺口/过期锁存及独立基线。
停用再启用建立新epoch并保留旧证据；gap恢复目前要求显式domain/Editor重载后再Full，
再次点击Full不会清除旧gap。旧import-queue-v2不双写、不迁移、不确认。

worker在发布前持久保存原始输入seal与prepared，应用确认重新验证实际published库、
manifest descriptor、scope、source/.meta和fence。Service已接同head失败抑制、合并Full及
内部任务60秒预算；观察在启动fence时失效只让本任务失败，沿原收尾释放所有权，
避免退出查询Service。发布后确认失败记录published_unconfirmed，已发布代不回滚。

v4统一原五操作，返回原data及独立freshness；查询A/B检查、严格解码、五工具和Unity
adapter已接线。原v2/v3及静态coverage职责保持，新协议不fallback、不触发构建或增强。

|证据|已完成范围|
|---|---|
|普通/验证构建|最终源码两图均零警告、零错误|
|观察核心|18项生成控制：双心跳、零水位基线要求、epoch、链、过期/暂停/损坏锁存、孤立观察拒绝|
|正式capture直接回归|6项既有定向控制，核对停用/启用新epoch、旧证据、范围过滤和原始移动对；旧v2专用控制未改|
|实际普通worker|5次独立执行、3个成功代；零水位发布基线、H后事件保留、未确认发布补确认/幂等、错误代拒绝、坏源/取消保持pending|
|真实store到v4|实际应用凭据支持一次v4 fresh get；静态coverage仍not_observed；fence竞态故障注入在worker前准确收敛|
|查询/codec/pipe|25项；五操作实际pipe，观察快照明确注入，含pending/offline/A-B变化和旧v2/v3拒绝及严格字段负控|
|Sidecar|固定14次生成SDK工具调用/8次假pipe；五操作完整wrapper、入参/坏响应/预期fresh拒绝，无真实MCP|
|Unity适配|65份Editor源以Unity 2022.3.47f1引用静态编译；4项惰性传输边界的NUnit断言；未启动Unity|
|离线开发自检|204个导出文件摘要、3个库与输入seal/源meta身份、原生版本5/正式版本1；474个构建输入及10锁文件保持|

不把不同快照、不同证据类别合并成一次全量运行PASS。最后一项是开发自检，不是独立审核。
具体RunId、摘要、原始响应及进程身份保留于忽略的C证据目录。

首个命令因传入外部ProjectRoot在预检拒绝，未创建运行；首个实际运行在跨范围移动
测试的旧目录断言失败，未启动worker。初始化本来会创建旧空观察目录，故定向修测试为
旧队列全文件路径/摘要保持且观察目录为空，新journal内容断言保持。后一次完整控制通过后，
开发自检发现启动fence的竞态，窄修任务收敛并增加负控，新attempt重新通过；旧证据保留。

## 尚未验收与下一阶段

本片没有运行完整常驻Service循环、真实Unity回调或真实进程崩溃恢复；“发布后恢复”控制
是跳过确认再调用实际恢复/确认函数，不等于杀进程现场。单Service自动合并、暂停/恢复、
正常退出和启动恢复的整条生命周期，还需下一片生成host控制。预算/上限有实现，未穷举
所有极值或发布故障窗口。已有A片故障证据仅属于其当时快照。

下一片先做有界生成host生命周期控制，再决定分发与现场卡；不因本片PASS直接安装或
在真实工程启动维护。当前现场仍是原TASK-188版本及其原有验收状态，本片没有刷新现场。

后续增量：[C2生成host生命周期](TASK-189-c2-generated-host-lifecycle-20261103.md)已通过
1个普通Service/5个普通worker/11次实际v4 pipe控制，验证单host自动合并、暂停/恢复、
失败head抑制、新epoch显式基线和正常退出。该增量有自己的源码快照，不替代本卡
既有控制，也不含重启、真实进程崩溃或真实Unity现场。
