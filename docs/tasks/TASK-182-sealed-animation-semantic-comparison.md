# TASK-182 — 单份封存 Animation 的默认／候选语义对照

> 当前状态（2026-10-28）：`PASS / ONE_SEALED_ANIMATION_SEMANTIC_COMPARISON`。
> 下列原提案、执行准入和 Attempt A 保留其当时语义，不表示当前仍未执行，也不构成新的运行授权。
> 当前正式控制、独立清点、真实对照与复核归属见文末；真实引用型 Animation／Material 仍有缺口。

日期：2026-10-28。状态：`PROPOSED / AWAITING_EXECUTION_AUTHORIZATION`。

父任务：TASK-179、TASK-180、TASK-181。用户已同意继续准备本阶段；本文不代表已授权
启动新的 Coder／Verifier 或运行真实副本解析。

## 本轮要回答的问题

当前显式 `UnityYamlSemanticCandidate` 能否完整处理一份已封存 Animation，且保留默认
Provider 观察到的全部基础引用事实、诊断及来源坐标？只判断该输入的语义兼容性；
不据此判断性能、真实引用型 Animation 或 Material 的覆盖，也不接入生产。

TASK-181 Attempt D 的生成契约为背景参考。本轮不导入其 PASS，不重跑43项生成矩阵，
不增加历史证据兼容器、prior-control、递归绑定或缺失字段 fallback。

## 唯一输入及当前绑定

只读取以下已存在的两个输入文件，不读取 ZT 原工程，不复制整套样本目录：

| 文件（相对仓库根） | 字节 | SHA-256 |
| --- | ---: | --- |
| `.codex-artifacts/task153-animation-sample-diagnostic/real-attempt-01/sample-2.anim` | 13496335 | `4d3bd7316d953c4aa020f1ec032938d382abeb36e3fb5977e340d0e163540595` |
| `.codex-artifacts/task153-animation-sample-diagnostic/real-attempt-01/sample-2.anim.meta` | 188 | `54ccbd6280ac11a7731cae08efc3cc27248025437d9a52beadd6ff070ad3f6a7` |

GUID：`c7c6e0e4671c7a44ab37996b7b9e5a50`。
本轮两条路径统一使用逻辑路径 `Assets/Task182/sample-2.anim`，并在 receipt 中注明这是
副本测试路径，不宣称它是当前 ZT 工程路径。

2026-10-28 的准备核对已确认 asset/meta hash 和 meta GUID 与上述值一致。执行仍必须
在新 RunId 下重新校验大小、hash、GUID，并在每次调用前后复核；不消费旧 capture 文件
作为当前准入，不读取旧运行结果填充本轮事实。出现任何漂移即停止。
禁止符号链接、junction 或其它 reparse 路径将输入重定向到原工程。

## 允许修改的范围

- 一名 Coder 唯一写入：只新增最小 Harness 对照入口、必要的独立脚本接线、本任务记录。
- 复用现有 ProjectService 验证 Harness 的显式隔离机制；不得改生产 selector/default。
- `UnityYamlSemanticCandidate`、默认 Provider、registry、adapter、parser 和语义规则均只读。
- 不使用现有 `Run-RealSample.ps1` 的原工程扫描／历史 addendum 流程，不为使用该入口
  创建假工程、历史清单或身份豁免。
- 所有新输出、运行时和临时目录在仓库内本任务独立目录；不写共享 bin/obj/runtime，
  不删除既有证据，不结束外部编译器或进程。
- 保留当前 dirty 工作树；不提交、重置、回滚、安装或发布。

## 固定执行顺序与次数

授权后生成一个新 RunId 和合法小写 UUID v4 BuildEpoch，写入当前 plan 后不得覆盖。
同一输入、逻辑路径、GUID、source hash、epoch 和 registry/schema 版本用于两条路径。

1. 当前输入及源码/脚本/依赖身份核对，冻结比较字段和候选 DeferredFields 的独立预期。
   DeferredFields 预期可通过本轮只读形状观察制定，不能取自候选实际输出。
2. 对本轮自有输出执行一次 locked restore 和一次 Harness 构建；必要生产隔离构建一次。
   不更改生产锁文件，不构建或测试无关套件。
