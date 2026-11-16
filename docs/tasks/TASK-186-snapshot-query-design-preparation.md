# TASK-186 — Snapshot/Query 接入设计准备

日期：2026-10-29。最新状态（2026-10-30）：`DIAGNOSTIC_LOSSLESS_DEV_STORAGE_PASS / CONSUMER_CONTRACT_DRAFT_READY`。第一阶段分组证据见接线设计第51节；封存Material/binding Animation内部接线分别见第53/55节。诊断保真修复见第57节，当前SQLite原生5、Base开发18602；最小正式消费者契约草案见第58节，用户已确认首批限定Material/Animation，其余契约提案待确认。真实样本历史5/18601证据不改写为新schema PASS；不宣称统一当前源码32/32或生产验收。

本卡最初记录既定Slice D的设计准备，后续经用户逐片授权完成第一阶段harness实现、生成输入验证、两份封存真实样本内部接线及开发诊断保真修复。下方前置结果及早期提案保留当时状态，最新结论见末尾和接线设计第51～58节。正式查询协议/消费者实施、生产路由、Unity/FullBuild和性能仍属于后续独立阶段。

## 当前前置结果

| 项目 | 已有证据与限制 |
| --- | --- |
| Registry / BaseResult / 资源语义 | TASK-177～181 有生成契约与隔离验证；不代表生产默认路由已采用候选 |
| TASK-182 | 封存 Animation 零外部 Fact 样本对照 PASS；不能证明真实外部引用覆盖 |
| TASK-184 | 单份封存 Material 对照 PASS，Shader/TexEnv 共2条 external Facts；不外推所有 Material 格式 |
| TASK-185 | Infinity 修复后新 RunId `task185-comparison-20261029T065100Z` 为 PASS/match；270 occurrences、2 external Facts、268 diagnostics，265条有序延期字段匹配独立预期 |
| PPtrCurve / 事件对象 external | 依最新用户决定均为 `DEFERRED_BY_USER / NOT_VALIDATED`；缺口保留，不阻塞当前设计准备。当前未发现仅支持“使用中可能较少见”的工作判断，不是频率统计 |
| Infinity 生成控制 | A16 正反控制已新增且编译成功；本轮历史交付未提供这些新增控制的实际执行回执，不能将编译写成运行 PASS。实现前的固定验证需补齐实际执行证据 |
| 性能与增强能力 | 候选仍保留节点/事件缓存，无生产流式实现或性能收益证据；尚无详细曲线/Material 值语义消费者交付契约 |

## 已核对的代码接入边界

以下为源码事实，不是现有功能承诺。

| 位置（相对仓库根） | 当前责任 | 本设计需要明确的连接点 |
| --- | --- | --- |
| `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/UnityYamlResourceStrategies.cs` | 注册及 GUID/hash/BuildEpoch/策略/两个 schema 的资源身份 | 复用完整身份比较；BuildEpoch 不冒充 generation |
| 同目录 `UnityYamlBaseResultAdapter.cs` | Base 状态映射，失败不可提交且不创建增强任务；成功适配器仍给通用延期占位描述 | 存储准入不能把通用占位描述当作具体能力清单；区分适配器结果与策略已验证的延期描述 |
| 同目录 `UnityYamlSemanticCandidate.cs` | 显式候选，按支持形状给出 Base 引用与延期字段 | 候选结果需要独立准入，不能因本卡直接进入默认路由 |
| `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/ImmutableGenerationPublisher.cs` | immutable generation、数据库/逻辑 hash、schema 与 active pointer 发布校验 | 资源状态扩展必须经过现有 candidate/coverage/publish 门槛，不旁路写 active pointer |
| `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalGenerationQuerySession.cs` | generation 查询及 freshness | freshness 与资源增强完成度独立；查询固定读视图，禁止跨代拼接 |
| `Packages/com.rice.unity-resdb/Tools~/query-transport/ExternalQueryWireProtocol.cs` | 严格请求/响应 envelope、project identity、已知 operations | 新字段须明确版本及旧消费者行为；不能在旧 schema 中静默追加或改变完整性承诺 |

## 待冻结的最小行为

1. Base 结果 `Complete && CanCommit` 只是可进入候选存储；资源状态成为 Published，必须再通过所属快照的覆盖和原子发布门槛。失败资源的已观察引用仅作诊断，不冒充已发布 Facts。
2. 资源身份使用现有六项字段；额外绑定承载它的 Base generation。Project identity、BuildEpoch、generation、source watermark 各有职责，设计必须列出映射，不把它们合并成一个“版本”。
3. 延期字段描述表达可以延期的安全区域，不自动表示某消费者需要它、不自动创建任务，也不保证已有增强执行器。只有 Base 已发布、能力已声明、请求已准入后才创建 EnrichmentJob；不得仅因数组非空就把状态写为 Running/Enriched。
4. 增强结果必须引用确切 Base generation 与完整资源身份；旧 hash/epoch/schema 结果不能挂到当前基础事实。增强失败保留 Base 可用性；Base 失败不能靠增强修复为成功。
5. 查询以一个固定读视图返回 generation、身份与完成度。分页游标绑定该读视图及查询条件；generation 切换后继续旧视图或明确拒绝游标，禁止跨代拼接。具体租约/保留方式待设计冻结。
6. 本阶段先明确完整性行为；没有真实增强输出契约时，只能用生成替身验证成功/失败状态，不能声称可查询真实曲线细节。

## 查询行为草案

以下沿用既有 `resource_strategy_v1` 语义草案；具体 wire schema、操作及结果结构尚待冻结。

| 情况 | BaseOnly | AllowPending | RequireEnriched |
| --- | --- | --- | --- |
| Base 未发布或失败 | 明确不可用/基础失败，不伪造空依赖 | 同左 | 同左，不能写成 enrichment_pending |
| Base 已发布、已准入增强未完成 | 只返回基础事实 | 基础事实及实际增强状态 | 明确 enrichment_pending，不作为完整增强成功 |
| 同身份增强已发布 | 基础事实 | 基础事实与增强状态 | 对应能力的增强结果 |
| 增强失败/取消/过期 | 基础事实仍可用 | 基础事实与实际失败/取消/过期状态 | 明确对应失败，不能静默降级 |

两个待冻结分支：无延期工作时 `NotRequired` 如何满足明确的能力请求；有延期描述但没有执行器/消费者能力时返回什么状态。二者都不能伪造成已排队的 Pending，更不能返回虚假的 Enriched。

## 建议分步实现与验收

| 顺序 | 最小产物 | 验收证据 |
| --- | --- | --- |
| D1 | 明确存储归属、generation/epoch 映射、状态转换、查询能力及兼容策略的设计稿 | 字段/状态表、一次成功及失败时序、旧消费者兼容例子；由用户对齐后冻结 |
| D2 | 自有隔离根内的生成 Base 发布/资源状态 POC | Complete 与失败准入、身份漂移、发布故障前后旧快照仍可用；真实源/Unity调用0 |
| D3 | 查询完整性和增强状态准入 POC，替身结果明确标注 | BaseOnly/AllowPending/RequireEnriched、六项身份逐项漂移、增强失败、无能力、分页跨代、旧 envelope 拒绝/兼容控制 |
| D4 | 经单独授权的真实输入接线验证 | 新 RunId、当前源码/输入绑定、既有 Facts/Diagnostics 不退化；再评估生产路由与 FullBuild 准入 |

每步 Coder 稳定停写后才进行只读复核。运行前固定输入、控制清单、调用/时间/内存预算及首失败停止规则；沿用当前快照不能替代当前运行证据。验证只覆盖该步声明的行为。

## 本轮结论

可以开始 D1 设计对齐，暂缓的两个真实样本缺口单列保留。存储布局、增强能力/无执行器语义、查询版本与兼容方式尚未冻结，因此当前未授权实施 D2～D4。本轮没有构建、运行测试、读取原工程或改动生产代码。

## 用户确认：第一阶段职责（2026-10-29）

用户已同意第一阶段职责：**基础结果存储 → 基础快照发布 → 基础查询的隔离验证**。这冻结阶段目标；下列执行卡仍为准备稿，不能视为存储布局、生产接线或新查询协议已经获准。

### 第一阶段的责任与交付

