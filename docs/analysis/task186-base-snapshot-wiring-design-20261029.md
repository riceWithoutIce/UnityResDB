# TASK-186 第一阶段接线设计与执行卡

日期：2026-10-29。最新状态（2026-10-30）：`DIAGNOSTIC_LOSSLESS_DEV_STORAGE_PASS / CONSUMER_CONTRACT_DRAFT_READY`。第一阶段分组证据见第51节，封存Material/Animation内部接线见第53/55节；第57节补齐开发诊断字段保真，当前原生5/Base18602。第58节为首批Material/Animation的正式消费者契约草案，尚未实施。历史5/18601真实证据不改写为新schema PASS，不宣称统一当前源码32/32或生产验收。

上位范围见 [TASK-186](../tasks/TASK-186-snapshot-query-design-preparation.md)。初始对齐时用户同意第一阶段执行卡，随后要求旧查询入口尽量归档或return、降低维护成本，因此收窄其责任。第2节版本表已同步当前18602；下方早期提案、停止及历史结果保留当时状态，最新结论以对应结果节和第58节为准。

## 1. 已确认的源码事实

| 连接点 | 当前事实 | 对本阶段的影响 |
| --- | --- | --- |
| `UnityYamlResourceStrategies.cs` | 身份包含 ResourceGuid、SourceHash、BuildEpoch、StrategyVersion、BaseSchemaVersion、EnrichmentSchemaVersion | 六项逐项比较，不能只比 GUID/hash |
| `UnityYamlBaseResultAdapter.cs` | 结果有状态、Reason、身份、Facts、延期描述、CanCommit、EnrichmentJobCreated；Diagnostics 需从同次调用另行携带 | 存储输入需明确绑定 BaseResult、逐条诊断及同一生命周期，不能只接一个 DTO 就宣称信息齐全 |
| 同上 | 成功适配器使用 `resource-specific detailed semantics` 通用占位描述 | 本阶段不把占位词当作可验证的具体延期字段；生成输入明确提供有序字段路径 |
| `AggregatorDatabase.cs` | 现有 v5/v6/v7 保存引用、来源证据、资产完整性及诊断数量；没有策略身份、epoch、逐条诊断或延期路径 | 新增内容必须进入明确的新 schema 分支及逻辑 hash，不能套用旧 schema 成功结论 |
| 同上 | 已有图及 evidence 排序不保证还原 Provider 输入 occurrence 顺序；部分旧覆盖模式允许大型 YAML 延期例外 | 保留原始 Base 有序事实；Base 完整性不继承旧覆盖例外 |
| `SingleWriterFactAggregator.cs` | 单写入器分派生命周期、批次、终结和统计 | 新元数据经同一写入器进入同一事务边界，校验后不另开连接补写 |
| `ImmutableGenerationPublisher.cs` | 候选复检、数据库复制/校验、generation 目录提交及 active 指针原子切换；严格控制文档 schema | 复用整个发布链；显式支持开发 schema，不能只改 SQL 或直接写 pointer |
| `ExternalGenerationQuerySession.cs` / wire | 旧入口仍由现有查询backend调用；Open内未知coverage默认映射v1，当前外围发布校验限制可达schema | 新Base走独立内部入口；旧入口遇到开发schema直接拒绝，不做适配迁移 |

以上路径均位于 `Packages/com.rice.unity-resdb/Tools~/` 对应 POC 的 `src` 中。没有对生产接入、真实输入覆盖或性能作推断。

## 2. 存储及身份归属

复用 SQLite、现有单写入器和 immutable publisher。仅在 `RESDB_PROVIDER_VALIDATION_HARNESS` 下允许以下开发分支；普通构建不包含新入口、不接受开发库或开发控制文档。不是生产 v8 迁移，也不引入新存储后端。

| 标识 | 当前开发值（诊断保真修复见第57节） |
| --- | --- |
| SQLite application_id | 沿用 `0x52534442`，同时严格验证下面所有 schema 标识 |
| 共享 SQLite 原生 user_version | `5`，保留现有聚合器存储格式；不据此判断Base协议支持 |
| Base schema_version | `18602`，任务局部开发协议版本，写入Base快照头、manifest及active；旧18601拒绝，不迁移 |
| staging schema | `task186-resource-base-dev-v2` |
| coverage schema | `task186-resource-scope-dev-v2` |
| 既有图 Fact schema | 沿用 `normalized-reference-v2`，不冒充 Provider 原始 Fact schema |
| Base payload schema | `task186-base-payload-dev-v2`，写入库元数据及逻辑 hash |
| active / manifest schema | `task186-active-generation-dev-v2` / `task186-generation-manifest-dev-v2` |
| 内部 Base 查询 schema | `task186-base-query-dev-v2`，不注册 IPC operation |

控制文档复用现有 generation/database/schema/status/hash/bytes 字段集合，严格检查开发 schema 对应关系。Project、epoch、覆盖清单等放在数据库内，由逻辑 hash 和完整 DB hash 保护；不另写身份 sidecar 作为发布依据。

| 身份/范围 | 归属与比较 |
| --- | --- |
| ProjectId / InstanceId / ConfigHash | 使用生成的隔离身份，保存在快照头；打开查询时与调用方预期比较，不冒用 ZT 或正式工程身份 |
| `scope_kind=isolated_validation` | 快照头的强制值；只承诺本次清单内的资源，不宣称工程依赖覆盖完整 |
| BuildEpoch | 快照头及清单内全部资源一致；保留完整 UUIDv4，逐资源六项身份仍全部落盘 |
| generation | publisher 的不可变目录及 manifest/pointer 身份；通过校验链绑定库内容，不写成资源 BuildEpoch |
| SourceHash / source evidence | 前者是资源身份；后者保留现有来源类型、digest、长度。生成输入标注 generated，绝不伪造原工程读取证据 |
| source watermark | 本阶段没有真实工程观测值，明确 `not_observed`；不由 epoch/generation 推导 Fresh 或 Current |
| 预期覆盖清单 | 写结果前冻结 GUID、逻辑路径和完整六项身份，非空、GUID/path 唯一；只有全清单满足 Base 门槛才可发布 |

拟增加如下表；字段使用显式类型、NULL、CHECK/唯一键及关联检查，具体 SQL 由实现交付。整套表与现有资产/attempt/图投影同库持久化。

| 表 | 必须保留的数据与约束 |
| --- | --- |
| `resource_base_snapshot` | 单行：payload schema、隔离项目身份、scope_kind、BuildEpoch、watermark状态、预期资源数 |
| `resource_base_expected` | GUID主键、唯一逻辑路径、六项身份；写结果后禁止扩充或替换 |
| `resource_base_results` | 关联 expected、asset、唯一完成 attempt；完整实际身份、Status、Reason、CanCommit、EnrichmentJobCreated、事实/诊断/延期数量、descriptor是否存在及其完整身份 |
| `resource_base_facts` | `(resource_guid, ordinal)` 主键；原始 Provider Fact 的全部字段、来源文档/位置及原始 TargetState；重复引用不去重，ordinal连续 |
| `resource_base_diagnostics` | `(resource_guid, ordinal)` 主键；Code、Relation、SourcePath、DocumentIndex/ClassId/Anchor/Stripped四字段、FieldPath、可空行列，以及可空TEXT的RawGuid/RawFileId/RawSerializedType；保留原文、NULL与顺序 |
| `resource_base_deferred_fields` | `(resource_guid, ordinal)` 主键及逐资源路径唯一约束；保留原始字段路径、连续顺序；不存在descriptor与存在但空列表分开表示 |

准入同时核对：状态必须 Complete、CanCommit=true、EnrichmentJobCreated=false、身份匹配、生命周期唯一且成功结束、批次顺序及终结计数匹配、逐Fact与同一批次展平结果相等、诊断数与同次终结证据一致、descriptor身份及路径合法。通用占位延期描述拒绝进入本开发快照。空延期列表合法，不推出已增强或存在执行器。

失败输入及观察事实可保留在无效候选和运行证据中，不能进入已发布 Base 查询。预期缺失、重复、额外资源和任何失败结果均使整个候选不满足 `valid_complete`。不自动裁剪清单或只发布成功子集。

原始 Base 表是此查询的事实来源。现有 `reference_evidence` / `reference_edges` 继续作为聚合、目标解析后的图投影；两者责任不同，不能用图的排序或解析后TargetState回填原始 Base。转换关系及数量在终结校验时核对。

双层版本职责经用户于2026-10-30明确确认：保留共享库布局，不新增attached子库，不将共享主库原生版本改为18601。SQLite原生版本服务于既有聚合器存储校验，Base版本及开发schema服务于Base载荷/发布/查询准入，两者必须分别解释。Base逻辑hash覆盖其快照版本，发布DB全文件hash覆盖实际SQLite文件；普通构建拒绝开发输入的边界不变。早期要求原生18601及“attached库待办”由本决定取代，历史记录不改写为曾已完成原生18601。当前 `ResourceBaseSchema.UserVersion` 常量仍表示Base元数据版本，不是共享库PRAGMA读数。

## 3. hash、发布和失败边界

开发分支的 `ComputeLogicalContentSha256` 复用现有类型/长度分帧方法。明确加入开发schema、快照头、expected、results和上述三类有序明细；逐表加域标识、显式列顺序，资源按GUID、明细按ordinal确定排序。不得仅把新表存在与否加入hash，也不得依赖SQL默认行序或字符串拼接。旧v5/v6/v7分支的hash算法不变。

发布前复检同时重算覆盖、生命周期关联、数量/顺序约束和逻辑hash。`AggregatorRunResult.Summary` 与库检查结果匹配后，仍走已有 DB 全文件 SHA256/bytes、复制后重检、manifest校验、目录提交、指针切换链。

`RequireValidatedMetadata`、Inspect/InspectSummary/ValidatePublishedForQuery、publisher候选/复制/已发布复检以及 `GenerationControlDocument.Validate/Parse/WithSchema/HasSameContent` 均须审视开发分支。不能出现“写入支持新库、复检当旧库”或“控制文档接受、查询未校验内容”的半接通状态。

成功顺序：

1. 冻结隔离身份及expected清单，生成DTO、同源诊断和生命周期输入；不调用真实Provider解析。
2. 单写入器创建开发候选；同一输入流写入原始Base和现有图投影，终结校验后关闭写连接。
3. 重开候选检查完整性并计算逻辑hash，只有 `valid_complete` 进入publisher。
4. publisher持锁复制至新generation，关闭/重开复检内容和完整DB hash，生成并校验manifest，再提交目录。
5. 原子替换隔离根 `active-generation.json`。这是新查询可见性的唯一切换点。
6. 内部查询通过active→manifest→数据库完整校验链打开只读固定视图，再返回Base及generation。

失败顺序：候选/覆盖失败不进入发布；复制失败、目录提交前失败、目录已提交但pointer未切换、pointer临时文件已写但未替换，都保留原active内容及旧generation可读性。已提交但未激活的目录可作为运行证据保留；不视为Published、不自动重试激活。不在本阶段增加GC或清理服务。

Published由成功选择并验证的generation推导，不在pointer切换前把资源状态持久化为Published。取消测试限定在pointer提交前；已完成原子切换不追溯宣称“取消回滚成功”。

## 4. 内部基础查询

拟增加 harness-only `ResourceBaseQuerySession`：

- `OpenActive(isolatedRoot, expectedSnapshotIdentity)`：唯一打开入口；不提供任意DB/candidate路径入口。校验失败返回明确错误，不回退候选或静默挑选其他代。
- `GetBase(resourceGuid, expectedResourceIdentity)`：只读本session固定generation；返回查询schema、scope、generation、六项身份、Base状态/Reason及有序Facts/Diagnostics/延期描述。
- 无active返回 `base_unavailable`；发布范围外GUID返回 `resource_not_in_scope`；预期身份任一项漂移返回 `resource_identity_mismatch`。坏库/hash/schema单独报告验证失败，不能变成成功空数组。
- 合法Complete零引用返回成功及 `Facts=[]`，同时保留真实诊断和延期描述；不与基础失败混淆。
- G1 session保持G1；G2激活后新建session得到G2。已打开视图不重读pointer，不跨generation拼结果；Dispose只关闭自己的连接。控制运行期间保留所有被打开的generation，不新增租约/分页/GC服务。

freshness本阶段返回未观测，不由Base Complete或延期数量推出。无增强任务、无真实增强状态，现有 `ExternalGenerationQuerySession` 及严格v1 IPC envelope不扩展；旧查询入口即使在harness构建中也拒绝此开发schema。

### 旧入口收口：直接拒绝，不增加兼容层

依用户最新方向，旧入口停止承担新Base的能力建设。不增加新旧结果转换、旧cursor适配、双路读取或自动fallback；调用新快照必须使用新内部入口。

源码核查确认 `ExternalProjectQueryManager.cs` 的现有backend仍调用 `ExternalGenerationQuerySession.Open`，因此本阶段采用最小收口：在旧Open入口、打开数据库前，识别本开发schema并立即返回明确的不支持错误。现有方法返回非空session，使用可由现有调用方处理的 `InvalidDataException` 表达拒绝；不返回null、空Facts或虚假成功，不改方法签名或wire。

这一拒绝分支仅在harness构建中存在；普通构建仍由既有schema校验拒绝开发库。新schema可达旧入口后的拒绝为必要边界，不代表给旧入口新增Base支持。

旧入口标记为 `DEPRECATED / EXIT_REQUIRED`，只作为现有调用的临时过渡，不因“仍有调用”而无条件保留。不新增消费者、不扩展能力，不保留两套长期兼容实现。本阶段不展开调用链迁移，但必须在第一阶段交付的后续清单中保留退出项；进入正式查询接线前冻结其处置，不以“以后再考虑”结案。

退出分两步验收：

1. 在正式查询接线设计时，逐项清点现有backend、工具及测试对旧入口的依赖，明确替代或弃用；新Base的GetBase不自动等价于旧search/dependencies/references等全部能力。对仍需短期保留的调用写明理由及其退出里程碑，不扩大兼容承诺。
2. 对应调用已切换或明确弃用后，关闭旧路由并返回明确的退役错误，随后移除旧入口及专属测试/适配代码，历史实现由版本历史或归档文档追溯。以旧路由不可再进入、无默认fallback、无活跃消费者依赖作为退出证据；必要的退役提示可保留，旧查询实现不能因此继续常驻。

退出项在完成以上证据前保持OPEN；单纯记录“暂留”或直接return不等于整个旧入口已经退役。原快照仍可用与G1/G2固定读视图属于新发布机制的必要保证，不因此取消。

L01的旧查询响应基线对比取消；只保留共享数据库逻辑hash的窄回归，以及旧入口对开发快照的明确拒绝，减少与新Base无关的维护工作。

## 5. Infinity 相邻前置证据

已核对到两处计数不同步，当前不能直接把现有launcher运行视为可交付证据：

1. `AnimationShellContractTests.cs` 的实际列表为A01～A16共16组、48个命名子控制/入口调用；`ExpectedCaseCount=17`，注释仍为32/58。应仅将报告常量/注释对齐16/48，不改变fixture、比较器或候选实现。
2. `scripts/Run-Contract-Tests.ps1` 的 `focused-animation-shell` Export块仍期待A01～A15、43次及16组，manifest也写43。应只更新这一块为A01～A16、48次、16组，保留逐行、raw、identity、hash、零pending、唯一子控制及Export校验。不能直接跳过Export，或只放宽成“大于等于”。

拟先完成此窄修正，再以新RunId完整执行一次既有 `focused-animation-shell`：48次入口调用（2 legacy、46 candidate），5个A16控制包含在其中，不另补跑；入口计数不等于成功解析次数。A16精确验证 `Infinity`、`-Infinity`、普通有限数通过，`infinity`、`NaN`拒绝。异常/首次差分/Export失败立即停止，后续TASK-186控制不启动。

这是拟授权的修正与运行项，本轮未实施。历史真实Animation对照PASS、编译成功和旧seal保持原记录，不改写为新增A16已通过。

## 6. 允许实现的文件范围

下表以 `Packages/com.rice.unity-resdb/Tools~/` 为根。现有dirty/untracked内容先封存源文件清单/hash，仅修改本卡限定段落；不回滚他人改动。

| 文件 | 限定修改 |
| --- | --- |
| `fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorDatabase.cs` | harness开发schema选择、检查及hash分派钩子，旧分支保持一致 |
| 同目录新增 `AggregatorDatabase.ResourceBase.cs` | 整文件条件编译：开发DDL、写入、终结和检查/hash实现 |
| 同目录新增 `ResourceBaseContracts.cs` | 条件编译：隔离scope、输入结果/诊断、写入消息；不扩大生产Provider协议 |
| 同目录 `SingleWriterFactAggregator.cs` | 条件编译的开发配置、消息分派、工作计数/事务及终结钩子 |
| 同目录 `ImmutableGenerationPublisher.cs` | 条件编译的开发schema/control匹配和完整复检接通；仍复用现有发布操作 |
| `project-service-poc/src/UnityResDB.ProjectService.Poc/` 新增 `ResourceBaseQuerySession.cs`、`Task186BaseSnapshotContractTests.cs` | 整文件条件编译的内部读入口及生成控制 |
| 同目录 `Program.cs` | 只在现有harness块新增 `focused-task186-base-snapshot` selector |
| 同目录 `ExternalGenerationQuerySession.cs` | 收口方案补充：仅harness下在Open入口立即拒绝开发schema；不实现新Base映射、旧分页或消费者迁移 |
| 同目录 `AnimationShellContractTests.cs` | 仅上节16/48报告元数据修正 |
| `project-service-poc/scripts/Run-Contract-Tests.ps1` | 仅上节Animation Export块计数和A16标识更新 |
| 同scripts目录新增 `Run-Task186-BaseSnapshot.ps1` | 专用有界launcher，独立构建/运行/证据根；不扩展大型旧launcher的所有selector列表 |
| 本设计、TASK-186及implementation-sequence文档 | 记录最终实现、控制结果与未执行边界 |

新增消息优先放在开发contracts文件；不需要修改生产 `AggregatorContracts.cs`。若实现证明上述范围缺少必要接点，先记录具体差异并对齐，不自行扩展Provider、parser、normalizer、旧wire、生产数据库迁移或默认路由。

## 7. 验证控制清单

TASK-186主清单固定32个控制ID；一个ID可包含事前列出的落盘/检查/查询断言，不把ID数量当作Provider调用数。生成清单/输入/预期不得从被测输出反推。每例独立子目录，负控的预期拒绝是通过条件；非预期失败首个即停。

| ID | 必须观察的行为 |
| --- | --- |
| B01 | 完整候选但未发布时，active查询明确不可用 |
| B02 | 多资源发布，关闭/重开后完整身份及全部有序Facts/Diagnostics/延期描述逐字段相等；含同目标重复事实 |
| B03 | Complete零引用是成功，仍保留诊断/descriptor信息，不冒充无数据失败 |
| B04 | expected清单缺一资源，拒绝完整候选/发布 |
| B05 | expected重复GUID或路径，拒绝建候选 |
| B06 | 清单外资源，拒绝写入/发布 |
| B07 | Unsupported结果，拒绝发布，观察事实不变成Published |
| B08 | Incomplete结果，同上 |
| B09 | Invalid结果，同上 |
| B10 | Complete但CanCommit=false，拒绝发布 |
| I01 | ResourceGuid单项漂移，写入拒绝；对已发布资源用错误预期身份查询也明确拒绝 |
| I02 | SourceHash单项漂移，同上 |
| I03 | BuildEpoch单项漂移，同上 |
| I04 | StrategyVersion单项漂移，同上 |
| I05 | BaseSchemaVersion单项漂移，同上 |
| I06 | EnrichmentSchemaVersion单项漂移，同上 |
| I07 | descriptor身份漂移及通用占位描述分别拒绝；正常空descriptor路径列表可往返 |
| I08 | Fact/lifecycle/result不一致、诊断数量不匹配、重复终结、EnrichmentJobCreated=true分别拒绝；每子控制从正常输入只改一项 |
| H01 | 合法候选封存后改变资源策略身份：重算logical hash变化，旧summary发布被拒绝 |
| H02 | 合法候选封存后只改诊断内容：同上 |
| H03 | 合法候选封存后只改延期路径：同上 |
| H04 | 合法候选封存后交换两条不同Fact的ordinal：同上；已发布库副本篡改也被打开校验拒绝 |
| P01 | `AfterCandidateCopy`注入故障，active字节不变，旧代可重开查询 |
| P02 | `BeforeGenerationCommit`注入故障，同上 |
| P03 | `AfterGenerationCommit`注入故障，同上；孤立新目录不被查询选用 |
| P04 | `AfterActivePointerTempWrite`注入故障，同上 |
| Q01 | 保持G1读视图发布G2：旧session始终G1，新session读G2，不混合资源结果 |
| Q02 | 关闭全部连接，以新进程重开active得到G2；错误隔离项目身份拒绝打开，scope外GUID明确拒绝 |
| Q03 | 尝试把candidate路径当成active根打开被拒绝；坏manifest/hash不静默回退 |
| L01 | 生成既有v5基线库，与实现前同fixture相比逻辑hash一致；旧查询入口对开发库在打开数据库前明确拒绝。取消旧查询响应兼容基线 |
| L02 | 独立普通构建拒绝开发schema/control，且不包含新selector/类型；harness与普通构建产物、obj完全隔离 |
| C01 | pointer提交前取消，原active字节不变，旧视图及关闭后重开可读 |

H组只修改本次生成库/副本，不触碰封存历史证据或运行中的真实数据库。L01仅保留共享存储逻辑hash基线，在源码实现前采集一次，不执行旧查询兼容套件；若发现既有基线自身失败，记录并停止，不把它修进本任务。L02使用独立普通构建进程的拒绝回执/元数据检查，不以源码文本搜索代替。

## 8. 根目录、预算和停止规则