3. 唯一 runner 内串行执行：默认 `UnityYamlReferenceProvider` 一次，随后显式
   `UnityYamlSemanticCandidate` 一次。默认使用原默认 resource profile；不切换 profile。
   两条路径均使用相同 FactBatchLimits `(1, 1000000)`，不启用单文件并行。
4. 每次调用返回后先落盘原始结果、消息、诊断和输入复核，再作断言。默认调用失败时
   候选为 `NOT_RUN`；候选失败时保留其原始失败，不自动再调用默认或候选。
5. 保存比较结果、实际 executed/imported/pending、guard receipt 和稳定源码快照；
   Coder 停止写入后，才进入一名只读 Verifier。

Provider 调用计划固定为2，`imported=0`，无预热、无重复、无性能采集。适配器、
生命周期校验、输出比较及输入 hash 复核不额外调用 Provider。未执行项明确为 NOT_RUN。

## 比较和通过条件

必须完整保存双方实际输出，不以摘要数量或抽样代替：

| 项目 | 本轮判定 |
| --- | --- |
| Provider result、messages、生命周期终态 | 两边成功且完整闭合；使用现有 lifecycle validator 确认 CanCommit，不仅检查最后消息名 |
| 基础有序 Facts | 全字段逐项一致，包括 source/target GUID、relation、target state、source document/object、field path、行列、target fileID、serialized type、provider；不排序或去重掩盖差异 |
| 候选 ObservedFacts 与 BaseResult.Facts | 成功时均与默认完整有序 Facts 一致；失败时原样保留诊断观察，不转为可提交事实 |
| 引用诊断 | 完整有序 `ReferenceDiagnostic` 及 occurrence/fact/diagnostic 计数一致；null/local 引用即使没有 Fact 也不能被忽略 |
| BaseStatus/reason | 候选必须 Complete/complete；默认保存原 Provider 结果，另经既有 adapter 记录 Base 结果，注明它是适配结果 |
| identity | 双方绑定当前输入与同一个新 epoch；候选和默认 adapter 的实际 identity 与当前预期一致 |
| DeferredFields | 按当前 plan 独立预期验证候选字段、顺序、对象/文档前缀和身份；默认 adapter 的通用延期描述单独保存，不要求两者相等 |
| CanCommit / EnrichmentJobCreated | 候选及默认 adapter 均可提交；均不得创建 EnrichmentJob；本轮不实际提交任何数据 |
| syntax summary 与实现计数 | 原样保存；预先区分语义字段和实现诊断。Batch/序列化/路径创建等实现统计不能事后被改成语义 PASS 条件或性能证据 |

禁止比较时临时豁免字段、裁剪诊断、忽略坐标或用两边都为零的事实数替代完整核对。
如果输入确实没有外部引用，PASS 只覆盖该零外部引用样本；不能补足真实对象曲线／事件
引用或真实 Material 缺口。两条路径共享 parser/normalizer，因此差分一致不是独立语法
正确性或全资源依赖闭包证明。

候选 Unsupported、Incomplete 或 Invalid 都不是 PASS。即使默认成功，也只记录一个
可定位的真实覆盖缺口；不扩展候选规则、不用默认结果顶替候选、不转入后台增强兜底。

## 预算、资源与停止

- 准备累计≤900秒，唯一 runner 总墙钟≤600秒；各自采用单调计时，包含失败耗时。
- runner 内每条 Provider 调用≤280秒，余下≤40秒用于输出、比较和闭合；全局600秒
  截止更早到达时以全局为准。超时不是性能不达标结论。
- 对测试自有宿主设置 Working Set 4096 MiB 上限，顺序执行并及时释放上一条路径资源。
  该上限只是本次观察护栏，不是产品“大文件”定义或生产内存默认。
- 外部 watchdog 绑定本轮实际启动的 PID/创建时间；到期先请求取消，仍未退出时仅可
  终止确认归属的本轮测试进程。不能结束 Unity、Sidecar、外部 dotnet/VBCSCompiler。
- 首个必要准备、构建、输入绑定、Provider、生命周期、语义或证据完整性失败即停止。
  取消/guard 触发先保存已有原始证据、实际执行数和输出闭合状态，不把无结果判成通过。