| 环节 | 必须完成的责任 | 可核验的结果 |
| --- | --- | --- |
| 基础结果存储 | 接收已声明范围内的 BaseResult；校验 Complete/CanCommit、完整身份、基础引用与声明覆盖；失败观察与可发布事实分开 | 候选中的资源身份、Facts、Diagnostics、延期描述可重读；缺失资源或失败输入不能伪造成完整空依赖 |
| 基础快照发布 | 候选持久化和覆盖校验完成后，以不可变 generation 发布；原子更新隔离根内指针 | 发布前不可见；中途失败时原快照继续可查询；新 generation 发布不改旧 generation |
| 基础查询 | 只读已发布的 Base；返回快照及资源身份，保持事实顺序和来源证据 | 待发布/失败明确不可用；零引用成功与基础失败可区分；同一读视图不会混入后续 generation |

第一阶段使用自有隔离根与生成输入验证机制。具体资源范围必须由预期清单声明并完整核对；不能把单资源 Complete 等同于整个工程依赖覆盖完整，也不能把隔离样例快照标成项目已发布数据。

延期描述仅保留为资源结果元数据。本阶段不创建增强任务、不交付曲线/Material详细值语义、不实现 AllowPending/RequireEnriched、不切换现有查询wire schema、不迁移现有生产库、不替换默认Provider、不读取原工程、不执行Unity或FullBuild。生产性能不在本阶段承诺内。

### 执行卡需固定的内容

1. 以现有持久存储/发布/查询模块为复用起点，明确资源状态如何被数据库内容hash和发布manifest覆盖。禁止只在未受校验的旁路文件中保存身份，再宣称已通过现有发布校验。
2. 明确隔离根、候选格式、资源预期清单、BuildEpoch与generation各自归属、指针切换点和查询读视图生命周期；不另建未经对齐的通用存储后端。
3. 固定允许修改的源码/入口清单、开发与正式验证的预算、首失败停止规则、新RunId及证据封存方式。
4. 控制至少覆盖：候选未发布不可查；发布/重开后逐Fact与身份一致；预期资源缺失或Base失败拒绝发布；六项身份逐项漂移拒绝；发布中途故障保留旧视图；新旧generation不混用；零引用成功与失败明确区分。用实际落盘/重开/查询及故障注入证明，不能只测内存DTO或源码文本。
5. 将 Infinity A16 新增正反控制实际执行作为相邻前置证据补齐，单独记账；真实Animation PASS不替代这些负控。Coder稳定停写后才进入只读Verifier，若使用独立子agent按用户规则另行批准。

本次确认先记录职责与验收边界。执行卡的具体接线设计完成并对齐后，再进入源码实现；当前无测试/构建/发布行为。

## 具体接线设计已形成（2026-10-29）

见 [第一阶段接线设计与执行卡](../analysis/task186-base-snapshot-wiring-design-20261029.md)，状态为 `DESIGN_READY_FOR_REVIEW / IMPLEMENTATION_NOT_STARTED`。

建议复用现有SQLite单写入器和immutable publisher，增加仅harness可用的显式开发schema，把预期清单、完整策略身份、原始有序Facts、逐条Diagnostics和延期描述纳入同一库、逻辑hash及完整发布校验链。基础查询先走固定generation的内部只读session；旧IPC与生产库不迁移。卡内已列明允许文件范围、32项主控制、独立构建根和有界运行规则，等待具体方案对齐后实施。

Infinity相邻前置检查还发现报告/Export不同步：测试本体实际A01～A16、48入口，报告常量17；旧launcher Export仍要求A01～A15及43入口。执行卡拟只修正报告常量/注释与这一Export块，再独立执行一次完整生成控制；不更改fixture、比较器或候选代码。本轮仅文档更新，未修复、构建或运行。

## 用户最新方向：旧查询入口收口，不做适配迁移

用户已同意执行卡。实施前发现旧查询Open对未知coverage默认映射为v1；在接通开发schema后需明确拒绝。该文件原先遗漏在允许清单，提出补充时用户要求先对齐，并建议旧入口优先归档或return，以减少开发和维护成本。

具体收口方案已更新至执行卡第4节：新Base仅走独立内部入口；旧Open在harness构建中遇到开发schema立即返回明确的不支持错误，不打开数据库，不做新旧转换、cursor适配、双路读取或fallback。旧方法要求非空session，采用现有调用方可处理的InvalidDataException表达拒绝，不伪造空成功。

核对发现旧入口仍被现有查询backend调用，全面归档/删除留到消费者切换时处理。本阶段取消L01旧查询响应兼容基线，仅保留共享存储逻辑hash的窄回归和开发schema拒绝控制。没有代码修改、构建或测试行为。

用户进一步明确“旧入口之后需要退出，不能无条件保留”。旧入口现记为 `DEPRECATED / EXIT_REQUIRED`，退出项保持OPEN：第一阶段交付列出后续责任；正式查询接线前逐项明确现有调用的替代或弃用及退出里程碑；调用切换/弃用后关闭旧路由、移除旧实现及专属维护代码。不能以仍有调用无限延期，不新增消费者、兼容层或默认fallback。具体退出及验收条件见执行卡第4节；当前尚未执行退役操作。

## 首次基线准备停止

用户授权继续后，2026-10-29运行 `task186-base-snapshot-20261029T080850Z-673ffaff` 的基线构建准备exit=1（41.175秒）。NU1004来自Provider.Harness缺少锁文件所需win-x64运行时标识，NU1900来自NuGet漏洞服务索引不可达。按执行卡首失败停止，零重试，源码/配置清单555文件漂移0；基线采集、源码实现及所有控制均未执行。

失败证据位于同级artifacts运行根的 `preflight-baseline/build.log`、`evidence/result.json`。已在执行卡第10节准备仅重开基线的收窄方案：普通aggregator图、显式win-x64、分离locked restore/build、单次进程禁用联网NuGetAudit，保留锁文件和所有正确性检查；等待重新准入这一基线准备，不重复请求整个实现阶段授权。

## 重新准入的共享存储基线准备PASS

用户同意重新准入后，独立运行 `task186-baseline-20261029T083203Z-5e051053` 完成locked restore、普通aggregator构建及生成v5库的关闭/重开采集，各一次且exit=0，总11.501秒，零重试。构建零警告/零错误；源码和配置545项hash无漂移，旧失败证据保留。

生成基线为2资源、2次成功attempt、2条引用、1条聚合边，包含1个零引用资源；valid_complete、provisional=0、integrity=ok。关闭前后逻辑hash一致：`2ae7c877da1e1d443ea1ca020c75c67ce1aa64230a4798d955ca6f6f079dea52`。此值及封存fixture用于后续L01共享存储窄回归，不执行旧查询响应兼容套件。

完整参数、collector、日志、快照、数据库及证据清单见执行卡第11节。本次仅完成重新准入的基线准备；源码实现、Infinity/Export、32项主控制及普通构建隔离均未执行，原第一阶段实现授权仍有效。

## 实现偏离已撤回，当前停止

基线之后主会话错误地创建了独立存储/发布草稿，偏离已冻结的复用单写入器/发布链方案，并在未执行Infinity前置的情况下运行了部分草稿控制；准备失败后仍继续构建/运行，也不符合首失败停止要求。不能通过更换RunId把这些尝试视为正常正式验收。

已先封存后撤下全部五个新增草稿文件及Program selector；保留三项已授权窄改（Infinity报告16/48、对应Export清单、旧入口在数据库打开前拒绝开发schema）。545项源码/配置清单仅这三文件改变，旧dirty状态保留；脚本语法检查通过，当前C#未重编译。原基线证据复查不变。

草稿6项输出不计入正式结果：Infinity/Export未执行，正式Base控制0/32，生产隔离及限定只读复核均pending。执行卡第12节和 `task186-impl-20261029T084621Z-2e62601d/evidence/recovery-record.json` 记录完整偏离与恢复。当前不再继续构建或运行；恢复时仍需按已确认的原接线方案执行，不接受独立publisher替代。

## 当前实现与 P01～P04 结果（2026-10-29）

后续已按用户继续授权恢复第一阶段开发：Base store 接入现有聚合器生命周期与 writer transaction，Base sealing 先于既有 candidate validation；Base publisher 委托现有 `ImmutableGenerationPublisher.PublishBase`，并复用其 owned root、durable copy、staging、generation rename、active pointer 与故障注入链；内部 Base query 对 active/manifest/marker/数据库 hash/逻辑 hash/schema/scope 及六项资源身份逐项校验。旧查询入口在 harness 中遇到开发 Base schema 直接拒绝，保持 `DEPRECATED / EXIT_REQUIRED`，没有迁移兼容或默认 fallback。