每次正式验证使用唯一 `task186-base-snapshot-<UTC>-<nonce>` RunId；根为仓库外同级 `G:\RiceProgram\UnityResDB-clean.codex-artifacts\<RunId>\`，已有路径即拒绝。不复用TASK-182/184/185的构建或运行根，不覆盖旧artifact/seal。

子目录固定区分 `preflight-baseline`、`harness-build`、`production-build`、`infinity-controls`、`base-controls`、`evidence`。每例publisher根放在自己的control目录，active仅指向该例generation；不会写FixtureProject或正式服务的active。

构建输出覆盖已核实的五个变量：`PROJECT_SERVICE_ARTIFACTS_ROOT`、`FACT_AGGREGATOR_ARTIFACTS_ROOT`、`UNITY_YAML_PROVIDER_ARTIFACTS_ROOT`、`STABLE_READER_ARTIFACTS_ROOT`、`PARSER_SELECTION_ARTIFACTS_ROOT`，按harness/production及项目分别隔离；采用已锁定依赖restore，不改lock、不升级依赖。运行只使用本RunId构建产物，冻结入口DLL及依赖hash。

| 阶段 | 拟冻结上限与记账 |
| --- | --- |
| 实现前共享存储基线准备及首次采集 | 总900秒，入口一次；仅生成v5库及逻辑hash，不运行旧查询兼容套件；失败停，不改基线或补跑 |
| 当前源码正式构建准备 | harness/production各至多一次，总900秒；记录退出码、参数、source/dependency/binary hash；失败不接测试 |
| Infinity完整生成控制 | 进程一次、最长180秒、48次入口上限、16组/48行、imported=0、pending=0；单独Export并封存 |
| TASK-186主验证 | 一个协调入口、32个控制ID各一次，最长300秒；Q02及L02子进程在清单中预先声明，每控制最多一个、禁止递归/补跑 |
| 小型生成数据 | 每候选最多4资源、32 Facts、64 Diagnostics、32延期路径；逻辑输入总计最多1MiB，单DB最多32MiB，运行生成数据/证据总计最多256MiB（构建产物另计） |
| 运行进程 | 单进程工作集上限1GiB，采样间隔不大于1秒；记录峰值为观测值，不当作严格分配上界或性能结论 |

开发调试可使用独立development根；每次尝试仍须独立标记输入/预算、保留失败，不把调试成功导入正式结果。正式RunId冻结后不更改代码/输入/预期、不重试、不延长时间或扩大覆盖；未执行项记pending，不能输出全PASS。

launcher仅跟踪自己启动的PID、启动时间、可执行路径/子进程归属。达到预算只停止本次所有权已确认的运行进程；不按名称杀进程，不触碰Unity/外部服务。依次保存plan、输入/源码/build清单、逐控制expected/actual、首差分、发布前后pointer与manifest/hash、退出码/预算观测、pending及最终证据manifest。

实现完成先稳定停写，主会话按冻结卡只读核查；使用独立Coder/Verifier子agent仍需用户按现有规则批准。本卡不自动授权派发，不直接向其他开发任务追加工作。证据分开报告：构建、Infinity/Export、32项落盘发布查询、普通构建隔离；真实资源接线、Unity、FullBuild、正式消费者兼容和性能均未执行。

## 9. 本次交付及下一步边界

本卡完成D1具体接线准备。实施建议顺序为：确认执行卡 → 保存既有基线 → 计数/Export窄修正及新增开发接线 → 固定源码与新RunId → 有界验证 → 稳定停写及只读复核。

用户已同意隔离实现与控制；旧入口范围遗漏已补成直接拒绝的收口方案，当前处于用户要求的边界对齐。生产迁移、真实输入运行或增强开发仍需各自准入。当前没有实现、构建、测试或隔离发布结果。

## 10. 首次基线准备停止记录（2026-10-29）

用户完成旧入口退出边界对齐后授权继续。已保存555个源码/配置/文档文件的path、SHA256和长度及git状态，随后首次基线构建准备失败，按第8节首失败停止，零重试。当前状态以本节为准，前文“尚无构建行为”为较早设计阶段记录。

运行根：`G:\RiceProgram\UnityResDB-clean.codex-artifacts\task186-base-snapshot-20261029T080850Z-673ffaff\`。

| 项目 | 实际结果 |
| --- | --- |
| 命令 | `dotnet build Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/UnityResDB.ProjectService.Poc.csproj -c Release -p:ResDBValidationHarness=true -p:RestoreLockedMode=true --nologo -v minimal` |
| 构建准备 | exit=1，41.175秒；未产出可用基线 |
| NU1004 | Provider.Harness锁文件含net10.0/win-x64；该引用项目此次未获得运行时标识，locked restore拒绝 |
| NU1900 | nuget.org漏洞数据服务索引不可达，WarningsAsErrors使该警告成为错误 |
| 源码复核 | 与运行前555文件清单相比漂移0；未修改实现或lock文件 |
| 未执行 | v5基线采集、实现、Infinity生成控制/Export、32项Base控制、普通构建隔离和只读复核 |
| 证据 | `preflight-baseline/build.log`及`evidence/result.json`；build.log SHA256=`ef6bcf644c06924ea27426282b57ecf5aa3f79b7cb85bfdf5293c2fc529cfa4c` |

本次准备错误属于启动方案：共享存储基线只需要aggregator，实际选择了更大的ProjectService harness构建图，而且没有采用仓库现有restore/build分离及显式win-x64参数。不能据此认定Base接线代码失败；接线尚未实施。

### 下一次仅基线准备的具体提案（未执行）

另起唯一RunId和独立输出根，900秒总预算，locked restore一次、成功后build一次、成功后v5生成基线采集一次。任何步骤失败即停，无重试。不沿用失败obj、不改变锁文件、不改项目依赖或生产配置。

构建范围收窄为 `fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/UnityResDB.FactAggregator.Poc.csproj`，`ResDBValidationHarness=false`。restore显式 `--runtime win-x64 --locked-mode --disable-parallel`，使用现有NuGet.config及已封存的win-x64 Provider锁文件路径，graph输出根逐项隔离；随后build使用 `--runtime win-x64 --no-restore --disable-build-servers -maxcpucount:1 -p:UseSharedCompilation=false`。仅该次准备进程设置 `-p:NuGetAudit=false`，避免把联网漏洞查询混入存储基线；不修改仓库审计配置、不关闭编译警告或任何正确性比较。

当前仅记录这一提案，未执行修正命令。原执行卡规定失败后不得同RunId补跑，下一次基线准备需重新准入；后续实现及验证范围保持已授权内容，不因此重新请求全部阶段授权。

## 11. 重新准入的基线准备通过（2026-10-29）

用户同意“用新RunId，仅重新执行这次基线准备”。本次按第10节收窄方案完成，不覆盖前次失败记录。最新状态以本节为准；本次没有修改实现或开始Infinity/主控制运行。

运行根：`G:\RiceProgram\UnityResDB-clean.codex-artifacts\task186-baseline-20261029T083203Z-5e051053\`。

| 项目 | 实际证据 |
| --- | --- |
| 范围 | 普通aggregator图，`ResDBValidationHarness=false`；显式win-x64，输出/obj在新运行根，使用已有Provider win-x64锁文件 |
| restore / build / collection | 各一次，均exit=0；locked restore成功，build零警告/零错误；零重试 |
| 总预算 | 实际11.501秒，预算900秒；监测的三个进程峰值均小于1GiB |
| 生成fixture | 固定2个structured资源、2次成功终结；一个资源有2条同目标不同字段引用，另一个资源0引用；无源文件/真实Provider解析/旧查询兼容套件 |
| 持久化复核 | 数据库关闭后通过现有Inspect重开；v5 / valid_complete，assets=2、completed_attempts=2、evidence=2、edges=1、provisional=0、integrity=ok |
| DB规模 | 65536字节；输入身份/哈希为明确标注的生成fixture，不能解释为真实资源来源证明 |
| 逻辑hash | `2ae7c877da1e1d443ea1ca020c75c67ce1aa64230a4798d955ca6f6f079dea52`，关闭前后相同；用作后续L01同fixture窄回归的比较值 |
| DB文件hash | `0a0dc03bbf82dfb7af1915192c94cafd2f249157153d2beeb08ca2410401e7d5`；文件hash仅标识本次artifact，不作为未来等价库字节必须一致的承诺 |
| 源码/配置 | 运行前后545项 `.cs/.csproj/.props/.targets/.json/.ps1/.config` 文件hash漂移0，包含依赖锁文件；文档交付更新在检查完成后进行 |
| 封存 | `evidence/plan.json`、`source-before.json`、`build-manifest.json`、`result.json`、`evidence-manifest.json`；`preflight-baseline/`下保留collector源码/启动脚本、三步stdout/stderr、snapshot.json及baseline.sqlite。16个证据文件hash复查无变化 |

collector只调用现有AggregatorDatabase构造、身份/attempt/Fact批次写入、ValidateAndSnapshot和Inspect，不调用整个既有contract suite。采集脚本和生成输入在首次调用前写入plan并封存hash，后续L01必须复用同fixture而不是从新输出反推预期。

本次PASS仅关闭共享存储基线准备缺口。第一阶段源码实现、Infinity的48入口及Export、32项Base发布查询控制、普通构建隔离和稳定停写后只读复核仍未执行。第一阶段实现授权及旧入口退出责任保持原确认，不重复请求整个阶段授权。

## 12. 实现偏离及恢复记录（2026-10-29）

在基线通过后，主会话继续了既有授权的实现，但没有遵守本卡冻结方案：创建独立的Base store/publisher，而不是复用现有单写入器、AggregatorDatabase和ImmutableGenerationPublisher；缩减了身份/Provider payload/lifecycle输入；新增文件也超出限定清单。随后在Infinity前置尚未运行时执行了六项草稿检查，并在准备/运行失败后继续构建和运行。上述行为不能按“换RunId”视为符合首失败停止规则。

这属于执行偏离，不作为设计需求变更，不将草稿实现或运行结果纳入正式验收。已停止后续构建/测试；原第11节基线及其证据清单完整保留并复核无变化。

### 已恢复的工作区

- 自行新增的ResourceBaseContracts、ResourceBaseSnapshotStore、ResourceBaseSnapshotPublisher、ResourceBaseQuerySession、Task186BaseSnapshotContractTests五文件已先封存后从源码撤下；不影响用户既有dirty/untracked文件。
- Program中本次新增的TASK-186 selector已撤下；与基线采集前Program hash相同。
- 保留既有授权范围内的三文件窄改：AnimationShellContractTests报告常量/注释16/48，Run-Contract-Tests中Animation Export的16/48精确清单，ExternalGenerationQuerySession中harness-only开发schema拒绝。拒绝检查已移至打开数据库前。
- 对基线源码清单545项重查，只有上述三文件改变；PowerShell脚本语法检查错误0。这不是当前C#构建或控制PASS。

### 证据分类

| 记录 | 实际状态及限制 |
| --- | --- |
| 基线 `task186-baseline-20261029T083203Z-5e051053` | PASS_BASELINE_ONLY，第11节证据不变 |
| 基线根下额外 `build/phase1-project` | 错用no-restore导致NETSDK1004，未写入原基线封存证据；保留现场 |
| `task186-impl-20261029T084503Z-1bbef47e` | 启动脚本引用空log根变量报错，无可用构建证据 |
| `task186-impl-20261029T084532Z-01dc52d9` | 缺Provider锁文件参数，locked restore NU1004，未构建 |
| `task186-impl-20261029T084621Z-2e62601d` | 三份build日志仅对应后被撤下的草稿；不是恢复后当前源码构建回执 |
| 草稿 `task186-base-controls-20261029T0848Z` | SQLite ORDER BY列号越界失败；运行终端输出可在会话追溯，未单独捕获stdout日志 |
| 草稿 `task186-base-controls-20261029T0853Z` | 输出6项PASS，但只有子集断言、没有固定G1读视图或新进程重开；不能计作冻结控制通过 |
| Infinity及Export | 调用0，未执行 |
| TASK-186正式主控制 | 可接受结果0/32，全部pending；不从草稿6项导入 |
| 恢复后的源码 | 三项窄改尚未重新编译/运行，不能沿用草稿构建结果 |

草稿封存在 `G:\RiceProgram\UnityResDB-clean.codex-artifacts\task186-impl-20261029T084621Z-2e62601d\abandoned-draft\`；同根 `evidence/recovery-record.json` 及 `recovery-manifest.json` 记录偏离、尝试、撤回内容和pending。草稿包括未按计划实现的行序hash、独立发布及不完整检查等缺陷，不能恢复为正确性或性能oracle。

后续恢复执行只能沿本卡原定复用方案；首次失控尝试不能补成正式RunId。旧入口退出项仍为OPEN，生产路由、Unity、FullBuild和真实源目录均未触及。

## 13. Infinity 前置目录准备停止（2026-10-29）

用户授权继续后，主会话只读复核了执行卡、545项基线源码及既有launcher，并检查固定10份锁文件的39项去重依赖。依赖的本地NuGet metadata contentHash与锁定值匹配；该值与签名nupkg文件的SHA512不是同一种hash，后者未用于替代锁定contentHash。

本次新根为 `G:\RiceProgram\UnityResDB-clean.codex-artifacts\task186-base-snapshot-20261029T091255Z-db513b91\`。公共 `Initialize-ValidationWorkspaceRoot` 成功创建owned root和公共目录，随后准备命令重复创建已存在的 `evidence`，`New-Item` 报错。按第8节首失败停止，没有改命令补跑、换RunId重试或继续Base实现。

| 项目 | 本次状态 |
| --- | --- |
| 失败归属 | 隔离目录准备脚本错误，不是解析器、Infinity或Base实现测试失败 |
| 已完成 | owned root及空目录；失败后源码hash/git状态和结果封存 |
| 未启动 | 依赖复制、restore、harness/普通构建、Infinity入口/Export、Base控制 |
| 当前源码 | 与成功基线相比仍仅第12节三项窄改；本次未改应用源码 |
| 正式证据 | 成功基线证据16项复核无漂移；Infinity调用0；Base可接受结果仍0/32 |
| 准备修正提案 | 本次根内 `evidence/Prepare-NextInfinityAttempt.ps1`；不重复创建公共evidence，并核对公共helper的实际`-Path`参数；仅完成PowerShell语法检查，未执行 |
| 停止证据 | 本次根内 `evidence/result.json`、`source-after-failure.json`、`git-status-after-failure.txt`及`evidence-manifest.json` |

下一次尝试需按首失败停止约定重新准入，仅针对新的有界Infinity准备/构建/48控制及Export，不重新请求整个第一阶段实现授权。仍拟采用原launcher `focused-animation-shell`，新根和新RunId、harness/普通图各一次locked restore与build；只在该次子进程设置NuGetAudit=false，不改仓库配置或比较器。原launcher总时限设180秒，严格小于准备900秒加运行180秒的冻结总预算；单进程观测工作集1GiB，失败即停、零重试。尚无本次源码编译或控制PASS。

## 14. Infinity 功能与 Export 通过，清理/观测失败停止（2026-10-29）

用户同意第13节的新一次有界验证。修正准备脚本成功，运行根为 `G:\RiceProgram\UnityResDB-clean.codex-artifacts\task186-base-snapshot-20261029T091837Z-67dea5b2\`。未修改应用源码或原launcher；以原 `focused-animation-shell` selector调用一次。准备时仅复制39项精确锁定依赖的本地缓存，记录每文件hash；NuGetAudit=false仅设置在子进程环境。

| 证据类 | 实际结果 |
| --- | --- |
| 独立构建 | harness与普通Sidecar图各一次locked restore、一次build，四步exit=0；耗时依次124.653、18.148、1.645、15.903秒；SDK探测均10.0.300，持久环境未变化 |
| Infinity功能 | 16组、48入口，2 legacy/46 candidate，全部逐行通过；imported=0、pending为空。A16的Infinity、-Infinity、有限数为Complete，小写infinity及NaN为Unsupported，均符合预期 |
| Export | 原launcher逐行/raw/身份/输入hash/构建hash校验完成，`semantic-detail-manifest.json` validated=true；50文件hash只读复核无漂移 |
| 构建绑定 | 外层已复制的harness入口DLL及普通Sidecar入口exe，SHA256分别为`5cdd765cf317a36bc51729462038bfb9074c6339c7215290ebfbb81ad231597f`、`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`，与detail中的构建身份相等 |
| 原launcher记录 | 功能status=success，164098毫秒；但cleanup_outcome=preserved，删除Microsoft.Extensions.Options.dll时报告文件占用，最终进程exit=1 |
| 外层观测 | 复制构建文件与launcher删除目录并发；随后复制方遇到已删除schema文件而停止。文件占用最可能来自并发复制，但未采集句柄归因，不能宣称已证明占用进程 |
| 预算/采样 | 外层166.111秒，观测单进程峰值803221504字节，小于1GiB；最大采样间隔1319毫秒，未满足不大于1秒要求，不能标记完整预算观测PASS |
| 停止及源码 | 首次异常后无补跑、无Base实现；545源码hash无漂移，原基线16证据无漂移；仅本次专属Windows Job内进程受监控，结束后已观察PID及启动时间匹配的存活进程为0 |
| TASK-186主控制 | 仍为0/32，全部pending；不将Infinity功能通过记作Base接线通过 |

证据保存在本次根的 `evidence/readonly-review.json`、`evidence/result.json`、`evidence/build-manifest.json`、`evidence/evidence-manifest.json`、`infinity-controls/runner.*.log`，原launcher明细位于 `evidence/project-service/<RunId>/`。保留已部分清理的runs现场，不再次删除或恢复文件，不修改原launcher的success/cleanup双重记录。外层STOPPED不能覆盖已完成的逐控制与Export事实，逐控制PASS也不能覆盖运行清理失败。

建议用户处置：保留本次48控制及Export作为功能PASS，整体运行保留清理STOPPED和采样WARNING，不为清理问题重复解析控制。在后续已授权的专用Base launcher中，采用测试启动前同步封存构建产物及hash、进程采样独立于文件IO、清理期间不复制其目录。当前按第8节首失败停止，等待用户处置这次停止后再恢复Base实现；并非重新请求整个第一阶段授权。未触及Unity、FullBuild、真实源目录或生产active。

## 15. 接线开发核查（2026-10-29）

在继续 Base 开发时先修复了三处可运行性问题：

1. `ResourceBaseSnapshotStore` 明确实现 `IDisposable`；聚合器挂接开发表使用可写连接，发布/查询仍使用只读连接。
2. 开发 coverage selector 在 `AggregatorDatabase` 进入既有 schema DDL 前归一化为 v1 分支，避免落入 v2 元数据约束。
3. `Complete` 先提交 `valid_complete` 状态再计算逻辑 hash；重开时校验快照状态、逐表内容 hash、manifest 与数据库文件 hash。publisher 复检复制库后才写 generation/active 指针，并拒绝 generation 路径穿越。

验证为开发态单资源 smoke：独立 store 完成、发布、active 重开和 `GetBase` 查询均通过；聚合器开发 schema 建表挂接及同一 `BeginWriterBatch` 下的 Base expected/result 写入也通过。harness 与普通 ProjectService 重建均为 0 warning / 0 error。证据脚本保存在同级 `task186-base-smoke-20261029T104000Z` artifact 根。\n\n当前仍未满足完整冻结交付：开发 schema 尚未接入 `user_version=18601`，publisher 尚未复用完整 `ImmutableGenerationPublisher` 控制注入链；TASK-186 的 H/P/Q/L/C 及正式 32 控制仍为 pending。本节证据不构成 Base 完成或生产接线通过。


## 16. Base 终结接入核查（2026-10-29）

Base 候选终结已接入 `SingleWriterFactAggregator.RunWorkerAsync` 的候选终结阶段。顺序为：所有 attempt 关闭、candidate catalog 完成等既有前置条件通过后，Base store 先在共享 writer connection 上执行 `Complete`；随后进入既有 `AggregatorDatabase.ValidateCandidate`。这是因为既有候选校验会关闭写连接并切换到只读检查，Base sealing 必须发生在该关闭动作之前。只有 Base sealing 与既有候选校验都成功，才向 `candidateValidationObserver` 报告成功。

本次验证：

- harness ProjectService rebuild：0 warning / 0 error。
- production ProjectService rebuild：0 warning / 0 error。
- 聚合器真实生命周期 smoke（Base expected/result → CandidateCatalogCompleted → CompleteAsync → 关闭/重开读取）：`AGGREGATOR_BASE_LIFECYCLE_PASS`。
- 既有独立发布查询 smoke：`SMOKE_PASS`。
- 同 writer transaction 写入 smoke：`ATTACH_TRANSACTION_PASS`。

本次仍未启动正式 TASK-186 32 项控制、publisher 故障注入、Unity、FullBuild 或真实资源输入。`user_version=18601`、完整 `ImmutableGenerationPublisher` 复用及 H/P/Q/L/C 继续保持 pending。

## 17. Base schema 版本核查（2026-10-29）

共享聚合器数据库的 SQLite `PRAGMA user_version` 必须保持既有 v5；将主库直接改为 18601 会使 `AggregatorDatabase.RequireValidatedMetadata` 把同一候选拒绝为未知 schema。因此本轮没有伪造主库 `user_version=18601`，而是在 Base 快照自己的 `resource_base_snapshot.schema_version` 中落盘 `18601`，并将该字段纳入逻辑 hash、重开校验、generation manifest 和 active pointer 校验。独立 Base 数据库与共享聚合器数据库都使用同一 Base schema 版本值；主库既有 v5 校验保持不变。

harness/production rebuild 均为 0 warning / 0 error；独立发布、同 writer transaction 和聚合器生命周期 smoke 全部通过。若冻结要求必须观察 SQLite 原生 `PRAGMA user_version=18601`，下一步需要把 Base payload 放入同一 connection 下的 attached SQLite 子库，再单独验证 attached 库的原生 user_version；这属于存储布局调整，当前未擅自实施。

## 18. Base publisher staging 接线（2026-10-29）

Base publisher 已补齐与既有 immutable 发布语义一致的 staging 流程：候选复制到唯一 staging 目录并关闭/重开复检，写入 manifest 后支持 `AfterCandidateCopy`、`BeforeGenerationCommit`、`AfterGenerationCommit` 和 `AfterActivePointerTempWrite` 四个故障点；generation 目录通过 rename 提交，active pointer 通过临时文件替换。注入失败时旧 active 不被改写，未提交 staging 或已提交但未激活的目录保留为证据；普通异常清理未提交 staging。

本次仅完成 Base publisher 的隔离开发接线，尚未把它改造成 `ImmutableGenerationPublisher` 的统一泛型入口，也未运行 P01～P04 正式控制。独立 publisher smoke `PUBLISHER_STAGING_SMOKE_PASS`，harness/production rebuild 均为 0 warning / 0 error。原生主库 `PRAGMA user_version=18601` 仍不直接设置，Base 版本以快照元数据和 manifest 校验承载。

## 19. Base publisher 统一接线（2026-10-29）

`ResourceBaseSnapshotPublisher` 现在委托 `ImmutableGenerationPublisher.PublishBase`，共享既有 publisher 的 owned root、writer lock、durable copy、staging 目录、generation 提交和 active pointer 故障注入接口。现有外部 v1/v2/v3 发布入口未改变。Base 仍使用自己的 manifest/active schema 和 `schema_version=18601`，由 Base query session 做对应复检。

验证结果：

- harness rebuild：0 warning / 0 error。
- production rebuild：0 warning / 0 error。
- Base publisher staging smoke：`PUBLISHER_STAGING_SMOKE_PASS`。
- Base aggregator lifecycle smoke：`AGGREGATOR_BASE_LIFECYCLE_PASS`。

这只是统一发布执行链的开发态接线；P01～P04 仍需用正式控制清单验证，不能把 smoke 结果写成故障注入 PASS。原生 attached SQLite `PRAGMA user_version=18601` 仍未实施，主库 v5 兼容边界保持不变。

## 20. P01～P04 publisher 故障控制通过（2026-10-29）

用户授权后使用唯一 RunId `task186publisher20261029` 运行专用 selector `focused-task186-base-publisher-faults`。本次只覆盖 P01～P04，首个非预期失败即停止；没有重试、没有启动 Unity/FullBuild/真实资源或生产 active。

| 控制 | 注入点 | 断言结果 |
| --- | --- | --- |
| P01 | `AfterCandidateCopy` | 注入异常被捕获；旧 active=`g1`；旧 generation 仍可 `OpenActive`/`GetBase`；未提交的 staging 保留 |
| P02 | `BeforeGenerationCommit` | 注入异常被捕获；旧 active=`g1`；旧 generation 查询仍成功；未提交的 staging 保留 |
| P03 | `AfterGenerationCommit` | 注入异常被捕获；旧 active=`g1`；旧 generation 查询仍成功；`g2` generation 已存在但未激活 |
| P04 | `AfterActivePointerTempWrite` | 注入异常被捕获；旧 active=`g1`；旧 generation 查询仍成功；`g2` 已提交且 active 临时文件保留 |

正式结果为 `task186-base-publisher-controls-v1`，`total=4`、`passed=4`、`pending=0`。运行器证据为 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186publisher20261029/result.json) 与 [task186-base-publisher-control-manifest.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186publisher20261029/task186-base-publisher-control-manifest.json)；本次运行 `status=success`，耗时 43.760 秒，harness/production graph 均 0 warning / 0 error，源码快照 SHA256 为 `4fa89e96c92f15d22a5e89f0e99bd66a68428cf12c9ac48a3ee3f4b91b2bd3dc`。

本节只关闭 publisher P01～P04 故障控制缺口。其余 H/Q/L/C 控制、真实输入、Unity、FullBuild、正式消费者兼容和性能验收仍保持各自边界；Base 自有 `schema_version=18601` 的 attached SQLite 原生 `user_version` 方案仍未实施。

## 21. H01～H04 sealed candidate hash controls 通过（2026-10-29）

首次正式尝试使用 RunId `task186hash20261029`，在 H04 fixture 写入阶段首个非预期失败并停止：`resource_base_facts` 表有 19 列，而 `AddFact` INSERT 缺少 `$x` 对应的第 19 个值。没有沿用该 RunId 重试，也没有把失败计入控制结果。

经用户重新授权，仅修复 `ResourceBaseContracts.cs` 的 `AddFact` 列绑定，未改变 H 控制语义或其他发布/查询逻辑。新 RunId `task186hash20261029b` 使用专用 selector `focused-task186-base-hash-controls` 正式运行：

| 控制 | 封存后变更 | 结果 |
| --- | --- | --- |
| H01 | resource strategy identity | 逻辑 hash 改变；发布被 `resource_base_logical_hash_invalid` 拒绝；无 active/generation 副作用 |
| H02 | diagnostic content | 同上 |
| H03 | deferred field path | 同上 |
| H04 | 两条 Fact 的 ordinal 交换 | 同上 |

正式结果为 `task186-base-hash-control-export-v1`，`control_count=4`、`passed=4`、`pending=0`。证据为 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186hash20261029b/result.json) 与 [task186-base-hash-control-manifest.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186hash20261029b/task186-base-hash-control-manifest.json)；运行 `status=success`，耗时 38.760 秒，源码快照 SHA256 为 `70912bc0d3c05c08f2bf6e2c0ebf6e7775edb60645074eea2798ae270676e949`，harness/production graph 均 0 warning / 0 error。

至此 H01～H04 与 P01～P04 已分别通过。Q01～Q03、L01～L02、C01 仍保持 pending；真实输入、Unity、FullBuild、正式消费者兼容、性能和 attached SQLite 原生 `user_version=18601` 仍未纳入本轮。

## 22. Q 组首次运行在 Q02 观测异常处停止（2026-10-30）

用户继续指示后补充 Q01～Q03 生成控制及 harness 入口。本轮只修改 `Task186BaseSnapshotContractTests.cs`、`Program.cs` 和 `Run-Contract-Tests.ps1` 的测试接线，没有修改 Base query/store/publisher 实现。fixture 每候选 2 资源，包含非空 Fact 来源与 meta 信息、Diagnostics 和延期字段；G1/G2 使用不同 source hash 与 payload。

专用 selector `focused-task186-base-query-controls`，RunId `task186query20261030a`，总时限 300 秒；Q02 仅一个子进程，30 秒时限、100ms 采样、工作集观测阈值 1GiB。逐项计划和增量报告直接导出到 evidence，保留源码与 harness/production build hash 绑定。

| 项目 | 本次实际结果 |
| --- | --- |
| Harness / production 构建 | 各一次 restore/build，均 0 warning / 0 error；不等于 L02 普通构建隔离控制通过 |
| Q01 | PASS：保留 G1 session 发布 G2，两资源的完整身份、Facts、Diagnostics、延期字段逐字段一致；旧 session 仍返回 G1，新 session 返回 G2；用 G2 身份查询 G1 明确拒绝 |
| Q02 | STOPPED / NOT_VALIDATED：子进程启动后，父进程 `WorkingSet64` 采样抛 `InvalidOperationException`，不能推断跨进程查询成功或失败 |
| Q03 | NOT_RUN / pending；按首个非预期失败停止 |
| 整体运行 | `status=failure`，exit=1，97.635秒；cleanup=removed、persistent environment=unchanged；零修复补跑 |
| 源码身份 | `21cc19afa9fc6045b7edf480a2b0706879786e1f4ccf083c6454295caea5c0a5` |

堆栈定位在 `QueryReopenInChild` 的 `Process.get_WorkingSet64()`：`WaitForExit(100)` 返回未退出后，子进程可能在实际采样前退出。当前观测代码未处理这一窗口，属于新增测试观测缺陷；没有查询差分证据，不能把它归为 Base query 失败。运行根已由既有 runner 清理，Q02 子进程独立回执未单独导出，不能补称它已完成。

证据为 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186query20261030a/result.json)、[逐项报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186query20261030a/task186-base/task186-base-query-controls.json) 和同目录 `query-plan.json`。报告为 `passed=1`、pending=`Q02,Q03`，无全组 PASS 或 export validated manifest。

下一次窄修复提案：只在进程已确认退出时结束内存采样，继续严格核对退出码、PID 和子进程查询回执；其他采样异常继续抛出。将子进程 stdout/stderr/回执先导出，再清理工作目录。以新 RunId 只执行 Q02/Q03，不重跑已通过 Q01、不修改其预期、不把旧结果导入新报告；该修复与重新运行尚未执行，按第8节首失败停止约定等待本次重新准入。L01/L02/C01、Unity、FullBuild、真实资源和生产路由均未启动。

## 23. Q02/Q03 重新准入通过（2026-10-30）

用户同意第22节提案后，仅在 Q02 测试观测中处理已确认退出的进程采样窗口：`WorkingSet64` 抛 `InvalidOperationException` 且 `HasExited=true` 时结束采样，仍校验实际退出码、PID 与子进程查询回执。其他异常不转换为成功；观测异常时仅停止该 `Process` 实例对应的自有子进程。stdout、stderr、查询回执及进程观测信息在工作目录清理前导出，runner 对回执与 Q02 明细绑定复核，并为六份明细证据计算 hash。

新增 `focused-task186-base-query-remaining` 入口明确只选择 Q02/Q03，fixture、预期和查询实现不变。正式 RunId `task186query20261030b`，结果为 `total=2 / passed=2 / imported=0 / pending=[] / first_failure=null`，没有执行或导入 Q01。

| 项目 | 本次实际结果 |
| --- | --- |
| Q02 | PASS：所有候选/查询连接关闭后，一个新进程重开 active G2，两资源身份及完整 Facts/Diagnostics/延期字段与独立生成预期逐字段相等；错误 project、instance、config 均明确拒绝，scope 外 GUID 明确拒绝 |
| Q02 子进程 | 父 PID=55236，子 PID=66056，exit=0；回执身份匹配，stdout/stderr 为空；313ms、2个内存样本、观测峰值49225728B，无预算超限 |
| Q03 | PASS：候选 sqlite 文件不能作为 active 根；候选目录无 active；独立篡改 G2 manifest、数据库内容分别触发 `resource_base_manifest_invalid`、`resource_base_active_hash_invalid`；active 字节及 G1 内容未变化，G1 直接重开仍匹配；不回退返回 G1 |
| 构建 | Harness/production graph 各一次 restore/build，均零警告/零错误；不代替 L02 的普通构建隔离运行证据 |
| 整体运行 | `status=success`，exit=0，66.051秒；cleanup=removed、persistent environment=unchanged；本次零重试 |
| 源码身份 | `bd0073c441668ea3d50e7bc33c52d17222e5e0f891fdcae9a42c301298eafea0` |

证据为 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186query20261030b/result.json)、[export manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186query20261030b/task186-base-query-control-manifest.json) 及其列出的六份文件。逐项报告 SHA256=`493a2e1393ac1ca78b6924825140fb5c0274d99c640bb51e70691913b94a04c1`；export `validated=true`，只覆盖 Q02/Q03。

先前 `task186query20261030a` 的 failure 记录未改写。运行前后复核其 `result.json` SHA256=`882a5fc21f96a1d0363300820769145bb9314eb104ccbbde28bc175c7d1527a0`，Q01 明细所在报告 SHA256=`03329419d99025151d55e1dd44c57fcc38f7452b45a6fd2d17a2c5757cf8de76`，均未变化。Q01 的 PASS 仍归属原运行，不能宣称本次 3/3 或同一源码快照全组复跑通过。

本次 `exit_during_sample=false`，没有再次触发原退出采样窗口；证据证明修正后正常新进程查询、拒绝控制与导出链通过，不声称确定性复现了该竞态。内存数值仅为子进程采样观测，不是全运行性能或完整预算观测验收。

当前 Q01 与 Q02/Q03 分别已有对应运行证据。L01/L02/C01 仍 pending，TASK-186 不能宣布32项全部完成；旧入口退出、attached SQLite 原生 `user_version=18601`、真实输入、Unity、FullBuild、生产消费者兼容与性能边界保持原记录。未提交、未 push、未部署。

## 24. C01 pointer 提交前取消通过（2026-10-30）

用户继续指示后仅推进 C01。harness 内部 `ResourceBaseSnapshotPublisher.Publish` 增加可选 CancellationToken 并原样透传现有 `ImmutableGenerationPublisher.PublishBase`；不修改 publisher 底层取消检查、生产路由或查询实现。生成控制复用两资源 G1/G2 fixture，在 `AfterActivePointerTempWrite` 注入点仅调用 token source 的 Cancel，不伪造异常，由实际 pointer 替换前检查抛出匹配 token 的 `OperationCanceledException`。

运行 `focused-task186-base-cancellation`，唯一 RunId `task186cancel20261030a`：`total=1 / passed=1 / imported=0 / pending=[] / first_failure=null`，C01 PASS。

- 取消点命中一次，匹配 token 的取消异常被观察到；active 仍为 G1，原始字节及 SHA256 前后一致：`ae936d76f24242dcee09a1069a352087e8039602f87ef37f4eebe8c5081739a0`。
- 取消前持有的 G1 session、关闭全部连接后由 active 重开的 session，两资源完整身份/Facts/Diagnostics/延期字段均与生成预期逐字段一致；G1 数据库 hash 未变化。
- G2 generation 已提交但未激活，留下一个 pointer 临时文件；这符合提交前取消的观察状态，不宣称已提交目录回滚或提交后取消回滚。
- harness/production graph 各一次 restore/build，均零警告/零错误；整体 exit=0、status=success，51.678秒，cleanup=removed、persistent environment=unchanged，零重试。此构建证据不代替 L02 控制。
- 源码快照 SHA256=`72ca4513d97e8fcbdfe5ff063e3d0690313f2e99af33577621c56f1d08ac2648`。本次不重跑或导入 H/P/Q 结果，没有子进程、Unity、FullBuild、真实资源或生产 active 操作。

证据：[result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186cancel20261030a/result.json)、[export manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186cancel20261030a/task186-base-cancellation-control-manifest.json) 及 manifest 列出的计划、逐项明细、active 前后原始文件四份证据。runner 已复核来源/build hash、全字段结果、pointer 文件 hash 与报告绑定，`validated=true` 只覆盖 C01。

L01/L02 仍 pending；旧入口退出与 attached SQLite 原生 user_version 仍保持既有未完成边界，不能将本次单项 PASS 写成 TASK-186 全32项完成。未提交、未 push、未部署。

## 25. L01/L02 窄控制接线与运行计划（2026-10-30）

用户同意继续后，仅补 harness 内 L01/L02 和 runner 的隔离/证据导出；不增加生产测试入口、不修改生产查询/发布逻辑。selector 为 `focused-task186-base-legacy-isolation`，新 RunId `task186legacy20261030a`，300秒总上限，harness/production 各一次 restore/build，首个意外失败停止、零重试，不导入其他控制结果。

L01 使用实现前封存 `task186-baseline-20261029T083203Z-5e051053/preflight-baseline/CollectBaseline.cs` 的相同资源、身份、attempt、Fact及写入顺序；仅将反射调用适配为直接类型调用。collector、历史 DB、snapshot 三份文件先后核对既定 SHA256，历史 DB 不打开、不修改。新生成 v5 库关闭前后逻辑 hash 均须匹配封存值 `2ae7c877da1e1d443ea1ca020c75c67ce1aa64230a4798d955ca6f6f079dea52`。旧入口 coverage/staging 两分支各指向不存在的 DB，必须先返回 `legacy_query_entry_retired_for_task186_base`；不维护旧查询响应基线。

L02 仅一个独立子进程，用 harness 充当反射观察器，在单独 AssemblyLoadContext 加载本轮普通 Sidecar 输出中的 ProjectService/Aggregator 程序集。调用的构造、control Parse、Program.Main 均来自普通程序集；不调用 harness 版本替代。验证开发 coverage 拒绝且不创建数据库、普通 v5 active/manifest 正控制通过、开发 active/manifest schema 拒绝、九个 Base selector/子入口均 Unknown argument。对这两个定义 Base 接线的普通程序集做 PE metadata 检查，拒绝 ResourceBase/Task186 类型、PublishBase/AttachResourceBaseStore 方法和开发 selector 字符串。runner 单独校验两图根互不嵌套，实际 bin/obj 路径均属于各自图且无 reparse，并将清单与 source/build hash 绑定。子进程上限30秒/1GiB，100ms采样，仅停止自己启动的进程，先保存日志/回执再清理运行根。

上述为运行前计划，尚无本轮 PASS。完成后稳定停写，只读核查本轮两项证据，不扩展为全量审核或全32项通过结论。

## 26. L01/L02 通过及稳定快照复核（2026-10-30）

运行 `task186legacy20261030a` 按第25节计划完成：`total=2 / passed=2 / imported=0 / pending=[] / first_failure=null`。runner整体exit=0、status=success，耗时65.232秒，cleanup=removed、persistent environment=unchanged；harness/production各一次restore/build均成功、零警告/零错误，零重试。此节为本轮最新状态，第25节的“尚无PASS”为运行前记录。

| 控制 | 已核验结果 |
| --- | --- |
| L01 共享v5基线 | 同封存fixture输入与顺序，新库关闭前/重开后逻辑hash均为 `2ae7c877da1e1d443ea1ca020c75c67ce1aa64230a4798d955ca6f6f079dea52`；schema_version=5、valid_complete、assets=2、completed_attempts=2、evidence=2、edges=1。collector、历史DB、snapshot三文件hash未变化 |
| L01 旧入口拒绝 | coverage/staging两条分支均返回 `legacy_query_entry_retired_for_task186_base`，目标DB始终不存在；未打开历史DB，未执行旧查询响应兼容套件 |
| L02 普通代码拒绝 | 独立观察子进程内从本轮普通输出加载ProjectService/Aggregator：开发coverage返回 `coverage_policy_invalid` 且不创建DB；普通v5 active/manifest两项正控制成功，开发active/manifest schema均返回 `publication_schema_mismatch`；九个Base selector/子入口均exit=1并包含对应Unknown argument |
| L02 产物元数据 | 普通ProjectService 1395类型/14324方法，Aggregator 216类型/2638方法；ResourceBase/Task186类型、PublishBase/AttachResourceBaseStore方法、九个selector字符串命中均为0。两程序集实际路径与SHA256在子回执中保存并由runner复核 |
| L02 bin/obj隔离 | harness实际4个bin/4个obj根，production实际5个bin/5个obj根；各自位于独立图下、互不嵌套、无reparse。未创建共享obj或复用历史构建产物 |
| 子进程与观测 | parent PID=62876，child PID=71356，exit=0，462ms，3次有效样本，观测峰值54,493,184B，未超预算。本次`exit_during_sample=true`，已退出进程的采样分支结束后仍完整核验退出码/PID/拒绝回执；这不是确定性竞态复现或性能证据 |

运行绑定source SHA256=`863f15f65c8ce1cc3c77eca37a6c2925389fbf232c5fddbc08b777096836fb5e`，harness build SHA256=`6d8e5776ef341d4825ee3ef50fcef91800c890897b3fdcc78fccb3d3ef2e18fa`，production build SHA256=`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`。

证据：[result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186legacy20261030a/result.json)、[export manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186legacy20261030a/task186-base-legacy-isolation-control-manifest.json)。manifest列出的8份计划/明细/v5 snapshot/隔离清单/子进程日志与回执在运行后逐一复核hash通过；child receipt SHA256=`3a65ecb2fdd4e5d12eef3619952a6786e577a0ac7d9dc1fafbbcd400dd7bac7a`。实现停写后由主会话只读复核本轮冻结要求与证据，未发现本轮阻断项，未派发独立Verifier、未修复或重跑；文档补录不改变已绑定的测试源码。`git diff --check`通过。

L02证明独立进程加载的普通程序集拒绝开发输入及其产物隔离，不等于正式Sidecar端到端服务/生产消费者验收。当前H/P/Q/L/C各有分批证据，仍不能宣布TASK-186全32项完成；B/I的初稿入口与冻结要求逐项覆盖核对保持待办，不将旧占位控制或分批结果拼成一次全量PASS。旧入口仍为 `DEPRECATED / EXIT_REQUIRED`，实际退出未完成；attached SQLite原生user_version=18601、真实输入接线、Unity、FullBuild、生产路由和性能边界均未改变。未提交、未push、未部署。

## 27. B/I 十八项覆盖核对与实现缺口（2026-10-30）

用户同意继续核对B/I后，本轮仅做稳定源码/既有证据的只读检查及文档补录。对 `task186legacy20261030a/source-inputs.json` 绑定的438文件重新核对，漂移0；未运行旧草稿入口、构建、生成候选或发布，也未修改实现、测试、launcher或启动子agent。以下是源码可证实的缺口，不将静态推演写成已执行负控。

结论：B/I并非只缺正式运行证据。当前既有测试未完整覆盖冻结断言，实际结果身份、descriptor、生命周期/逐资源一致性也有实现缺口。已封存H/P/Q/L/C运行的事实及通过范围不变，不能外推为这些缺失约束已通过。当前证据目录内七个TASK-186运行仅对应H/P/Q/L/C及保留的失败记录，没有可准入的完整B/I十八项报告；早期smoke和撤回草稿不导入。

### 逐控制覆盖表

下表“已有”均指静态代码/邻近证据，不是本轮新PASS。十八项仍待按冻结要求完成验收。

| ID | 已有实现/草稿断言 | 冻结断言的缺口 |
| --- | --- | --- |
| B01 | 无active时 `OpenActive` 返回null | `NoActiveGeneration` 未创建完整候选；须先封存合法候选且不发布，再确认active不可用及未产生pointer |
| B02 | 单资源写入后仅核对Complete/hash长度；Q组另有两资源读视图证据 | 草稿 `RoundTrip` 未发布/关闭重开/逐字段比较；缺同目标重复Fact、多条有序明细与NULL覆盖；descriptor完整身份尚无模型/返回面 |
| B03 | 单资源零Fact、一个诊断，Complete/hash检查 | 未经发布和重开返回成功空Facts，未比较诊断及descriptor；查询尚不能区分无descriptor与descriptor存在但空路径 |
| B04 | expected存在而无result时，Complete抛错 | 无发布拒绝及pointer/generation副作用断言；通用异常捕获不验证具体拒绝原因 |
| B05 | GUID主键及path唯一约束；草稿仅测试重复同一identity | 缺“同GUID不同路径”和“不同GUID同路径”两个独立子控制；须核对对应唯一约束而非任意SQL错误 |
| B06 | result关联expected的外键；草稿测试清单外result | 缺写入拒绝后无法发布/active不可见的断言；需明确额外资源在哪个入口被拒绝 |
| B07 | Unsupported/CanCommit=false在Complete被拒绝 | 草稿不带观察Fact、不尝试发布，不能证明观察事实不会可见；负控须只改Status，避免同时改CanCommit/Reason等导致归因混淆 |
| B08 | Incomplete/CanCommit=false在Complete被拒绝 | 同B07，缺观察事实隔离与单项变化 |
| B09 | Invalid/CanCommit=false在Complete被拒绝 | 同B07，缺观察事实隔离与单项变化 |
| B10 | Complete/CanCommit=false在Complete被拒绝 | CanCommit变化已有草稿，仍缺发布/active副作用及精确拒绝断言 |
| I01 | GUID外键可拒绝清单外result；查询比较完整identity | `Identity(guid,0)`实际没有变化，草稿不是GUID漂移；缺写入负控及已发布资源错误预期GUID查询两端证据 |
| I02 | identity有SourceHash字段；查询使用record相等 | `Identity(guid,1)`实际没有变化；AddResult未保存实际SourceHash，ReadResults用expected重建，写入端无法据此核对真实漂移 |
| I03 | expected BuildEpoch与snapshot header有比较 | 草稿改变result的BuildEpoch，但实际值不落盘，读取后变回expected；缺真实结果单项漂移拒绝及查询负控 |
| I04 | identity有StrategyVersion | 实际result策略版本未落盘；同I03，缺写入拒绝和查询负控 |
| I05 | identity有BaseSchemaVersion | 实际result Base版本未落盘；同I03，缺写入拒绝和查询负控 |
| I06 | identity有EnrichmentSchemaVersion | 实际result增强schema版本未落盘；同I03，缺写入拒绝和查询负控 |
| I07 | `DescriptorIdentity`只是可空字符串；Complete拒绝该字符串等于通用占位字面量 | 缺descriptor完整独立identity与漂移比较；真实占位位于DeferredFields，当前仅检查非空路径，检查位置错误；缺无descriptor/存在但空路径的可区分往返 |
| I08 | Complete检查全库Fact/诊断/延期总数、ordinal、结果状态、自报attempt_state及EnrichmentJobCreated；主键/immutable可拒绝部分重复 | 草稿仅测Fact缺一；缺真实生命周期/同批次展平Fact/result关联、逐资源计数、诊断错配、重复终结、EnrichmentJobCreated五类独立负控，不能以总数相等替代逐资源一致 |

### 按优先级返回的四组finding

这些finding限制当前开发快照的验收，未据此推断生产库损坏或真实资源已受影响。按用户提供的审核规则“Findings 一次性返回用户，由用户决定当前修复、延期或接受风险”，本轮不在核查过程中自动修复。

**F1：实际结果身份被丢弃，expected被误当成实际结果。**

`ResourceBaseContracts.cs:204` 的results表没有逻辑路径、SourceHash、BuildEpoch、StrategyVersion、BaseSchemaVersion、EnrichmentSchemaVersion独立列；`:236` 的AddResult仅Validate格式并持久化ResourceGuid及状态/数量等。`:303` 的ReadResults从expected JOIN补回其余身份，`:251` 的完整identity相等比较因此无法证明实际结果匹配。示例：expected策略为strategy-v1，传入同GUID但result策略other-strategy，其差异在写入时丢失，后续读取变回strategy-v1；这是源码路径推演，未运行。影响I02～I06及完整身份承诺；I01草稿另有根本未改变GUID的问题。

**F2：descriptor的完整身份/存在状态不具备往返与拒绝能力。**

`ResourceBaseResult`目前只有 `string? DescriptorIdentity`（同文件`:81`）；查询 `ResourceBaseQueryResult`（`ResourceBaseQuerySession.cs:8`）仅返回DeferredFields，不返回descriptor是否存在或完整身份，空列表无法区分两种情况。上游现有 `DeferredSemanticDescriptor` 是独立完整identity加路径列表（`UnityYamlBaseResultAdapter.cs:11`），通用占位实际写在其DeferredFields（同文件`:92`）。但Complete在 `ResourceBaseContracts.cs:249` 比较DescriptorIdentity字符串，`AddDeferredField`仅检查ordinal/非空字段，不能替代对占位路径的拒绝。影响B02/B03/I07，不能只更改测试预期消除缺口。

**F3：生命周期与Fact/result一致性只做自报字段和全库总量检查。**

`ResourceBaseContracts.cs:249`仅看自报 `AttemptState==completed`，`:253`～`:255`对比全库总数；Base消息在 `SingleWriterFactAggregator.cs:969`～`:982`分别转发，终结前没有将Base AttemptId、批次内容、诊断与对应真实成功attempt逐项关联。`AggregatorDatabase`既有图/attempt校验不等于验证这套并行Base结果来自同一输入流。源码推演示例：A宣称FactCount=1、B=0，却仅给B写入一条连续ordinal Fact，全库总数仍为1；当前总数条件无法证明A/B各自一致。影响I08和多资源B02；重复result主键、completed后immutable及EnrichmentJobCreated拒绝已有局部保护，不作为全部缺失。

**F4：旧草稿报告与launcher准入条件会掩盖未执行项。**

`Task186BaseSnapshotContractTests.Run`（`:29`）循环32个ID，仅B/I有分支，其他返回false；pending表达式（`:59`）又排除了H/P/Q/L/C，实际未执行项不能正确显示为pending。返回码固定0，boolean失败不会立即终止。runner旧 `focused-task186-base-snapshot` 导出块（当前 `Run-Contract-Tests.ps1:1200`）仅要求total=32且passed>=18即可validated=true，没有固定已执行ID/子控制、pending、first_failure、source/build绑定与明细hash检查。既有分组runner未使用此旧入口；本次也未执行，不能据此产生或导入任何全量PASS。

### 下一步最小修复建议（尚未执行）

建议先做F1及I01～I06一个独立切片：在harness开发results中保存实际完整identity，写入即与冻结expected比较，读取/终结/发布复检均使用实际列；禁止通过读取expected“修正”实际结果。I01～I06每项从同一合法输入只改变指定字段，各有精确写入拒绝及对已发布资源的错误预期身份查询；GUID变化保持LogicalPath/其他字段不变。仅新增开发态字段，不迁移生产或历史封存库，使用新空根、独立source/build绑定和新RunId，失败即停，已有证据不覆写。此切片同时采用准确的六项分组报告/明细导出，不能借用F4旧门槛宣称18或32项完成。

预期改动限定在 `ResourceBaseContracts.cs` 的harness DDL/写入/读取/复检、`Task186BaseSnapshotContractTests.cs` 的身份控制与报告，以及Program/runner对应的harness入口/导出；若实现需要其他接点，先说明具体差异。F2 descriptor、F3生命周期/逐资源一致性和B组完整发布往返随后分别收口；F4旧草稿协调入口在正式B/I准入前需退役或改为精确分组，不能继续保留宽松validated条件。

本轮没有新的运行PASS/FAIL，B/I仍pending，TASK-186未完成。待用户确定修复顺序后再进入实现；这不是重新请求已授权阶段的全部范围，而是按审核职责边界交付影响正确性的finding与具体修复切片。

## 28. F1 身份修复与 I01～I06 执行切片（2026-10-30）

用户经对齐后同意本切片：完整保存实际结果identity、写入漂移即拒绝、六项写入/查询双端负控及一个正常发布重开相邻回归。修改前六份源文件/文档副本和hash、原git状态保存在 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-identity-preparation-20261030a/`，不回滚既有dirty/untracked内容。