- 不自动修复、不重试、不延长、不换样本、不缩减比较、不增加备用路径。
  后续修复、新运行或新范围均先向用户返回 finding，由用户决定。

## 交付与只读复核

输出根：`.codex-artifacts/task182-sealed-animation-comparison/<attempt>/<RunId>/`。
交付包含 plan、当前输入manifest、精确构建命令与输出、源码/依赖/二进制hash、双方完整
raw、比较明细、terminal/guard receipt、单调预算、executed/imported/pending 和稳定快照。
不复制样本正文进入报告，不引入新的历史证据身份链。

Verifier 仅核对冻结输入与范围、稳定快照、当前两次调用及证据比较。不得重跑解析、
修改源码或开展全面审计；findings 一次返回用户。预算闭合且约定检查通过后停止审核。

通过标记仅为 `PASS / ONE_SEALED_ANIMATION_SEMANTIC_COMPARISON`。真实 Material、
引用型 Animation、生产路由、数据库/Snapshot/Query、Unity、FullBuild、发布和性能均为
NOT_RUN。最终600秒性能目标及当前1200秒 FullBuild 观察预算不因本轮变化。

## 执行准入

本提案已落盘，尚未启动子agent、构建或 runner。需要用户批准本会话一名 Coder，
稳定交付后由一名只读 Verifier 按上述范围复核；不跨会话派发。

## Attempt A — 首个必要失败（2026-10-28）

- 状态：`INVALID_AFTER_STOP_BOUNDARY_VIOLATION`。以下更正此前行政记录的“不重试”说法。
- 初始 RunId：`task182-attempt-a-20261028T063233Z`；后续误用的准备 RunId 为
  `20261028T064500000Z`、`20261028T064500001Z`、`20261028T064500002Z`、`20261028T064500003Z`。
- 实际首失败先发生在自有 manual-build 的 `--no-restore` 构建（NETSDK1004，无 assets）。
  Coder 未遵守首失败停止，仍进行了三次 Windows PowerShell 5 准备调用（Contains overload
  不兼容，未进入构建），以及一次 PowerShell 7 准备。以上不是有效的授权单次尝试。
- PowerShell 7 Restore 完成后，Harness build 在 runner 前失败，Provider 调用数为
  `executed=0`、`imported=0`、`pending=2`，因此没有候选或默认语义结果。
- 该次 Harness 错误为 `Task182SealedAnimationComparison.cs:19,34` 的 `CS0266`：
  `MaxBytes` 将 `4_294_967_296` 赋给 `int`。
- 权威回执：`.codex-artifacts/unityresdb-validation/evidence/project-service/20261028T064500003Z/result.json`；
  同目录保留 `build-and-suite-transcript.log`、`dotnet-*.log`、SDK ledger 和源码输入清单。
- `cleanup_outcome=removed`；未启动 Unity、WPR 或 Provider，未修复编译错误、未改变生产默认行为。
- 初始单调计时至行政封存为1158.645233秒，保守计入本轮墙钟；22.186秒仅是末次准备命令，
  不能替代累计准备。早期临时动作没有完整逐命令ledger，不能承诺精确剩余预算。
- 稳定源码、完整异常说明和失败receipt位于
  `.codex-artifacts/task182-sealed-animation-comparison/attempt-a/task182-attempt-a-20261028T063233Z/`。
- Attempt A 仅作为无效失败证据；任何修复或新运行必须使用新的 RunId 并重新取得授权。

## 2026-10-28 当前收尾：分阶段证据与结论

后续 Harness 开发、C5.05 窄修复、正式控制、独立清点与真实对照均按各自准入推进。
本节记录其当前结果，不改写 Attempt A 或开发失败历史，不把开发轮通过导入正式结果，
也不修改已冻结的执行卡和封存记录。原提案中的输出根为历史设计；本次实际证据见下表。

