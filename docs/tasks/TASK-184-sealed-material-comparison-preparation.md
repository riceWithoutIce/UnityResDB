# TASK-184 — 已准入 Material 的默认／候选语义对照准备

日期：2026-10-29。状态：`SUPPORT_GAP_REPAIRED_GENERATED_CONTROL_PASS / REAL_COMPARISON_PASS`。

本卡先记录静态核算，再记录用户授权的最小候选支持修复和生成回归结果。
真实 Material 默认／候选语义对照已在独立授权下完成一次；生成控制与真实输入结果仍分开记录。

## 已准入输入与身份

唯一允许作为后续讨论输入的是 TASK-183 admission 封存中的两份原样副本：

| 角色 | 精确路径 | 字节 | SHA-256 | GUID／路径说明 |
| --- | --- | ---: | --- | --- |
| asset | `.codex-artifacts/task183-material-admission/task183-material-admission-20261029T090000Z/inputs/kun_mat.mat` | 821 | `db9fb5c4639f50dd8701e526148fb90e2e7420640f9ad908034e2d3a7ec8f1ba` | meta GUID `182f5a4ec022cfe479726743102b2172` |
| meta | `.codex-artifacts/task183-material-admission/task183-material-admission-20261029T090000Z/inputs/kun_mat.mat.meta` | 188 | `2dff159d91be488ef24e00496a9b085e39d5d072fff0962d551f26aca3a23819` | 与 asset 同名绑定 |

来源的原始 logical path 是
`Assets/GameResources/Art/Role/NPC/zongemn/kun/tex/Materials/kun_mat.mat`；
admission 阶段的存储别名是
`task183-material-admission-20261029T090000Z/inputs/kun_mat.mat`，只标识该阶段的副本位置。
本次真实默认／候选 Provider 实际统一使用测试 logical path `Assets/Task184/kun_mat.mat`，
它与原始 logical path、admission 存储别名分别记录，不能混用。
Provider 只需这份副本及其身份；未复制 Shader、Texture 或其它依赖，也未验证 target 存在/解析。

## 只读静态核算与确切阻塞

已读入仓库内 admission 副本正文和现有候选实现源码，未调用 parser、Provider、Unity、build 或 test。
副本中可见的额外 Material 字段为：

- `stringTagMap: {}`（空 mapping）；
- `disabledShaderPasses: []`（空 sequence）；
- `m_BuildTextureStacks: []`（空 sequence）。

候选 `UnityYamlSemanticCandidate.Material` 在
`Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/UnityYamlSemanticCandidate.cs`
第232—268行先遍历 Material body：`m_Shader` 单独检查，随后只有 `node.IsScalar` 或 `IsPointer`
可以直接跳过；其余 key 必须是 `m_SavedProperties`，否则调用 `Unsupported()`。
因此该副本按 body 顺序遇到 `stringTagMap` 时即进入已知的
`semantic_shape_unsupported` 分支，尚未到达 `m_SavedProperties`。

Node 的静态定义在同文件第349—358行：`IsScalar` 仅表示 `Kind == Scalar`，
`IsMapping` 表示 `MappingStart`，`IsSequence` 表示 `SequenceStart`；空 mapping/sequence
仍分别是 mapping/sequence，不会被 `IsScalar` 放行，也不是 pointer。这个结论是源码控制流结论，
不是一次运行失败或样本损坏报告。

若单独看后续形状，`Entries`（第272—298行）允许 legacy `data` mapping 与 modern sequence；
`Texture`（第300—320行）允许 `m_Texture`、scale、offset；`m_Floats` 和 `m_Colors`
也有对应形状检查及延期记录（第249—266行）。但这些静态可达性不能抵销前面的额外字段阻塞，
也不能写成真实默认／候选语义通过。

静态结论曾为 `REAL_COMPARISON_NOT_ADMITTED`，支持缺口为
`stringTagMap`、`disabledShaderPasses`、`m_BuildTextureStacks` 等 Material body 的已知
空 collection 字段没有被候选 `Material` 放行。该缺口随后按本卡范围修复并由生成控制覆盖；
不修 production、通用 parser、默认 Provider、registry、adapter、Animation 成功行为或生产路由。

