# TASK-186 C1：正式 Base 存储核心与单资源 reader 执行卡

日期：2026-10-30。状态：`EXECUTION_CARD_READY / IMPLEMENTATION_NOT_STARTED`。

用户已确认首批Material / Animation、按类型声明覆盖，并要求继续。本卡将[消费者契约草案](../analysis/task186-minimal-base-consumer-contract-draft-20261030.md)中的C1落实为可审核实施范围；正式schema和普通构建核心变化在本卡列明，确认执行后才实施。C2～C4、v2 IPC、Int64 wire表示及正式消费者尚未冻结/实施。

## 1. 唯一目标及验收含义

普通构建中具备可由后续producer调用的正式Base存储、发布和单资源只读核心；生成数据能经真实SingleWriter生命周期、候选校验、immutable publisher、active及固定generation reader完整往返。开发18602仍可在验证构建中使用，共用字段/持久化核心，不新增一套独立SQL实现。

C1不注册生产selector、IPC operation、MCP tool或Unity按钮；不改ProductionProjectService、正式Full Rebuild worker路由、watcher/增量及旧query manager/Sidecar。存在普通核心类型不等于已有生产调用链。正式接口仅供后续C2接入，默认未显式启用的聚合器路径不变。

成功标记只为`C1_FORMAL_BASE_STORAGE_CORE_GENERATED_PASS`。E1整体消费者契约、E2服务、E3消费者及E4退出仍未完成；不得写成实际工程/生产接入PASS。

## 2. 正式profile及覆盖记录

| 字段 | C1冻结提案 |
| --- | --- |
| 原生SQLite | application_id沿用现有值，user_version=5。 |
| 正式Base版本 | schema_version=1；不比较版本大小。 |
| 正式staging / coverage | `resdb-resource-base-v1` / `resdb-resource-scope-v1`。 |
| 正式payload | `resdb-base-payload-v1`。 |
| 正式active / manifest | `resdb-base-active-generation-v1` / `resdb-base-generation-manifest-v1`。 |
| 正式scope | `configured_resource_types`；支持类型固定Material / Animation，实际覆盖另由记录说明。 |
| 内部正式查询标识 | `resdb-resource-base-query-v1`；本片为内部载荷，非IPC协议。 |
| Provider语义 | 既有strategy及resdb-base-facts-v1 / resdb-enrichment-facts-v1不变。 |
| 开发profile | 18602及全部task186-…-dev-v2、isolated_validation保持原值，仅验证构建可创建。 |

profile仅有受控的正式/开发两个定义，禁止调用方拼接schema或“版本未知按默认值”；创建/读取必须显式选profile。普通构建不含开发profile创建入口。开发reader拒绝正式库、正式reader拒绝开发18601/18602及旧图库；拒绝应发生在读取不同布局列前，明确schema错误而非SQL缺列异常。历史库不迁移、不覆盖、不补默认值。

正式覆盖记录随候选初始化冻结，至少包括：固定支持类型、有序逻辑资源根、有序排除规则及其sha256、expected清单sha256、预期/完成资源数、排除的其他类型计数、watermark_state=not_observed。候选完成只能填实测完成数，不能替换根/规则/expected清单。正式profile允许0/0空清单发布；开发18602仍拒绝空清单。空库GetBase返回resource_not_in_scope，不能返回伪造资源。

C1只处理已规范化的逻辑目录根及排除目录前缀：统一正斜杠、拒绝绝对路径/空段/点段/反斜杠、移除目录尾斜杠，按Ordinal排序且禁止重复；命中须为目录本身或`目录/`边界，不能用纯字符串前缀把`Assets/Role2`算入`Assets/Role`。比较采用Ordinal，不做大小写折叠。C2承接实际配置选择器时必须显式校验其规则能否无损映射，不能把未知glob静默转换为此目录前缀规则；其他规则语法留待C2冻结。

规则hash按域标识、UTF8字节长度和有序规则串计算；expected清单hash按域标识及GUID排序后的完整七身份计算，NULL/字符串/整型使用显式类型及长度分帧。实际算法与SQL列顺序须在首次运行前写入implementation-freeze.json，独立Python复核不得调用被测hash实现。覆盖表/新元数据进入正式logical hash，控制文档绑定相同profile、scope、generation及完整库hash/bytes；声明与数据库不一致拒绝。

所有Material/Animation expected必须归属于声明根及排除规则并与对应strategy一致；类型/策略不符、重复GUID/path、少结果、额外结果、CanCommit=false、非Complete、descriptor漂移、原始Fact与实际完成attempt proof不一致均拒绝。已有生成开发默认身份/校验行为不改；正式project为小写UUIDv4，instance/config为64位小写hex，BuildEpoch为原样UUIDv4。