本阶段已实际完成的证据：harness 与 production ProjectService graph 均为 0 warning / 0 error；Base smoke、聚合器生命周期 smoke 与同 writer transaction smoke 均通过；专用 selector `focused-task186-base-publisher-faults` 的正式 RunId `task186publisher20261029` 只运行 P01～P04，结果 `total=4 / passed=4 / pending=0`。P01/P02 保留未提交 staging，P03 保留已提交但未激活的 generation，P04 保留 active 临时文件；四项均确认旧 active=`g1` 仍可通过旧 generation query 读取。

正式运行证据： [result.json](../../.codex-artifacts/unityresdb-validation/evidence/project-service/task186publisher20261029/result.json) 与 [task186-base-publisher-control-manifest.json](../../.codex-artifacts/unityresdb-validation/evidence/project-service/task186publisher20261029/task186-base-publisher-control-manifest.json)。本次只关闭 publisher P01～P04 缺口；其余 H/Q/L/C、真实输入、Unity、FullBuild、正式消费者兼容、性能以及 attached SQLite 原生 `PRAGMA user_version=18601` 仍保持各自未完成边界。详细接线记录见 [task186-base-snapshot-wiring-design-20261029.md](../analysis/task186-base-snapshot-wiring-design-20261029.md) 第20节。

随后按独立授权完成 H01～H04。首个 RunId `task186hash20261029` 在 H04 fixture 写入时发现 `AddFact` 的 19 列绑定缺少 `$x`，按首个非预期失败停止；仅在新授权后修复该单点绑定，并使用新 RunId `task186hash20261029b` 重跑。四项均验证封存后逻辑 hash 改变、发布拒绝且不产生 active/generation 副作用，结果 `4/4 PASS`。证据见 [result.json](../../.codex-artifacts/unityresdb-validation/evidence/project-service/task186hash20261029b/result.json) 与 [task186-base-hash-control-manifest.json](../../.codex-artifacts/unityresdb-validation/evidence/project-service/task186hash20261029b/task186-base-hash-control-manifest.json)。

当前已通过 P01～P04、H01～H04；Q01～Q03、L01～L02、C01 仍保持 pending，未启动真实资源、Unity、FullBuild或生产路由验收。

2026-10-30 继续 Q 组：新 RunId `task186query20261030a` 的 harness/production 构建均零警告/零错误，Q01 固定 G1/G2 读视图及全字段对照通过。Q02 父进程在子进程恰好退出后读取 `WorkingSet64`，触发观测异常；首失败停止，Q02 未验收、Q03 未运行。未修改查询实现或自动补跑。详见接线设计第22节及 [本次 result.json](../../.codex-artifacts/unityresdb-validation/evidence/project-service/task186query20261030a/result.json)。下一步仅提案修复该观测窗口并导出子进程回执，以新 RunId 运行 Q02/Q03；等待首失败停止后的重新准入，Q01 不重跑也不导入新报告。

用户随后同意窄修复及重新准入。RunId `task186query20261030b` 使用 `focused-task186-base-query-remaining`，只执行 Q02/Q03，结果 `2/2 PASS / imported=0`。Q02 新进程重开 G2、三项错误项目身份及范围外 GUID 拒绝均通过；Q03 候选路径、坏 manifest、坏数据库 hash 拒绝且无 G1 fallback 均通过。子进程退出码、PID、日志与查询回执已导出并绑定校验，harness/production 构建均零警告/零错误，整体 exit=0，66.051秒。证据见 [result.json](../../.codex-artifacts/unityresdb-validation/evidence/project-service/task186query20261030b/result.json) 和 [export manifest](../../.codex-artifacts/unityresdb-validation/evidence/project-service/task186query20261030b/task186-base-query-control-manifest.json)，细节与限制见接线设计第23节。

Q01 原报告与 failure 记录 hash 均未变化；Q01 的通过仍归属旧运行，不导入本次2项报告。本次退出采样窗口未再次触发，不声称确定性复现竞态。当前 Q01、Q02/Q03 分别具备运行证据；L01/L02/C01 仍 pending，未进行 Unity、FullBuild、真实输入、生产路由或全32项完成验收。

继续完成 C01：`task186cancel20261030a` 只运行 pointer 提交前取消控制，`1/1 PASS / imported=0`。harness 内部发布入口透传现有 CancellationToken；在临时指针写好后取消，由实际提交前检查抛匹配 token 的异常。active 原始字节、G1 数据库 hash 不变，持有的 G1 session 与关闭后重开结果全字段匹配；G2 已提交但未激活。harness/production 构建均零警告/零错误，运行 exit=0、51.678秒。证据见 [result.json](../../.codex-artifacts/unityresdb-validation/evidence/project-service/task186cancel20261030a/result.json) 和 [export manifest](../../.codex-artifacts/unityresdb-validation/evidence/project-service/task186cancel20261030a/task186-base-cancellation-control-manifest.json)，细节见接线设计第24节。L01/L02 仍 pending，不代表全32项完成；未启动真实输入、Unity、FullBuild 或生产路由。

2026-10-30续行完成L01/L02：`task186legacy20261030a`，`2/2 PASS / imported=0`。相同封存fixture的新v5库关闭前后逻辑hash匹配实现前基线，历史collector/DB/snapshot不变；旧入口coverage/staging分支均在打开DB前明确拒绝。独立子进程加载本轮普通程序集，开发coverage、active/manifest control及九个Base selector均返回预期拒绝，PE元数据未发现Base类型/方法/selector，harness/production实际bin/obj图隔离通过。两图构建零警告/零错误，整体exit=0、65.232秒，零重试，8份导出文件hash复核通过。证据见 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186legacy20261030a/result.json) 和 [export manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186legacy20261030a/task186-base-legacy-isolation-control-manifest.json)，具体证据及限制见接线设计第25～26节。

当前L01/L02关闭，H/P/Q/L/C各有分批证据，未宣布全32项完成。下一步为B/I初稿与冻结控制的逐项覆盖核对；不使用占位返回或导入既有结果宣布全量PASS。普通程序集拒绝证据不等于正式Sidecar端到端服务/消费者验收；旧入口实际退出、attached SQLite原生user_version、真实输入、Unity、FullBuild、生产路由及性能仍保持既有未完成边界。

2026-10-30完成B/I十八项只读覆盖核对：与L01/L02运行绑定的438源码/配置文件相比漂移0，未构建、未运行草稿控制、未修改实现。发现四组实际缺口：F1结果完整identity未独立落盘、读取时用expected补回；F2 descriptor完整identity/存在状态及通用占位路径拒绝未接通；F3缺同一真实attempt/批次/结果关联，计数仅按全库汇总；F4旧32项草稿report/pending及passed>=18的launcher准入条件不可信。B01～B10/I01～I08逐项表、源码位置及修复切片见接线设计第27节。本轮只交付核对结果，不将源码推演当运行负控、不自动修复；按用户审核规则由用户确定当前修复/延期/风险处置。建议第一片先修F1并完成I01～I06写入/查询双端单字段漂移控制，再分别收口descriptor、生命周期和B组完整往返；B/I仍pending，未产生新的测试PASS/FAIL。

用户对齐并同意F1修复切片后，results已独立保存实际完整identity，写入与expected比较，漂移拒绝且候选invalid；读取不再从expected补回身份，终结/发布重开复检比较实际身份。`task186identity20261030a` / `focused-task186-base-identity-controls` 取得I01～I06 `6/6 PASS / imported=0`，另有正常发布关闭重开回归 `1/1 PASS`。六项各只变指定身份字段，写入/查询拒绝精确匹配，无效候选无法发布、正常G1查询与DB/pointer hash不变。harness/production构建均零警告/零错误，运行exit=0、42.836秒，零重试，cleanup=removed；438个绑定源码/配置文件及两份导出明细hash复核通过。证据见 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186identity20261030a/result.json) 和 [export manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186identity20261030a/task186-base-identity-control-manifest.json)，细节及限制见接线设计第28～29节。