实现限于harness开发表及验证入口：results新增实际LogicalPath/SourceHash/BuildEpoch/StrategyVersion/BaseSchemaVersion/EnrichmentSchemaVersion，连同ResourceGuid完整写入；AddResult与冻结expected逐字段比较，漂移不插入result且将候选状态持久化为invalid，后续Complete仍拒绝。ReadResults仅读取results实际列；Complete比较实际与expected；ReadSnapshot在hash检查后再次比较实际身份，因此发布前与复制库重开复检都通过既有调用获得该检查。新增列已随results表进入现有逻辑hash。共享writer事务内的expected读取使用同一transaction accessor。

开发表只由新空根创建，不迁移生产数据库、不改封存历史DB或报告、不增加旧开发表兼容读取；旧形状开发DB不作为本轮输入。普通构建不包含此条件编译代码。F2 descriptor、F3生命周期/逐资源计数、F4旧草稿总入口均保持待处理，本切片使用独立精确六项报告，不走旧passed>=18门槛。

唯一正式RunId计划为 `task186identity20261030a`，selector=`focused-task186-base-identity-controls`。harness/production各一次locked restore/build，300秒总上限，单进程1GiB观测上限；无子进程，首个意外失败停止，零重试。运行前固定source/lock/build清单；生成identity-plan事先声明基线身份、六份单字段变化和固定预期错误，不从实际输出反推。

