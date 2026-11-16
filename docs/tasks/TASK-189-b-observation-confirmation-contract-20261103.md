# TASK-189 B：观察与应用确认契约准备

日期：2026-11-03。状态：`B_CONTRACT_PREPARED`，文档切片收口。
承接[A片](TASK-189-a-refresh-execution-card-20261103.md)的完整候选更新验证；
[实施契约](../contracts/formal-base-observation-and-freshness-v1.md)定义B的设计结果。
本片未修改产品代码、运行控制、读取真实工程、调用MCP或启动任何Unity/Service/worker。

## 源码核查与决策

以下路径均相对 `Packages/com.rice.unity-resdb/`。

|当前依据|核查结论|B决策|
|---|---|---|
|Editor/Control/UnityResDBEditorSessionPublisher.cs|1秒Poll，但同配置已发布后直接return；不是每秒写心跳。SessionId是静态初始化值|保留生命周期职责；新增capture专用epoch/心跳，不能把旧open文件当持续在线|
|Editor/Watch/UnityResDBImportQueueV2.cs|持久录入后通知是best effort；没有producer epoch|正式capture显式切新队列；持久观察不因通知失败失效|
|Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlProtocol.cs、ExternalControlAdapter.cs|旧Editor session含进程启动身份/SessionId/Sequence，校验配置及序号回退|复用身份核对思路，不据此推断回调连续性|
|同目录FullRebuildImportQueueV2.cs|旧head/observation/fence无生产者epoch；ObserveUpdateState可因无pending报告caught_up；ack要求特定outcome与active|新正式队列/凭据独立；新建0水位不能当fresh，不调用旧meta drain/ack|
|同目录FullRebuildIncrementalProduction.cs|旧intent支持已发布successor补outcome；payload属于meta coverage|沿用先发布后确认及幂等原则，不复用旧成功payload|
|同目录ProductionProjectService.cs|RunFormalAsync与旧watch/drain循环隔离|C接正式单Service调度，不把历史维护存在当已接线|
|同目录IndexWorkerFormalBaseBuild.cs|Full-only、完整候选/输入封存、并发1，active漂移检查及正式发布|增加外置fence/prepared绑定；保留现有完整候选和版本职责|
|同目录FormalBaseQueryDispatcher.cs、FormalBaseQueryService.cs、FormalBasePageQueryService.cs|当前正式require_fresh直接拒绝；status固定not_observed|当前行为保持；C通过v4一次接完整证明，不局部放开|
|同目录FormalBaseQueryCodec.cs；Tools~/query-transport/ExternalQueryWireProtocol.cs|v2/v3严格schema、操作/字段校验|新v4包装原payload，原v2/v3不变；五工具名不增加|
|Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/ResourceBaseStorageProfile.cs、ImmutableGenerationPublisher.cs|正式coverage要求not_observed，数据库与active/manifest不可变身份已有校验|实时证明外置，不升级数据库或暗改旧coverage|

历史 full-rebuild-import-queue-v2、incremental-reconcile 和query-response-envelope契约
只作为机制参考；不恢复旧图入口，不把AssetDatabase最终依赖delta覆盖到source-visible Facts。

## 核心处理方案

1. 新正式观察epoch、单调水位和回调连续性心跳，缺口锁存；离线/重载后显式Full建基线。
2. 构建前取H，合并小范围完整重建；发布验证、持久凭据、推进应用水位按顺序进行。
   H后的观察不随本次确认消失；发布后故障只能验证已发布代后补确认，不重建/重发布。
3. 静态coverage与实时证明分开；require_fresh只放行同epoch、同G且A/B稳定的追平结果。
4. v4统一五操作，结果包装原v1数据及独立证明；v2/v3和旧入口退出边界保留。

这些是实施选择，尚无对应运行证据。C需验证候选摘要可在active切换前持久绑定，且复制后
数据库与prepared一致；不能只在Service见到成功终态后补写一个没有输入依据的凭据。

## C 实施清单与验证矩阵

C先形成具体执行卡、锁顺序及新DTO逐字段规范/测试向量，再实施生成工程控制；
不能在本片文档状态下直接启动真实维护。建议按以下依赖顺序完成：

|工作包|主要文件/组件|最小验证|
|---|---|---|
|观察生产|新增正式观察契约/store/capture heartbeat；Editor Watch ingress与postprocessor直接依赖|持久顺序、锁/路径边界、epoch、0基线、捕获失败锁存、通知失败不丢事件|
|发布确认|正式worker handoff/summary、构建、publisher必要挂点；新增prepared/applied store|输入/输出摘要、H后积压、取消/失败旧代、切换后补确认、幂等及错误代拒绝|
|Service维护|RunFormalAsync及现有所有权/预算直接依赖|合并Full、单worker、显式基线、无界重试防止、关闭/重载/过期、Service重启在线重新确认|
|查询与协议|正式session/services/dispatcher/codec、共享wire与pipe admission|A/B稳定性、普通心跳可续期、generation/epoch/queue ABA、旧读者/分页、严格v4/原v2/v3|
|消费者适配|Sidecar五工具bridge/manager、Unity Query run/wire/window；保持工具目录及参数|完整原data保真、证明严格解码、未知版本不fallback、UI区分静态coverage与实时证明|

生成工程应使用实际普通worker和正式publisher/reader，不手写数据库行冒充维护。
故障注入分别绑定发布前、active切换后、凭据后/应用指针前；每个失败保留独立证据。
契约中的TTL/预算、序号/文件上限与来源语义须以控制证明；不延伸到整工程性能或长期运行。

本片仅做文档链接、范围和字节基线检查，不重复A片worker控制。
检查摘要、读取源码SHA256和前后文件基线保存在忽略的
`.codex-artifacts/task189-b-contract-20261103/`。该检查属于文档自检，不是freshness PASS。

下一阶段是C执行卡及生成工程实现。真实安装、输入变更、Index或现场自动维护不在本片内。

后续增量：[C核心执行卡](TASK-189-c-maintenance-execution-card-20261103.md)已完成所记录的
实现与生成控制，B原设计记录保留。完整Service循环与现场验收仍未完成。