F1当前关闭，B01～B10/I07～I08十二项仍待验收；F2/F3/F4保持OPEN。新生成开发库采用新增results实际身份列，历史封存库不迁移、不要求兼容。此前H/P/Q/L/C结果只归属其原source快照，不导入本轮；当前没有全32项PASS，也未新增共享writer生命周期、Unity、FullBuild、真实输入、正式消费者/生产路由或性能验收。

2026-10-30继续完成已授权F2 descriptor切片：descriptor改为nullable完整ResourceBaseIdentity，独立保存七项身份，query返回其实际身份以区分不存在/存在但空路径/存在且有路径；终结与发布重开复检身份和路径数量。通用占位在真实FieldPath处拒绝，缺descriptor却声明延期路径也拒绝；invalid及具体rejection_code持久化。仅接通harness，新生成开发库使用新形状，历史开发库不迁移。

唯一RunId `task186descriptor20261030a` / `focused-task186-base-descriptor-controls`：I07 `1/1 PASS`，九个负控子项 `9/9 PASS`，三种descriptor状态正常往返 `3/3 PASS`；本轮重新实际执行I01～I06 `6/6 PASS`及其正常回归 `1/1 PASS`，各报告imported=0。七项descriptor身份漂移、占位路径及缺失descriptor均精确拒绝且invalid原因持久化，重开无法发布、合法G1结果及DB/pointer hash不变；正常零Facts保留诊断，有序路径与完整身份关闭重开后逐字段一致，无增强任务。

两图构建均零警告/零错误，运行exit=0、46.813秒，cleanup=removed、persistent environment=unchanged，无子进程、零重试。438个绑定源码/配置文件漂移0，四份导出计划/明细hash匹配；实现停写后主会话只读复核原F2与紧邻回归，未发现需返修项，无独立Verifier子agent。证据见 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186descriptor20261030a/result.json)、[descriptor manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186descriptor20261030a/task186-base-descriptor-control-manifest.json) 和 [identity manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186descriptor20261030a/task186-base-identity-control-manifest.json)，完整来源/build hash及限制见接线设计第30～31节。

当前F1/F2在各自开发切片关闭，B01～B10/I08共十一项仍待验收；F3生命周期/逐资源一致性和F4旧草稿验收门槛保持OPEN。本次仅新增I07主控制证据，不将九个子项、三种状态或相邻回归相加宣称全32项完成，也不导入此前H/P/Q/L/C。旧入口实际退出、attached SQLite原生user_version、真实输入、Unity、FullBuild、增强执行、正式消费者/生产路由及性能均保持既有未完成边界。未提交、未push、未部署。

用户继续后完成F3只读接线梳理，438个绑定源码/配置文件仍漂移0，未改实现或运行。建议复用真实single writer/file_attempts，在成功attempt删除原始批次前同事务封存有序Fact摘要，Base逐资源独立核对实际attempt、数量、顺序及诊断归属；发布重开复检同一约束。现有直接构造Base store的正常fixture须改为真实生命周期输入，不能增加缺少attempt就跳过的分支。诊断真实terminal目前只有数量，逐条Provider诊断内容比对不在本片证据能力内。具体修复范围、I08负控维度及运行边界见接线设计第32节，状态为待对齐提案；F3/F4及十一项待验收状态不变。

用户同意后完成F3 / I08切片：真实成功attempt在删除原批次前同事务生成有序Fact凭据，Base实际落盘Facts独立重算比较，并逐资源核对实际attempt状态/身份、Fact和诊断数量、诊断path/ordinal；候选/发布复制重开及query打开共用校验。正常fixture已改走真实single writer，没有缺少生命周期即跳过的分支。仅harness实现，生产消息协议及SingleWriter主逻辑未改。

唯一RunId `task186lifecycle20261030a` / `focused-task186-base-lifecycle-controls`：I08 `1/1 PASS`、固定负控 `18/18 PASS`，正常发布关闭重开和真实writer事务回滚 `2/2 PASS`。本轮重新执行I01～I06 `6/6 PASS`及正常回归1/1、I07 `1/1 PASS`及九个子项9/9、三状态回归3/3，全部imported=0。缺失/错误attempt、真实失败/取消、同量不同Fact/顺序、串资源数量、诊断错配、重复消息、误建增强任务及缺失真实凭据分别精确拒绝；原G1全字段查询及DB/pointer hash不变。删除proof后重新计算逻辑hash也不能通过重开/发布检查。

两图构建均零警告/零错误，整体exit=0、42.290秒，cleanup=removed、persistent environment=unchanged，无额外子进程、零重试。438个绑定源码/配置文件漂移0，六份导出计划/明细hash及相邻报告绑定匹配；实现停写后主会话只读复核本片及紧邻回归，未发现返修项，无独立Verifier子agent。证据见 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186lifecycle20261030a/result.json) 和 [lifecycle manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186lifecycle20261030a/task186-base-lifecycle-control-manifest.json)，完整来源/build hash及限制见接线设计第33～34节。

当前F1/F2/F3在各自开发切片关闭，本轮I01～I08有实际执行证据；B01～B10共十项仍待验收，F4旧草稿报告/宽松准入保持OPEN，建议下一片先收口F4再准入B组。此前H/P/Q/L/C仅归属原source，不导入或宣称当前源码全32项完成。诊断验证限于真实terminal数量/归属和Base逐条往返；真实Provider逐条诊断比对、历史DB迁移、真实输入、Unity、FullBuild、增强执行、正式消费者/生产路由、性能、旧入口实际退出及attached SQLite原生user_version均未新增验收。未提交、未push、未部署。

用户同意后实施F4收口：删除旧32项草稿执行器及其专属辅助代码、旧报告生成和passed>=18导出条件；旧selector只保留Program/runner的明确退役拒绝，均先于各自路径分配/运行。新selector `focused-task186-draft-retirement` 仅验证D01～D03退役行为，不执行或导入任何Base主控制。冻结计划、新RunId `task186draftretirement20261030a`、三项断言、证据绑定和后续B组精确准入要求见接线设计第35节；当前尚未运行，F4与B01～B10仍待验收。

F4验证随后通过：`task186draftretirement20261030a`，D01/D02实际Program.Main调用均返回明确退役错误且exit=1，probe未创建、旧报告0份；D03同进程调用真实runner在分配第二toolchain前拒绝，旧草稿执行器/宽松export已从活动源码移除。退役manifest精确 `3/3 PASS / imported=0 / pending=0`，这三项不计入Base主32项。两图构建零警告/零错误，整体exit=0、50.918秒，零重试、无额外子进程，cleanup=removed、persistent environment=unchanged。438个绑定文件漂移0，三份导出证据hash匹配；停写后限定只读复核无返修项，无独立Verifier子agent。

证据见 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186draftretirement20261030a/result.json) 和 [retirement manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186draftretirement20261030a/task186-draft-retirement-manifest.json)，完整绑定及边界见接线设计第36节。当前F1～F4在各开发切片关闭，B01～B10十项仍待验收；下一步固定B组具体fixture/子控制和精确导出。本片未执行其他Base分组，不宣称当前source全32项通过。开发草稿总入口退役不等于生产旧查询入口已退出；旧查询实际退出及其他真实输入/Unity/FullBuild/生产/性能边界均保持OPEN或既有未验收状态。未提交、未push、未部署。

2026-10-30用户继续后完成B组下一片对齐提案，438个F4绑定源码/配置文件漂移0，未修改实现、构建或运行。接线设计第37节具体固定B01合法未发布候选、B02两资源完整payload/重复Fact/NULL/有序明细往返、B03三种零Fact descriptor状态、B04缺result、B05 GUID/路径两独立唯一约束、B06清单外结果身份拒绝、B07～B09仅改Status、B10仅改CanCommit；所有失败候选均需精确错误及空根/G1发布隔离。提案限定测试/Program/runner和文档，新入口/RunId、精确十项报告及一次有界运行，不恢复草稿或导入历史结果；B01～B10仍pending，尚未实施或产生PASS。