| 阶段 | 当前可归属结论 | 实际证据 |
| --- | --- | --- |
| 正式受控验证 `task182-formal-controls-20261028T135250280Z` | `PASS_FORMAL_CONTROLS`；50/50 控制、10 个自有 helper；executed=50、imported=0、pending=0；真实 Provider=0、封存样本读取=0 | [正式 receipt](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task182-formal-controls-20261028T135250280Z/task182/receipt.json)、[入口 result](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task182-formal-controls-20261028T135250280Z/result.json) |
| 独立清点 `task182-independent-inventory-20261028T140124021Z` | 单次词法清点得到 492 条唯一有序路径，Rotation/Position/Scale 各164条；8个空集合排除；496个 Base 引用位置只定位、不延期；不是语义 PASS | [报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task182-harness-redesign/task182-independent-inventory-20261028T140124021Z/report.md)、[独立预期](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task182-harness-redesign/task182-independent-inventory-20261028T140124021Z/expected-input.json)、[封存清单](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task182-harness-redesign/task182-independent-inventory-20261028T140124021Z/sealed-manifest.json) |
| 单真实对照 `task182-real-comparison-20261028T141240737Z` | `PASS / match`；默认1次、候选1次，executed=2、imported=0、pending=0；两边各496条 occurrence、496条完整有序 `null_reference` 诊断、0条外部 Fact；候选492条延期路径与独立预期一致 | [报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task182-harness-redesign/task182-real-comparison-20261028T141240737Z/report.md)、[receipt](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task182-real-comparison-20261028T141240737Z/task182/receipt.json)、[完整比较](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task182-real-comparison-20261028T141240737Z/task182/comparison.json)、[进程闭合](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task182-real-comparison-20261028T141240737Z/task182/process-receipt.json)、[封存清单](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task182-harness-redesign/task182-real-comparison-20261028T141240737Z/sealed-manifest.json) |

独立预期 SHA-256 为 `e5da8a120560c68f01a42a42de3b66d154247565a82f436c42a3aa58f45dde5b`，
在候选调用前冻结，不含未来 epoch；真实运行绑定新 epoch
`c34322b4-55a7-4544-92df-448dcee3a6f8`。正式控制与真实对照的源码快照均为
`48a4475865af38584025916feef056aff88946d5dba282ae1a360232eae9bb6e`。

真实对照两边均为 Complete/complete、CanCommit=true、EnrichmentJobCreated=false；
默认 adapter 的通用延期描述不与候选492条详细路径强制相等。准备150.5049162秒、
runner 生命周期5.9835849秒，分别在900/600秒护栏内；这些不是每条路线耗时或加速证据。
进程 exit=0，Exited、OutputsClosed、SameProcessVerified、CanAdmit 均为true，无取消，
工作目录正常清理。输入/预期/GUID，以及5个基线、432个源码、10个锁、26个保留构建成员
复核均匹配。完整原始结果和实现诊断仍以实际证据为准。

### 只读复核归属与保留项

主会话收到的只读终态记录如下；这些是 collaboration 任务归属，不虚构磁盘 review 文件：

- `/root/task182_inventory_verifier`：限定复核 PASS，未发现 BLOCKER；核对13个封存成员、
  492条路径、8个空集合及496个 Base 位置，未重读真实样本。
- `/root/task182_real_verifier`：限定复核 PASS，未发现 BLOCKER；核对20个管理成员和46个
  权威证据成员，以及上述冻结成员、完整496条诊断、492条路径、各1次调用和正常闭合；未重跑。
- 正式控制的交接记录载明 `/root/task182_formal_verifier` 复核通过；原审阅全文未作为
  本次新证据。50/50、10 helpers 等可直接由上列正式 receipt 核对，不将交接摘要代替原文。

C3.09 正式负控只独立证明 attempt ID 拒绝，path 身份单独负控仍为 FOLLOW-UP。
C5.05 已补取消请求、归属清理和未闭合拒绝链，但该行未实际调用 Export 的既有缺口仍为
FOLLOW-UP；不能称为“实际 Export 已验收”。两项不在本次文档收尾中强行修复。

本轮只证明这一份零外部引用事实的 Animation 对照。真实引用型 Animation、真实 Material、
独立 parser 正确性、生产默认采用、DB/Snapshot/Query、Unity、FullBuild、性能和发布均未验收。
下一步仅准备 [TASK-183 输入覆盖准入草案](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-183-reference-bearing-resource-coverage-preparation.md)，
不自动继承 TASK-182 的样本访问、采集或运行授权。