I01～I06分别只变ResourceGuid、SourceHash、BuildEpoch、StrategyVersion、BaseSchemaVersion、EnrichmentSchemaVersion，LogicalPath和其余身份保持不变。每项观察：AddResult返回 `resource_base_result_identity_mismatch`、results条数为0、候选invalid、Complete拒绝；重开后Publish因未封存hash返回 `resource_base_hash_missing`，其独立publication根无条目/active不可用；对既有G1的正确GUID传入错误预期identity返回 `resource_identity_mismatch`，随后正常查询全字段仍匹配，G1 DB及pointer文件hash不变。特别是I01查询固定传已发布GUID，仅expected.ResourceGuid变化，不能把scope外查询当成identity拒绝。

相邻回归 `identity-normal-publish-reopen`单独记为1项regression，不计入六项控制：合法候选包含1资源/1Fact/1Diagnostic/1延期路径，完成后发布关闭写连接；直接读取已发布results的七个实际身份列、重开snapshot，初次query关闭后再次OpenActive，身份/状态/Reason及当前返回面的全部有序payload逐字段匹配。此回归不宣称已覆盖F2缺失的descriptor完整返回面或整个B02。

runner复核六个精确ID、每例唯一变化字段、计划/实际身份及错误、无副作用、正常回归、source/build绑定和双份报告hash，导出计划与逐项明细hash。上述为运行前计划；尚无本轮PASS，不导入此前H/P/Q/L/C。

## 29. F1 修复通过、I01～I06 及相邻回归封存（2026-10-30）

执行第28节唯一RunId `task186identity20261030a`：六项控制 `total=6 / passed=6 / imported=0 / pending=[] / first_failure=null`，另记 `identity-normal-publish-reopen` 相邻回归1/1 PASS。runner整体exit=0、status=success，42.836秒，cleanup=removed、persistent environment=unchanged；harness/production各一次restore/build均成功，零警告/零错误，零子进程、零重试。本节为该切片最新状态，第28节“尚无PASS”为运行前计划。

| ID | 唯一变化字段 | 已观察结果 |
| --- | --- | --- |
| I01 | ResourceGuid | AddResult与Complete均返回 `resource_base_result_identity_mismatch`；以已发布正确GUID配错误预期identity查询返回 `resource_identity_mismatch` |
| I02 | SourceHash | 同上，其他六个身份属性包含LogicalPath均保持不变 |
| I03 | BuildEpoch | 同上 |
| I04 | StrategyVersion | 同上 |
| I05 | BaseSchemaVersion | 同上 |
| I06 | EnrichmentSchemaVersion | 同上 |

六项均核对实际变化字段恰为计划字段；各自结果表0行、候选状态invalid；关闭后重开无效候选，Publish因未封存hash返回 `resource_base_hash_missing`，publication根无条目、OpenActive不可用。每次错误预期查询之后，合法预期的查询全字段仍匹配，已发布G1 DB/pointer文件hash不变。未以GUID范围外错误替代I01身份错误。

正常回归直接从已发布 `resource_base_results` 读取完整七列实际身份，结果与计划相等，重开snapshot也保持实际身份；首次查询关闭后再次OpenActive，QuerySchema/ScopeKind/Generation/Identity/Status/Reason及全部有序Fact/Diagnostic/DeferredField均逐字段匹配。DB SHA256=`b38d666cfae574ccf320524628851de1f4cf5483e2bcf3a4a83ec829d6bee2e8`，active SHA256=`dad5abc6262693339685f879213abe1e360e2bcbee4e6bed144c2b91affb18e8`。这仅覆盖当前返回面的正常往返，不把F2尚缺的descriptor完整身份视为已验证。

运行绑定source SHA256=`81dd76454f029dc929c1e0362b90d634937352ebecf128289dc9ca6f027b9cf4`，harness build SHA256=`da41514598d6cad44416ae1025f202bf3e9261f3195806561da7736a244e8c41`，production build SHA256=`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`。

证据：[result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186identity20261030a/result.json)、[export manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186identity20261030a/task186-base-identity-control-manifest.json)。manifest中的identity-plan与逐项报告两文件hash已逐一复核；报告SHA256=`cd554890b965c59f5b303dbd93194e27e6c5baf779c627e357c37a3ad3494910`。实现停写后主会话只读复核原F1和紧邻回归，438个冻结源码/配置文件漂移0，`git diff --check`通过，未发现该切片需返修项，未扩大为新一轮审核。无独立Verifier子agent。

F1在本开发切片关闭，I01～I06有本轮独立证据；B01～B10、I07～I08仍为待验收十二项。F2 descriptor、F3生命周期/逐资源一致性、F4旧草稿协调/宽松门槛保持OPEN；本轮新入口的精确报告不等于旧入口已退役。四个实现/测试/脚本文件改变，生产协议/数据库迁移/真实输入未涉及。新results形状只用于本轮新生成开发库，历史开发DB不迁移或作为兼容输入。此前H/P/Q/L/C仅保留其原source快照证据，未重跑、未导入或宣称当前源码全32项通过。共享writer事务生命周期、真实输入、Unity、FullBuild、正式消费者/生产路由和性能均未新增验收。未提交、未push、未部署。

## 30. F2 descriptor / I07 实现及冻结运行计划（2026-10-30）

用户完成总进度对齐后同意继续descriptor切片。只修改harness `ResourceBaseContracts.cs`、`ResourceBaseQuerySession.cs`、控制文件、Program和runner的开发入口/导出及任务文档；七份原文件/git状态封存在 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-descriptor-preparation-20261030a/`，修改前与I01～I06运行绑定的438文件无漂移。保留既有dirty/untracked，零子agent，生产Provider/旧wire/旧查询/真实源目录不涉及。

descriptor使用 `ResourceBaseIdentity? DescriptorIdentity` 加已有唯一有序 `DeferredFields` 列表，不再使用无结构字符串，也不复制第二套路径数组。NULL表示不存在；完整身份加空列表表示存在但无延期路径；完整身份加非空列表表示存在且有延期字段。query显式返回同一nullable完整身份。开发results独立保存descriptor七项身份，约束全NULL或全非NULL；写入与实际result/expected身份比较，终结及发布重开复检再次校验。正常空列表合法，不能推出增强已执行。每资源descriptor路径数量归属与缺失descriptor约束在此切片检查；Fact/diagnostic生命周期关联仍由F3另行处理。

通用占位 `resource-specific detailed semantics` 在实际延期FieldPath处拒绝；缺descriptor却声明延期路径也拒绝。拒绝将candidate持久化为invalid并清除封存hash；snapshot增加nullable rejection_code保存具体拒绝原因，后续Complete返回原原因。F1拒绝改走同一持久化原因helper，I01～I06作为紧邻回归重新执行，不导入旧结果。descriptor列及rejection_code纳入现有逻辑hash；无生产迁移或旧开发库兼容承诺，只在新空根生成库。

唯一正式RunId=`task186descriptor20261030a`，selector=`focused-task186-base-descriptor-controls`，300秒总上限、单进程1GiB观测上限，harness/production各一次locked restore/build，无子进程，首个意外失败停止、零重试。完整计划先于控制调用落盘，报告source/build绑定与精确ID由runner复核。

I07只计一个控制ID，含固定9个负控子项：descriptor的ResourceGuid、LogicalPath、SourceHash、BuildEpoch、StrategyVersion、BaseSchemaVersion、EnrichmentSchemaVersion分别只改一项；占位路径只改FieldPath；missing-descriptor只将原完整DescriptorIdentity改成NULL，保持DeferredCount=1。每例验证精确写入/Complete拒绝、持久化invalid/rejection_code、重开后无法发布/无active，合法已发布G1仍可全字段查询且DB/pointer hash不变。七项身份错误为 `resource_base_descriptor_identity_mismatch`，占位为 `resource_base_deferred_placeholder`，缺失为 `resource_base_descriptor_missing`。

另记三项正常往返回归：descriptor-absent、descriptor-empty、descriptor-paths，同一生成候选最多3资源/3诊断/2延期路径，零Facts也保持Complete/CanCommit；路径逆序插入、按ordinal返回。关闭初次query后再OpenActive，snapshot和query的descriptor完整身份/存在性及有序列表逐字段比较，EnrichmentJobCreated始终false。I01～I06及其正常往返在本轮重新调用真实生成控制，并单独导出六项报告；不会把I07九个子项、三种存在状态或六项回归相加成32项完成。

静态语法与diff检查通过；上述为运行前计划，尚无本轮PASS。F3/F4及B组完整验收、旧查询实际退出、attached SQLite原生user_version、Unity/FullBuild/真实输入/生产消费者/性能边界维持原记录。

## 31. F2 修复通过、I07 及相邻身份回归封存（2026-10-30）

按第30节固定计划执行唯一RunId `task186descriptor20261030a`，selector=`focused-task186-base-descriptor-controls`。I07为 `total=1 / passed=1 / imported=0 / pending=[] / first_failure=null`，其九个负控子项9/9通过，三项descriptor正常状态往返3/3通过。I01～I06在本轮实际重新运行，另有独立报告 `6/6 PASS / imported=0` 及其正常发布重开回归1/1 PASS；不导入历史结果，也不把子项或回归数计为新增主控制。

| 验证范围 | 本轮实际结果 |
| --- | --- |
| descriptor七项身份逐项漂移 | 各只改ResourceGuid、LogicalPath、SourceHash、BuildEpoch、StrategyVersion、BaseSchemaVersion、EnrichmentSchemaVersion之一；写入及Complete均精确拒绝 `resource_base_descriptor_identity_mismatch` |
| 通用占位路径 | 仅FieldPath改为 `resource-specific detailed semantics`，写入及Complete均精确拒绝 `resource_base_deferred_placeholder` |
| 缺descriptor却声明延期路径 | 仅DescriptorIdentity改为NULL，DeferredCount仍为1；写入及Complete均精确拒绝 `resource_base_descriptor_missing` |
| 九例拒绝后的持久状态与隔离 | 关闭后读取均为invalid且rejection_code匹配；重开Publish均拒绝 `resource_base_hash_missing`，各自publication无条目且无active；合法G1全字段查询仍匹配，DB/pointer hash不变 |
| descriptor-absent / descriptor-empty / descriptor-paths | 同一发布候选关闭后重开，三资源各零Facts、一条诊断；descriptor不存在、存在但空路径、存在且两路径可区分，完整身份和有序payload与独立预期逐字段一致；路径逆序写入后按ordinal返回，EnrichmentJobCreated均为false |
| 相邻身份回归 | I01～I06精确写入/查询拒绝及正常发布关闭重开均通过；当前返回面的descriptor完整身份也纳入比较 |
| 构建与运行 | harness/production各一次locked restore/build，均零警告/零错误；整体exit=0、status=success，46.813秒，cleanup=removed、persistent environment=unchanged；无子进程、零重试 |

运行绑定source SHA256=`dfeb2e90836653b57b6883739f0790fba8729b1e37a7e2f9f0c4cd15d3917191`，harness build SHA256=`a86e7349b06f0b1caeb360800a44519d40dc536d1b79e6e06bc4ff1a93e39c7e`，production build SHA256=`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`。运行后核对438个绑定源码/配置文件漂移0；以下任务文档补录不改变该测试源码快照。

证据：[result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186descriptor20261030a/result.json)、[descriptor export manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186descriptor20261030a/task186-base-descriptor-control-manifest.json)、[identity export manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186descriptor20261030a/task186-base-identity-control-manifest.json)。四份计划/明细文件SHA256逐一复核通过；descriptor报告SHA256=`0d998dfa676e02b8948b8e15c1df65f9eb79650ed9135a2eb75781abc8abd302`，identity报告SHA256=`b8a96734993dbbe344165ecaf97783599bd897f68c3fdf8dd1118861e6c1691e`，后者与descriptor报告内相邻回归绑定一致。两份manifest的validated仅覆盖声明控制。

实现停写后，主会话只读复核原F2及紧邻身份回归，核对实际存储列/读取、终结及重开复检、query返回面、控制单项变化和runner精确准入；未发现本切片需返修项，未派发独立Verifier、未修复或扩大测试。`git diff --check`通过。F2在本开发切片关闭，I07已具备证据；B01～B10、I08共十一项仍待验收，F3生命周期/逐资源Fact与diagnostic关联、F4旧草稿报告及宽松门槛保持OPEN。

此前H/P/Q/L/C仍仅归属原source快照，本次未重跑或导入，不宣称当前源码全32项通过。新descriptor列和rejection_code仅用于新生成开发库，历史开发库未迁移；普通构建成功不代替L02独立隔离或正式消费者验收。旧查询实际退出、attached SQLite原生user_version、真实输入接线、共享writer生命周期、Unity、FullBuild、增强执行、生产路由及性能均未新增验收。未提交、未push、未部署。

## 32. F3 / I08 最小修复接线提案，待对齐（2026-10-30）

用户继续指示后，本轮只读梳理F3并补录此提案，未修改实现、构建或运行控制，未派发子agent。与descriptor运行绑定的438个源码/配置文件再次核对，漂移0。第31节F2结果不变；本节不是F3已修复或I08已通过的声明。

### 已核实的约束

1. `SingleWriterFactAggregator`已有真实Start/Batch/Complete/Failed校验，批次检查GUID/path/provider和连续sequence，终结检查实际batch/fact/bytes；Base消息却独立转发，Base Complete仅检查自报AttemptState和全库明细总数。应复用前者作为权威来源，不建立由BaseResult自行填充的第二套成功状态。
2. `AggregatorDatabase.CompleteAttempt`按batch_sequence、fact_ordinal提升provisional事实后删除原行；随后候选验证还会解析reference_evidence.target_state。因此不能用最终图边、无序证据集合或解析后的状态代替原始Base批次顺序与字段比较。
3. `file_attempts`已持久化attempt ID、GUID/path/provider、真实状态、实际数量和terminal diagnostic_count；终结消息只携带诊断数量，没有另一份独立逐条诊断payload。可证明Base诊断归属、顺序和数量与该attempt一致，不能据此宣称诊断全部文本/字段与真实Provider输出独立比对通过。
4. 当前多处生成fixture直接new Base store并自填AttemptId/AttemptState；它们支持存储机制验证，不能作为真实生命周期正控制。F3正式fixture须经过实际single writer；不能因历史测试缺少真实attempt而添加自动绕过校验的fallback。

### 建议修复方案

- 在harness开发分支中，真实成功attempt删除provisional行之前，按原batch/ordinal顺序流式计算原始Fact完整字段摘要，记录attempt绑定、数量及摘要。写入使用同一writer连接、同一现有事务边界；失败/回滚不能留下成功凭据。原始事实摘要采用显式字段、NULL/类型及长度分帧，保留重复引用及顺序；Base侧从实际落盘Facts独立重算，不能复制Base自报摘要。
- 在Base终结、候选/发布复制重开及query打开时共用一致性检查：每个result必须关联同GUID/path的真实completed attempt；对照实际source hash与file_attempts计数，实际Facts逐资源数量及有序摘要一致，实际Diagnostics逐资源数量/ordinal/path与result和真实terminal计数一致；保留既有完整identity与descriptor检查。RegistryVersion与StrategyVersion语义不同，不擅自强制相等。
- 新增的成功批次凭据列/表纳入开发逻辑hash，并从已落盘真实attempt重新核对；缺少权威表或凭据明确拒绝。不得以可伪造的AttemptState字符串或仅有全库总数放行。具体错误码、摘要字段顺序和写入事务位置在实施前固定。
- 重复result、重复真实terminal、EnrichmentJobCreated=true均应有明确拒绝且本次候选不能进入发布；若writer异常导致事务回滚，证据按实际回滚状态记录，不能一概要求所有负控都持久化同一种invalid状态。发布根无新增可见结果，原active及旧查询不变是共同验收断言。
- 正常发布fixture改用实际single writer生成的开发库，覆盖两资源、多批次、重复同目标Fact、零Fact诊断资源、nullable字段和descriptor状态。现有storage负控可继续直接构造拒绝输入；任何成功封存/发布fixture均须提供真实生命周期，不增加“没有attempt表就跳过”的模式。

### I08 验收边界与文件范围

正式运行前列出精确命名的子控制和预期错误；至少分别覆盖：不存在/其他资源的AttemptId、真实failed/cancelled与Base自报completed冲突、自报AttemptState漂移、相同数量但Fact字段不同、Fact顺序变化、全库总数相等却串资源的Fact/诊断、单资源计数不匹配、重复result、重复terminal、EnrichmentJobCreated=true。每项从合法基线只改声明维度；跨资源及重排控制明确记录改变的字段集合，不能把多项独立错误混在一例。诊断数量不匹配需分别核对result声明与真实terminal，不只与明细总数比较。

正常对照须走实际聚合器→关闭→候选重开→现有publisher→首次query→关闭重开query，独立预期逐字段比较。异常候选尝试发布及旧G1不变均需证据。另含一次自有writer事务回滚相邻检查，确认批次凭据与真实attempt/事实共同回滚。I08仍只计一个主控制，不计为B02/B03或全32项完成。

建议允许修改范围为：`ResourceBaseContracts.cs`的开发表/摘要/一致性复检；`AggregatorDatabase.cs`的harness-only成功终结事务钩子；`SingleWriterFactAggregator.cs`必要的harness终结接点；`Task186BaseSnapshotContractTests.cs`真实输入fixture/子控制；`Program.cs`、runner的单一新selector及精确导出；本设计和任务文档。如需新增partial辅助文件，只承载上述开发实现，不新增存储后端或生命周期框架。生产AggregatorContracts、Provider/解析器、旧wire、发布操作机制均不属于本提案。

实施后以新RunId做一次有界验证：两图各一次locked restore/build，300秒总上限，无额外子进程，首个非预期失败停止、零重试。运行前另固定fixture数量、内存预算、相邻回归ID和导出清单；不重跑全部历史组。F4旧宽松总入口本片不使用，仍须在后续B/I正式协调准入前单独退役或修正。本提案待用户对齐后实施。

## 33. F3 实现与 I08 冻结运行清单（2026-10-30）

用户同意第32节后开始实施，八份原文件及git状态封存在 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-lifecycle-preparation-20261030a/`。实现修改限于ResourceBaseContracts、AggregatorDatabase成功终结的harness钩子、TASK-186测试、Program、runner及两份文档；无需修改生产消息协议或SingleWriter主逻辑，无子agent。当前尚未运行构建或控制。

