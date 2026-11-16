# TASK-186：正式消费者边界与旧查询退出梳理

日期：2026-10-30。最新状态：`DIAGNOSTIC_LOSSLESS_DEV_STORAGE_PASS / CONSUMER_CONTRACT_DRAFT_READY`。首批Material/Animation范围已确认，其余正式契约提案尚未冻结。

用户在 Animation 内部接线通过后要求继续。第1～6节保留当时只读梳理及修复前问题；随后用户同意诊断无损开发片，实施与生成输入验证结果见第7节。此前 Material / binding Animation 的5/18601证据及其范围保持原记录；正式消费者契约尚未冻结。

## 1. 当前源码中的调用链

| 调用方 | 当前读取路径 | 实际责任与退出影响 |
| --- | --- | --- |
| Unity Window Query tab | `UnityResDBProjectWindow` → `UnityResDBExternalQueryRunner` → named pipe → `ExternalQueryPipeBroker` → `ExternalProjectQueryManager` → `ExternalGenerationQuerySession` | 当前支持Search/Get/Dependencies/References；是现有旧图查询消费者，不能只归档session而遗留可点击的成功路径。 |
| Sidecar `mcp-bridge` | `ExternalMcpBridgeClient` → `ExternalQueryPipeClient` → 同一个Project Service broker/manager/session | 与Unity共享旧查询后端；bridge验证现有query_schema_version 1～3，不能直接接受TASK-186 Base DTO。 |
| Sidecar `mcp` | `ResDbQueryManager` → `ReadQuerySession` / consumer active | 是另一路旧consumer模式，不经过上述external manager；不能因external入口退役就宣称此路径已退出。 |
| TASK-186 Base | 验证selector → `ResourceBaseSnapshotPublisher.OpenActive` → `ResourceBaseQuerySession.GetBase` | 仅验证编译分支，未注册IPC操作、未进入正式host或上述两类MCP模式。 |

源码定位（均相对 `Packages/com.rice.unity-resdb/`）：

- `Editor/Control/UnityResDBProjectWindow.cs:1149` 创建旧batch，`:1156` 调用旧runner。
- `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs:276` / `:281` 创建旧manager/broker。
- 同目录 `ExternalProjectQueryManager.cs:121` 打开旧generation session。
- `Tools~/resdb-mcp/src/UnityResDB.Sidecar/ExternalMcpBridge.cs:89` 起为external pipe client；`:169` 起检查旧响应版本。
- 同目录 `Program.cs` 显式区分 `mcp` 与 `mcp-bridge`；`ResDbQueryManager.cs` 的 `ProjectResDbQueryBackend` 走独立consumer state。
- `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ResourceBaseQuerySession.cs` 整体受验证编译条件约束。

这是源码可达性清点，不代表当前外部机器/Unity/进程已运行这些路径。

## 2. Base与旧查询不能直接互换的边界

| 方面 | 当前Base验证能力 | 正式接入需要冻结的决定 |
| --- | --- | --- |
| 数据语义 | 单资源有序原始Facts、原字段及raw文本保真的diagnostics（18602生成输入验证见第7节）、延期描述及完整资源身份 | 首个正式能力建议只提供明确命名的Base单资源读取；旧Get返回资产元信息，图操作返回遍历结果，不能沿用旧名称静默改变语义。 |
| 发布来源 | 隔离schema、`scope_kind=isolated_validation`、watermark=`not_observed` | 正式producer何时写Base及发布、正式schema/覆盖职责必须先明确；不能把现有验证快照挂入正式active，或直接删除条件编译晋级。 |
| 项目身份 | 开发ProjectId/InstanceId为隔离字符串，资源保留真实UUID epoch | 现有wire要求ProjectId为小写UUIDv4、InstanceId/ConfigHash为64位小写hex；后续fixture要从正式身份规则独立构造，不能映射旧样本身份后回写历史证据。 |
| 完整性 | 本次清单内Complete，原始Fact目标仍`unresolved` | 不推出全工程依赖图完整、目标已解析或Fresh；新消费者不得将265条延期路径当已排队任务或已有增强输出。 |
| 协议 | 内部`GetBase(guid, expectedIdentity)`，返回固定generation | 冻结新请求/响应版本、错误及大小/取消界限；旧v1严格协议不能静默扩字段。消费者正常调用只提供GUID时，服务负责在选定generation内取得资源身份；可选expected身份只作前置条件，不让UI要求用户填写hash/epoch。 |

首个消费者建议复用现有external MCP bridge的服务通路，在明确的新Base协议上增加单资源读取；不另建长期CLI/第二套客户端。Unity端随后接入最小Base展示，旧图能力按退出计划禁用/退役。此处为方向建议，不固定新operation/tool命名，不授权生产接入。

## 3. 修复前发现的诊断保真差异（历史观察，修复见第7节）

设计原文要求`SourceDocument各字段`及诊断raw值。修复前18601实现存在有损映射：