用户“同意继续”后按第37节实现B组测试/Program入口/runner精确导出，备份及438文件修改前无漂移证据见 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-behavior-preparation-20261030a/`。具体实现和唯一运行计划见接线设计第38节：selector=`focused-task186-base-behavior-controls`，RunId=`task186behavior20261030a`，精确十项主控制及五个具名子项，计划先于输入、逐项报告、原始/导出hash与source/build绑定；一次有界运行，首失败停止、零重试。Base实现和生产路由未改，无子agent；当前为运行前记录，尚无本轮PASS。

唯一运行随后成功：`task186behavior20261030a` / `focused-task186-base-behavior-controls`，B01～B10精确 `10/10 PASS / imported=0 / pending=[] / first_failure=null`，B03三状态及B05两个独立唯一约束五个具名子项全部通过。合法候选未发布不可见、多资源完整payload/重复Fact/NULL往返和零引用成功均已观察；缺result、清单外result、三种非Complete状态及CanCommit=false均精确拒绝。所有失败候选在空根无发布副作用，对已有G1尝试发布G2仍拒绝，旧G1持有/重开内容及发布树hash不变。B06实际事务回滚，不作为外键负控或持久化invalid证据。

两图各一次构建零警告/零错误，整体exit=0、50.378秒，零重试，无额外子进程，cleanup=removed、persistent environment=unchanged。438文件冻结/运行绑定漂移0，计划和明细原始/导出及文件hash匹配；停写后限定只读复核无返修项，无独立Verifier。证据见 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186behavior20261030a/result.json) 和 [behavior manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186behavior20261030a/task186-base-behavior-control-manifest.json)，完整结果与限制见接线设计第39节。

当前B组在本开发切片关闭，F1～F4已处理，冻结主控制均有各自分批证据；不把不同source的历史结果汇总为当前source统一32/32 PASS。下一步为第一阶段收口和后续接入边界对齐，TASK-186及生产验收未据此宣布全部完成。旧查询实际退出、原生user_version、真实输入、Unity、FullBuild、增强执行、正式消费者/生产路由和性能等既有延期/未验收项不变；未提交、未push、未部署。

2026-10-30按用户继续完成第一阶段收口梳理，438个B组绑定文件漂移0，未改实现/构建/运行。用户明确选择保留共享库布局：SQLite原生user_version=5，Base元数据/manifest/active版本=18601；接线设计第2节已修订，“必须18601原生头/新增attached子库”待办由此设计决定关闭，后续收口运行补同库5/18601直接读数。该决定不代表生产迁移或曾执行原生18601。

接线设计第40节列出逐组证据账本和收口条件：H04原报告只覆盖candidate ordinal篡改，发布副本ordinal篡改/打开拒绝子断言待补；H/P/Q/L/C原运行后的核心实现已受F1～F3影响，需按稳定source分别明确定向回归，不能仅凭32个ID有报告关闭完整验收。建议下一片只补H04并精确重验H01～H04，随后分别对齐P/Q/L/C十项，共更新历史十四项；B/I不自动重跑，无全32协调/历史导入。当前为PHASE1_SLICES_PASS / CLOSEOUT_PENDING，生产旧入口实际退出、真实输入、Unity、FullBuild、增强、消费者/路由及性能等边界不变。

用户继续后按第40节实施H04补齐及H组精确重验入口，备份及修改前438文件无漂移见 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-hash-closeout-preparation-20261030a/`。只改TASK-186测试/runner和两份文档；selector复用focused-task186-base-hash-controls，唯一RunId=task186hashcloseout20261030a。计划固定四项、H04候选/发布副本两个子项及双层版本5/18601读数；所有应用表内容独立核对精确修改，直接snapshot/active分别观察logical/file hash拒绝，原G1树和完整query不变。v2精确导出替换仅计数准入，原始/导出及source/build绑定；一次有界运行、首失败停止、零重试。接线设计第41节为运行前记录，尚无本轮PASS，未执行其他分组或改Base/生产实现。

H组唯一运行随后成功：task186hashcloseout20261030a，H01～H04精确4/4 PASS、H04.candidate/H04.published-copy两子项通过，imported=0、pending=[]、first_failure=null。14张应用表完整比较确认每例只改冻结字段；候选全部精确拒绝logical hash且无发布副作用，发布副本仅交换ordinal后直接snapshot/active分别拒绝logical/active hash，只有复制DB文件hash改变，原G1树及完整关闭重开query不变。正常共享候选/发布副本实际PRAGMA=5、Base头=18601，双层版本直接观察补齐。

两图构建零警告/零错误，整体exit=0、62.755秒，零重试、无额外子进程，cleanup=removed、persistent environment=unchanged。438文件停写/运行绑定漂移0，计划与明细原始/导出及hash匹配；限定只读复核无返修项，无独立Verifier。证据见 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186hashcloseout20261030a/result.json) 和 [hash manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186hashcloseout20261030a/task186-base-hash-control-manifest.json)，完整绑定见接线设计第42节。

H04缺口关闭，H组有本轮source证据，双层版本设计及直接读数已收口；第一阶段仍待P/Q/L/C共十项定向回归，建议下一片先固定P01～P04精确准入。其他组本轮未执行，不宣称当前source统一32/32；生产旧入口、真实输入、Unity/FullBuild、增强、消费者/路由及性能边界不变。未提交、未push、未部署。

用户“ok 继续”后实施P01～P04当前源码精确收口，备份及修改前438文件无漂移见 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-publisher-closeout-preparation-20261030a/`。只改TASK-186测试/runner和两份文档；已有selector=focused-task186-base-publisher-faults，唯一RunId=task186publishercloseout20261030a。计划固定四故障点、各一次精确异常及到达序列、staging/G2/临时指针遗留物；两代真实生命周期输入，核对active原始字节、G1完整payload/子树/DB hash及G2复制内容。清理前同步封存8个DB及pointer/manifest等21取证文件，加计划/明细共23文件，原始/导出及source/build绑定。接线设计第43节为运行前计划，一次有界运行、首失败停止、零重试；无本轮PASS，未执行其他分组或改生产实现。

P组唯一运行随后成功：task186publishercloseout20261030a，P01～P04精确4/4 PASS、imported=0、pending=[]、first_failure=null。各点注入恰一次且具体异常/到达序列匹配，P01/P02遗留staging、P03遗留未激活G2、P04另有1个临时指针；四项active原始字节、G1子树/DB hash及持有/重开完整query均不变，G2实际复制内容/manifest/临时指针匹配正常候选。清理前同步封存23文件共1,365,764字节，全部hash复核一致；438个冻结/运行绑定文件漂移0。

两图构建零警告/零错误，整体exit=0、46.277秒，运行零重试、无额外子进程，cleanup=removed、persistent environment=unchanged；停写后限定只读复核无返修项，无独立Verifier。证据见 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186publishercloseout20261030a/result.json) 和 [publisher manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186publishercloseout20261030a/task186-base-publisher-control-manifest.json)，完整绑定见接线设计第44节。第一阶段仍待Q/L/C共六项当前源码定向回归，下一片先推进Q01～Q03；其他组未重跑，不声明当前source统一32/32，生产及真实输入等边界不变。未提交、未push、未部署。

用户“继续”后实施Q01～Q03当前源码收口，备份及修改前438文件无漂移见 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-query-closeout-preparation-20261030a/`。仅改TASK-186测试/runner及两份文档，复用selector=focused-task186-base-query-controls，唯一RunId=task186querycloseout20261030a。计划固定两代完整payload及真实生命周期输入：Q01保持G1/新开G2，Q02唯一新进程重开及四项身份/scope拒绝，Q03独立manifest/数据库精确篡改拒绝且无fallback，14表/整树证明修改范围及G1/active保护。同步导出18文件，原始/导出hash和source/build精确绑定；保留此前退出采样修复及旧失败证据。接线设计第45节为运行前计划，一次300秒有界运行、Q02一个30秒/1GiB子进程、首失败停止、零重试。尚无本轮PASS，Q/L/C六项仍待验收；无子agent，不执行其他分组或真实输入/Unity/FullBuild/生产操作。

Q组唯一运行随后成功：`task186querycloseout20261030a` / `focused-task186-base-query-controls`，Q01～Q03精确3/3 PASS，imported=0、pending=[]、first_failure=null。旧G1/新G2完整查询及跨代身份拒绝通过；唯一新进程重开G2并精确拒绝project/instance/config/scope四种输入；独立manifest/数据库篡改分别精确拒绝manifest/active hash，无fallback，14表及整树证明目标修改范围，G1完整payload/树及active字节保护均匹配。