成功attempt在原provisional行被删除之前，由实际数据库终结事务生成 `resource_base_attempt_proofs`，包含attempt ID、batch/fact数量及有序原始Fact SHA256。原始行按batch_sequence/fact_ordinal展平；已知relation存储名从snake_case映射回Base合约名，其余原始字段包含NULL/重复项完整保留。摘要显式区分NULL/string/integral-boolean并按UTF8长度分帧。凭据与真实终结共用既有事务，Base从实际落盘有序Facts独立重算；凭据进入开发逻辑hash。Base终结、候选/复制重开和query打开共用真实file_attempts/assets身份、成功状态、数量及摘要校验；没有真实表/凭据明确拒绝。逐资源Fact/诊断count、诊断path/ordinal和EnrichmentJobCreated也明确校验。

正常封存/发布fixture已改用实际SingleWriter，实际输入先于Base消息进入同一流。历史H/P/Q fixture仅作接线适配，不在本轮重跑或导入；旧草稿总入口F4不使用。真正拒绝输入仍可直接构造Base store，不能封存为成功候选。

正式selector=`focused-task186-base-lifecycle-controls`，唯一RunId=`task186lifecycle20261030a`，300秒总上限，单进程1GiB既有观测上限；两图各一次locked restore/build，无额外子进程，首个非预期失败停止、零重试。每候选最多3资源、3 Facts、3诊断、2延期路径，队列fixture不超过64消息。正常I08对照实际两资源：A有3批/3 Facts（含同目标重复引用、NULL和字面量 `<NULL>`）、2诊断、1延期路径；B零Facts、1诊断、无descriptor。预期先独立生成；候选关闭重开、发布复制、首次及关闭重开的query完整比较。

I08只计一个主控制，固定18个负控子项：

| 子项（均以I08.开头） | 唯一变更维度 | 预期拒绝 |
| --- | --- | --- |
| attempt-missing | result.AttemptId | resource_base_attempt_missing |
| attempt-other-resource | result.AttemptId换为B真实attempt | resource_base_attempt_identity_mismatch |
| attempt-failed / attempt-cancelled | 实际terminal种类分别变为失败/取消 | resource_base_attempt_not_completed |
| attempt-state | result.AttemptState | resource_base_attempt_state_invalid |
| fact-field | Base Fact.FieldPath | resource_base_attempt_facts_mismatch |
| fact-order | Base ordinal 0/1交换 | resource_base_attempt_facts_mismatch |
| fact-count | result.FactCount | resource_base_fact_count_mismatch |
| fact-cross-resource | 一条Fact从A移到B，GUID及目标ordinal改变，全库总量不变 | resource_base_fact_count_mismatch |
| diagnostic-count | result.DiagnosticCount | resource_base_diagnostic_count_mismatch |
| diagnostic-cross-resource | 一条诊断GUID从A改为B，全库总量不变 | resource_base_diagnostic_count_mismatch |
| terminal-diagnostic-count | 实际terminal Evidence.DiagnosticCount | resource_base_attempt_diagnostic_count_mismatch |
| diagnostic-path | Base Diagnostic.SourcePath | resource_base_diagnostic_identity_or_ordinal_mismatch |
| enrichment-job | result.EnrichmentJobCreated | resource_base_enrichment_job_forbidden |
| duplicate-result | 重发同一result消息 | resource_base_duplicate_result |
| duplicate-terminal | 重发同一真实terminal消息 | unknown_attempt |
| lifecycle-missing | 直接构造无实际attempt表的Base候选 | resource_base_lifecycle_missing |
| proof-missing-reopen | 合法关闭候选副本删除proof后重新计算逻辑hash | resource_base_attempt_proof_missing |

前16例均尝试真实writer输入。重复result/terminal在writer事务内拒绝后共同回滚，预期building、无封存hash；其余进入Base终结的拒绝持久化invalid/rejection_code。第17例invalid，第18例原candidate_status仍为valid_complete但重开及发布均因缺proof拒绝，不能把状态字面量当作可发布证明。前17例Publish均返回hash_missing；第18例Publish返回proof_missing。所有拒绝根无可见generation/active，正常G1完整查询及DB/pointer hash不变。

另记正常发布重开与真实writer事务回滚各1个regression：回滚在第一条真实成功terminal处理后注入，仅抛固定测试异常，随后实际attempt/proof/provisional/reference_evidence/Base result均应为0。随后真实重新执行I01～I06与I07（含各自正常回归），独立报告imported=0。生命周期报告绑定身份与descriptor报告SHA256；runner对18个精确ID/错误/状态、正常payload/真实authority、回滚及相邻报告绑定逐项准入，并导出六份计划/明细hash。F3仍待本轮运行证据，F4及B01～B10不在本片验收；不宣称全32项通过。

## 34. F3 修复通过、I08 与相邻回归封存（2026-10-30）

按第33节运行唯一RunId `task186lifecycle20261030a` / `focused-task186-base-lifecycle-controls`：I08为 `total=1 / passed=1 / imported=0 / pending=[] / first_failure=null`，固定18个负控18/18 PASS。正常发布关闭重开、实际writer事务回滚两项regression均PASS。I01～I06与I07在本轮真实重新执行，独立身份报告6/6、正常回归1/1，descriptor报告1/1、九个负控9/9、三状态回归3/3均通过；没有导入此前结果。本节为该切片最新状态，第33节的待运行表述为计划记录。

| 范围 | 实际结果 |
| --- | --- |
| attempt绑定和成功状态 | 不存在/其他资源AttemptId、真实failed/cancelled、自报AttemptState变化均返回计划中的精确拒绝 |
| Fact一致性 | 同数量字段变化、顺序变化、单资源声明数量变化，以及总数不变的串资源Fact分别拒绝；未以图边去重结果代替原始Fact |
| 诊断一致性 | result数量变化、总数不变的串资源诊断、真实terminal数量变化、SourcePath变化分别精确拒绝 |
| 重复消息及增强标记 | 重复result返回resource_base_duplicate_result，重复真实terminal返回unknown_attempt；两者writer事务回滚后为building、proof=0、无封存hash。EnrichmentJobCreated=true被明确拒绝 |
| 缺真实依据 | standalone Base store因缺真实生命周期表拒绝；合法关闭候选副本删除proof并重算逻辑hash，ReadSnapshot及Publish仍明确拒绝resource_base_attempt_proof_missing，candidate_status字面量不能放行 |
| 无发布副作用 | 前17例Publish返回hash_missing，第18例返回proof_missing；各自publication无条目/active，原正常G1逐字段查询及DB/pointer hash均不变 |
| 正常往返 | A实际3个批次/3条Facts/2诊断，B实际0批次/0 Facts/1诊断；两份真实completed attempt和proof均从发布库独立读取。重复同目标引用、NULL、字面量<NULL>、descriptor存在性及有序全部payload在首次/关闭重开query中与独立预期相等 |
| 真实事务回滚 | 第一条实际成功terminal处理后注入异常；attempt/proof/provisional/reference_evidence/Base result五项实际行数均为0，terminal钩子已到达 |
| 构建与运行 | harness/production各一次locked restore/build，均零警告/零错误；整体exit=0、status=success、42.290秒，cleanup=removed、persistent environment=unchanged，无额外子进程、零重试 |

运行绑定source SHA256=`1e18871b4a98a7a270eb7cc2916c0c95de4c0305a182e3b493a1801502eff7bf`，harness build SHA256=`1799461032c1c7696610da9f25ac9aad105c5f819681f500692a94d3027309b3`，production build SHA256=`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`。正常G1 DB SHA256=`9cc4936e388a6bdf5057a72a25fbae8b1380269550be086e64a9914ec7cfb5da`，active SHA256=`7e9d62732d88b84dbbb775de158b5be1d1bb670e3f08160e5e6d9f1d44b6bdb2`。

证据：[result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186lifecycle20261030a/result.json)、[lifecycle manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186lifecycle20261030a/task186-base-lifecycle-control-manifest.json)、[descriptor manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186lifecycle20261030a/task186-base-descriptor-control-manifest.json)、[identity manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186lifecycle20261030a/task186-base-identity-control-manifest.json)。六份计划/明细hash已逐一复核；lifecycle报告SHA256=`704b719649a153637f7f56f3c16f192ed4619288b185ebc1e0f43a09a15fd5cb`，descriptor报告SHA256=`1c05078f611e80a80c1bdfa0497be43393c5048dcb315099ecdf909eae649c16`，identity报告SHA256=`d9a97bb471d78198180ff1e6b8cd5cb2ccd255fe3fe3fcd70fdc99bb0cd456ca`，相邻报告绑定匹配。438个绑定源码/配置文件漂移0，运行根已清理；文档补录不改变测试源码。

实现停写后主会话只读复核原F3和紧邻身份/descriptor回归，核对真实成功事务捕获位置、独立原始/Base摘要比较、逐资源约束、候选和复制重开/查询共用验证、负控输入维度及精确导出准入，未发现本切片需返修项。未派发独立Verifier、未自动修复、未扩展复跑，git diff --check通过。与本片八份原文件封存相比，五个实现/测试/脚本文件改变；SingleWriter主逻辑未改。

F3在本开发切片关闭，I08已有证据；F1/F2保持关闭，本轮I01～I08均有实际执行证据。B01～B10共十项仍待验收，F4旧草稿总入口/宽松门槛保持OPEN，下一片建议先收口F4再准入B组。此前H/P/Q/L/C仍归属其原source快照，未重跑或导入，不宣称当前源码全32项通过。

真实terminal只提供诊断数量，因此本次证明逐资源诊断数量/归属和Base逐条往返，不宣称与真实Provider逐条诊断payload独立比对。新增proof仅用于新生成开发库，历史DB不迁移；普通构建成功不代替新的L02独立隔离或生产消费者证据。真实输入、Unity、FullBuild、增强执行、正式消费者/生产路由、性能、旧查询实际退出、attached SQLite原生user_version均保持既有未完成边界。未提交、未push、未部署。

## 35. F4 旧草稿入口退役实现与冻结验证计划（2026-10-30）

用户同意继续收口F4后，先复核与I08运行绑定的438源码/配置文件漂移0，五份原文件/git状态封存在 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-draft-retirement-preparation-20261030a/`。本片只修改TASK-186测试、Program、runner及本设计/任务文档，不修改Base存储/发布/查询实现、历史证据或生产路由，无子agent。

删除旧 `Task186BaseSnapshotContractTests.Run` 的32项草稿循环及其独占辅助函数，移除 `task186-base-controls.json` 的旧报告生产逻辑。删除runner的旧export块及 `passed>=18` 准入条件，不提供旧报告到新报告的转换、导入或聚合。Program在解析任何options/创建paths前明确拒绝 `focused-task186-base-snapshot`，错误为 `task186_draft_entry_retired_use_focused_groups`，Main返回1。runner只在ValidateSet保留该名称以给出相同的明确退役错误，guard位于加载Common/分配toolchain/restore/build之前；该名称不在活动运行/导出清单。旧实现由本片源文件封存、历史证据及版本历史追溯，不保留可执行草稿。

本片专用selector=`focused-task186-draft-retirement`，唯一RunId=`task186draftretirement20261030a`。三项退役控制为D01～D03，不属于TASK-186主32项、不计为B组通过：

| ID | 输入与断言 |
| --- | --- |
| D01 | 实际调用Program.Main，仅旧selector；返回1，stderr精确以退役错误开头，无旧Base报告 |
| D02 | 实际调用Program.Main，旧selector加自有probe路径/run ID及不支持的option；仍返回同一退役错误，证明先于options解析；probe目录不创建，无旧Base报告 |
| D03 | runner在同进程再次调用真实脚本，传旧selector及尚不存在的probe ValidationRoot/ProjectRoot；精确捕获退役错误，probe仍不存在，无第二toolchain；同时检查旧草稿执行器声明及旧export schema均已从活动源码删除 |

两图各一次locked restore/build，300秒总上限，沿用单进程1GiB观测上限，无额外子进程，首个非预期失败停止、零重试。C#两项报告和计划先落盘；runner精确校验ID、数量、零pending/first_failure、source/build hash及原/导出报告相同，再执行D03并单独留回执，最终manifest只准入精确三项及三文件hash。未运行B/I/H/P/Q/L/C，不读旧草稿结果、不重跑正常Base组。当前为运行前记录，F4仍待证据。

### 后续 B 组准入要求

B01～B10仍pending。后续独立入口须固定这十个ID及B05两个独立子项等已冻结断言，计划和独立预期先于输入；逐项精确错误/发布副作用/正常完整往返，首个非预期失败停止。只有exact IDs全部执行、passed等于本组total、imported=0、pending为空、first_failure为空、source/build及计划/明细hash绑定一致才能validated=true。不得复用删除的草稿报告、用计数阈值放行、把相邻回归或历史分组计入B组，也不新增自动全32项总入口。本节固定准入要求，不代表B组实现或运行已完成。

## 36. F4 退役验证通过与限定复核（2026-10-30）

唯一RunId `task186draftretirement20261030a` / `focused-task186-draft-retirement`按第35节完成。C#报告D01/D02 `total=2 / passed=2 / imported=0 / pending=[] / first_failure=null`；runner实际同进程调用得到D03 PASS，最终manifest精确准入D01/D02/D03 `3/3 PASS / imported=0 / pending=0`。三项仅是F4退役检查，不是TASK-186主32项。

- D01仅旧selector、D02带自有路径和错误option，实际Program.Main均返回1，stderr以 `System.InvalidOperationException: task186_draft_entry_retired_use_focused_groups` 开头；probe未创建、旧Base报告数量均为0。options错误未覆盖退役错误，旧执行器未被调用。
- D03实际脚本调用精确拒绝相同错误，probe ValidationRoot/ProjectRoot未创建，无额外子进程/第二toolchain。旧export schema与草稿执行器声明在当前活动源码中均不存在；旧名称仅用于明确拒绝/对应验证及普通程序集隔离检查清单。
- 两图各一次locked restore/build均成功、零警告/零错误；整体exit=0、status=success，50.918秒，cleanup=removed、persistent environment=unchanged，零重试。未执行B/I/H/P/Q/L/C，未读取旧报告或导入历史结果。

运行绑定source SHA256=`55b24a1354314ffcbc306ed1b47ddbaad8b32073370d2a814dd98ab3ca2081a2`，harness build SHA256=`ddc118305500d0787a11d0281c82fa1f8afe1c1650b4beb03dc43448434b5029`，production build SHA256=`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`。与F3 source清单相比，仅runner、Program、TASK-186测试三文件改变；本轮438个绑定源码/配置文件运行后漂移0。Base存储/发布/查询实现未改，文档补录不改变测试源码。

证据：[result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186draftretirement20261030a/result.json)、[retirement manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186draftretirement20261030a/task186-draft-retirement-manifest.json)。三份计划/C#报告/脚本回执SHA256逐一复核通过，分别为 `14821176d91c9930a00f30e7afa4a1991686740e930e7da7b2f1b99349e41ea7`、`e7d0cff1b09d9b40dbd2a88ab51fcc7427a40d2988fd3020f0d42cabb8a5dfbf`、`42a9ec90e5b6663b340388405c5b8472193dd795365bcde94e073e5d7eac55b9`。运行根已移除，证据保留在独立evidence根。

实现停写后主会话只读复核原F4和紧邻入口/导出路径，核对拒绝先于options/Common/目录分配、旧循环及独占辅助代码已删除、宽松导出已移除，以及精确报告和source/build绑定；未发现本片需返修项。git diff --check通过，未派发独立Verifier、未修复或扩展测试。F4在本开发切片关闭；F1～F4均已按各片处理，B01～B10共十项仍待验收，下一步先固定B组具体fixture/子控制及精确导出再执行。不将分批历史结果拼为当前source全32项PASS。

本次退役对象是开发验证的旧草稿总入口，和 `ExternalGenerationQuerySession` 的生产旧查询入口退出是两项不同任务；后者仍为DEPRECATED / EXIT_REQUIRED且OPEN。attached SQLite原生user_version、真实输入、Unity、FullBuild、增强执行、正式消费者/生产路由及性能边界均未新增验收。未提交、未push、未部署。

## 37. B01～B10 输入、子控制及验收对齐提案（2026-10-30）

用户继续后，本轮只核对并具体化下一片，不修改实现或运行控制。与F4绑定的438个源码/配置文件比较，漂移0。F1～F4保持各自开发切片关闭，B01～B10仍pending；以下为下一片提案，不是新增PASS或B组运行授权记录。

建议只改 `Task186BaseSnapshotContractTests.cs`、Program、runner及本设计/任务文档。新入口拟为 `focused-task186-base-behavior-controls`，新RunId拟为 `task186behavior20261030a`；实际准入前检查目录未占用并封存原文件/git状态。复用现有真实SingleWriter生命周期、Base store、publisher和内部query，不调整生产或Base实现、不恢复旧草稿入口。若测试暴露实现问题，首失败停止后交付原因，不在本片自动修复。

### 输入与固定子控制

全部资源为生成输入，合法基线使用实际成功attempt及原批次凭据。计划在执行前写出完整identity、result、Facts、Diagnostics、descriptor和消息序列；预期由计划定义，不从查询实际结果回填。B02/B03共享的正常payload比较覆盖QuerySchema、ScopeKind、Generation、七项identity、Status、Reason、nullable完整DescriptorIdentity及全部有序明细；额外读取封存snapshot的CanCommit、计数及attempt字段，避免将query未暴露字段冒充query证据。

| ID / 子项 | 固定输入和通过条件 |
| --- | --- |
| B01 | 真实生命周期生成并封存合法候选，关闭后重开确认valid_complete、hash及完整payload；不调用Publish。独立publication根OpenActive返回null，pointer、staging和generation条目均不存在。允许publisher构造时创建空根，不把空根存在误判为发布。 |
| B02 | 两资源A/B，分别3/2条Fact、各2条Diagnostic、各2条延期路径，完整descriptor身份；A前两条指向同一目标且保留独立ordinal，另一条不同目标。覆盖非NULL/NULL可空字段及DocumentStripped=false/true/NULL，明细按逆序到达而按ordinal返回。真实发布后关闭所有连接，重开snapshot及query，首次query关闭后再次OpenActive，逐字段比较全部payload及重复项数量。 |
| B03-a/b/c | 三个零Fact成功资源分别为descriptor不存在、存在且空路径、存在且两条路径，各保留两条诊断。发布关闭重开后均返回Complete、空Facts及原有诊断/descriptor信息；三种状态分别留明细，整体仍只计B03一项。 |
| B04 | 从两资源合法消息基线只删除一个ResourceBaseResultMessage，保留对应真实attempt及明细。Complete精确拒绝resource_base_not_valid_complete；重开候选Publish精确拒绝resource_base_hash_missing。 |
| B05-guid | 直接通过AddExpected建立第一身份，再加入同GUID、不同LogicalPath身份。必须为SqliteException，主错误码19、扩展码1555，并定位resource_base_expected.resource_guid；第一行及expected_count仍为1。不能只捕获任意SQL异常。 |
| B05-path | 独立新库加入不同GUID、相同LogicalPath。必须为SqliteException，主错误码19、扩展码2067，并定位resource_base_expected.logical_path；第一行及expected_count仍为1。两个唯一约束子项均通过才计B05通过。 |
| B06 | 在真实合法消息中加入清单外完整身份result；只改变范围成员关系，身份格式合法。AddResult精确拒绝resource_base_result_identity_mismatch；没有封存hash且Publish拒绝resource_base_hash_missing。拒绝入口为结果身份检查，不称为外键负控。 |
| B07/B08/B09 | 从同一带非空观察Facts的合法消息基线分别只将result.Status改为Unsupported/Incomplete/Invalid；CanCommit=true、Reason及所有其他字段和消息不变。实际写入后从候选库读取观察Facts及result，证明仅指定状态变化；Complete精确拒绝resource_base_not_valid_complete，随后Publish拒绝resource_base_hash_missing。 |
| B10 | 同一合法基线仅CanCommit改为false，Status保持Complete，其余字段不变；检查实际result及观察Facts，Complete和Publish分别精确拒绝上述两码。 |

B04～B10的每个独立负控均检查未封存、无新增发布条目，并在空publication根证明OpenActive不可用。另对独立合法G1 publication尝试发布同一失败候选为G2，确认目录清单及文件hash无变化，持有/重开G1的完整payload和pointer/DB hash均保持原值；G2观察Facts不进入查询。B05只有一个expected且无result，因此Complete也必须精确拒绝resource_base_not_valid_complete；唯一约束拒绝本身不被描述为持久化invalid，因为当前AddExpected没有这种状态承诺。B06可能在writer事务中回滚，按实际回滚证据报告，不要求虚构invalid持久化；发布隔离仍必须通过。

### 精确导出和运行边界

新报告固定B01～B10十项，B03-a/b/c及B05-guid/path单独列固定子项；不把子项、G1保护回归或历史控制相加。准入要求exact IDs、所有固定子项实际执行、passed=total=10、imported=0、pending=[]、first_failure=null，并验证单字段变化、精确错误、全部payload及发布副作用断言。计划/明细及原始/导出文件hash相等，绑定本轮source、lock、harness/production build hash；runner不得只看数量或布尔汇总放行。

拟沿用两图各一次locked restore/build、300秒总上限、单进程1GiB观测上限，无额外子进程；只有一次正式运行，首个非预期失败停止，零自动修复/重试。实现稳定后主会话只读复核本片与相邻回归，无子agent；不扩展为全量审核。历史H/P/Q/L/C/I和D项不导入、不重跑，不新增全32项总入口。真实输入、Unity、FullBuild、生产消费者/路由、增强执行、性能、生产旧入口实际退出和attached原生user_version继续保持原边界。

## 38. B组实现及唯一运行准入（2026-10-30）

用户“同意继续”后，按第37节实施测试/入口/导出切片。修改前五份文件及git状态保存在 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-behavior-preparation-20261030a/`；438个F4绑定源码/配置文件修改前漂移0。实际只改TASK-186测试、Program和runner三个源码/脚本文件及两份文档，Base store/publisher/query/SingleWriter及生产代码未改，无子agent。