## 3. 实现结构及单资源读取

共用DTO/字段编解码/SQL读写及生命周期校验抽取为普通核心；ResourceBaseSchema、Generated身份及验证入口仍受条件编译隔离。共用store持有显式profile，禁止自动探测后降级。SingleWriter只在显式正式构建上下文或原有验证开发coverage下attach该store；其余默认构造不启用Base。

正式publisher继续复用现有owned-root、锁、durable copy、staging、目录提交及active原子切换，不新增并行发布后端。首次候选和复制后都复核profile、项目、覆盖、生命周期、完整性；失败保持既有G1。C1只暴露调用接口，后续host尚不使用该接口。

正式reader OpenActive校验active→manifest→DB，固定一个generation。校验头、覆盖和全库hash可以顺序扫描，但不得把全库资源/明细构造成快照列表；每次GetBase按参数化resource_guid查询三类明细和关联身份，只返回该资源、ordinal连续有序、重复事实保留。可选expectedIdentity完整比较七项；不给expected时从所选generation取得身份。GUID不在清单为resource_not_in_scope，不推断资源删除。

Open和查询均传CancellationToken；文件hash分块、SQL逐行、明细读取都检查取消。单资源结果设置有界条目和文本字节预算（C1生成控制采用明确的ReadLimits）；包括单个超长字段，必须在将全部文本/数组载入结果前拒绝。C1验证的是内部reader预算，不宣称已实现含envelope的8MiB wire预算；最终wire编码和Int64字符串由C2/C3负责。

将“首次完整验证读取的行数”与“GetBase物化的行数”分别记录为生成控制观测；查询100个其他资源不应将其明细计入目标资源物化。观测钩子仅验证构建，普通runtime不包含测试计数器/故障注入控制。这里是访问范围证据，不外推真实大库性能。

## 4. 允许文件和禁止扩展

路径前缀：`Packages/com.rice.unity-resdb/Tools~/`。

| 目录 | 允许改动 |
| --- | --- |
| fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc | ResourceBaseContracts.cs（共用核心抽取）、SingleWriterFactAggregator.cs、AggregatorDatabase.cs、ImmutableGenerationPublisher.cs；仅Base显式profile、coverage准入、attach/终结和复用发布接口。新增ResourceBaseStorageProfile.cs、ResourceBaseCoverage.cs、ResourceBaseGenerationReader.cs。 |
| project-service-poc/src/UnityResDB.ProjectService.Poc | ResourceBaseQuerySession.cs（开发reader明确profile）；新增FormalResourceBaseQuerySession.cs、Task186FormalBaseStorageControls.cs；Program.cs只增加验证selector。 |
| project-service-poc/scripts | Run-Contract-Tests.ps1新增focused-task186-c1-storage-core selector和证据检查；ProjectService.Common.ps1仅将新增测试入口从普通输出验证中排除/绑定新增源（如现有递归清单已覆盖则不改）。 |
| 本片artifact根 | 修改前备份、执行计划、独立预期、launcher、普通binary只读反射驱动、复核脚本和封存证据。 |
| docs | 本卡、消费者草案及原TASK-186三份索引，补计划/实际结果且不改历史PASS范围。 |

不改Provider/parser/Candidate、不引入包/新依赖/新项目、不更改package locks/csproj或生产CLI入口。不得修改生产host/worker、正式IPC/bridge/Unity、旧查询/增量行为。若本卡指定文件无法完成目标，先报告具体依赖及影响，不自动扩大实现。

## 5. 固定生成控制

主控制精确8项，每项明细另列，不能相加为新的主项数。独立expected在被测写入/映射之前冻结；只生成DTO/生命周期消息，Provider解析0、真实样本0。

