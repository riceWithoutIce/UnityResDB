# TASK-182 Harness 实施与受控验证执行卡

日期：2026-10-28（Asia/Shanghai）。状态：`DEVELOPMENT_ITERATION_ALIGNED / AWAITING_BUDGET_CONFIRMATION_AND_START`。

本卡是在 `docs/analysis/task182-harness-redesign-20261028.md` 基础上形成的可评审执行边界。
用户已同意开发阶段在范围内迭代，以及第8节四项最小交付；50项是源码冻结后的正式验收计划，不是开发进度。
本次授权只修订文档，不启动源码编辑、构建、测试或样本读取。开发总预算5100秒仍为待确认提案；
预算获确认并由母会话核对开发启动记录后，Coder才开始动源码。正式验收、样本清点与真实对照按各阶段分别准入。
本卡统一当前开发/验收阶段规则；早期设计记录中“实现期不得编译迭代/首次编译失败即终止整个开发”的旧口径不再适用。
三层职责、语义边界、独立预期与真实单次运行约束继续有效；不修改旧失败或历史授权记录。

## 1. 目标与禁止扩大

唯一目标是验证同一份封存 Animation 在默认 Provider 与显式候选入口下的基础引用语义是否一致，
并验证候选的独立 DeferredFields 预期及当前 RunId 的运行/证据闭合。

本卡不覆盖性能结论、生产路由、FullBuild、Unity、数据库/Snapshot/Query、设备、发布或真实 Material。
真实封存 Animation 只在本卡最后一个阶段、获得单次单独授权后读取；本卡本身不读取样本。

## 2. 当前只读代码核算

| 项目 | 当前可确认事实 | 对执行卡的约束 |
| --- | --- | --- |
| 真实入口 | `Task182SealedAnimationComparison.Run` 串行调用默认 Provider 1 次，再调用候选 1 次 | 真实对照固定 Provider calls=2；默认失败时候选 `NOT_RUN` |
| 候选边界 | `UnityYamlSemanticCandidate.Execute` 自建 Provider attempt，并返回 BaseResult、ObservedFacts、Messages、Diagnostics | 候选失败保留原状态，不能用默认结果填充 |
| 生命周期 | `UnityYamlBaseResultAdapter` 使用现有 `ProviderAttemptLifecycleValidator` | 不能只检查最后消息名；要核对 started、batch、terminal、计数与 CanCommit |
| 当前不足 | C# 两次调用的 linked token 目前从 `CancellationToken.None` 创建；PowerShell 当前在进程退出后才做一次内存判断，且把 Working Set 与 Private Memory 都当触发条件 | 实施阶段必须修正为单一 RunId 取消链、活跃采样和 Working Set 触发/Private Memory仅记录 |
| 延期预期 | 现入口仍使用五个家族前缀，并以 `StartsWith` 判断 | 实施阶段必须改为独立、完整、有序路径清单；不得从候选结果反推 |
| 受控入口草稿 | `Task182HarnessContractTests.cs`、Program controls分派及脚本selector已有未完成草稿，含占位控制；不是可验收实现 | 继续开发必须建立当前草稿基线，清除占位，补齐同一被测机制；不能把文件存在或编译成功当机制PASS |

此前无效尝试的行政封存保持原样。旧编辑前字节清单和单调起点缺失，不能追补；
后续开发只从新开发身份下当前实际草稿开始，不能重新解释为旧尝试继续通过。

## 3. 开发允许范围（启动门通过后）

唯一 Coder 可写入以下四个实现文件及本任务行政记录；所有运行产物只写当前开发/验收身份的自有目录：

1. `Task182SealedAnimationComparison.cs`：比较器、调用控制、当前 RunId 证据写入。
2. `Run-Contract-Tests.ps1`：完成 `focused-task182-harness-controls` 的必要接线（`ValidateSet`、PowerShell 7/Core 早期 guard、当前 RunId/证据根绑定、Harness/Production 隔离构建、唯一受控 runner 启动、stdout/stderr/退出码/结果回执处理）；以及真实 `focused-task182-real-sample` 另行准入所需的取消文件、PID/创建时间归属、活跃采样及输出导出。controls selector不得复用真实样本路径或读取封存输入。
3. `Program.cs`：仅完成 `focused-task182-harness-controls` 的参数解析、`ProjectServicePaths` 归属检查、受控入口调用和退出结果接线；真实 `focused-task182-real-sample` 保持独立。
4. `Task182HarnessContractTests.cs`（同一 Harness 源目录，`RESDB_PROVIDER_VALIDATION_HARNESS` 隔离）：完成本卡的生成结果、受控替身与自有子进程 helper，移除占位控制；不拆出新服务或通用框架。该文件不读取真实样本、不调用生产 Provider。
5. 本卡规定的 `docs/tasks/` 行政记录及本 RunId 证据。