## 最小支持修复与生成控制结果（2026-10-29）

用户授权补齐本缺口。候选 `UnityYamlSemanticCandidate.Material` 现在只按精确字段名和上下文接受：

- `stringTagMap` 必须是空 mapping `{}`；
- `disabledShaderPasses` 和 `m_BuildTextureStacks` 必须是空 sequence `[]`。

非空、错误容器、scalar、pointer 以及未知 Material 根 mapping/sequence 仍返回
`Unsupported / semantic_shape_unsupported`。Shader 和 TexEnv 的 partial pointer 仍保持
`Incomplete / reference_shape_incomplete`；没有调整通用 pointer normalizer 或默认 Provider。

生成矩阵在既有 focused `focused-resource-semantic-boundary` 入口中增加 M13—M17 共24项，
并保留原有 Animation/Material/identity/default 对照。M13 覆盖三个空字段和完整的生成 kun 形状；
M14 覆盖未知根 mapping/sequence；M15 覆盖三个字段各自非空、错误容器、scalar、pointer；
M16 覆盖 Shader/TexEnv guid-only 与 missing-type partial pointer；M17 覆盖错误上下文。
最终矩阵为37 case、82 calls、imported=0，全部82行通过，pending为空。

第一轮在 M16/shader_guid_only 首失败后停止：候选本身正确返回 Incomplete 且无可发布 Base Fact，
但初稿 golden 遗漏了共享归一化器保留的 provisional ObservedFact。该失败和原始输出保留；
第二轮只修正了独立 golden（未改变候选或归一化器），并以新 RunId 完整通过。初稿计划中
`broken-fileID` 控制因共享 normalizer 会先抛 `invalid_file_id`，未冒充本修复覆盖，改用
同类 missing-type 的 Incomplete 控制；没有修改该既有异常路径。

稳定源码快照、两轮命令/回执、生成 plan/detail、失败记录和 hash 见
[TASK-184 开发 artifact](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task184-material-empty-root-support/task184-development-20261029T023000Z/)。
本结果是生成输入下的候选支持控制 PASS，不是已准入 `kun_mat.mat` 的运行结果。

## 已准入 Material 单次真实默认／候选对照（2026-10-29）

用户随后明确授权真实 Material 对照。新 RunId 为
`task184-real-material-20261029T030000Z`，只使用 TASK-183 admission 封存的本地
`inputs/kun_mat.mat`（821B，SHA256 `db9fb5c4639f50dd8701e526148fb90e2e7420640f9ad908034e2d3a7ec8f1ba`）
及同名meta（188B，SHA256 `2dff159d91be488ef24e00496a9b085e39d5d072fff0962d551f26aca3a23819`，
GUID `182f5a4ec022cfe479726743102b2172`）。两条 Provider 实际测试路径均为
`Assets/Task184/kun_mat.mat`，与原始 logical path 和 admission 存储别名分开；
未读取 F: 源、未复制 Shader/Texture 依赖、未访问 target、未运行 Unity。

事前冻结的新 BuildEpoch 为 `10c579e4-4178-4877-a359-d6991682fb75`；strategy/base/enrichment
schema 仍为 `material-base-v1` / `resdb-base-facts-v1` / `resdb-enrichment-facts-v1`。
独立 DeferredFields 预期在任何 candidate 调用前冻结为：
`document[0]/object[21:2100000]/Material.m_SavedProperties.m_Floats` 和
`document[0]/object[21:2100000]/Material.m_SavedProperties.m_Colors`，没有从 candidate 输出反推。

执行严格为 default 一次，default 完整成功且 CanCommit/lifecycle 闭合后 candidate 一次；无预热、
无重试、无备用输入。两边均为 Complete/`complete`/CanCommit=true，2 external Facts、3 diagnostics、
OccurrenceCount=5；DeferredFields 与独立预期一致，comparison 为 `PASS / match`。
总计 `executed=2`、`imported=0`、`pending=[]`。进程回执 ExitCode=0、Exited/OutputsClosed/
SameProcessVerified/CanAdmit 均为 true，2次活跃采样，峰值 Working Set 52,695,040B；这些是闭合证据，
不是性能结论。