| ID | 固定内容 |
| --- | --- |
| C101 | 正式两类型正常链：Material/Animation各1资源、每资源2 Facts/4 diagnostics/2 deferred；重复Fact、raw NULL/空串/32位零GUID/+001/-0002/0003、Stripped true/false、Int64 min/max原值。真实attempt/proof→候选→发布→首次/关闭重开GetBase完整匹配独立预期，覆盖元数据hash匹配。 |
| C102 | 正式0资源、0结果空清单可发布且status覆盖0/0、任意合法GUID明确不在scope；同样空清单在开发18602拒绝。 |
| C103 | 版本/项目拒绝：正式reader拒绝旧生成18601、开发18602、旧图v5；开发reader拒绝正式；普通binary找不到开发profile创建入口；正式项目/instance/config三项错误分别拒绝。旧fixture及源hash不变。 |
| C104 | 覆盖准入9个子项：不支持的strategy、根外path、命中排除规则、错误规则hash、错误expected清单hash、重复GUID、重复path、缺少结果、非Complete；拒绝候选及实际publish，原G1完整payload/tree不变。测试不以SQL报错替代声明的准入错误。 |
| C105 | 完整性6个独立单字段篡改：raw_file_id、document_stripped、覆盖root、覆盖expected清单hash、Fact target_file_id、active profile；独立比较确定仅指定cell/JSON字段变化，前五项logical hash变化并拒绝读取/发布，active profile在Open时明确拒绝，原G1不变。 |
| C106 | 单资源隔离：102资源，前两个为独立小oracle，其他100各32 Facts/32 diagnostics/4 deferred；物化两个目标时各仅2/4/2条。G1持有session期间发布G2，旧session仍全G1、新session全G2；七项expected_identity单字段漂移分别拒绝。 |
| C107 | 内部读取界限及取消：精确条目上限可读、超过一条拒绝；精确文本预算可读、超过一UTF8字节拒绝；预取消、文件hash首块后取消、目标明细首行后取消分别闭合，active及G1不变；用实际token异常及文件独占重开确认释放。不是wire/pipe取消验收。 |
| C108 | 普通runtime证据：从本次Production冻结binary用独立临时反射驱动调用正式创建/发布/Open/GetBase，两个生成资源和空库往返；无Harness DLL/测试selector依赖，普通PE核对正式类型存在、开发profile/控制类型无创建入口。使用本次源码及binary manifest，不以Harness执行替代普通runtime。 |

旧18601输入只复制既有AW01生成库；开发18602输入从本片生成，旧图v5输入从本片标准aggregator生成，不读封存真实库。每个negative使用独立copy，不污染正向oracle，不以捕获任意Exception计PASS。

另对本次源码执行既有DG01～DG04诊断无损控制4/4作为紧邻回归；其旧fixture路径保持只读。C1 profile抽取可能影响的开发默认非空、诊断保真和hash拒绝由此检查。其他历史组不全量重跑、不拼接统一32/32。

## 6. 固定顺序、预算及首失败停止

实施前保存允许既有文件及本片文档hash/dirty清单；精确核对上片443文件，保留所有未授权dirty/untracked。新artifact根=`.codex-artifacts/task186-c1-storage-core/task186c1storage20261030a/`，不覆盖本次准备根。implementation-freeze和独立plan/expected/工具hash在构建前封存。

1. 唯一build RunId=`task186c1storagebuild20261030a`，既有focused-task184-material-controls先做两图各一次构建及生成Material控制6/6，保留Harness/Production frozen binary。runner仅补普通binary封存及清单，不重建第二次。
2. 紧邻DG控制唯一RunId=`task186c1diagnosticregression20261030a`，从同一冻结Harness运行既有diagnostic selector一次，4/4后才继续。
3. 唯一新控制RunId=`task186c1storagecontrols20261030a`，focused-task186-c1-storage-core，C101～C108顺序；C108只启动一个本片普通反射驱动自建进程。驱动用已安装dotnet编译一次，无NuGet网络还原/包下载，不启动服务或更换编译器。
4. 全部停写后主会话限定只读复核，独立Python检查SQL原文/覆盖/清单/hash/proof/物化范围与profile，核对source/binary/旧fixture及非允许文件无漂移。不使用子agent，不自动修复finding。

预算：两图build≤300秒；DG work≤90秒/hard≤120秒；C1 work≤180秒/hard≤240秒（含驱动编译≤60秒和普通驱动运行≤30秒）；每个新建运行进程Working Set≤4096MiB。固定精确Popen/Process handle，取消后最多15秒闭合，否则只终止本片自建handle；不按名称杀进程。采用单一绝对工作deadline，子进程不重置总预算。

任何首个非预期构建/运行/证据失败即停止整个C1，保留STOP和进程回执；不改代码/工具、不重试、不自行换RunId继续。启动前静态核对可以修正尚未冻结的实现，首次执行后失败需单独重新准入。

## 7. 收口要求

精确报告Material 6/6、DG 4/4、C1 8/8及各子项，不混合成全量统一通过。记录普通runtime独立结果、两图源码/binary绑定、零真实/Provider调用、source漂移、首次/重开完整payload和原G1保护；未执行的wire/pipe/consumer/host/实际工程/Unity/性能必须保留未执行。

本卡本身不启动实施。用户确认本卡后可执行C1全部允许工作，无需对卡内常规实现级联再逐文件询问；C2～C4仍单独对齐。当前无源码改动、构建或新控制PASS。