`UnityYamlSemanticCandidate.cs`、`UnityYamlBaseResultAdapter.cs`、`UnityYamlResourceStrategies.cs`、`ProviderLifecycle.cs`、默认 Provider 与 parser 均只读。
它们若阻碍实施，返回用户决定，不能凭本卡改语义或增加支持形状。

禁止修改生产 selector/default、ParserMode、数据库/publication、FullBuild、既有历史回执；禁止 reset、回滚、删除、安装、提交、push。

## 4. 阶段、预算与迭代边界

### 阶段 I：开发完整实现与范围内迭代

- 启动前先建立新开发ID、允许文件当前草稿的逐文件path/bytes/SHA-256基线（含不存在项）及单调起点/frequency；母会话只读核对记录后才由唯一Coder编辑源码。不能补造旧缺失基线或旧耗时。
- **待确认预算提案：开发总墙钟≤5100秒**，将原3600秒编辑、900秒准备、600秒验证合并。包括当前开发全部编辑、源码核对、restore/build、生成DTO/替身测试、失败与闭合时间；更换轮次、RunId或目录均不重置累计。正常运行取消/清理应提前预留在剩余总额内，预算耗尽则停止并如实封存，不自动追加。
- 开发阶段允许在这一个开发身份下迭代实现、编译及生成DTO/替身测试。每轮有独立子目录/执行RunId、计划、命令日志、退出码、轮前后源码身份、所用二进制身份、实际控制/调用/进程计数、首失败与未执行项；失败先关闭本轮输出并封存，才可在范围及剩余预算内开启下一开发轮。不得覆盖、改写首失败，或将失败轮次当PASS、历史导入。
- 每次入口调用准备≤900秒、suite≤600秒，同时受开发剩余总额限制。不得仅在退出后检查预算；剩余额度不足取消/输出闭合时不启动新工作。每轮继续保持Working Set/进程归属/取消文件链和当前输出边界；正常600秒额度内沿用570/585/600秒分段，剩余额度较短时相应提前工作截止，绝不在开发总额之外追加取消宽限。
- 开发轮可运行明确命名的生成控制子集，按实际数量记账，不借50项名义填充未执行项；开发轮全矩阵通过仍只是开发证据。不得读取封存anim/meta或调用真实Provider。
- 编译/受控测试失败可在下一开发轮修正本卡范围内的问题，无需为每轮反复申请许可；越界、身份/证据失真、错误进程清理或预算耗尽立即停止并返回用户，不能把开发迭代许可当边界豁免。

### 阶段 II：源码冻结后的正式50项验收

- 四项最小交付完成后，保存封闭源码manifest并冻结；正式验收单独准入新验收RunId，不能用开发轮结果减少本轮工作。正式预算独立为准备≤900秒、runner≤600秒，不隐含增加5100秒开发额度。
- 固定一次Harness locked-restore/build、一次隔离Production locked-restore/build和一个完整suite；构建命令见第10节。全过程源码/锁文件不得漂移，所有50行从零执行、imported=0；真实Provider及样本读取=0。
- 比较器、运行控制和证据保存均使用同一被测逻辑，不复制一套仅供测试通过的替代实现；源码文本匹配、恒定布尔值或独立if不能代替行为证据。
- 一个suite runner≤600秒（含全部50行和10个自有helper：C5.05新增一个未闭合取消helper）。沿用570秒停止新工作并请求取消、取消后最多15秒且不晚于585秒归属清理、600秒回执闭合；逐调用最多280秒且受剩余工作时间约束。纯DTO不声称运行了Provider；M/T/C5.05 helper走同一取消文件→根token→linked token→受控被调用者及退出/回执链。
- 正式准备、编译或控制首个必要失败即停止，保存原始失败、实际计数和`NOT_RUN`，不在本验收RunId修复、重试、缩矩阵、改预期或换宿主/命令。是否返开发由用户决定；允许返开发也不能抹去本次正式失败。

### 阶段 III：稳定只读复核

- Coder 停止写入后交付稳定快照；Verifier 只读核对本卡、允许文件、行为证据和紧邻回归。
- Findings 一次返回用户；不向 Coder 追加工作，不扩展全面审计。