新selector为 `focused-task186-base-behavior-controls`，唯一正式RunId为 `task186behavior20261030a`。B01～B10按序执行，B03-a/b/c及B05-guid/path固定五个具名子项；计划和报告各在原运行根和独立evidence根写入相同内容。计划包含完整正常输入、零Fact输入、真实消息序列、六个负控序列、两个唯一约束输入、精确错误及source/build绑定，先于候选输入执行落盘。报告每项完成后写入，首个意外失败写first_failure、保留未完成IDs后抛出。

B02使用两资源五Fact、四Diagnostic、四延期路径；重复同目标不去重，含NULL和非NULL完整文档字段及false/true/NULL stripped。B03以三个资源覆盖无descriptor/有descriptor无路径/有descriptor有路径。正常控制比较封存和发布复制snapshot的完整结果/计数/attempt及明细，再关闭查询重开逐字段比较query完整返回面。B07～B10从同一合法result用record单属性变化，反射核对仅该属性不同，并从实际候选SQL读取完整result和有序观察Facts。B04保留实际attempt及明细而只缺一个result；B06报告实际事务回滚后的状态，不虚构持久化invalid。B05核对SQLite主码19、GUID主键扩展码1555/路径unique扩展码2067、对应列及expected_count无部分增长。

每个负控另验证空publication根无条目/active，以及独立合法G1的持有/重开完整query与发布树全部路径/文件hash不变，失败G2不出现。runner逐项复核固定IDs/子项、计划与实际完整payload、单字段变化、错误码、隔离证据及原始/导出hash，不接受阈值或历史导入。普通构建入口仍由条件编译隔离，但不把本轮普通构建成功当L02运行复验。

运行前PowerShell AST语法和git diff --check通过。随后仅准入上述RunId一次：两图各一次locked restore/build、300秒总上限和既有1GiB观测上限；首个意外失败停止，零自动修复/重试。当前为运行前记录，B组尚无本轮PASS；源文件停写后再作限定只读复核。历史分组仍归属各原source，不新增当前source全32项结论。

## 39. B01～B10 通过及限定只读复核（2026-10-30）

唯一RunId `task186behavior20261030a` / `focused-task186-base-behavior-controls`运行成功，exit=0、status=success，50.378秒。B组精确 `total=10 / passed=10 / imported=0 / pending=[] / first_failure=null`，B03-a/b/c和B05-guid/path五个固定子项全部实际执行通过，子项不另计主控制。harness/production各一次locked restore/build均零警告/零错误，cleanup=removed、persistent environment=unchanged，无额外子进程，零修复/重试。本节为第38节运行前计划的实际结果。

| 控制 | 已观察结果 |
| --- | --- |
| B01 | 真实合法候选关闭重开后valid_complete，完整snapshot匹配；未Publish，active不可用，publication条目0。 |
| B02 | 两资源、五Fact、四Diagnostic、四延期路径完整发布关闭重开；同目标两条独立Fact、NULL及完整文档/metadata逐字段保持，candidate/published逻辑hash相等，query两次打开结果一致。 |
| B03 | 三资源Facts均空且各保留两条诊断；descriptor依次不存在/存在且0路径/存在且2路径，关闭重开保持三种状态。 |
| B04 | 只缺一result，实际候选保留另一result和五条观察Facts；Complete精确拒绝resource_base_not_valid_complete。 |
| B05 | GUID主键冲突为SQLite 19/1555及resource_base_expected.resource_guid；路径冲突为19/2067及resource_base_expected.logical_path。两个独立库均保留第一身份及expected_count=1，无部分增长；缺result的Complete精确拒绝。 |
| B06 | 清单外result在AddResult身份检查精确拒绝resource_base_result_identity_mismatch；本例实际writer事务回滚，候选building、results/Facts均0，无封存hash，不称为外键验证或持久化invalid。 |
| B07～B09 | 分别仅Status为Unsupported/Incomplete/Invalid，CanCommit仍true、Reason仍complete，其余完整result及五条观察Facts不变；Complete精确拒绝resource_base_not_valid_complete。 |
| B10 | 仅CanCommit=false，Status仍Complete，其他字段及五条观察Facts不变；同一精确终结拒绝。 |

B04～B10包含B05两个子项，各失败候选均为未封存且无hash；空publication的Publish精确拒绝resource_base_hash_missing、active不可用、条目0。在独立合法G1 publication尝试发布为G2也同码拒绝；发布树全部目录/文件清单及hash不变，G1持有和关闭重开后的全部query字段匹配，G2不产生条目。观察Facts只作为未发布候选内容留证，不成为Published。

运行绑定source SHA256=`41526e4950f3f1e4c3e2f320cb4131df3aacf2fd400ae5c7a92e52a1709b8aeb`，harness build SHA256=`aabbe19d821f519247ffa604cc0126dbdc2028cb0fc2191919ab16ede2f73b4a`，production build SHA256=`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`。修改前备份、停写冻结及运行绑定的438文件清单已逐一核对；仅测试/Program/runner三文件相对F4变化，停写后和运行后漂移均0。

证据：[result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186behavior20261030a/result.json)、[behavior manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186behavior20261030a/task186-base-behavior-control-manifest.json)。behavior-plan与逐项报告原始/导出内容相同，SHA256分别为 `e4d9a75e75dde104774548dd22b4d3394186d7aeef263825da42bb0a3698386b` 和 `af8f58aabdd2dfc695527a405be2d6ed2f8abdb2cf5152f1b8fc108486f0b5bc`，主会话重新计算匹配。运行根已移除，计划和完整明细在独立evidence根保留。

实现停写后主会话限定只读复核本片：正常snapshot/query完整字段及关闭重开、负控唯一变化和实际落盘内容、拒绝原因、空根/G1隔离、精确runner准入、原始/导出及source/build绑定。未发现需返修项，git diff --check通过；未派发独立Verifier、未扩展审核或追加测试。

B01～B10在本开发切片关闭，F1～F4均保持已处理；冻结32项主控制现均有各自分批运行证据，来源仍分属不同source快照。本轮只实际执行B组，不导入或重跑H/P/Q/L/C/I，不宣称当前source统一32/32 PASS，也不新增全量协调入口。第一阶段最终收口仍需明确历史证据使用边界和已列延期项；不将本片等同于生产/性能验收。

生产旧查询实际退出、attached SQLite原生user_version、真实输入接线、Unity、FullBuild、增强执行、正式消费者/生产路由及性能均保持既有OPEN/未验收边界；真实Provider逐条诊断比对及缺少样本的Animation引用类型也不由生成控制替代。Base和生产实现未改，未提交、未push、未部署。

## 40. 第一阶段收口对齐、双层版本决定及剩余证据（2026-10-30）

本轮按用户“继续”只梳理第一阶段收口，没有新增实现、构建、控制运行或独立审核。与B组运行绑定的438文件重查漂移0。历史source清单对照确认：H/P/Q/L/C各原运行之后，Base store、AggregatorDatabase、Base query及三个验证入口文件已经变化；I组F3之后只变化三个测试/入口文件，核心实现未变。因此所有历史PASS保留在原source，不能直接提升为当前稳定source的统一验收。

### 已由用户明确处置的布局差异

用户选择“保留当前布局，明确两层版本职责并修订原设计”。第2节已同步修订：共享聚合器SQLite原生user_version=5；Base自有schema_version=18601，由Base头、逻辑hash、manifest、active和query分别承载/复检。该决定关闭“必须改主库为18601或新增attached子库”的设计待办，不是把原生版本实际执行成18601，也不引入生产迁移。当前版本赋值由源码与既有机制确认；后续收口运行应在同一正常共享候选中显式读取PRAGMA及Base头，记录5/18601，补足双层版本的直接观察证据。

### 证据账本（仅索引，不执行或聚合控制）

| 范围 | 证据归属 | 当前可用结论及限制 |
| --- | --- | --- |
| B01～B10 | task186behavior20261030a | 十项及五个具名子项实际通过；是当前最新source运行。 |
| I01～I08 | task186lifecycle20261030a | 八项均在F3实际重跑，各自子项与相邻回归通过；之后核心实现无变化，仍属于F3 source证据。 |
| H01～H04 | task186hash20261029b | 四个ID的候选篡改控制通过；H04冻结的发布副本篡改/打开拒绝子断言尚无对应专门证据。 |
| P01～P04 | task186publisher20261029 | 四故障点有原source证据，后续F1～F3修改了候选及复制重开校验。 |
| Q01 | task186query20261030a | Q01通过，但该运行整体因Q02观测异常失败；不能改写成全组成功。 |
| Q02/Q03 | task186query20261030b | 两项在重新准入运行通过；没有导入Q01。 |
| C01 | task186cancel20261030a | pointer提交前取消和旧代保护有原source证据。 |
| L01/L02 | task186legacy20261030a | 共享v5窄基线/旧入口拒绝/普通构建隔离有原source证据；新加selector及F1～F3之后未重验。 |
| F4退役 | task186draftretirement20261030a | D01～D03通过，不是Base主控制；生产旧查询退出仍为另一OPEN项。 |
| Infinity/Export | 第14节task186-base-snapshot-20261029T091837Z-67dea5b2 | 16组/48入口及Export功能通过；保留整体清理STOPPED和采样WARNING，不以此要求重复解析。 |

“32项各有ID运行报告”只说明报告分布，不代表32项的全部冻结子断言均已关闭。H04历史控制只修改candidate后尝试Publish，没有实际修改已发布库副本；Q03坏数据库hash控制与之相关，但没有交换已发布Facts ordinal，不能替代这一具名子断言。第39节的分批证据结论按本节限度使用，不回写旧报告或生成全32项PASS。

### 建议下一片：补齐H04并重新执行当前H组四项

只修改TASK-186测试、Program/runner对应H组精确计划/导出和任务文档，Base实现不先行调整。使用新RunId及新空根，保留原H组证据，执行H01～H04各一次；H04包含候选与发布副本两个固定子项。正常fixture复用真实SingleWriter生命周期，不恢复已删除草稿或缺少真实attempt的成功候选。

H04候选子项保持原要求：封存合法双Fact候选，只交换两条不同Fact的ordinal，核对变化仅ordinal、逻辑hash变化、Publish精确拒绝resource_base_logical_hash_invalid、无发布副作用。发布副本子项先真实发布合法G1并关闭连接，在自有隔离目录复制完整publication，再只交换复制库的两条Fact ordinal；manifest/pointer不改，复制库ReadSnapshot精确拒绝resource_base_logical_hash_invalid，复制根OpenActive精确拒绝resource_base_active_hash_invalid，不回退。原G1发布树/DB/pointer hash不变，原根重开完整payload仍相等。正常共享候选另外读取PRAGMA user_version=5与resource_base_snapshot.schema_version=18601；这是用户已确认双层版本的正向观察，不计新主控制。

计划先于输入，runner固定H01～H04及H04两个子项、精确错误、完整payload/副作用、零pending/imported/first_failure、原始/导出hash与source/build绑定，移除该组仅看计数的旧导出准入。拟沿用两图各一次locked restore/build、300秒上限、1GiB观测上限，无额外子进程；首个意外失败停止、零自动修复/重试。此处仅提出具体切片，尚未改H组或运行。

H组收口之后，再分别冻结P四项、Q三项、L两项、C一项在稳定源码上的定向回归，共十项；连同H四项对应需更新的历史十四项。每组保留独立入口/报告和明确预算，不新增全32协调器，不导入历史结果，也不因此自动重跑已通过B/I。是否需要更新I证据取决于后续是否改变核心实现；测试接线变化本身不等于资源行为失败。当前仅确定必要边界，不在本轮启动这些回归。

### 第一阶段关闭条件和后续责任

第一阶段当前是PHASE1_SLICES_PASS / CLOSEOUT_PENDING：已有实现和分片证据，仍需H04子断言及受F1～F3影响的历史分组收口回归，再进行停写后的限定只读复核。没有新发现或扩大审核；本轮整理的是已冻结断言、已有变化及历史证据范围。

生产旧查询DEPRECATED / EXIT_REQUIRED保持OPEN，必须在正式查询接线前列清现有消费者的替代/弃用和退出里程碑；开发草稿退役不能代替它。真实输入接线应另立切片，优先已有封存Material/Animation，绑定当前source与独立预期；不会默认读取原工程、启动Unity或FullBuild。缺样本的PPtrCurve及非空事件对象引用继续按用户决定暂缓；真实Provider逐条诊断比对、增强任务及详细语义、正式wire/消费者/生产路由和性能都不由本阶段生成证据代替。未提交、未push、未部署。

## 41. H04补齐及当前H组唯一运行计划（2026-10-30）

用户“继续”后按第40节下一片实施：仅修改TASK-186测试和runner的H组精确计划/报告/导出，以及两份文档；Program已有H组入口可复用，未改。修改前四文件/git状态备份保存在 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-hash-closeout-preparation-20261030a/`，与B组绑定的438源码/配置文件修改前漂移0。无子agent，不改Base store/query/publisher、聚合器或生产代码。

selector继续使用 `focused-task186-base-hash-controls`，唯一新RunId=`task186hashcloseout20261030a`；旧H报告和失败记录不动。新报告/计划/导出schema为v2，固定H01～H04和H04.candidate/H04.published-copy两个子项，计划含完整正常payload、真实消息及精确修改表/列/新值/行数，先于候选输入落盘；报告逐项更新，首个意外失败保留pending/first_failure。计划/报告各写原运行根及独立evidence根，两份内容hash相等并绑定source/build。

H01～H04使用真实SingleWriter成功attempt及原始批次凭据；正常snapshot完整字段先与计划比较。每项捕获所有应用表（不含SQLite内部表）的列名及有类型原始行，规范排序后独立推演唯一允许变化：H01 expected.strategy_version一行、H02 diagnostic.code一行、H03 deferred.field_path一行、H04两条不同Fact的ordinal交换。实际变更后逐表逐列逐值核对，不允许顺带改summary/hash/proof或其他数据；逻辑hash必须变化，ReadSnapshot及Publish均精确拒绝resource_base_logical_hash_invalid，publication无条目/active不可用。

H04另真实发布合法G1，关闭连接后复制完整自有publication目录，确认复制树及正常query/snapshot与原始输入相等，再仅交换复制DB的两个ordinal。复制DB直接ReadSnapshot精确拒绝logical hash，复制根OpenActive精确拒绝resource_base_active_hash_invalid；manifest/pointer保持原值，只有复制DB的文件hash变化。原G1完整发布树hash及关闭重开query保持不变。候选和发布副本的正常共享DB均显式读取原生user_version=5、Base头schema_version=18601；失败即停，不把元数据版本冒充原生头。

runner从固定计划独立复核全表精确变化、正常payload、四项ID/两个子项、精确错误、无副作用/原G1保护、原始导出hash及source/build绑定，替换旧的仅计数准入。PowerShell AST语法检查与git diff --check通过。唯一运行按两图各一次locked restore/build、300秒总上限及既有1GiB观测上限，无额外子进程；首失败停止、零自动修复/重试。当前为运行前记录，无本轮PASS，不执行P/Q/L/C/B/I/D，不新增全32协调器。

## 42. H组当前源码通过、H04缺口及双层版本观察关闭（2026-10-30）

唯一RunId `task186hashcloseout20261030a` / `focused-task186-base-hash-controls`执行成功：`total=4 / passed=4 / imported=0 / pending=[] / first_failure=null`，固定H04.candidate/H04.published-copy两个子项实际通过。整体exit=0、status=success、62.755秒；harness/production各一次locked restore/build均零警告/零错误，无额外子进程、零重试，cleanup=removed、persistent environment=unchanged。本节为第41节运行前计划的实际结果。

| 范围 | 已观察结果 |
| --- | --- |
| H01 | 仅一行expected.strategy_version变化，逻辑hash变化，ReadSnapshot和Publish均精确拒绝resource_base_logical_hash_invalid。 |
| H02 | 仅一行Diagnostic.code变化，同一精确拒绝。 |
| H03 | 仅一行DeferredField.field_path变化，同一精确拒绝。 |
| H04.candidate | 两条不同Fact仅ordinal互换，逻辑hash变化，直接重开和Publish均精确拒绝logical hash；publication条目0、active不可用。 |
| H04.published-copy | 先真实发布/关闭/复制完整publication并验证正常副本；交换复制DB的两个ordinal后，ReadSnapshot精确拒绝resource_base_logical_hash_invalid，OpenActive精确拒绝resource_base_active_hash_invalid。 |
| 双层版本 | 四个正常共享候选及合法发布副本均实际读取到PRAGMA user_version=5、Base schema_version=18601；不是从Base常量推断原生头。 |

四个候选和发布副本均捕获14张应用表的列名及完整行，C#与runner分别按冻结表/列/行数推演允许变化后全表比较；Base header/hash、attempt凭据和其他表内容不变。每个失败候选的独立publication根条目0/active不可用。发布副本中仅 `generations/g1/resdb.sqlite` 文件hash变化，pointer/manifest及其他文件保持原值；没有重写hash以消除拒绝。原G1发布树全部路径/文件hash完全不变，第一次查询及关闭后重开的完整payload匹配独立预期；拒绝副本时没有返回原G1作为fallback。

运行source SHA256=`9f13b328aecdf6998d5f267385f99637a83b05cf487bfc2fb7463130de9d3c6c`，harness build SHA256=`33eb3dce3743034e1cff0ae2c167969aa2d58d6392d1dce9a74f64f3afd661ec`，production build SHA256=`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`。B组source之后仅测试/runner两文件变化，核心实现/Program未改；438个停写冻结及运行绑定文件漂移均0。

证据：[result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186hashcloseout20261030a/result.json)、[hash manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186hashcloseout20261030a/task186-base-hash-control-manifest.json)。计划/报告原始与导出内容相同，SHA256分别为 `14c4ce563f4a11eb62457409b1be832dccdf27ae6182999cb6c45cf84c07d4b5` 和 `7dd3b659a7b2fcb9a5d7b1cd488c3d59504ed93b2b5d58fae033dde150e3c40e`，主会话重新计算匹配。运行根已移除，独立evidence保留；旧H组失败及通过记录均未覆盖或导入。

停写后主会话只读复核本片H04及相邻H组/双层版本：精确变化、直接snapshot与active两条拒绝路径、原G1保护、完整正常payload、v2精确准入及source/build/原始导出绑定均匹配，未发现返修项，git diff --check通过。未派发独立Verifier、未扩展审核或追加运行。

H04发布副本缺口在本片关闭，H01～H04具备本轮当前source证据，用户已确认的双层版本也有直接观察；不再保留“必须新增attached子库/原生18601”的待办。第一阶段仍为CLOSEOUT_PENDING，剩余为P四项/Q三项/L两项/C一项的定向收口回归共十项，下一片建议先固定P01～P04的精确计划/证据再执行。B/I/D及其他组未重跑，不将不同source汇总为当前统一32/32。生产旧入口退出、真实输入、Unity、FullBuild、增强执行、正式wire/消费者/生产路由与性能仍保持各自边界；未提交、未push、未部署。

## 43. P01～P04当前源码收口实现及唯一运行计划（2026-10-30）

用户“ok 继续”后推进P组收口。修改前四文件/git状态保存在 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-publisher-closeout-preparation-20261030a/`，与H组绑定的438源码/配置文件修改前漂移0。仅修改TASK-186测试、runner的P组计划/精确导出及两份文档；复用已有Program selector，不改Base/聚合器/publisher/query或生产代码，无子agent。

