# TASK-186：封存 binding Animation Base→snapshot→query 执行卡

日期：2026-10-30。当前状态：`ANIMATION_BINDING_ORIGINAL_IDENTITY_DEV_WIRING_PASS`（第9节）；批准前冻结状态为 `SCOPE_READY / IMPLEMENTATION_AND_RUN_NOT_STARTED`。

本卡承接 Material 原始身份接线收口。第1～7节为批准前范围，第8节为批准后的运行前记录，第9节为实际结果；冻结原卡保存在attempt根的before目录。

## 1. 本片目标

使用 TASK-185 已封存的 binding-reference Animation，验证当前源码一次默认/候选对照后，原始资源身份及完整 payload 经真实 attempt、Base、候选 snapshot、发布副本、首次 query、关闭重开 query 保持一致。重开指同进程的新 session，不承诺新进程查询。

原始身份包括 GUID、test logical path、source hash、UUID epoch、strategy/base/enrichment 版本；项目身份包括 project/instance/config。预期须在调用前独立构造，不使用 candidate 或被测映射 helper 生成 oracle。

## 2. 固定输入与预期来源

- Asset：`.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/inputs/dadian_jiesuo1.anim`，1,133,130 bytes，SHA256=`fd8f6d71f642103e1c9ec892ab76535f12189e2d8e644c00bf3ceaaa6f0c107a`。
- Meta：上述路径追加 `.meta`，188 bytes，SHA256=`8eab7efefa67220e4338c7c438079a5e9d8f7fe4bbc38bc1543e68bee8bb4997`。
- GUID：`d09636aeb22868a4ca3b91036e03419f`；test logical path：`Assets/Task185/dadian_jiesuo1.anim`；class ID/type：74 / `AnimationClip`。
- 版本：`animation-base-v1` / `resdb-base-facts-v1` / `resdb-enrichment-facts-v1`。
- 原始来源路径仅作溯源：`Assets/GameResources/Art/Role/NPC/menpai/npc_heihuang/animation_lod1/dadian_jiesuo1.anim`，本片不回访 F:。
- 对照格式预期：`.codex-artifacts/task185-binding-animation-comparison/task185-comparison-20261029T065100Z/expected-input.json`，SHA256=`d04cc336999b6889b42f161ea54d537a5b44195df4589627424d9159435490f5`。
- 独立清点来源：admission 根下 `repair-inventory-20261029T041000Z/expected-input.json`，SHA256=`4f3f40ecac62d19872b56f1e4e66664bbeb1a4517ead6d26a910b48f29200113`。本轮已逐项确认两份 OrderedPaths 序列相同，共265条：Rotation88、Position88、Scale88、Float1。两文件格式不同，不要求整文件 hash 相同。

真实调用前复制并封存上述预期与本卡。准入数量固定为2 external Facts、268 diagnostics、270 occurrences、265 deferred paths；数量基线来自 TASK-185 既有证据，路径来自独立清点。逐条诊断仍以当前默认/候选对照及完整持久化往返验证，不提升为独立诊断真值。

## 3. 必须处理的 harness 差异

`Task186MaterialBaseSnapshotQuery.WireCandidate` 当前硬编码 Material 类型，`ToBaseIdentity` 固定 Material path；二者不得直接用于 Animation。

该 helper 还有 enqueue 全部消息后才释放 writer gate 的顺序。实际 writer 在 gate 后才读取 bounded queue，容量为128；Animation 仅 diagnostics+deferred 就有533条。因此直接复制此顺序会在放行前耗尽队列并等待。这是静态控制流结论，本轮没有实际触发死锁，也不说明当前小 Material 样本失败。

本片采用 Animation 专用 harness writer，使用现有默认即时启动（不传延迟 gate），保持固定128容量和既有 single writer / 事务机制。所有 PublishAsync 显式传 token，bridge、aggregator、publisher 共用本片 token。不得改为无界队列、按真实样本放大容量，或修改生产 Aggregator 生命周期。Material helper 保持原样，不将本片扩成共享框架重构。

Animation 专用映射必须使用本卡 test logical path、AnimationClip 类型及原 UUID epoch。Fact relation 使用既有 proof 契约枚举名，target state 保持既有契约表示；任何新映射差异首停后再讨论。

## 4. 修改范围

相对 `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`：

- 新增 `Task186AnimationBaseSnapshotQuery.cs`：真实入口、Animation identity 映射、即时 writer 接线及完整查询比对。
- 新增 `Task186AnimationWiringControls.cs`：下表三项生成控制及精确逐项报告。
- 修改 `Program.cs`：仅验证编译分支，增加 `focused-task186-animation-wiring-controls` 和 `focused-task186-animation-base-query` 两个 selector。

构建沿用现有 `Run-Contract-Tests.ps1` 的 `focused-task184-material-controls`：两图各构建一次并实际运行既有6项生成控制；从该次冻结 harness 运行两个新 selector，不扩展 runner 选择器矩阵。不修改 Material harness、TASK-185 comparison、Provider/Candidate/parser、Base schema、旧查询入口或生产路由。