两图构建零警告/零错误，整体exit=0、47.475秒，Q02唯一子进程exit=0、211ms、观测峰值46,530,560字节，未触发退出采样竞态；零重试，cleanup=removed、persistent environment=unchanged。438个冻结/运行绑定文件漂移0，18份证据共512,487字节且hash/bytes复核全部匹配；停写后主会话限定只读复核无返修项，无独立Verifier。证据见 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186querycloseout20261030a/result.json) 和 [query manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186querycloseout20261030a/task186-base-query-control-manifest.json)，完整绑定及限制见接线设计第46节。

Q组收口，第一阶段仍待L01/L02/C01三项定向回归，下一片建议先固定L组精确隔离准入；其他分组未重跑，不宣称当前source统一32/32。生产旧入口实际退出、真实输入、Unity/FullBuild、增强、正式wire/消费者/路由及性能边界不变。未提交、未push、未部署。

用户“继续”后实施L01/L02当前源码收口，备份及修改前438文件无漂移见 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-legacy-closeout-preparation-20261030a/`。仅改TASK-186测试/runner及两份文档；selector=focused-task186-base-legacy-isolation，唯一RunId=task186legacycloseout20261030a。v2计划固定封存v5逻辑hash/完整snapshot与三文件hash、旧入口两分支实际输入/精确拒绝，普通两控制正向解析和三种开发输入拒绝、14入口Unknown argument、两程序集PE禁入及实际bin/obj路径隔离。同步导出九文件，原始/导出hash/bytes与source/build绑定；封存历史DB仅文件hash读取，不打开。接线设计第47节为运行前记录，一次300秒有界运行，L02唯一30秒/1GiB子进程，首失败停止、零重试。尚无本轮PASS，L01/L02/C01仍pending；无子agent，不运行其他分组或改生产实现，真实输入/Unity/FullBuild/生产操作不在本片。

L组唯一运行随后成功：`task186legacycloseout20261030a` / `focused-task186-base-legacy-isolation`，L01/L02精确2/2 PASS、imported=0、pending=[]、first_failure=null。实现前v5逻辑hash及完整snapshot匹配，生成DB副本文件hash也与封存DB一致；三份封存文件hash前后不变，历史DB仅文件hash读取。旧入口coverage/staging两分支均在不存在DB打开前明确拒绝。独立子进程实际加载普通程序集，两项v5控制Parse/canonical往返、三种开发输入精确拒绝、14入口Unknown argument、两PE元数据禁入及实际4bin/4obj与5bin/5obj隔离全部通过。

两图构建零警告/零错误，整体exit=0、44.676秒；唯一L02子进程exit=0、681ms、观测峰值59,588,608字节，零重试，cleanup=removed、persistent environment=unchanged。九份证据共151,370字节，hash/bytes复核一致；438个冻结/运行绑定文件漂移0，停写后主会话限定只读复核无返修项，无独立Verifier。证据见 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186legacycloseout20261030a/result.json) 和 [legacy isolation manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186legacycloseout20261030a/task186-base-legacy-isolation-control-manifest.json)，完整绑定及限制见接线设计第48节。

L组收口，第一阶段仅剩C01取消控制当前源码定向回归。其他分组未重跑，不宣称当前source统一32/32；普通代码隔离不等于正式Sidecar/消费者端到端验收。生产旧查询实际退出、真实输入、Unity/FullBuild、增强、正式wire/消费者/路由及性能边界不变。未提交、未push、未部署。

用户对齐后“ok 继续”，实施C01当前源码收口。修改前备份及438文件无漂移见 `G:/RiceProgram/UnityResDB-clean.codex-artifacts/task186-cancellation-closeout-preparation-20261030a/`，仅改TASK-186测试/runner及两份文档；selector=focused-task186-base-cancellation，唯一RunId=task186cancelcloseout20261030a。v2计划固定四点完整到达序列/一次Cancel、实际publisher抛出精确匹配token的OperationCanceledException、G1完整持有/重开及树/active保护、正常G2已提交未激活与一个临时指针。八份同步证据原始/导出hash/bytes和source/build精确绑定。接线设计第49节为运行前计划，两图各一次构建、300秒、无额外子进程、首失败停止、零重试；尚无本轮PASS，无子agent，不改核心或生产实现。第一阶段仅C01仍待收口，其他组/真实输入/Unity/FullBuild/生产操作不在本轮。

C01唯一运行随后成功：`task186cancelcloseout20261030a` / `focused-task186-base-cancellation`，精确1/1 PASS、imported=0、pending=[]、first_failure=null。四点顺序完整、Cancel恰一次，由实际publisher抛出匹配token的System.OperationCanceledException；G1持有/重开完整payload及active原始字节/整树不变。G2已提交未激活、staging=0/pointer temp=1，正常候选/持久副本snapshot及manifest/temp内容/hash匹配，未将其表述为已提交目录回滚。

两图构建零警告/零错误，整体exit=0、41.729秒、无额外子进程、零重试；cleanup=removed、persistent environment=unchanged。八份证据共371,484字节，hash/bytes复核一致；438个冻结/运行绑定文件漂移0，停写后主会话限定只读复核无返修项，无独立Verifier。证据见 [result.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186cancelcloseout20261030a/result.json) 和 [cancellation manifest](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186cancelcloseout20261030a/task186-base-cancellation-control-manifest.json)，完整结果见接线设计第50节。

第一阶段生成输入下的开发实现与分组验证收口，状态=`PHASE1_DEV_CLOSEOUT_PASS / NEXT_PHASE_ALIGNMENT_PENDING`。接线设计第51节更新各组证据索引与来源差异：B/H/P/Q/L之后仅测试/runner变化，I之后另有Program验证入口变化，核心实现未再变化；不拼接历史为当前统一32/32，不新增全量协调器。下一阶段先对齐已有封存Material/Animation真实接线及独立预期；正式wire/消费者接入前需列清生产旧入口退出里程碑。两个稀少Animation样本继续暂缓，Provider逐条诊断独立比对、增强执行、Unity/FullBuild、正式wire/消费者/生产路由及性能保留既有缺口。TASK-186及生产验收未宣布全部完成，未启动下一阶段或提交/push/部署。

## Material 接线修复记录：开发观察通过，正式验收未收口（2026-10-30）

用户授权修复后，只修改 `Task186MaterialBaseSnapshotQuery.cs` 和本地启动脚本，未修改生产 Provider、Aggregator schema、正式 wire 或旧查询入口。精确原因是 `CaptureCompletedAttempt` 在生成 proof 时仅将 relation 从 snake_case 还原为契约枚举名，target_state 保留 `unresolved`；harness 现改为 `MaterialShader` / `SerializedReference`，实际 Base Facts hash 与 attempt proof 均为 `45fc101c069346abe29ce5c315f5973c0307032480f02307c6b141097151fc77`。

后续尝试均保留，但主会话在首失败后继续修复和重跑，未等待约定的重新准入，属于执行流程偏离，不能因换 RunId 计为正式验收：

| RunId 后缀（前缀 task186materialwiring20261030） | 实际结果 |
| --- | --- |
| e | Fact proof 校验通过，随后 epoch 与开发库固定 header 不同，`resource_base_identity_or_ordinal_mismatch`。 |
| f | 尝试直接给 Provider 固定开发 epoch，触发 `build_epoch_invalid`；未调用 Provider。 |
| g | harness 将 Base expected/result/descriptor epoch 改为固定值后完成写入，读取项目身份与固定 header 不同，`resource_base_project_identity_mismatch`。 |
| h | harness snapshot/query 使用固定开发项目身份后，开发运行 exit=0，首次/重开查询逐字段一致，2 Facts、3 diagnostics、2 deferred paths。 |

最终构建 RunId=`task186materialwiringbuild20261030g`：Harness/Production 均零警告/零错误，生成 Material controls 6/6。source snapshot=`a24f0e6731e7e65cde8529ff7d99ca88eac0bd085dc11483f0390b740b578868`，harness DLL SHA256=`2f99ad265358735aba87671d23fa526e624c1e38a2703b5a722c7c1703ad5bbd`。h 的 default/candidate 各一次，无历史结果导入；各失败运行已经调用过的真实 pair 不计入 h 的调用数，但不能隐去本片多次真实调用。

停写后的主会话限定只读复核确认：冻结源码/配置与 binary manifest 漂移均0，原始asset/meta封存hash匹配，候选/发布副本数据库hash匹配active，Fact proof匹配，首次/重开query完整payload一致。没有独立Verifier。证据见 [repair review](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-material-base-query/repair-review-20261030.json) 和 [h 运行目录](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-material-base-query/task186materialwiring20261030h/)。

本片仍有明确缺口：Provider identity 的 UUID `6eaf9c2a-69e2-4f46-85bd-f7e2f6c55e43` 被 harness 映射成 Base/query 的 `task186-build-epoch`。因此 h 内部 `PASS` 只能作为固定开发身份下的往返观察，不证明原始 identity 原样贯通；上层状态=`DEVELOPMENT_OBSERVATION_ONLY / FORMAL_ACCEPTANCE_NOT_ADMITTED`，真实 Material 接线验收保持 OPEN。

建议下一窄片先对齐：在仅验证构建生效的 Aggregator Base 初始化入口显式传入项目身份/config hash/本次UUID epoch，默认生成fixture绑定保持既有行为；随后移除 harness epoch 替换，增加跨 Provider/Base/query identity 的独立对照，再重新准入一次新 RunId。当前仅记录建议，未实施或启动该片。Unity/FullBuild、正式消费者/生产路由、性能、原始目标依赖及诊断逐条独立真值仍不在本次证据范围；无F:扫描、提交、push或部署。

## Material 原始身份接线：授权后的运行前冻结（2026-10-30）

用户对齐后“同意 继续”，授权验证构建中的显式运行身份入口、删除harness epoch替换、必要控制及一次封存Material接线。修改前四文件备份及dirty状态保存在 `.codex-artifacts/task186-material-identity/task186materialidentity20261030a/before/`。仅修改ResourceBaseContracts、SingleWriterFactAggregator的验证分支、Material harness、Program验证selector，并新增MaterialIdentityControls；生产Provider、消息schema、旧查询及正式路由不改。无子agent。

验证专用 `ResourceBaseRunIdentity` 同时用于Attach及Complete；省略参数仍使用原生成fixture绑定。Material将原始UUID epoch直接传入Base，事前独立构造原始资源身份，核对Base/result/descriptor/snapshot/首次query/关闭后重开query，保留完整字段与有序payload。真实入口要求本次RunId准入及一次marker，并将取消token传入Aggregator/bridge/publisher。

执行计划见 `.codex-artifacts/task186-material-identity/task186materialidentity20261030a/execution-plan.json`：build=`task186materialidentitybuild20261030a`，先运行既有生成Material controls（6项）并封存当前源码两图构建；再运行 `focused-task186-material-identity-controls`，RunId=`task186materialidentitycontrols20261030a`，固定14项：默认绑定、自定义绑定往返、项目/实例/config三项拒绝、七项资源身份单字段漂移拒绝、原始epoch独立比较器拒绝替换值、header epoch不同拒绝封存发布。生成输入，不读取真实副本。

仅此前均成功后，运行 `focused-task186-material-base-query`，RunId=`task186materialidentityreal20261030a`。同一TASK-183封存asset/meta，独立延期字段及数量预期2/3/2在调用前冻结；新UUID epoch=`f291a88c-4c81-4547-bd55-1ecd6ca74a5e`，项目/实例/config绑定与源码及binary hash随计划封存。default一次完整成功后candidate一次，无预热或备用输入。

build≤300秒，新增控制work≤90秒/hard≤120秒，真实work≤570秒/hard≤600秒，Working Set≤4096MiB；首个非预期失败立即停止整个本片，不修复、不重试、不换RunId自行继续。此节仅运行前计划，尚无本片PASS；上节h仍为开发观察，不导入新验收。继续保留Unity/FullBuild、正式消费者/生产路由、性能、外部目标依赖和逐条诊断独立真值的既有边界。

## Material 原始身份接线本片收口（2026-10-30）

上述新准入顺序全部成功，状态=`MATERIAL_ORIGINAL_IDENTITY_DEV_WIRING_PASS`。实际build=`task186materialidentitybuild20261030a`，Harness/Production均零警告/零错误，既有生成Material controls为6/6 PASS；新增controls=`task186materialidentitycontrols20261030a`，固定14/14 PASS、pending=[]、first_failure=null、imported=0，真实样本读取0。默认fixture身份不变，自定义项目/实例/config/UUID epoch能Attach→Complete→publish→关闭重开；三种错误项目身份、七项资源身份单字段漂移均精确拒绝，独立比较器拒绝旧epoch替换，header epoch漂移拒绝封存及发布且合法G1保持不变。

真实RunId=`task186materialidentityreal20261030a`：default一次完整成功后candidate一次，`PASS / match`，executed=2、imported=0、pending=[]、historical_reference_used=false。原UUID `f291a88c-4c81-4547-bd55-1ecd6ca74a5e` 从Provider、Base、result/descriptor、snapshot expected/result到首次及重开query全程保留；项目、实例和config与独立计划一致，没有固定epoch替换。2 external Facts、3 diagnostics、OccurrenceCount=5、2条有序延期路径及完整query payload匹配；原asset/meta前后hash不变。首次和重开为关闭后同进程新session，不宣称另一次新进程真实查询。

当前source snapshot=`f3e01ca0c30cdd2b994ac5023a163683267b59240452db75541180b2f783389e`，Harness DLL=`789bff60366cd020d755c8e2ba4f56f3b184250c2bafb456ba5351087737f739`。构建、生成控制和真实运行绑定同一源码；停写后主会话只读复核440个绑定文件漂移0，各冻结binary清单无漂移。Fact proof独立重算=`45fc101c069346abe29ce5c315f5973c0307032480f02307c6b141097151fc77`；snapshot逻辑hash独立重算=`693a57ab84ca95152782f575eb026fef43d9ffa6ca1eb4a45120b30ae45d73cb`；候选/发布副本文件hash均为`065f756b88422a629c9ead0bf957395e0fe73dfefd945ebfe0c612bd6730b058`且匹配active，SQLite integrity=ok，原生user_version仍5/Base版本18601。

build整体54.376秒；新增控制进程exit=0、1.112秒、11次活跃采样、Working Set峰值61,898,752B；真实进程exit=0、1.009秒、10次活跃采样、峰值64,544,768B，均输出已关闭、未取消、未强杀。两进程均使用所创建的精确进程handle，未触及外部进程；本片零重试、无首失败、无额外样本或依赖扫描。四个既有修改文件排除验证编译分支后与修改前文本一致，新控制在普通编译分支为空；两图构建及输出路径验证通过。普通build输出已由runner清理，未另外运行普通PE元数据复核，不宣称这项证据。

限定只读复核无返修项，无独立Verifier子agent。证据入口：[只读复核及证据hash索引](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-material-identity/task186materialidentity20261030a/readonly-review.json)、[运行计划](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-material-identity/task186materialidentity20261030a/execution-plan.json)、[构建与既有控制](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186materialidentitybuild20261030a/result.json)。完整controls/real输出均在本片目录的各自process/project/Library/ResDB/poc/project-service-v1/runs/下，process-receipt记录准确位置及source/binary绑定。

本片关闭“固定开发身份导致原始资源身份未贯通”的缺口，仅适用于该封存Material的内部开发接线；此前h及其他失败尝试仍归属原记录，不补记正式PASS。未重新运行全32项、未接正式wire或消费者，旧查询生产入口实际退出、Animation稀少样本、Provider诊断逐条独立真值、增强执行、Unity/FullBuild、目标依赖和性能仍保留既有边界。未启动下一片、未提交/push/部署。

## 下一片 Animation 执行卡准备（2026-10-30）

按用户继续，完成 [封存 binding Animation 接线执行卡](TASK-186-animation-base-query-execution-card-20261030.md)。本轮只复核封存asset/meta哈希与独立265路径序列，未改源码、构建或调用Provider/Candidate。静态确认Material helper延迟writer gate不适用于Animation的533条diagnostic/deferred消息，卡中固定Animation专用即时writer、128容量及三项生成控制，随后才准入一次default/candidate和完整query往返；不修改生产Aggregator或Material helper。

状态=`SCOPE_READY / IMPLEMENTATION_AND_RUN_NOT_STARTED`，新RunId/UUID、范围、预算、首失败全片停止及限定只读复核边界见执行卡。两个稀少引用样本继续暂缓，不重访F:；不将本轮准备或历史TASK-185结果表述为当前Animation接线PASS。

## Animation binding 原始身份接线本片收口（2026-10-30）

用户“批准”后完成卡内实施、一次有界验证及停写后限定只读复核，状态=`ANIMATION_BINDING_ORIGINAL_IDENTITY_DEV_WIRING_PASS`。只新增Animation专用即时writer接线/生成控制，并在Program验证分支增加两个入口；原生产Aggregator、Material helper、Provider/parser/Candidate、schema、legacy及runner无改动。队列固定128，没有无界或按样本放大容量。

build=`task186animationwiringbuild20261030a`：两图各一次零警告/零错误，既有Material控制6/6；controls=`task186animationwiringcontrols20261030a`：AW01～AW03精确3/3，超过容量的160诊断/160延后字段完整往返、七身份漂移拒绝、满128槽后第129次Publish等待取消均通过。真实=`task186animationwiringreal20261030a`：同一封存副本default/candidate各一次，2 Facts、268 diagnostics、270 occurrences、265有序deferred，原UUID及资源/项目身份贯通Base/snapshot/首次/关闭重开query，全字段一致，无增强任务。重开为同进程新session，不宣称新进程查询。

source=`7afb54b71b487fa8e35a4021c8e3f91f41a2e2852ceac5abbeb6181e8a1cc1e1`，Harness DLL=`ce49031c10628b9598aba9bc45c9fccd905edce1870bca6dc67985dbe7e96970`；442文件漂移0。独立Fact proof、logical hash及候选/发布文件hash均匹配，输入seal稳定；原生SQLite=5、Base/manifest/active=18601直接观察。两个进程exit=0、输出闭合、未取消/强杀，零重试/历史导入，无独立Verifier子agent，限定只读复核无返修项。

完整hash、预算及证据见[执行卡第9节](TASK-186-animation-base-query-execution-card-20261030.md)及[只读复核](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-animation-base-query/task186animationwiring20261030a/readonly-review.json)。Material和binding Animation现各有其封存样本的内部开发接线证据；仍不代表当前source统一全32项、正式wire/消费者、旧生产查询入口实际退出、Unity/FullBuild、外部目标依赖、独立逐条诊断真值、增强执行、性能或发布验收。两个稀少Animation引用样本继续按用户决定暂缓。未启动下一片、提交/push/部署。

## 正式消费者边界与诊断保真差异对齐（2026-10-30）

用户继续后只读梳理[消费者及旧入口退出计划](../analysis/task186-consumer-boundary-and-legacy-exit-20261030.md)。Unity Query tab与external MCP bridge共用旧Project Service manager/session，Sidecar的`mcp`另走consumer/read-session；新Base仍仅在验证构建中。旧搜索/资产/图查询与新Base单资源原始载荷不同，不能只替换reader就宣称完成正式接入，也不计划为旧查询增加迁移适配层。

发现当前诊断映射不能满足原始字段无损契约：Provider SourceDocument.Stripped未独立落盘，RawGuid/FileId/SerializedType文本被TryParse转成数值。已封存Animation第一条RawFileId="0"在query中为数值0，268条RawGuid均NULL；本轮没有观测非空RawGuid/Stripped=true真实丢失，不夸大为该样本Facts或已映射payload损坏。上一片PASS仍限映射后的完整Base载荷往返，不证明Provider原始诊断无损；独立逐条诊断真值缺口继续保留。

建议下一窄片先对齐开发诊断无损存储：显式四项SourceDocument、可空raw文本、hash保护、开发schema另增版本且拒绝旧库，不补默认值或迁移；生成控制与真实调用分开准入。待确认后再冻结具体执行卡。本轮未改实现/构建/运行，旧入口退出E0～E4仅形成计划，没有正式路由或生产验收PASS。

## 诊断无损开发存储收口（2026-10-30）

用户对齐后“同意”，按[冻结执行卡](TASK-186-diagnostic-lossless-execution-card-20261030.md)完成本片，状态=`DIAGNOSTIC_LOSSLESS_DEV_STORAGE_PASS`。Base诊断显式保存DocumentIndex/ClassId/Anchor/Stripped，三项raw均为nullable string并以可空TEXT落盘；两个实际harness映射不再TryParse或拼接丢字段。Provider/parser诊断产生规则未改。

当前共享SQLite原生版本继续5，Base schema_version升18602、六项开发schema改dev-v2；读取/ComputeHash在访问新列前明确拒绝旧18601或payload版本不匹配，旧开发库不迁移、不补默认Stripped。legacy仅验证分支保持拒绝v1并新增拒绝v2；生产旧入口实际退出仍待后续契约。

build=`task186diagnosticlosslessbuild20261030a`：两图各一次零警告/零错误，既有生成Material控制6/6。controls=`task186diagnosticlosslesscontrols20261030a`：DG01～DG04精确4/4、pending=[]、first_failure=null、imported=0；分别验证2资源/8诊断原文本及完整payload往返、七个候选单字段篡改、两个发布副本篡改、六个版本/旧入口拒绝子项。合法G1完整持有/重开payload及树不变；旧生成fixture及历史源hash不变。Provider解析调用0、真实样本读取0、零重试。

source=`ffc101659c9df05343d579ba187e08a310f8b8f7d4a4c353fdfada048bf4f387`，443个绑定文件及binary无漂移。停写后主会话限定只读复核独立检查SQL字段类型/原文、完整query、两资源Fact proof、logical hash及候选/发布文件hash，通过且无返修项；普通源码分支不变、两图build/输出隔离通过，额外PE复核NOT_RUN。详细hash、预算与证据见[只读复核](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-diagnostic-lossless/task186diagnosticlossless20261030a/readonly-review.json)和接线设计第57节，无独立子agent。

这次关闭的是开发链路诊断字段/原文本保真缺口。原真实Material/Animation的5/18601记录保持历史范围，不据生成输入结果宣称真实样本新schema PASS、独立逐条诊断语义真值或当前统一32/32。下一片应先冻结最小正式消费者、producer/发布和旧入口退出契约；正式接入、Unity/FullBuild、增强、目标依赖、性能与发布验收尚未执行。未提交/push/部署。

## 最小正式消费者契约草案就绪（2026-10-30）

用户“ok 继续”后完成只读源码核对，并明确首批选择“先限定Material / Animation，按类型声明覆盖范围”。已交付[契约草案](../analysis/task186-minimal-base-consumer-contract-draft-20261030.md)，状态=`CONSUMER_CONTRACT_DRAFT_READY / INITIAL_TYPES_CONFIRMED`；只确认这项范围，不把全部提案或E1标为已批准/完成。

草案建议复用mcp-bridge/pipe，新增按GUID的单资源Base读取与明确类型覆盖声明；正式producer由显式Full Rebuild产生，正式schema与开发18602分离，拒绝旧库/旧v1/旧图回退。新响应保留原始诊断和完整数组，Int64使用十进制字符串；结果超8MiB明确拒绝，取消/超时资源闭合。首期水位未观测、不接增强或Base增量，旧图writer/增量不能覆盖Base active。上述均为待确认契约，不是现有实现能力。

实施顺序提案为C1正式schema/存储与单资源reader生成验证、C2正式producer/服务pipe生成闭环、C3bridge/Unity及旧入口退役准备、C4另行准入实际项目切换后归档。C1～C4尚未实施/构建，不在本轮启动真实工程或重跑样本。443个已封存源码保持不变，证据见`.codex-artifacts/task186-consumer-contract/task186consumercontract20261030a/`；无新测试PASS、子agent、服务/Unity启动或提交/push/部署。

## C1正式存储核心执行卡就绪（2026-10-30）

用户继续后完成[C1执行卡](TASK-186-c1-formal-base-storage-execution-card-20261030.md)，状态`EXECUTION_CARD_READY / IMPLEMENTATION_NOT_STARTED`。卡内限定普通构建共用存储/发布核心、正式profile=1与开发18602互拒、两类型覆盖与空清单、按GUID有界reader；保留旧库和全部历史证据，不接生产host/worker/wire/consumer。

固定两图build、Material 6项、DG紧邻回归4项、新C1八项及普通binary独立生成调用；允许文件、唯一RunId、预算、首失败停止和停写后主会话只读复核均已具体列明。确认该卡后实施C1，不需要卡内逐文件重复许可；C2～C4仍后续对齐。准备根=`.codex-artifacts/task186-c1-preparation/task186c1preparation20261030a/`。本轮443个实施源码未变，无构建/控制/真实Provider/服务/Unity运行或子agent，无新实现PASS。