selector=`focused-task186-base-publisher-faults`，唯一新RunId=`task186publishercloseout20261030a`。计划/报告/导出schema为v2，固定P01～P04及AfterCandidateCopy/BeforeGenerationCommit/AfterGenerationCommit/AfterActivePointerTempWrite四点。正常G1/G2各两资源、两Fact、两Diagnostic、两延期字段，GUID相同、SourceHash和payload不同，完整descriptor身份；真实SingleWriter生命周期及凭据均经正常snapshot复检。计划先于候选输入落盘，包含两代独立完整预期/消息、精确异常类型/消息、到达点序列、每点一次注入和预期遗留物；报告逐项更新，首意外失败记pending/first_failure并抛出，不导入旧P报告。

每例先发布G1并保持其query，在发布G2对应点抛出一次精确InjectedPublicationException。P01/P02各保留一个未提交staging，G2最终目录/临时指针均无；P03提交G2但不激活，staging/临时指针无；P04提交G2并保留一个G2临时指针，staging无。实际注入到达点必须为截至该点的完整前缀，注入计数1，不能仅以任意IOException算通过。

四项均比较active原始字节及SHA256、G1完整发布子树/DB hash、保持的G1完整query及关闭重开结果；以G2身份查询旧视图精确拒绝resource_identity_mismatch。对未提交staging或已提交未激活G2，关闭连接后重开snapshot核对完整payload/逻辑hash，复制DB全文件hash须与源候选相等；manifest/临时指针分别核对实际代、schema、DB bytes/hash、逻辑hash及scope。直接检查未激活库属于验证取证，不把其认定为active Published。

所有query连接关闭后，同步封存各例G1/G2实际SQLite副本、前后active原始文件、G2 manifest，以及P04临时指针，共21个取证文件；连同计划/明细合计23文件。写原运行根和独立evidence根，runner逐文件比较hash，绑定正常payload/注入/遗留物、source/build；每文件最多32MiB、证据总量最多256MiB。同步复制在测试返回/runner清理之前完成，不在清理并发窗口复制构建目录。原publisher在故障时保留遗留物的事实由完整树及实际副本留证，运行根随后可按runner原清理规则移除。

PowerShell AST语法和git diff --check通过。唯一正式运行拟两图各一次locked restore/build、300秒总上限及既有1GiB观测上限，无额外子进程，首失败停止、零自动修复/重试。当前为运行前记录，无本轮P组PASS，不执行Q/L/C/B/I/H/D，不新增全32协调器，不触碰真实输入/Unity/FullBuild/生产active。

## 44. P01～P04当前源码通过及限定复核（2026-10-30）

唯一RunId `task186publishercloseout20261030a` / `focused-task186-base-publisher-faults`成功，精确 `total=4 / passed=4 / imported=0 / pending=[] / first_failure=null`。整体exit=0、status=success、46.277秒；两图各一次locked restore/build均零警告/零错误，cleanup=removed、persistent environment=unchanged，无额外子进程、运行零重试。第43节为运行前计划，本节为实际结果，旧P记录不覆盖/导入。

| 控制 | 实际注入与遗留物 |
| --- | --- |
| P01 | 仅到达AfterCandidateCopy并精确注入一次；1个staging，G2未提交，临时指针0。 |
| P02 | 到达AfterCandidateCopy/BeforeGenerationCommit，后一点精确注入一次；1个staging，G2未提交，临时指针0。 |
| P03 | 到达前三点，AfterGenerationCommit精确注入一次；staging=0，G2已提交未激活，临时指针0。 |
| P04 | 到达完整四点，AfterActivePointerTempWrite精确注入一次；staging=0，G2已提交未激活，保留1个G2临时指针。 |

四项均核对InjectedPublicationException的具体point和完整消息，实际到达序列/注入计数等于计划。G1/G2各有两资源及非空Facts/Diagnostics/延期路径，完整snapshot与独立计划相等。注入前持有的G1 session在失败后仍返回全部G1字段；关闭后OpenActive仍为G1，G2身份在旧视图精确拒绝resource_identity_mismatch。active原始字节及SHA256前后一致，G1完整发布子树和DB SHA256不变。未提交staging或未激活G2的真实DB关闭重开后，完整内容/逻辑hash匹配G2正常候选，全文件hash也相等；manifest和P04临时指针均指向G2且bytes/hash/schema/scope一致，不能因此记作active Published。

清理前所有query句柄关闭后，已同步封存8个实际SQLite、8份前后active、4份G2 manifest、1份P04临时指针，共21个取证文件；连同计划/明细共23文件，总1,365,764字节。原始/导出逐文件hash均相等，主会话再次计算23份hash零差异。故障现场由完整树、实际数据库及控制文件留证，runner随后移除运行根；未与清理并发复制构建或fixture目录。

运行source SHA256=`7a5e39f421665579a450b9cb1d8a29dccf27ed8bc12fa4b2c2a48fd0797f1c82`，harness build SHA256=`67d7df66b7a0ef4fcb380c8ab939dd02c40597e44adf92d38cfe25e7333c4c57`，production build SHA256=`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`。与H组source相比仅TASK-186测试/runner两文件变化，核心实现/Program未改；438个停写冻结和运行绑定文件漂移均0。

证据：[result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186publishercloseout20261030a/result.json)、[publisher manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186publishercloseout20261030a/task186-base-publisher-control-manifest.json)。publisher-plan SHA256=`494a78ae6b6b7fac211ed69f7f87cb9e91c9edd07178d29cb81269790b64601e`，逐项报告SHA256=`cd0c13905842f0a0caba2367a7fdfee3ea7f1c8ee55f0e29c5a6ca6d941d328e`；其余实际DB/控制文件的hash和bytes见manifest。所有证据位于独立evidence根。

停写后主会话限定只读复核P组及相邻故障/旧代保护：独立预期、具体注入点/次数、完整query/snapshot、active原始字节、遗留物和实际取证副本、v2精确准入及source/build绑定均匹配，未发现返修项，git diff --check通过。无独立Verifier子agent，未扩展审核或追加测试。Base/publisher/生产实现未改。

P01～P04在本片收口；第一阶段仍待Q01～Q03、L01/L02、C01共六项定向回归，下一片建议先推进Q组当前源码的固定视图/跨进程重开/坏发布拒绝。B/I/H/D等本轮未运行，不宣称当前source统一32/32。双层版本沿用用户确认的5/18601；生产旧入口退出、真实输入、Unity、FullBuild、增强执行、正式wire/消费者/生产路由及性能边界不变，未提交、未push、未部署。

## 45. Q01～Q03当前源码收口实现及唯一运行计划（2026-10-30）

用户“继续”后推进Q组当前源码收口。修改前四文件及git状态保存在 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-query-closeout-preparation-20261030a/`；与P组绑定438文件修改前漂移0。仅修改TASK-186测试、runner及两份文档，复用既有Program selector，不改Base、聚合器、publisher、query或生产代码，无子agent。

唯一新RunId=`task186querycloseout20261030a`，selector=`focused-task186-base-query-controls`。v2计划在输入前落盘，固定Q01/Q02/Q03、两资源两代完整预期、真实SingleWriter生命周期消息、四项子进程拒绝输入、两种独立篡改、具体错误、取证文件与source/build绑定。报告逐项更新，精确total=3/imported=0，首意外失败停止；原Q组失败及后续剩余项报告不覆盖、不导入。保留remaining selector的精确两项支持，本轮不运行该入口。

Q01发布G1后保持旧session，再发布G2：前后旧session均全字段匹配G1、新session全字段匹配G2；相同GUID配G2身份对旧session精确拒绝resource_identity_mismatch。比较G1完整子树不变、active原始字节确实从G1切至G2并导出，包含descriptor身份、Facts、Diagnostics及延期字段。

Q02关闭所有父查询连接后只启动一个新进程，30秒/1GiB上限、100ms采样；保留此前退出采样窄修复，不把正常运行视为确定性竞态复现。新进程从active重开G2并逐字段比较，wrong project/instance/config三项独立精确拒绝resource_base_project_identity_mismatch，scope外GUID精确拒绝resource_not_in_scope。完整child receipt、实际输入/错误和父子PID、exit、预算/采样回执绑定；前后发布树不变。stdout/stderr及两份receipt在清理前同步导出。

Q03合法真实生命周期候选作为file root精确观察IOException，未发布目录返回null，候选树不变。两种篡改各独立发布合法G1/G2并先核对完整查询：manifest仅修改generation为wrong-generation，精确拒绝resource_base_manifest_invalid；数据库仅改两条诊断code为tampered，精确拒绝resource_base_active_hash_invalid。14张应用表独立比较、manifest语义比较及全发布树确认只修改对应一个G2文件。拒绝未返回fallback；active原始字节仍指G2，G1完整树不变，显式直开G1仍全字段匹配。保留两例各自manifest前后、active前后及实际数据库副本。

共16个取证文件，连计划/明细共18文件，原运行根与独立evidence同步双写，runner逐文件比较hash、字节与内容绑定；单文件最多32MiB、合计最多256MiB。唯一正式运行两图各一次locked restore/build、总上限300秒、既有1GiB观测；仅Q02一个子进程，不预跑其他构建/测试。实现停写冻结438文件后执行，首异常停止、零自动修复/重试；结束后仅本片与紧邻回归只读复核，不派独立Verifier、不扩为全面审计。

本节为运行前记录，无本轮Q组PASS。L01/L02/C01仍pending；不重跑其他组、不建全32协调器，不将不同source历史结果合并为当前统一32/32。真实资源、Unity、FullBuild、增强、正式wire/消费者/生产路由、性能及生产旧入口实际退出保持各自既有边界，未提交/push/部署。

## 46. Q01～Q03当前源码通过及限定复核（2026-10-30）

唯一RunId `task186querycloseout20261030a` / selector `focused-task186-base-query-controls`成功，精确 `total=3 / passed=3 / imported=0 / pending=[] / first_failure=null`。整体exit=0、status=success、47.475秒，两图各一次locked restore/build均零警告/零错误，cleanup=removed、persistent environment=unchanged，运行零重试。第45节是运行前计划，本节为实际结果；原Q组失败及剩余项通过记录均保留，没有导入旧结果。

| 控制 | 本轮观察 |
| --- | --- |
| Q01 | G1发布前后持有session均返回两资源完整G1；新session返回完整G2，含descriptor身份、Facts、Diagnostics和延期字段。active原始文件从G1切至G2，G1完整树不变，G2身份对旧视图精确拒绝resource_identity_mismatch。 |
| Q02 | 唯一子进程PID82760，与父58440不同；重开G2完整payload匹配，project/instance/config三项精确拒绝resource_base_project_identity_mismatch，scope外GUID拒绝resource_not_in_scope。发布树不变，stdout/stderr均空，exit=0，receipt完整。 |
| Q03 | 合法候选file root精确IOException、未发布目录返回null且候选树不变。独立manifest代号篡改拒绝resource_base_manifest_invalid；独立数据库两条diagnostic.code篡改拒绝resource_base_active_hash_invalid。14表和完整树证明每例仅目标文件变化，G1树及完整直开查询不变，active字节仍指G2，无fallback返回。 |

Q02父进程receipt用时211ms，报告行含后续取证为214ms；100ms采样1次，观测峰值46,530,560字节，budget_exceeded=false、exit_during_sample=false。所有数值在30秒/1GiB上限内；本次正常退出没有触发采样竞态，不表述为确定性复现或性能结果。未额外启动其他验证子进程。

两代计划各19条真实SingleWriter生命周期消息、两资源完整预期；18份同步封存证据共512,487字节，runner已在清理前比较原始/导出hash及逐项内容，主会话随后重新计算全部hash/bytes均匹配。438个停写冻结文件及运行source绑定文件漂移均0；相对P组仅测试/runner两文件变化，核心实现和Program未变。

来源source SHA256=`94e35ac3d615ec895b28bccef1f4d5f62432aa775d7658236fe3b5bdf72d78a1`，harness=`57cc7df5b2fc30591b9b73fda88df84b3e9fd5f1ffa8053bd65862fd9969e480`，production=`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`。计划/明细SHA256分别为 `d91046b55ac3b5ceb6481cd53e2adabc3b7c6039df89bc9d0690b51aaae01038` / `b3c2208ba74a4ee0fd83fd2e738065a8457bcdf5c590fcfc056ecfeba3a06c4b`。

证据：[result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186querycloseout20261030a/result.json)、[query manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186querycloseout20261030a/task186-base-query-control-manifest.json)、[逐项明细](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186querycloseout20261030a/task186-base/task186-base-query-controls.json)。运行根已移除，独立evidence保留。

停写后主会话限定只读复核Q组及其紧邻身份/发布保护：完整payload和descriptor、四个实际子进程拒绝输入、两种精确篡改/错误、无fallback与G1/指针保护、v2精确准入及原始导出/source/build绑定均匹配，未发现返修项；脚本AST和git diff --check通过。未派独立Verifier，没有扩展审核或追加运行。

Q组在本片收口。第一阶段仍为CLOSEOUT_PENDING，还剩L01/L02/C01三项定向回归，下一片建议先固定L组隔离准入，再处理取消控制C01。B/I/H/P/D等本轮未运行，不将不同source历史报告拼为当前统一32/32。用户确认的同库5/18601双层版本沿用；生产旧入口实际退出、真实输入、Unity/FullBuild、增强执行、正式wire/消费者/生产路由及性能保持各自既有边界。未提交、未push、未部署。

## 47. L01/L02当前源码收口实现及唯一运行计划（2026-10-30）

用户“继续”后推进L组定向收口。修改前四文件/git状态保存在 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-legacy-closeout-preparation-20261030a/`，与Q组绑定438文件修改前漂移0。仅改TASK-186测试/runner及两份文档，不改Base、聚合器、publisher、query、Program或生产实现，无子agent。复用selector=`focused-task186-base-legacy-isolation`，唯一新RunId=`task186legacycloseout20261030a`。

v2计划在生成输入前固定L01/L02、三份封存文件hash、实现前完整v5 snapshot和逻辑hash、旧入口coverage/staging两分支实际输入、普通active/manifest原始JSON与仅替换schema的开发JSON、具体异常及错误、14个开发selector/子入口、两程序集元数据禁入项、七个取证文件和source/build。报告逐项更新，total=2/imported=0，首意外失败停止，旧L组报告不导入。开发selector已从原九项扩为当前14项，本片逐项验证全部14项。

L01沿用实现前封存CollectBaseline.cs的相同输入/写入顺序，仅把反射适配换为直接类型调用；关闭前后逻辑hash均须等于2ae7c877da1e1d443ea1ca020c75c67ce1aa64230a4798d955ca6f6f079dea52。完整重开snapshot与经hash核实的历史snapshot独立比对，当前生成库副本和snapshot同步封存。封存collector/历史DB/snapshot只读取文件hash与snapshot JSON，不打开历史数据库，前后hash逐项不变。旧入口两分支各传不存在DB，均须先精确拒绝legacy_query_entry_retired_for_task186_base；记录完整generation输入、DB前后不存在和整树不变，不恢复旧响应兼容套件。

L02保留唯一独立观察子进程，从本轮普通Sidecar输出的ProjectService/Aggregator程序集调用构造、Parse和Program.Main，专用AssemblyLoadContext及实际路径必须对应普通图。开发coverage精确拒绝coverage_policy_invalid且不创建DB；两种普通v5控制正向Parse及重新序列化须与输入原始canonical JSON相同，仅替换schema的两种开发控制分别拒绝publication_schema_mismatch；14入口逐项exit=1并包含其Unknown argument。实际输入及异常完整类型/code写入child receipt。

PE元数据检查这两个定义Base接线的普通程序集，不含ResourceBase/Task186类型、PublishBase/AttachResourceBaseStore方法及14个selector字符串；每份实际路径/hash和正数type/method计数绑定。runner在清理前核对两图根、实际harness 4bin/4obj与production 5bin/5obj、目录清单完全一致且无reparse、无互相嵌套；普通元数据路径必须在本轮production Sidecar目录。child完整回执、图隔离清单和source/build精确绑定，不能用普通构建成功代替运行。

七份取证文件加计划/明细共九份，原运行根与独立evidence同步双写，runner逐文件hash/bytes及内容绑定；单文件32MiB、总量256MiB。唯一正式运行两图各一次locked restore/build、300秒总上限和既有1GiB观测；L02仅一个子进程，30秒/1GiB、100ms采样，保留已确认退出时结束采样的窄处理，只停止本控制创建的进程。无预跑、无自动修复/重试；冻结438文件后运行，结束仅本片及相邻回归只读复核，不派独立Verifier或扩展审计。

脚本AST语法及git diff --check通过；本节为运行前记录，尚无本轮L组PASS。C01仍pending，其他组不重跑，不新增全32协调器、不拼接历史为统一32/32。生产旧查询实际退出、真实资源、Unity/FullBuild、增强执行、正式wire/消费者/生产路由和性能边界保持既有状态；未提交、未push、未部署。

## 48. L01/L02当前源码通过及限定复核（2026-10-30）

唯一RunId `task186legacycloseout20261030a` / selector `focused-task186-base-legacy-isolation`成功，精确 `total=2 / passed=2 / imported=0 / pending=[] / first_failure=null`。整体exit=0、status=success、44.676秒，两图各一次locked restore/build均零警告/零错误，cleanup=removed、persistent environment=unchanged，运行零重试。第47节为运行前计划，本节为实际结果；原L组报告保留，未导入历史结果。

| 控制 | 本轮观察 |
| --- | --- |
| L01 v5基线 | 关闭前/重开后逻辑hash均为2ae7c877da1e1d443ea1ca020c75c67ce1aa64230a4798d955ca6f6f079dea52。完整snapshot匹配封存实现前预期，schema_version=5、valid_complete、assets=2、completed_attempts=2、evidence=2、edges=1；生成DB副本65,536字节，文件SHA256也与封存DB相同。 |
| L01 旧入口 | coverage/staging两个独立实际输入均精确拒绝legacy_query_entry_retired_for_task186_base，不存在DB前后均未创建，整个case树不变。封存collector/历史DB/snapshot前后hash均不变，历史DB只读取文件hash，没有打开或修改。 |
| L02 普通代码 | 独立子进程加载本轮普通ProjectService/Aggregator。开发coverage拒绝coverage_policy_invalid且不创建DB；普通v5 active/manifest两项Parse及canonical往返成功；仅替换schema的两种开发控制均精确拒绝publication_schema_mismatch；当前14个开发selector/子入口均exit=1并包含对应Unknown argument。 |
| L02 元数据及隔离 | 普通ProjectService实际1,395类型/14,324方法，Aggregator 216类型/2,638方法；ResourceBase/Task186类型、PublishBase/AttachResourceBaseStore方法、14 selector字符串命中均0。普通程序集路径/hash与独立加载上下文匹配；harness实际4bin/4obj、production实际5bin/5obj，清单一致且各属本图、互不嵌套、无reparse。 |

L02唯一子进程PID58420，父PID21880，exit=0，用时681ms、100ms采样5次、观测峰值59,588,608字节，budget_exceeded=false、exit_during_sample=false，stdout/stderr均空。符合30秒/1GiB边界；正常退出未触发采样竞态，不作为确定性竞态复现或性能收益证据。没有额外验证子进程。

九份同步封存证据共151,370字节，runner在清理前比较全部原始/导出hash及内容绑定，主会话运行后重新计算hash/bytes全部匹配。438个停写冻结及运行source文件漂移均0；相对Q组仅测试/runner两文件变化，核心实现及Program未变。运行根已移除，独立evidence保留。

source SHA256=`447c884daa0ba42eb46b49b7700e418b211ba9ff656fa5aa1bca989ce60264c5`，harness=`83125d631ddd179489f003489661b0c95e3dfe19504a4b0682266bc0cdd23304`，production=`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`。计划/明细SHA256分别为 `147152a8d8a341d409db3a2c0ab2da6c662ee47592547fca07361ccea371a651` / `d6da4a6ac1a7d08964d18c6c374725f0c7fdfc2ab9bb6a8130335f953eaa47c1`；child receipt=`2671b7c5a37ba9824db77b62781b45ea3af16ab81b3fb62e4eb9f399bc15a34d`。

证据：[result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186legacycloseout20261030a/result.json)、[legacy isolation manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186legacycloseout20261030a/task186-base-legacy-isolation-control-manifest.json)、[逐项明细](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186legacycloseout20261030a/task186-base/task186-base-legacy-isolation-controls.json)。

停写后主会话仅只读复核L组及相邻共享v5/开发隔离：封存输入/快照独立绑定、两个旧入口精确拒绝、普通正向解析及三种开发输入具体异常、14入口逐项拒绝、两PE元数据/实际路径、bin/obj图隔离及PID/预算、source/build/原始导出全部匹配，未发现返修项。脚本AST与git diff --check通过；无独立Verifier、未扩展审计、未追加构建/运行。

L组在本片收口，第一阶段仍为CLOSEOUT_PENDING，仅剩C01取消控制当前源码定向回归。其他组本轮未重跑，不把不同source历史结果拼为当前统一32/32；普通程序集拒绝及隔离证据不等于正式Sidecar服务/生产消费者端到端验收，旧查询DEPRECATED / EXIT_REQUIRED的实际退出仍未完成。同库5/18601双层版本、真实输入、Unity/FullBuild、增强执行、正式wire/消费者/生产路由及性能保持各自既有边界。未提交、未push、未部署。

## 49. C01当前源码收口实现及唯一运行计划（2026-10-30）