### 阶段 IV：独立样本清点与真实封存副本单次对照（分别授权）

- 阶段III完成后，先单独授权唯一封存副本只读形状清点，冻结完整独立预期；随后再单独授权真实对照。二者均使用新的当前身份，不能由开发/正式受控验收授权推导。
- 真实对照新RunId；重新校验 asset/meta bytes、SHA-256、GUID、无 reparse 路径及输入归属。
- 准备≤900 秒独立计时；runner 从子进程成功启动开始≤600 秒。
- runner 工作截止 570 秒；失败/取消/到期后请求取消；最多等待至 585 秒；不晚于 600 秒闭合输出/回执。
- 默认与候选各最多 280 秒，且受剩余全局工作时间约束；默认未成功或未闭合时候选 `NOT_RUN`。
- 取消后未退出时，只清理确认归属的本轮 PID/创建时间；强制清理只能记 guard/cleanup，不能写成 Provider 正常取消 PASS。
- Working Set >4096 MiB 触发取消；Private Memory 只记录峰值；运行中建议 250ms 采样。输入 `MaxBytes` 不替代内存护栏。
- 首失败停止；不自动修复、重试、延长、换样本、缩减比较或导入历史证据。

## 5. 正式受控行为矩阵（冻结计数）

50项用于阶段II正式验收，不用于宣称阶段I开发进度。每个ID是一行独立控制；每行恰好进入一次对应被测操作，生成DTO/替身不调用Provider、不读取样本。
有意注入的负控仅当预先声明的拒绝/状态/首差异被完整观察时才PASS；正式验收的意外异常立即首失败停止。开发轮记录实际子集与失败，不伪装成50项正式通过。

| 组 | 按执行顺序冻结的ID与预期 | 行数 |
| --- | --- | ---: |
| C1 比较器 | C1.01 全字段相等通过；C1.02 Fact顺序交换拒绝；C1.03 Fact坐标改变拒绝；C1.04 引用诊断改变拒绝 | 4 |
| C2 延期 | C2.01 完整有序路径及identity通过；C2.02 缺项拒绝；C2.03 额外项拒绝；C2.04 乱序拒绝；C2.05 空预期且无descriptor通过；C2.06 DeferredSemantics.Identity漂移拒绝 | 6 |
| C3 生命周期/计数 | C3.01 started/batch/completed通过；C3.02 started/failed闭合但不可提交；C3.03 缺started拒绝；C3.04 batch乱序拒绝；C3.05 terminal后消息拒绝；C3.06 terminal batch计数错拒绝；C3.07 terminal **FactCount**错拒绝；C3.08 terminal **SerializedFactBytes**错拒绝；C3.09 attempt/path身份错拒绝；C3.10 Provider **FactCount** 与有序Facts漂移拒绝；C3.11 Provider **DiagnosticCount** 与诊断列表漂移拒绝；C3.12 Provider **OccurrenceCount** 与完成归一化次数漂移拒绝 | 12 |
| C4 调用编排 | C4.01 默认完整成功后候选恰好一次；C4.02 默认失败后候选零次；C4.03 默认缺terminal后候选零次；C4.04 候选Unsupported保留原状态且无提交/延期；C4.05 部分raw拒绝完整PASS且零次后续调用；C4.06 EnrichmentJobCreated=true拒绝 | 6 |
| C5 取消编排 | C5.01 正常监视join且无伪造取消；C5.02 调用取消传播且阻止候选；C5.03 总截止取消传播且阻止候选；C5.04 未链接根token的替身被控制检查拒绝；C5.05 发出取消但未闭合不得PASS；C5.06 错误RunId取消文件不消费；C5.07 取消后任何候选启动都被拒绝 | 7 |
| C6 当前证据 | C6.01 当前RunId且输出关闭后导出通过；C6.02 旧RunId导出拒绝；C6.03 历史目录fallback拒绝；C6.04 工作根越界拒绝；C6.05 输出未关闭拒绝封存；C6.06 重复receipt拒绝覆盖；C6.07 imported冒充executed拒绝 | 7 |
| M 活跃采样 | M.01 Working Set≤4096MiB不触发；M.02 Working Set>4096MiB触发并闭合取消；M.03 Private Memory>4096MiB但Working Set正常时仅记录；M.04 退出后的峰值不可替代缺失活跃采样，证据不通过 | 4 |
| T 时间/归属 | T.01 每调用期限与剩余工作时间取小值；T.02 工作截止按570秒触发；T.03 取消15秒后且不晚于585秒只清理本轮helper，保留未归属哨兵；T.04 600秒仍未闭合记录未闭合，不重试/延长 | 4 |
| **合计** | **42 次主控制 + 4 次内存控制 + 4 次时间/归属控制** | **50** |