- Provider `ReferenceDiagnostic` 的`SourceDocument`包含DocumentIndex/ClassId/Anchor/**Stripped**四项；Base存成`document[n]/object[class:anchor]`字符串，没有Stripped列。
- Provider的`RawGuid`、`RawFileId`、`RawSerializedType`均为可空字符串；Base分别存为可空long、long、int。Material/Animation `ToBaseDiagnostic`用TryParse转换，原字符串表示没有独立保存。
- 两份harness和持久化层可以一致地往返这份转换后的载荷；这不能检测转换之前已经丢失的字段/原文本。

位置：`ResourceBaseContracts.cs:82`起；Material harness的`ToBaseDiagnostic`；Animation harness `Task186AnimationBaseSnapshotQuery.cs:133`。Provider定义在`ReferenceNormalization.cs:17`起，正常izer通过`CreateDiagnostic`原样保留raw文本。

对上一片既有证据的只读观察：Animation有268条诊断，RawGuid非NULL数为0；第一条Provider RawFileId为字符串`"0"`，query中为数值`0`；Provider SourceDocument.Stripped=false，query只保留三个数字拼成的字符串。因此本轮观察到了表示转换，不宣称这份真实样本已经出现非空RawGuid或Stripped=true时的丢失。正常izer把有效非零GUID作为Fact输出，不能凭此编造常见“字母GUID诊断被丢弃”的实测结论。32位零GUID原文本、带正号/前导零的合法数字和Stripped=true差异适合由独立生成控制验证。

这一差异属于**正式原始诊断契约的前置决策项**，不是新增生产发布BLOCKER：本轮没有生产发布；原开发接线PASS继续限于映射后的Base载荷往返。原逐条诊断独立真值缺口未关闭。Raw字段保真与独立验证诊断是否应产生是两项不同承诺，修前者不自动证明后者。

推荐下一窄片先补诊断无损存储，再冻结正式消费者响应；避免把有损结构写成长期协议后增加迁移负担。

## 4. 开发库诊断无损存储的原计划

以下记录修复前提出的范围；后续已获用户同意，按精确执行卡实施，结果见第7节：

1. Base诊断保留Provider全部字段。SourceDocument显式保存DocumentIndex/ClassId/Anchor/Stripped；RawGuid/RawFileId/RawSerializedType保留可空文本。既有SourceDocument显示字符串可由字段生成，不能作为四字段事实源；解析后数字如确有消费者需要另设规范化字段，不覆盖raw。
2. 修改验证构建DTO、建表/写读、逻辑hash及两个harness映射，并增加独立生成控制。不得修改Provider解析/诊断产生规则，不顺便接wire/正式消费者。
3. 开发schema明确另增版本；共享SQLite原生user_version继续5。保持旧18601数据库/历史证据原样，新入口明确拒绝旧开发schema，不做兼容迁移或读取时补默认Stripped=false。具体新schema标识及允许文件必须在执行卡中统一冻结。
4. 独立生成预期至少覆盖NULL与非空raw、32位零GUID文本、合法正号/前导零/负值文本、Stripped true/false、字段顺序及关闭重开；同时验证只改raw文本或Stripped会改变logical hash、坏发布拒绝且原active不变。oracle从Provider字段独立定义，不能先调用被测映射生成expected再比较。
5. 先做生成控制，真实样本重跑只在后续另有确切必要时准入；当前不扩大真实扫描。生成控制通过不冒充独立语义真值或真实稀少样本覆盖。

上述原计划当时尚未冻结RunId、控制ID/项数、schema新值及修复文件列表；后续[执行卡](../tasks/TASK-186-diagnostic-lossless-execution-card-20261030.md)统一冻结，按首失败停止、稳定快照后主会话限定只读复核执行。没有启动Coder/Verifier子agent。

## 5. 旧入口退出里程碑

| 里程碑 | 具体关闭条件 | 旧路径处置 |
| --- | --- | --- |
| E0 当前梳理 | 外部调用链、mcp与mcp-bridge两种模式、能力差异和诊断差异列清 | 状态仍`DEPRECATED / EXIT_REQUIRED`，尚未修改任何入口。 |
| E1 冻结新契约 | 诊断保真决定、新Base最小读能力、生产身份/覆盖/发布来源和明确错误确定 | 新代码不新增旧协议适配器，不承诺旧图能力自动平移。 |
| E2 服务接入 | 正式producer/发布与新Base reader使用同一schema，服务有界取消/错误、禁止回退；生成闭环及普通构建证据成立 | 切换为Base模式时，旧operations在dispatch处明确返回retired/unsupported；不能返回成功空结果、读旧库或悄悄转旧图。具体public错误码随新契约冻结。 |
| E3 首个external消费者接入 | bridge接受新响应，真实project身份/单generation绑定，调用失败不启动建库或修复 | 同批退役external旧Get/Search/graph工具或明确拒绝；Unity旧按钮也要同步禁用并说明退出，避免悬空用户入口。不要求补齐旧能力才可退役。 |
| E4 清理归档 | 所有选择保留的调用点有明确新去向，其余都已拒绝；普通编译无旧session引用 | 归档/删除旧manager/session及专属测试/文档。Sidecar独立`mcp`模式如不采用新Base，明确退役该模式及独立consumer读链，不无条件保留两套长期查询。 |

E2～E4是待冻结计划，不能将本轮静态清点写为任何里程碑运行PASS。归档只处理源码和文档，不删除用户数据库、配置、快照或证据，不停止外部服务。

## 6. 原只读梳理产物和限制

原只读梳理只交付本文件、TASK-186状态索引及只读观察回执，未改实现/运行。随后第7节完成诊断无损开发片；剩余顺序：**新Base最小消费者契约及正式producer/发布边界 → external消费者接入并退役旧入口 → 清理归档**。

不要求为旧查询写迁移层；不启动增强执行器、不补两个稀少真实样本、不宣布性能收益或生产验收。原Material/Animation样本hash与开发PASS原样保留，未重新解析真实输入。原只读梳理没有源码变更、构建或新控制；后续片只有第7节列明的开发改动与生成验证，Provider调用、Unity/FullBuild、commit/push/部署均未执行。

## 7. 用户授权后的诊断无损开发片结果

状态=`DIAGNOSTIC_LOSSLESS_DEV_STORAGE_PASS`，仅关闭字段/原文本的开发存储保真。Base显式保存DocumentIndex/ClassId/Anchor/Stripped，三项raw为nullable string/可空TEXT，两个harness映射不再数值化；Provider诊断产生规则不变。共享SQLite原生5、Base18602，六项开发schema统一dev-v2；旧18601读取/发布及旧active明确拒绝，不迁移或补默认值。legacy拒绝v1/v2只在验证构建，生产退出仍为E1～E4待办。

唯一build=`task186diagnosticlosslessbuild20261030a`：两图零警告/零错误、Material生成控制6/6。唯一controls=`task186diagnosticlosslesscontrols20261030a`：DG01～DG04精确4/4，两个生成资源共8条诊断完整往返，七个候选单字段篡改、两个发布副本篡改、六项版本/旧入口拒绝分别通过；合法G1及旧fixture/源hash不变。Provider解析调用及真实样本读取0，零重试/历史结果导入。

source=`ffc101659c9df05343d579ba187e08a310f8b8f7d4a4c353fdfada048bf4f387`，443文件及binary无漂移；主会话停写后限定只读复核通过，独立检查数据库原文/类型、完整payload、Fact proof及logical/file hash，无独立子agent。详细证据见[执行卡](../tasks/TASK-186-diagnostic-lossless-execution-card-20261030.md)和[只读报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-diagnostic-lossless/task186diagnosticlossless20261030a/readonly-review.json)。

旧5/18601真实Material/Animation证据仍仅证明当时映射载荷的内部接线，不自动升级为真实新schema PASS。独立判断Provider每条诊断是否应产生的语义真值仍延期。下一片需冻结最小正式消费者响应、生产身份/覆盖/发布来源、取消与大小限制及旧入口明确退出；本片未实现生产接入或宣布E2～E4完成。

## 8. 首批类型确认及正式契约草案

用户选择“先限定Material / Animation，按类型声明覆盖范围”，已写入[最小正式消费者契约草案](task186-minimal-base-consumer-contract-draft-20261030.md)。已确认的是首批类型和显式覆盖范围，其余具体schema/operation/wire及生产接入安排为待确认提案。E1尚未整体冻结，E2～E4未执行。

草案建议：首个consumer沿用mcp-bridge/pipe，GUID单资源读取；由显式Full Rebuild产生正式Base，不把开发库挂入生产；响应明确generation、两类型/资源根/清单范围与未观测水位，原始诊断及完整数组保真，超限明确拒绝。生产reader按资源读取，不能照搬开发全snapshot装载。旧v1、旧图操作、独立mcp及旧增量/publisher的退役与新链路切换成套安排，不新增长期兼容模式。

按C1存储核心、C2producer/服务生成闭环、C3consumer及退役准备、C4另准入实际切换/归档分片。本轮仅设计文档/源码只读核对，443个实施源码保持不变，无构建、新测试、Provider/真实资源/服务/Unity调用或生产切换。

## 9. C1待执行卡边界

[C1具体执行卡](../tasks/TASK-186-c1-formal-base-storage-execution-card-20261030.md)已准备，待确认普通构建共用核心及正式schema后实施。仅存储/发布/内部reader、生成输入及普通binary验证；不接正式生产来源，不切换旧入口。正式与开发profile互拒、覆盖声明/空清单、单资源读取及有界取消是本片明确目标，尚无实施或运行证据。C2～C4和E1整体协议冻结仍待后续确认。