可以新增本片 artifact 根下的计划、启动/只读复核脚本、备份、预期副本和证据；更新本卡、TASK-186、TASK-185、接线设计的相应记录。保留所有既有 dirty/untracked 文件，不提交/push/启动 Unity。

## 5. 生成控制：固定三项，先于真实调用

| ID | 输入与断言 |
| --- | --- |
| AW01 | 独立构造合法 Animation attempt/消息及预期，不读取真实副本。2 Facts、160 diagnostics、160 deferred fields，预期在写入前固定；单项 diagnostics 和 deferred 数量均超过128容量。走与真实入口同一个即时 writer helper，校验真实 terminal/proof、完整 snapshot、发布后首次及重开查询的全部字段与顺序，确认无丢失、无增强任务。逆序发送 Base ordinal payload，读取须恢复契约顺序；固定容量，不把输入规模当作性能测试。 |
| AW02 | 独立 expected identity 与实际映射逐字段比较，七项资源身份分别单字段漂移均拒绝，包含原 UUID 被 fixture epoch 替换；属于1项主控制/7个具名子项，不宣称7次真实调用。复用生成输入，不调用真实 Provider/Candidate。 |
| AW03 | 仅控制 fixture 使用独立 start gate 确定性填满128槽，使下一次 PublishAsync 等待后取消同一 token；等待操作和 writer 终止，token 匹配，关闭输出且无 active 发布。测试 gate 不进入真实 helper，不依赖时间猜测取消时机，不强杀外部进程。 |

固定 receipt：三项 ID 精确一致、passed=3、imported=0、pending=[]、first_failure=null；AW02七个子项逐条记录。每项失败均为本片首停，不在同次进程继续剩余控制。AW01 证明超过容量的总消息量能在有限时间内完整处理，不宣称观察到某个特定队列峰值或性能收益。

Infinity/-Infinity 集中支持保持既有实现；本片不改数值语法，也不扩展重跑全套 Animation 测试。

## 6. 新身份、RunId 与有界顺序

拟用 attempt 根：`.codex-artifacts/task186-animation-base-query/task186animationwiring20261030a/`。

- Build RunId：`task186animationwiringbuild20261030a`。
- Controls RunId：`task186animationwiringcontrols20261030a`。
- Real RunId：`task186animationwiringreal20261030a`。
- ProjectId：`task186-animation-project-20261030a`；InstanceId：`task186-animation-instance-20261030a`。
- BuildEpoch：`8afe9ad8-19cc-4ead-91ba-0720a7a91954`，本轮新生成，尚未传入任何 Provider。
- ConfigHash：实现前对本片规范化独立配置文件取SHA256，明确原始字节/文件并写入 execution-plan，不使用 fixture 零值或 candidate 输出。

执行顺序固定：备份和dirty清单→冻结实施计划及预期→实现停写→source manifest→一次两图 build及既有6项Material控制→新生成控制→一次真实 default→成功门后一次 candidate→真实 attempt/Base/snapshot/publish/query→停止写入→主会话限定只读复核。

真实入口要求与 RunId 完全相等的专用 admission 环境变量和 CreateNew invocation.marker，运行前验证 input/expectation/source/binary hash。使用 `ResourceBaseRunIdentity` 显式传入项目绑定和原 UUID；既有 fixture 默认绑定不改。数量与有序路径不从本次 candidate 推导。Provider、Base、result/descriptor、snapshot expected/result、first/reopened query 全链路 identity 原样相等。

build hard≤300秒；controls work≤90秒、hard≤120秒；real work≤570秒、hard≤600秒；进程 Working Set≤4096MiB。使用精确创建进程 handle，软取消后仅可终止本片自建进程。记录退出、输出闭合、取消/强杀与采样；没有额外 Provider 预热或后台重跑。

整个本片首个非预期失败立即停止后续阶段，保留失败现场，不修复、不重试、不自行换 RunId 继续。若失败发生在构建/生成控制，真实调用数必须为0。遇到已占用的拟用 RunId 先停，不覆盖证据。

## 7. 停写后只读复核及完成口径

绑定源文件清单与构建二进制 hash；输入前后seal；真实 default/candidate 各一次；完整 lifecycle/Fact proof；独立重算 snapshot logical hash；候选/发布文件hash与active；完整首次/重开payload，265路径的内容/顺序/ordinal；原始身份及项目绑定；没有增强任务。SQLite原生user_version=5、Base metadata/manifest/active=18601继续按已批准双层设计直接读取。

主会话在稳定快照后进行限定只读复核，不自动启动子agent；如发现问题，一次性返回用户，不边审边改。普通分支隔离只按实际源码/build证据报告；runner清理的普通输出不补写不存在的PE检查证据。

全部成功后才能记录 `ANIMATION_BINDING_ORIGINAL_IDENTITY_DEV_WIRING_PASS`，仅适用于这一封存样本和内部开发链路。此前 TASK-185/Material 历史PASS不导入本片，不宣称当前source统一32/32。