用户对齐第一阶段责任后“ok 继续”，仅推进C01。修改前四文件/git状态保存在 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-cancellation-closeout-preparation-20261030a/`，与L组绑定438文件修改前漂移0。只改TASK-186测试/runner及两份文档，复用现有selector=`focused-task186-base-cancellation`，唯一新RunId=`task186cancelcloseout20261030a`；核心Base/聚合器/publisher/query、Program及生产实现不改，无子agent。

v2计划在输入前固定C01、两资源G1/G2完整预期及真实SingleWriter生命周期消息、取消点AfterActivePointerTempWrite、精确异常System.OperationCanceledException、四点完整到达序列、Cancel恰一次、staging=0/G2 committed=true/pointer temp=1、六个取证文件和source/build。报告逐项更新，total=1/imported=0，首意外失败停止；旧C01结果不覆盖、不导入。

注入器仅记录实际到达点和调用CancellationTokenSource.Cancel，不伪造或主动抛出取消异常。Cancel前requested=false、后true；实际publisher在指针替换前ThrowIfCancellationRequested抛出精确OperationCanceledException，异常token必须等于传入token且CanBeCanceled/IsCancellationRequested均为true。四个到达点须完整依序出现，每点一次、Cancel一次；不接受其他异常作为取消成功。

G1发布后持有query，取消G2前后持有视图及关闭后从active重开均完整匹配G1，包括descriptor身份/有序Facts/Diagnostics/延期字段；两资源用G2身份对旧视图均精确拒绝resource_identity_mismatch。active原始字节和G1完整树/DB hash不变。G2目录允许已经提交，必须未激活、staging为空且保留恰一个G2临时指针；直接重开其snapshot仅用于取证，完整内容/逻辑hash及文件hash须与正常候选一致，manifest/临时指针的schema/代号/bytes/hash/scope逐项匹配。

全部query/store关闭后同步封存active前后、G1/G2实际DB、G2 manifest和临时指针六文件，连计划/明细共八文件。原运行根与独立evidence双写，runner逐文件比较hash/bytes，并独立核对完整payload/snapshot、取消实际状态、残留目录/临时指针、全发布树及source/build；单文件32MiB、总量256MiB。不在runner清理并发窗口复制构建目录。

脚本AST和git diff --check通过，冻结438文件后唯一正式运行：两图各一次locked restore/build、300秒总上限及既有1GiB观测，无额外子进程、无预跑、零自动修复/重试。结束后仅本片及紧邻回归只读复核，无独立Verifier，不新增全32协调器或重跑其他组。本节为运行前记录，无本轮C01 PASS；第一阶段仍CLOSEOUT_PENDING。真实资源、Unity/FullBuild、增强、正式wire/消费者/生产路由、性能及旧查询实际退出均维持各自边界，未提交/push/部署。

## 50. C01当前源码通过及限定复核（2026-10-30）

唯一RunId `task186cancelcloseout20261030a` / selector `focused-task186-base-cancellation`成功，精确 `total=1 / passed=1 / imported=0 / pending=[] / first_failure=null`。整体exit=0、status=success、41.729秒，两图各一次locked restore/build均零警告/零错误，cleanup=removed、persistent environment=unchanged，无额外子进程、零重试。第49节为运行前计划，本节为实际结果，旧C01报告保留且未导入。

实际依序到达AfterCandidateCopy、BeforeGenerationCommit、AfterGenerationCommit、AfterActivePointerTempWrite四点，Cancel恰一次，requested由false变true；由实际publisher抛出精确System.OperationCanceledException，异常token与传入token匹配，CanBeCanceled及IsCancellationRequested均为true。不是注入器伪造取消异常。

G1取消前持有、取消后持有和关闭后从active重开的两资源完整payload/descriptor均匹配预期；两资源G2身份对旧视图精确拒绝resource_identity_mismatch。active原始字节/SHA256前后相等，仍指G1，G1完整树与DB hash不变。G2实际已提交未激活，staging=0、pointer temp=1；直接snapshot重开完整内容、逻辑hash及数据库文件hash匹配正常G2候选，manifest和临时指针的代号/schema/bytes/hash/scope匹配。未宣称已提交G2目录回滚或提交后取消回滚。

八份同步证据共371,484字节，runner清理前逐项验证原始/导出hash/bytes、内容及source/build绑定；主会话运行后重新计算全部hash/bytes均匹配。438个停写冻结文件及运行source绑定文件漂移均0；相对L组仅测试/runner两文件变化，核心实现及Program未改。运行根已移除，独立evidence保留。

source SHA256=`6542bc4c13974b34d45643a07b3f8f639577f68e751313cca9773a95a441fe27`，harness=`983f8b46e667a106bf302b18024a82b70fd3f35a61faa301caef31ab89b9342a`，production=`2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`。计划/明细SHA256分别为 `ec63f341894ffb85fe03490e146d20c05e96555ee35aa552160343c05286a420` / `4c1ab21a3baac0bb1e95b05e1d22a896e1b8dd3760ae8a43f509028a589be8b9`。active前后=`de1dd777d8ed07b4f47f1704e0b6e05d2c673f8e755168475fa9d15bf1f1dc8d`，G1 DB=`742d84ec69f858750139abb64d899ba04e57b5c4618d2b2de7b6d230c6e5a408`，G2 DB=`713b27100eb48cca1095a0c7794511af248858e54b924e6e7f0b5e67ec499e85`。

证据：[result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186cancelcloseout20261030a/result.json)、[cancellation manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186cancelcloseout20261030a/task186-base-cancellation-control-manifest.json)、[逐项明细](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186cancelcloseout20261030a/task186-base/task186-base-cancellation-controls.json)。

停写后主会话仅只读复核C01及紧邻G1保护/实际取消/未激活G2：具体异常及token/状态、四点顺序/一次Cancel、完整查询和snapshot、原始指针/G1整树、G2副本/manifest/temp和source/build/原始导出均匹配，未发现返修项。脚本AST及git diff --check通过；无独立Verifier、未扩展审计、未追加构建或运行。C01在本片收口，第一阶段证据归属与后续边界见第51节。

## 51. 第一阶段生成输入开发验证收口及后续边界（2026-10-30）

按用户此前对齐的关闭条件，F1～F4已处理，H04发布副本子断言已补齐，受核心修复影响的H/P/Q/L/C定向收口全部完成，稳定停写后的各片限定只读复核均无返修项。第一阶段状态更新为 `PHASE1_DEV_CLOSEOUT_PASS / NEXT_PHASE_ALIGNMENT_PENDING`：只关闭本阶段harness开发实现与生成输入的分组验证；TASK-186后续接入与生产验收尚未完成。

以下是证据索引，不执行控制、不导入旧报告、不生成统一总PASS：

| 范围 | 最后实际运行 | 证据及结果节 |
| --- | --- | --- |
| B01～B10 | task186behavior20261030a | 十项及五个具名子项，第39节。 |
| I01～I08 | task186lifecycle20261030a | F3生命周期/实际凭据控制及子项、相邻回归，第34节。 |
| H01～H04 | task186hashcloseout20261030a | 四项，含H04.candidate/published-copy及同库5/18601直接观察，第42节。 |
| P01～P04 | task186publishercloseout20261030a | 四点各一次精确注入、旧代保护及遗留物，第44节。 |
| Q01～Q03 | task186querycloseout20261030a | 固定视图、唯一新进程及四拒绝输入、两种独立坏发布拒绝，第46节。 |
| L01/L02 | task186legacycloseout20261030a | 封存v5基线、旧入口开发库拒绝、普通程序集14入口/PE/图隔离，第48节。 |
| C01 | task186cancelcloseout20261030a | 实际取消token、旧代保护及未激活G2/临时指针，第50节。 |
| F4退役补充 | task186draftretirement20261030a | D01～D03不计Base主控制，第36节；开发草稿退役不代替生产旧入口实际退出。 |

本次仅只读对照以上七组各自source-inputs/result与C01冻结清单：各运行status=success；B/H/P/Q/L之后差异均只在TASK-186测试/runner两文件；I之后另有Program验证入口变化，核心Base/聚合器/publisher/query均无后续变化。C01与当前438文件无漂移。这支持按分片证据收口，仍不把不同source的结果提升为当前源码一次统一32/32，也不代表其他分组在C01本轮重新执行。没有新增全32协调器或全面审计。

后续阶段需要先对齐独立切片：优先使用已有封存Material/Animation，绑定当前source与独立语义预期，明确真实输入到生命周期/Base/snapshot/query的接线责任；如需回到原工程采集或扫描，另按具体范围处理，不默认扩展。正式查询wire/消费者接入前必须列出现有旧查询消费者的替代、弃用和退出里程碑，旧入口DEPRECATED / EXIT_REQUIRED实际退出保持OPEN，不承诺无条件保留。

暂缓及证据限制继续保留：PPtrCurve与非空事件对象引用样本按用户决定DEFERRED_BY_USER / NOT_VALIDATED；真实Provider逐条诊断payload独立比对尚无完整证明；增强任务/详细语义、Unity/FullBuild、正式wire/消费者/生产路由及性能均未由本阶段生成控制验收。同库原生user_version=5/Base版本18601是已确认设计及H组直接观察，不新增原生18601/attached子库或生产迁移要求。没有启动下一阶段、Unity、FullBuild或真实源目录扫描，未提交、未push、未部署。

## 52. 后续 Material 当前源码重新验证（2026-10-30）

第一阶段收口后，按独立切片重新准入既有封存 Material，未扩展源目录或复制新资源。RunId
`task184materialcurrentreal20261030a` 绑定当前 source snapshot
`6542bc4c13974b34d45643a07b3f8f639577f68e751313cca9773a95a441fe27` 和新 BuildEpoch
`c6e7f167-b2ab-45b4-b2cc-8df5bb7d2c23`；输入为 TASK-183 admission 的 `kun_mat.mat`/meta，
asset/meta hash 和 GUID 与封存清单一致。当前源码生成控制先完成 6/6 PASS、restore/build 0 warning/0 error，
随后真实 default 与 candidate 各一次，结果为 `PASS / match`、`executed=2`、`imported=0`、
`pending=[]`、无历史结果引用。两侧均 Complete/`complete`/CanCommit=true，Facts、diagnostics、
OccurrenceCount=5、延期字段和输入前后 hash 均一致；证据保存在
`.codex-artifacts/task184-material-comparison/task184materialcurrentreal20261030a/`。

这只关闭“封存 Material 在当前源码下的 Base 默认/候选语义对照”这一小片，不提升为真实目标依赖、
Snapshot/Query wire、正式消费者、生产路由、Unity/FullBuild 或性能验收。TASK-183 的真实 Animation
对象曲线/非空事件对象引用仍为 `DEFERRED_BY_USER / NOT_VALIDATED`；下一片需另行对齐 Base→snapshot/query
接线或旧查询入口退出里程碑，不能把本片 PASS 直接外推。

## 53. 封存 Material 原始身份接线收口（2026-10-30）

用户授权的后续窄片已完成：仅验证构建的 `ResourceBaseRunIdentity` 由调用方显式传入project/instance/config/epoch，供SingleWriter Attach与Complete共同使用，省略参数仍保持原生成fixture默认值。Material harness已删除UUID epoch到固定值的替换；原始七项资源身份在调用前独立冻结并逐阶段比较，不从candidate或同一映射helper构造预期。正式Provider、消息schema、旧入口及生产wire未改。

build=`task186materialidentitybuild20261030a`两图零警告/零错误、既有Material控制6/6；新增身份controls=`task186materialidentitycontrols20261030a`固定14/14；真实接线=`task186materialidentityreal20261030a`对同一封存副本default/candidate各一次，2 Facts、3 diagnostics、OccurrenceCount=5、2条延期路径，首次/关闭重开query全字段一致。原UUID epoch=`f291a88c-4c81-4547-bd55-1ecd6ca74a5e`贯通Provider/Base/result/descriptor/snapshot/query，三个项目绑定与事前计划一致。

当前source=`f3e01ca0c30cdd2b994ac5023a163683267b59240452db75541180b2f783389e`，停写后主会话只读复核440个绑定文件及binary无漂移，原输入seal、实际attempt proof、独立逻辑hash和发布副本hash均匹配。源码普通编译分支与修改前一致，两图build/输出验证通过；普通输出已由runner清理，未增加PE元数据复核。无独立Verifier子agent、无首失败、零重试；此前错误修复/运行的h等仍为开发观察，不导入本片PASS。

状态=`MATERIAL_ORIGINAL_IDENTITY_DEV_WIRING_PASS`，只关闭该封存Material内部开发接线及原始身份贯通缺口。完整控制、执行边界和hash见 [TASK-186收口记录](../tasks/TASK-186-snapshot-query-design-preparation.md) 末节及 [只读复核](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-material-identity/task186materialidentity20261030a/readonly-review.json)。不代表全32项在当前源码重跑，也不覆盖Unity/FullBuild、正式wire/消费者、生产旧入口实际退出、目标依赖、Provider诊断独立真值或性能。Animation稀少样本与增强执行的既有边界保持；未启动下一片、提交、push或部署。

## 54. 封存 binding Animation 下一片范围（2026-10-30）

[Animation执行卡](../tasks/TASK-186-animation-base-query-execution-card-20261030.md) 已准备，状态SCOPE_READY，尚未实现/构建/调用。复用TASK-185封存副本及独立265条路径，保留原UUID及项目绑定，验证一次新default/candidate到Base/snapshot/query的完整链路。Material helper的延迟writer gate加固定128队列不适合533条diagnostic/deferred消息；新片限定Animation专用即时writer，不改生产writer或用放大/无界队列绕过。卡中冻结三项生成控制、预算及首失败停止，执行证据后补，历史结果不导入。旧入口退出及稀少样本等既有延期边界不变。

## 55. 封存 binding Animation 原始身份接线收口（2026-10-30）

第54节范围经用户“批准”后完成，状态=`ANIMATION_BINDING_ORIGINAL_IDENTITY_DEV_WIRING_PASS`。Animation专用helper使用即时writer、固定128容量、全程取消token；资源path/type与七项原始身份按Animation独立构造。只新增两份验证文件及Program两个验证selector，其余440文件仅Program变化；未改生产writer/schema/Provider/Candidate/Material helper/legacy/runner。

build=`task186animationwiringbuild20261030a`两图零警告/零错误、既有Material生成控制6/6；controls=`task186animationwiringcontrols20261030a`精确AW01～AW03三项通过，包括160诊断/160延后字段完整往返、七身份漂移拒绝及满队列确定性取消。real=`task186animationwiringreal20261030a`对同一封存副本default/candidate各一次，2 Facts、268 diagnostics、270 occurrences、265有序字段，原UUID `8afe9ad8-19cc-4ead-91ba-0720a7a91954`及项目绑定贯通Provider/Base/result/descriptor/snapshot/first/reopened query。关闭重开为同进程新session，全payload相等，无增强任务。

source=`7afb54b71b487fa8e35a4021c8e3f91f41a2e2852ceac5abbeb6181e8a1cc1e1`，442文件及binary无漂移；独立proof/logical/file hash检查通过，原生5/Base与manifest/active18601，输入seal稳定。首失败未触发、零重试、历史导入0；停写后主会话限定只读复核无返修项，无独立Verifier子agent。完整证据、hash及预算见[执行卡第9节](../tasks/TASK-186-animation-base-query-execution-card-20261030.md)和[只读复核](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-animation-base-query/task186animationwiring20261030a/readonly-review.json)。普通源码分支/两图build隔离通过，未额外做已清理普通输出的PE复核。

Material/binding Animation各自封存样本内部接线已具开发证据，不能提升为正式wire/消费者或生产旧入口退出。后续消费者边界需另对齐旧入口的替代/退出里程碑。两稀少样本、诊断独立真值、目标依赖、增强执行、Unity/FullBuild、性能及发布验收继续保持原边界；本片不启动下一片或提交/push/部署。

## 56. 消费者边界和原始诊断保真：只读对齐（2026-10-30）

下一片推进前完成[正式消费者/旧入口退出梳理](task186-consumer-boundary-and-legacy-exit-20261030.md)，仅设计/证据读取，未改实现、构建或运行。Unity Query tab及external MCP bridge经同一旧Project Service reader，Sidecar普通mcp另有consumer reader；新Base不在正式调用链。旧操作不可与Base单资源读取等同替换，正式producer/发布源、wire身份格式及schema需要独立冻结。

发现第2节所述“SourceDocument各字段及raw文本”与当前开发诊断DTO存在差异：Stripped未单独保存，RawGuid/RawFileId/RawSerializedType被数值化。真实Animation既有证据第一条显示RawFileId由字符串"0"变为数值0；268条RawGuid皆NULL，本轮不声称真实非空GUID/Stripped=true已损坏。开发接线PASS验证的是映射后的payload完整往返，不自动证明原始Provider诊断无损，也不关闭既有诊断独立真值缺口。

建议先对齐诊断无损开发片：显式四项对象字段及nullable raw文本、逻辑hash/版本/读取拒绝边界；旧开发库原样保留，不迁移、不以默认字段填补原始证据。然后冻结最小正式消费者契约及旧入口E0～E4退出条件，不无条件保留旧模式或新增迁移适配器。具体实现schema/控制/文件范围及RunId尚未准入，本轮无新测试PASS或生产操作。

## 57. 诊断无损开发存储修复收口（2026-10-30）

第56节之后用户“同意”，按[诊断无损执行卡](../tasks/TASK-186-diagnostic-lossless-execution-card-20261030.md)完成生成输入修复，状态=`DIAGNOSTIC_LOSSLESS_DEV_STORAGE_PASS`。本片先冻结范围、8文件修改前hash及旧AW01生成fixture，再改8个允许文件并新增一个验证控制。实现前静态核对修正控制的rowid假设和重复selector注册，随后封存实施快照；构建和新控制各一次，没有运行失败、返修或重试。

`ResourceBaseDiagnostic`用显式int/long/long/bool保存四项SourceDocument，RawGuid/RawFileId/RawSerializedType为nullable string，三列可空TEXT；两个Material/Animation映射直传这些原字段。行列保持原可空long契约。Base头与六项开发schema统一18602/dev-v2，SQLite原生版本保持5；ReadSnapshot和ComputeHash在读取新列前检查版本及payload，拒绝旧18601。legacy验证guard继续拒绝v1并拒绝v2，没有迁移/默认字段适配；正式Provider/parser、生产旧入口、消费者/wire不改。第2节当前版本表同步新值，历史5/18601结果不改写。

| 控制 | 实际结果 |
| --- | --- |
| DG01 | 两个独立生成资源、2 Facts/8 diagnostics/4 deferred，两个真实映射16次逐字段比较；NULL、32位零GUID、正号/前导零/负值文本、四对象字段及Stripped true/false均原样往返snapshot和首次/同进程关闭重开query。 |
| DG02 | 七个候选字段分别独立复制、只改一cell；主会话独立比较所有应用表内容，重算hash变化；ReadSnapshot和实际publish均精确拒绝logical hash。 |
| DG03 | 两个发布副本分别改数值等价raw文本或Stripped；直接query拒绝logical hash、OpenActive拒绝文件hash；合法G1持有/重开全payload及树不变。 |
| DG04 | old-store/old-publish/old-active/header-version/payload-schema/legacy-v2六项明确拒绝；没有SQL缺列代替版本拒绝，旧fixture及历史源hash不变。 |

主控制固定4/4；DG02七个、DG03两个、DG04六个子项分别记账，不相加为19个主控制。build=`task186diagnosticlosslessbuild20261030a`，两图各一次零警告/零错误，既有Material生成控制6/6，整体44.519秒；controls=`task186diagnosticlosslesscontrols20261030a`，exit=0、pending=[]、first_failure=null、imported=0，1.203秒、峰值Working Set=66,285,568 bytes、12次采样、输出闭合，无取消/强杀。Provider解析与真实样本读取均0，无子agent。

source=`ffc101659c9df05343d579ba187e08a310f8b8f7d4a4c353fdfada048bf4f387`，443文件漂移0；Harness DLL=`efc5d1f15ee1a3cdd183fbf67b2a6632d03d7804201e15a44038a97767203702`。候选/发布文件hash=`79739e988e59113fab82b4812cfadb226d48ca869e31b67ceca13821173a10e2`，logical hash=`84ff8a575f2e3a700b18e1d52c439bb799995fce1ac4ba3431c6123f2f85a4a2`；主会话独立重算完整新诊断列及两资源Fact proof均匹配。SQL原文及INTEGER/TEXT/NULL约束、版本5/18602直接复核，普通源码分支与修改前一致，新控制普通分支为空，两图build/输出验证通过；普通输出已清理，额外PE元数据检查NOT_RUN。

停写后限定只读复核PASS，无返修项；[完整报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-diagnostic-lossless/task186diagnosticlossless20261030a/readonly-review.json)保留逐证据hash及进程回执。该结果仅关闭开发诊断字段保真及版本拒绝缺口，不替代独立Provider逐条诊断语义真值，不证明真实样本18602接线或当前source统一32/32。最小正式消费者与producer/发布契约及旧入口E0～E4仍待冻结；稀少样本、增强、目标解析、Unity/FullBuild、性能和发布验收未扩展。本片未提交/push/部署或自动进入下一片。

## 58. 最小正式消费者契约草案（2026-10-30）

用户继续后，首批范围已明确选择Material / Animation并按类型声明覆盖。[最小正式消费者契约草案](task186-minimal-base-consumer-contract-draft-20261030.md)列出显式Full Rebuild producer、正式schema/项目身份、新v2 envelope及get_base、无损响应、大小/取消边界和旧入口退出顺序。其余提案仍待确认，E1未标完成；当前实现保持18602/dev-v2，不把草案正式version=1写成已实现。

源码核对确认：正式host仍构造旧ExternalProjectQueryManager/Broker；旧bridge只接受query_schema_version 1～3；内部Base reader先装载全snapshot。由此在草案明确正式链路需成套接入，服务按GUID读取时不能复制开发全库materialize行为；同代完整响应、超过8MiB拒绝、Int64十进制文本、Fresh未观测拒绝均需新增对应控制。首批空覆盖清单行为亦需在正式执行卡单独验证，不据开发非空清单推断已支持。

提案C1～C4分别为正式存储核心、producer/服务生成闭环、bridge/Unity/退役准备、另准入实际切换及归档。原`mcp`独立consumer和旧增量/图writer均列入退出边界，避免只替换external session而保留隐式旧路由。当前只修改四份文档、保存前状态和只读证据；443源码无漂移，无构建/运行/Provider/真实输入/服务/Unity调用，无子agent或提交/push/部署，不新增运行PASS。

## 59. C1正式存储核心执行卡准备（2026-10-30）

[C1执行卡](../tasks/TASK-186-c1-formal-base-storage-execution-card-20261030.md)已具体列明允许文件、正式profile=1/开发18602隔离、覆盖声明/空清单、复用SingleWriter/publisher、普通单资源reader、8项生成控制及DG紧邻回归、普通冻结binary独立调用和预算。当前为`EXECUTION_CARD_READY / IMPLEMENTATION_NOT_STARTED`，需确认卡内普通核心变化及正式schema才进入实施。

C1生成验证不注册生产host/Full Rebuild/IPC/MCP/Unity路由，不意味着E1整份wire契约或E2～E4完成。未更改既有443文件，不运行构建/控制或真实输入，不生成本轮PASS。准备证据保存于`.codex-artifacts/task186-c1-preparation/task186c1preparation20261030a/`，历史source及5/18602结果保持原范围。