准备起点至 launcher 的实际 elapsed 为594.6965761秒，launcher elapsed 0.7082355秒，均在冻结预算内。
首次 launcher 因日期解析时区往返误触发 `task184_prepare_budget_exceeded`，没有创建 marker、进程或
Provider 调用；该失败保留。随后仅修正 launcher 的 UTC 解析（不改 plan、BuildEpoch、源码 binary、
候选或 Provider），重新冻结 hash 后执行唯一实际 pair；因此 guard失败计1、修后launcher计1，
而 default/candidate 各最多且实际均1次。

完整 raw/messages/diagnostics/Facts/ObservedFacts/BaseResult/identity/lifecycle/DeferredFields、
输入前后 hash/GUID、comparison、process/output closure 和命令回执见
[TASK-184真实比较 artifact](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task184-material-comparison/task184-real-material-20261029T030000Z/)。
本 PASS 仅证明该封存 Material 在当前候选与默认入口的一次受控对照一致；不扩展为 target 存在、Unity、
生产 Provider 路由、性能或其他 Material 形状的结论。后续不得直接复用 TASK-182 Animation 入口。

## 历史准入门槛与未来新尝试

原准备阶段要求另行授权支持修复、独立延期预期、Material 入口与真实对照；这些门槛已按上节
分别完成。Floats/Colors 的两条完整有序预期在 candidate 调用前冻结，Material 专用入口及6项
生成控制已实现；同一封存 asset/meta、测试路径、GUID、hash、新 epoch/schema 下的默认／候选
各一次已完成，完整 Facts/diagnostics/坐标/identity/终态/计数/输入复核见该 RunId 证据。
prepare≤900秒、runner≤600秒、单调用≤280秒、Working Set≤4096MiB 是本次冻结并使用的护栏，
不是当前尚未实现的提案，也不自动授权未来运行。

任何未来新输入或新尝试仍须单独准入、冻结独立预期与预算；真实首个必要失败停止、无重试。
TASK-182 的 `Task182SealedAnimationComparison` 固化 sample-2 身份和 Animation 路径，不能
直接替换其输入来运行 Material，既有 Animation 成功行为保持不动。TASK-182 的50项控制与
历史结果也不代替本次 Material 入口控制。

本卡不改变 TASK-183 的 Animation PPtrCurve `OPEN` 或事件
`DEFERRED_BY_USER / NOT_VALIDATED` 决定，也不把 Material 静态缺口写成运行时结论。

## 当前源码重新准入验证（2026-10-30）

由于历史真实对照绑定的 `UnityYamlSemanticCandidate` 源码快照与当前源码不同，未直接复用历史
PASS。本片重新冻结并只使用同一份 TASK-183 Material admission 副本：

- RunId：`task184materialcurrentreal20261030a`；当前 source snapshot：
  `6542bc4c13974b34d45643a07b3f8f639577f68e751313cca9773a95a441fe27`。
- 输入仍为 `kun_mat.mat` 821B、asset SHA256
  `db9fb5c4639f50dd8701e526148fb90e2e7420640f9ad908034e2d3a7ec8f1ba`，同名 meta 188B、
  SHA256 `2dff159d91be488ef24e00496a9b085e39d5d072fff0962d551f26aca3a23819`，GUID
  `182f5a4ec022cfe479726743102b2172`；测试 logical path 仍为 `Assets/Task184/kun_mat.mat`。
- 当前源码 Harness/Production restore/build 0 warning、0 error；生成 Material controls 为 6/6 PASS。
- 真实阶段严格 default 一次、candidate 一次；结果 `PASS / match`，`executed=2`、`imported=0`、
  `pending=[]`、`historical_reference_used=false`。两侧均 Complete/`complete`/CanCommit=true，
  2 external Facts、3 diagnostics、OccurrenceCount=5；Facts、diagnostics、identity、完整延期字段
  和输入前后 hash 均逐项一致。延期字段为
  `document[0]/object[21:2100000]/Material.m_SavedProperties.m_Floats` 与
  `document[0]/object[21:2100000]/Material.m_SavedProperties.m_Colors`。