PPtrCurve external、事件对象非空引用继续 `DEFERRED_BY_USER / NOT_VALIDATED`。生产旧入口实际退出、正式wire/消费者、目标依赖、逐条诊断独立真值、增强执行、Unity/FullBuild、性能和发布验收均不由本片关闭。

## 8. 批准后的实施停写记录（2026-10-30）

用户“批准”后按本卡实施，尚未运行。备份、dirty清单、独立预期、配置原始字节及计划位于拟定attempt根；前一片440个源码绑定无漂移。仅新增两份Animation harness和修改Program验证分支；其他源码保持原样。三文件implementation-freeze已封存，下一步唯一build及6项既有Material控制，成功后才准入AW01～AW03和真实pair。

ConfigHash=`9f9cf855cbc414d3e2b0b335dbe79eaf6fabb16c63693a5fed76e69cda46bd13`，精确定义为config.json的UTF8字节（含末尾LF）SHA256。AW03遵循现有queue实现：等待Publish抛出的是queue与调用token链接后已取消的token，writer抛出原调用token；分别核对取消来源及writer精确token，不修改生产queue以强求两个token值相同。仅控制fixture用延迟gate，真实helper即时启动。运行结果后补，当前不记PASS。

## 9. 本片实际运行与限定只读复核

全部按冻结顺序一次成功，未触发首失败、零重试、历史结果导入0，无子agent。build=`task186animationwiringbuild20261030a`，Harness/Production两图各一次构建，零警告/零错误，既有生成Material控制6/6；runner整体50.135秒，cleanup=removed、persistent_environment=unchanged。

controls=`task186animationwiringcontrols20261030a`，AW01/AW02/AW03精确3/3、pending=[]、first_failure=null。AW01独立完整预期与snapshot/首次/重开query相等，2 Facts、160 diagnostics、160 deferred fields；AW02七项具名单字段漂移全部拒绝；AW03实际填满128槽、观察第129次Publish等待后取消一次，链接token和writer原token分别核对，等待和writer关闭、DB句柄释放且无发布。没有读取真实输入或调用Provider/Candidate。

real=`task186animationwiringreal20261030a`：default一次成功后candidate一次，`PASS / match`，2 Facts、268 diagnostics、270 occurrences、265条有序延期路径，executed=2、imported=0、pending=[]、historical_reference_used=false。原UUID `8afe9ad8-19cc-4ead-91ba-0720a7a91954`及七项原始资源身份贯通Provider/Base/result/descriptor/snapshot/first/reopened query；项目/实例/config绑定与事前计划一致。首次及关闭重开为同进程新session，全字段一致；无增强任务，输入前后seal匹配，没有目标依赖或F:扫描。

source snapshot=`7afb54b71b487fa8e35a4021c8e3f91f41a2e2852ceac5abbeb6181e8a1cc1e1`，Harness DLL=`ce49031c10628b9598aba9bc45c9fccd905edce1870bca6dc67985dbe7e96970`。停写后442个source/config绑定及binary清单漂移0；相较批准前440文件，仅Program增加两个验证selector及新增两份Animation文件，其余Material/Provider/parser/Candidate/schema/legacy/runner源码无改动。Program普通分支文本一致，两个新文件普通分支为空；两图build/输出验证通过，未额外执行普通PE元数据复核。

Fact proof独立重算=`77b15c836642802a1be2636cd1d13477f64b5a3aca24cc71bdabe73750c01f4e`；snapshot logical hash独立重算=`6d4877c86baad657796001405c56fd04deff21165d690f3d7889b8fe7c5a1a3d`；候选/发布副本DB均299,008 bytes，SHA256=`ed504acf27f2d6721cddf669d292c66856e728637e96a87e38b04ec7c056ae30`，匹配active/manifest。SQLite integrity=ok，原生user_version=5，Base/manifest/active=18601。

controls进程exit=0、0.906秒、9次活跃采样、Working Set峰值68,550,656 bytes；real进程exit=0、1.718秒、17次采样、峰值112,529,408 bytes。输出均关闭，没有取消/强杀；使用自建精确进程handle，没有操作外部进程。这些是预算和闭合证据，不作为性能结论。

主会话稳定快照后的限定只读复核无返修项，无独立Verifier。证据：[主只读复核与完整证据hash索引](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-animation-base-query/task186animationwiring20261030a/readonly-review.json)、[修改范围及版本复核](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-animation-base-query/task186animationwiring20261030a/readonly-scope-review.json)、[冻结计划](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-animation-base-query/task186animationwiring20261030a/execution-plan.json)、[build及既有Material控制](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186animationwiringbuild20261030a/result.json)。controls/real完整输出位置由本片各process-receipt绑定。

本片只关闭这一封存binding Animation内部开发接线及原始身份贯通；第7节的延期/未验收边界保持，不提升为统一32/32、生产或发布验收。未提交、push、部署或启动下一片。