50是**控制操作调用数**，不是Provider调用数或进程数。C1–C6使用生成结果/内存替身；M/T每行启动一个自有runner helper，C5.05新增一个未闭合取消helper，T.03另启动一个自有哨兵helper，总计划子进程数=10。
哨兵只是验证归属拒绝，不是真正外部进程；结束后由创建者按记录身份正常关闭。每个helper使用固定生成输入，绝不调用生产Provider。
全部行为测试真实Provider calls=0、sealed samples read=0、imported=0；每行记录自己的`case_executed`、`stub_default_calls`、`stub_candidate_calls`与`owned_process_launches`，不能把不同单位相加。

C4固定default/candidate替身调用分别为：C4.01=1/1、C4.02=1/0、C4.03=1/0、C4.04=1/1、C4.05=0/0（直接比较已有partial DTO）、C4.06=1/1；合计default=5、candidate=3。其他组不做真实Provider调用，内部控制动作按逐行ledger原样记录。

C3.09粒度不足已披露为`FOLLOW-UP`：正式本行只注入一个身份字段（attempt ID），记录修改成员、原值、实际值和拒绝原因；path不同时注入，不能据此声称attempt与path分别独立证明。该延期项不扩大50行矩阵。

## 6. 语义比较契约

比较器必须逐项保留并比较：有序 Facts 全字段、ReferenceDiagnostic 全字段及顺序、source document/object/path/坐标、target GUID/fileID/type、serialized type、Provider、身份六元组、BaseStatus/reason、CanCommit、EnrichmentJobCreated、terminal 消息与 batch/fact/serialized 计数。

首差异输出包含集合名、索引、成员名、两边原值；不能用整段JSON不同或数量不同代替定位。默认adapter通用延期不与候选具体延期比较。候选Unsupported/Incomplete/Invalid均保存原值，不统一改成Invalid；两边共享parser/normalizer，差分一致不证明独立语法正确。

| 字段 | 权威来源及判定 |
| --- | --- |
| FactCount | 成功时Provider.FactCount=有序batch Facts数=Base Facts数=ObservedFacts数；双方语义计数一致 |
| DiagnosticCount | Provider.DiagnosticCount=原始诊断列表数；双方完整有序内容一致 |
| OccurrenceCount | consumer每次完成引用归一化计一次；成功且每项返回Fact或Diagnostic时=FactCount+DiagnosticCount；null/local对应诊断而非外部Fact；失败时只保留，不要求成功等式 |
| batch/serialized bytes | 以`ProviderAttemptLifecycleValidator`返回的terminal及canonical batch内容为权威；两边分别校验，随后比较相同限额下的结果 |
| ProviderResult.BatchCount/SerializedFactBytes | 默认Provider填充；当前候选构造器未填充，默认0。作为“未填充实现诊断”原样记录，不能拿该0替代terminal权威值，不因此改候选代码 |
| SyntaxSummary/retained depth/scalars/path materialization/skipped events/Diagnostics snapshot | 原样保存的实现诊断，不作双方相等硬门，不用于性能结论；不能在失败后临时更改分类 |

DeferredFields 预期必须在候选调用前由独立清单提供，清单包含 document/object/class/anchor/完整字段路径/序列下标及顺序，并绑定 asset/meta hash、GUID、epoch、strategy/schema。空集合必须是明确空集合；未知、PPtr 不完整或歧义形状停止，不能猜测延期。

真实预期尚不存在。阶段III后先申请一次**唯一副本只读形状清点**：仅输出完整路径、顺序、数量和可定位行号，不输出关键帧值，不调用候选、不读原ZT工程。清点发现未知/PPtr/歧义即停止。该独立产物冻结hash后，再申请阶段IV的真实默认/候选各一次；运行时只绑定新的epoch，不回填旧epoch。清点仅证明定位数量，不证明无引用。

## 7. 取消、输出与证据字段

取消链固定为：外层观察器写当前 RunId 唯一取消文件 → runner 根 `CancellationTokenSource` → 每次调用 linked token → Provider。正常停止监视任务不产生运行取消原因。

runner 只写 `ProjectServicePaths` 自有工作根；外层在 stdout/stderr 关闭后导出到当前 RunId 证据根。不得查询最近目录或 fallback。receipt 至少包含：RunId、PID/创建时间、取消原因、work/close ticks、Working Set 峰值、Private Memory 峰值、output closed、cleanup outcome、executed/imported/pending、历史引用字段。