证据目录：
[当前源码 Material 对照](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task184-material-comparison/task184materialcurrentreal20261030a/)、
[当前源码生成控制](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task184materialcurrentcontrols20261030a/)。
本片仍不证明目标依赖存在、Unity/FullBuild、生产 Provider 路由、正式消费者接入或性能；Animation
真实 PPtrCurve/事件对象引用仍按用户决定暂缓。

## 本轮边界与证据

本轮没有读取 `F:` 源目录；生成控制阶段没有真实输入调用，授权后的真实阶段仅将已准入本地副本
送入 default Provider 一次和 candidate 一次；
生成控制使用人工构造 fixture，允许必要的 Harness restore/build/focused 入口验证，未运行 Unity、
未访问 target 或修改生产路由；Material comparison harness 仅在本任务独立入口中使用。
admission 复制身份证据见 [TASK-183 Material admission 报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-material-admission/task183-material-admission-20261029T090000Z/admission-report.md)、
[复制回执](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-material-admission/task183-material-admission-20261029T090000Z/copy-admission-receipt.json)
和 [封存清单](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-material-admission/task183-material-admission-20261029T090000Z/sealed-manifest.json)。
源码静态依据和修复文件见上述开发 artifact；随后授权的真实 Material 比较已使用独立延期预期和
Material 专用 Harness 完成一次。任何新输入或新尝试仍须独立准入，不得直接复用 TASK-182 Animation 入口。

## 后续 Base→snapshot→query 修复的证据边界（2026-10-30）

TASK-186 harness 的 relation 映射已修复，最终开发运行 `task186materialwiring20261030h` 观察到2 Facts、3 diagnostics、2 deferred paths首次/重开查询一致，Fact proof及发布数据库hash匹配。该运行仍将 Provider UUID epoch 替换为固定开发库 epoch，且本片首失败后出现未重新准入的多次修复/运行；因此不计正式接线验收，不改变上文 TASK-184 原有语义比较的证据归属。当前状态=`DEVELOPMENT_OBSERVATION_ONLY / FORMAL_ACCEPTANCE_NOT_ADMITTED`，完整失败记录、构建绑定及下一窄片建议见 [TASK-186 修复记录](TASK-186-snapshot-query-design-preparation.md) 末节和 [只读复核](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-material-base-query/repair-review-20261030.json)。未修改生产Provider或扩展原始输入范围。

## 后续原始身份缺口的新准入收口（2026-10-30）

用户对齐并授权后，以全新build/controls/real RunId完成显式开发运行身份接线，未引用前次h作为验收结果。`task186materialidentitybuild20261030a`两图零警告/零错误、Material生成控制6/6；`task186materialidentitycontrols20261030a`新增身份控制14/14；`task186materialidentityreal20261030a`仅对同一封存副本default/candidate各一次，PASS / match、2 Facts、3 diagnostics、OccurrenceCount=5、2条独立有序延期路径，首次/重开query完整一致。

本次UUID epoch `f291a88c-4c81-4547-bd55-1ecd6ca74a5e` 原样贯通Provider→Base/result/descriptor→snapshot→query，独立身份预期在调用前冻结。当前源码、binary及输入封存、实际attempt proof、逻辑hash和发布副本hash经停写后只读复核均匹配，无重试或首失败，状态=`MATERIAL_ORIGINAL_IDENTITY_DEV_WIRING_PASS`。详见 [TASK-186本片收口](TASK-186-snapshot-query-design-preparation.md) 末节及 [只读复核与hash索引](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-material-identity/task186materialidentity20261030a/readonly-review.json)。仅关闭内部开发接线身份缺口，不外推为正式消费者、生产Provider路由、Unity/FullBuild、目标依赖或性能验收；历史失败及h的观察性质保持不变。