## 8. 四项最小开发交付（用户已同意，启动仍受第4节约束）

四项必须全部完成后才提出源码冻结，不能用“已补selector/文件能编译/静态检查通过”替代完整闭环：

1. **完整比较器**：按第6节比较有序Facts/引用diagnostics全字段、身份、终态/语义计数和独立完整DeferredFields，输出首差异成员、位置及两边原值；保留候选原始失败，默认失败/未闭合阻止候选；不排序/去重/反推预期，不使用占位布尔值。
2. **真实运行控制链**：外层当前RunId取消文件→runner根取消源→各调用linked token→真实对照入口或受控被调用者，走同一实现。正常监视join不伪造取消；落实调用/全局期限、活跃Working Set触发与Private Memory记录、PID/创建时间归属、协作退出及强制清理的不同回执。
3. **当前证据闭环**：以开发ID/轮次或验收RunId显式绑定工作根与证据根；runner只写自有工作根，外层等输出关闭后导出；完整raw/detail、命令/退出码、输入/源码/二进制身份、真实计数与闭合状态可以重核对；没有硬编码attempt目录、历史fallback、失败覆盖或imported冒充executed。
4. **编译与受控验证清除占位**：完成已有controls草稿及Program/脚本接线，开发中编译并使用生成DTO、替身及自有进程反复验证同一机制。每项有实际输入/动作/观察/断言，负控仅在观察到预定拒绝时通过；删除空壳、直接回true、仅比较独立if等替代证明。正式矩阵的50行和10个helper实现就绪，开发证据明确不等于正式验收PASS。

任何一项若触及生产语义、允许文件之外的共享脚本或扩大支持规则，必须停止并返回用户决定。允许文件内的Task182接线按第3节处理，不因文件具有其他selector而推导为全面修改授权。

## 9. 预期交付与 PASS 边界

开发交付包含四项完成说明、全部开发轮账本/失败记录/当前源码与二进制身份、累计预算和冻结manifest。
正式验收交付包含固定restore/build命令与退出码、50行逐行raw/detail、10个helper归属/关闭证据、当前验收RunId receipt和稳定源码清单；随后停止写入，才进入只读Verifier。

只有阶段 I–III 完成并且 50 次受控控制全部通过，才可申请阶段 IV 单次真实对照授权。阶段 IV 通过标记仅为
`PASS / ONE_SEALED_ANIMATION_SEMANTIC_COMPARISON`；其余真实资源、生产、数据库、Unity、FullBuild、性能和发布边界均保持 `NOT_RUN`。

## 10. 开发与正式验收入口（本次文档修订不调用）

显式selector `focused-task182-harness-controls`与测试文件已有未完成草稿；开发需要完成该入口，不能把当前草稿当稳定版本运行验收。
唯一构建/suite入口仍为`Run-Contract-Tests.ps1`，PowerShell 7/Core早期拒绝检查在输出创建之前完成，不自动探查/切换宿主。开发轮或正式验收的调用形状为：

```powershell
& '<已核对的PowerShell7绝对路径>' -NoProfile -File '<仓库>/Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1' -Selector focused-task182-harness-controls -RunId '<开发轮次或正式验收RunId>' -HardTimeoutSeconds 900
```

宿主、SDK绝对路径和版本从现有仓库toolchain绑定提取，写入当前plan；不下载、不安装或借用旧attempt二进制。执行前若无法解析唯一宿主/SDK即停止。固定复用`New-ProjectServiceValidationToolchain`、`Get-ProjectServiceValidationGraphProperties`及现有SDK ledger；不另建manual-build路径。

每次该入口调用对Harness图与Production图各执行一次locked restore/Release build（win-x64、`--no-restore --no-incremental --disable-build-servers -maxcpucount:1 -p:UseSharedCompilation=false -p:BuildProjectReferences=true`，带现有图隔离properties）。记录实际展开命令与退出码，调用期间校验锁文件/冻结源码未漂移。
开发阶段允许范围内修复后开新轮再次调用，全部计入同一开发ID的5100秒待确认总预算；不能静默换宿主/工具链/生产语义。阶段II正式验收则固定一次调用，restore/build/suite首失败停，不修复或重试，返开发须用户决定。

controls入口不消费真实样本环境变量；不能用真实样本selector代替受控测试。真实入口仍为`focused-task182-real-sample`，样本清点和真实默认/候选各一次均单独准入。
