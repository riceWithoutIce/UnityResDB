# TASK-185 — binding 脚本引用 Animation 最小准入／对照提案

日期：2026-10-29。状态：`REAL_COMPARISON_CANDIDATE_UNSUPPORTED / FIRST_FAILURE_STOPPED`（inventory `INVENTORY_COMPLETE_NOT_SEMANTIC_PASS / EXPECTED_INPUT_CREATED`；复制阶段 `COPY_IDENTITY_PASS`）。

用户随后明确授权精确两文件复制及独立本地清点。复制身份只读复核通过后，母会话准入第二阶段；
本轮清点已按首失败规则停止，没有生成完整延期预期、没有重试。没有 parser/Provider/candidate/
build/Unity 调用；不保证候选支持该动画。Slice D 仍独立，不新增通用框架或存储设计。

## 唯一来源线索

复制前的来源线索是 TASK-183 已封存的
[binding补充JSON](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-source2-20261028T153032Z/animation-binding-supplement.json)
和对应 [metadata inventory](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-source2-20261028T153032Z/metadata-inventory.json)。
本轮精确复制另行核对了源/目标身份，后续清点仅使用新根封存副本，没有再次访问 F:。

| 项目 | 已有记录 |
| --- | --- |
| 原始 logical path | `Assets/GameResources/Art/Role/NPC/menpai/npc_heihuang/animation_lod1/dadian_jiesuo1.anim` |
| 已授权精确源路径 | `F:\work\ZT\Client\Assets\GameResources\Art\Role\NPC\menpai\npc_heihuang\animation_lod1\dadian_jiesuo1.anim`，meta仅追加 `.meta` |
| asset／meta 大小 | 1,133,130B／188B；metadata 中同名 meta 的 `meta_snapshot.length=188` |
| GUID | `d09636aeb22868a4ca3b91036e03419f` |
| asset SHA256 | `fd8f6d71f642103e1c9ec892ab76535f12189e2d8e644c00bf3ceaaa6f0c107a` |
| meta SHA256 | `8eab7efefa67220e4338c7c438079a5e9d8f7fe4bbc38bc1543e68bee8bb4997` |
| external 词法线索 | document0／class74／anchor7400000，行24505：`AnimationClip.m_ClipBindingConstant.genericBindings[93].script`，fileID=`11500000`／GUID=`a805f8893c92e5a47bbceb2125c0086a`／type=`3` |

它是旧发现中单列的 supplemental binding 线索，不是冻结的 PPtrCurve/events 推荐，不回写旧发现
或 seal，也不关闭 PPtrCurve `OPEN`。目标仅为真实非空 binding 覆盖；事件真实样本仍按
`DEFERRED_BY_USER / NOT_VALIDATED` 处理。词法线索不等于 Fact、Complete 或 target 存在/解析。

## 分阶段最小卡

1. **精确两文件原样复制身份准入**：授权后在新独立 RunId/artifact 根先落盘计划，只复制上述
   `.anim` 与同名 `.meta`，新建目标不覆盖，保留原字节。拟定测试 logical path
   `Assets/Task185/dadian_jiesuo1.anim`，与原始 logical path、artifact 内存储位置分别记录。
   复制前后核对源/目标 bytes、hash、mtime、meta GUID、普通文件和 reparse/路径边界；漂移或
   不一致首失败停止。本次拟复制合计1,133,318B，不复制脚本 target 或依赖树。旧批准上限
   ≤2anim+2mat及各自meta、单资产≤32MiB、累计≤128MiB、复制≤300秒保持不变，不扩大目录。
2. **独立有界形状与延期预期准入**：复制身份复核后，按本次已授权范围仅清点该封存 asset/meta，冻结
   ≤300秒、单次正文完整读取，输出完整 document/object/class/anchor/字段路径/下标/顺序与定位，
   不调用候选或原工程。binding script 是 Base 引用，不能延期；数值 payload 仅在逐项形状明确后
   提出独立 DeferredFields；拟延期 payload 内出现 PPtr、未知、不完整或歧义形状先停。本次首停后仍没有完整延期清单，不能
   从候选输出反推，也不凭一个 external clue 推断其余形状安全。
3. **必要隔离 Harness 接线与生成控制**：现有 registry 显式注册 `.anim`／class74／
   `AnimationClip`、`animation-base-v1`，schema为 `resdb-base-facts-v1`／`resdb-enrichment-facts-v1`；
   可复用现有生命周期、完整比较、取消和证据基础。TASK-182 真实入口固化 sample-2 的
   bytes/hash/GUID/路径，不能直接替换输入或绕过身份检查，旧 Animation 成功行为保持不动。
   最小新入口及生成控制须另行授权、冻结源码/binary与控制预期；生成 PASS 不代替真实 PASS。
   开发阶段允许常规工具/编译迭代，每轮失败如实保留；不把此许可扩展为真实调用重试。
4. **同一封存输入单次真实对照**：入口和独立预期复核后再授权新 RunId/BuildEpoch；两条路径
   绑定同一封存 asset/meta、测试路径、GUID/hash、strategy/schema。默认一次完整成功、
   CanCommit且lifecycle闭合后，候选一次。完整保存有序 Facts、diagnostics、来源坐标、identity、
   BaseStatus/reason、ObservedFacts、DeferredFields、CanCommit/EnrichmentJobCreated、
   lifecycle terminal/计数、输入前后身份、executed/imported/pending、进程及输出闭合；输出
   首差异和双方原值，不排序/删项。首个真实必要失败即停，无预热、重试、备用输入或自动修规则。

真实阶段预算仅提议 prepare≤900秒、runner≤600秒、单调用≤280秒、Working Set≤4096MiB，
具体起止、累计准备、取消传播、PID归属和闭合须在执行前冻结；本卡不批准执行。
每阶段 Coder 稳定停写后交只读 Verifier；findings 一次返回用户决定。

前序结果见 [TASK-184](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-184-sealed-material-comparison-preparation.md)。
本提案只补 binding 类型的真实输入证据，不代替独立语法、依赖闭包、Unity、性能、生产采用或发布验收。

## 本次已授权准入结果（2026-10-29）

独立新根为 `task185-binding-animation-admission/task185-admission-20261029T033030Z/`。
唯一一次原样复制成功，0重试、0.031秒；asset/meta为1,133,130B/188B，合计1,133,318B；
源前后读取合计2,266,636B。源/目标bytes、SHA256、mtime、meta GUID及普通文件/non-reparse身份核对通过，
句柄全部关闭。复制阶段封存后由只读Verifier复核PASS，无BLOCKER，母会话才准入独立清点。
历史 `copy-phase-seal.json` 的待母会话复核状态保持原样；后续准入记录见本节及新清点计划，不改旧seal。
原始logical path如上表，未来测试logical path为 `Assets/Task185/dadian_jiesuo1.anim`；
artifact存储仅为新根 `inputs/dadian_jiesuo1.anim`，三者不混用。

独立工具由已知Animation形状及旧独立清点基线准备，没有读取候选实现或反推候选输出。
20项生成控制一次通过后，先冻结工具/计划/schema，再执行唯一一次真实本地清点。
asset与meta各一次完整字节读取，总计1,133,318B；同一内存字节用于hash、GUID和词法扫描，
没有为后置hash重复读取正文。读取前、打开及读取后文件身份稳定；扫描在首个异常停止，未完成全文词法清点。

首停为 `unknown_numeric_curve_shape`，行622，document0/class74/anchor7400000，
`m_RotationCurves[6]`。此前只得到7条局部拟延期payload位置（均有各自end_line和keyframe_count），
以及行6/7/8的3个Base null指针；`complete=false`，空集合观察数0也仅限该前缀。
本次尚未扫描到 `genericBindings`，上表external binding仍仅是旧线索，未被此次独立清点复核。
不能用这些局部记录作为完整DeferredFields预期，未创建 `expected-input.json`，没有未来BuildEpoch绑定。
工具回执monotonic用时为0.0秒（时钟粒度），UTC起止差0.010971秒；仅为账本记录，不作性能证据。
唯一命令退出1，0重试、全部句柄关闭，Provider/candidate/YAMLparser/build/Unity/F重访均为0。

首停只表示当前独立工具未识别该处形状，不能据此判定源文件损坏、PPtr进入数值区或候选不支持。
没有重读第622行、修工具、重跑或切换样本。后续先由用户决定是否授权最小只读诊断/规则修订及新清点；
完整独立预期通过复核之前，不进入隔离Harness接线或真实对照。未来最小Harness仍限于独立绑定新测试路径/
sealed identity与完整ordered预期、保留旧TASK-182固定入口，以及另行冻结生成控制和执行预算。
PPtrCurve external仍 `OPEN`，事件非空external仍 `DEFERRED_BY_USER / NOT_VALIDATED`。

## 一次窄修复后的再清点（2026-10-29）

父会话按用户“需要修复然后再继续”授权，在原封存根下新建
`repair-inventory-20261029T040000Z/`，不改旧 `inventory/` 首停证据、copy seal 或旧最终清单。
修复仅放宽一个已确认形状：长 unquoted `path` 的六空格纯文本续行；生成 `generated-r2` 保留旧20项并新增
续行接受/标点拒绝控制，全部通过。新工具 SHA、计划/schema、生成回归和新回执均在修复子根保存。

冻结后对同一封存 local inputs 做唯一一次新清点：asset/meta 各一次，共1,133,318B；读取前/打开/读取后
身份及hash稳定；0重试、句柄关闭，Provider/candidate/parser/build/Unity/F 均0。修复越过旧的第622行，
在第23,636行再次首停：`m_FloatCurves` 使用 `- serializedVersion: 2`（族级缩进）后跟 `curve:` 的
数值描述形状，工具当前仍未知。结果 `INVENTORY_REPAIR_FIRST_FAILURE / DEFERRED_EXPECTATION_NOT_CREATED`；
局部264条payload（均有各自行段和keyframe_count）及3个Base null仅截至此停止点，empty exclusions=2，
generic binding=0，尚未到旧binding[93]线索。没有创建 `expected-input.json`，不把局部记录当完整预期。

这仍是清点器形状缺口，不是样本损坏或candidate不支持；本轮不继续修、不重跑、不创建真实比较卡。
后续若要支持该明确 FloatCurve 序列形状，需用户另行授权新的修复/清点；保持PPtr payload、未知/歧义和
partial pointer首停边界。事件非空external继续 `DEFERRED_BY_USER / NOT_VALIDATED`，PPtrCurve external继续 `OPEN`。

证据：[修复报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/repair-inventory-20261029T040000Z/repair-report.md)、
[修复清点回执](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/repair-inventory-20261029T040000Z/receipt.json)。

## 最终窄修复与完整独立预期（2026-10-29）

在父会话再次授权的明确范围内，新建 `repair-inventory-20261029T041000Z/`，保留前两次首停
及其脚本/回执不覆盖。仅增加 `m_FloatCurves` 的 `- serializedVersion: 2` 后接缩进 `curve:` 映射，
并保留路径折行的精确规则；`generated-r3` 保留旧20项控制并新增合法/错误上下文控制，全部通过。

冻结后对同一 sealed local inputs 进行唯一一次新清点：asset/meta各一次、合计1,133,318B，0重试、句柄关闭、
hash/stat前后稳定，Provider/candidate/parser/build/Unity/F均0。完整扫描到26075行，唯一document0/class74/anchor7400000。
共265条有序Deferred payload：Rotation88、Position88、Scale88、Float1；7个空集合按准确路径/行号排除。
共270个Base引用，均 `deferred=false`；genericBindings共265条，binding[93]行24502–24510。
其中两个external均完整记录：FloatCurve descriptor script行23655，以及
`m_ClipBindingConstant.genericBindings[93].script`行24505，fileID11500000、GUID
`a805f8893c92e5a47bbceb2125c0086a`、type3。已创建独立 `expected-input.json`，含265条有序路径、
完整身份字段与schema/strategy版本，不含未来BuildEpoch。

状态更新为 `INVENTORY_COMPLETE_NOT_SEMANTIC_PASS / EXPECTED_INPUT_CREATED`。这只完成独立词法清点和身份预期，
不等于候选支持、语义对照或真实比较通过；在父会话只读Verifier复核完整inventory/expected-input前，
不接线、不调用Provider、不运行真实对照。PPtrCurve external继续 `OPEN`，事件非空external继续
`DEFERRED_BY_USER / NOT_VALIDATED`。

证据：[最终修复报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/repair-inventory-20261029T041000Z/final-report.md)、
[最终expected-input](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/repair-inventory-20261029T041000Z/expected-input.json)、
[最终清点回执](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/repair-inventory-20261029T041000Z/receipt.json)。

证据：[准入报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/admission-report.md)、
[复制阶段seal](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/copy-phase-seal.json)、
[清点冻结计划](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/inventory/plan.json)、
[独立schema](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/inventory/schema.json)、
[局部清点与首停](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/inventory/inventory.json)、
[清点回执](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/inventory/receipt.json)、
[最终封存清单](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/sealed-manifest.json)。


## 一次真实默认/候选对照结果（2026-10-29）

用户授权后新建独立 comparison 根；前两次 PowerShell runner 参数接线失败均发生在进程启动前，Provider/Candidate=0，证据原样保留。第三个 RunId `task185-comparison-20261029T050000Z` 使用新建 Animation 专用 harness 入口，冻结同一封存副本、test logical path `Assets/Task185/dadian_jiesuo1.anim`、265条独立有序 DeferredFields、完整 Base identity/schema 与合法小写 UUID BuildEpoch `123e4567-e89b-42d3-a456-426614174185`。没有修改生产 parser/Provider/Candidate；编译0警告0错误。

真实进程 PID37276，2.0600054秒后退出1，stdout/stderr/evidence均闭合；真实调用恰为default1、candidate1，无预热、重试、备用输入或Unity调用。Default一次通过：Complete/complete/CanCommit=true，270 occurrences、2 Base facts、268 diagnostics、2 batches；两条Base facts正是FloatCurve descriptor script行23655和 `genericBindings[93].script` 行24505的external引用，均保留目标GUID、fileID11500000/type3。

Candidate仅在default Complete gate后调用，返回 `Success=false`、`FailureCode=semantic_shape_unsupported`，Base为Incomplete/CanCommit=false/无DeferredSemantics。对照状态为 `REAL_COMPARISON_CANDIDATE_UNSUPPORTED / FIRST_FAILURE_STOPPED`，comparison reason=`provider_not_complete`；没有first value difference，也没有语义PASS。该结果只说明当前candidate对该完整Animation形状存在支持缺口，不推断源损坏，不自动修改candidate/parser/Provider，不重试。

原始default/candidate raw、messages、diagnostics、Facts、ObservedFacts、BaseResult、identity、Deferred及计数见新根 evidence；生命周期摘要与输入运行后seal观察另存，前后输入hash稳定，imported/pending=0。没有发布、生产采用、性能、Unity/device/release验收。PPtrCurve external仍 `OPEN`，事件非空external仍 `DEFERRED_BY_USER / NOT_VALIDATED`。

证据：[真实对照报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-comparison/task185-comparison-20261029T050000Z/comparison-report.md)、[comparison](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-comparison/task185-comparison-20261029T050000Z/evidence/comparison.json)、[最终清单](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-comparison/task185-comparison-20261029T050000Z/sealed-manifest.json)。

## Infinity 修复后的真实对照闭环（2026-10-29）

针对上一次真实对照定位到的 `inSlope/outSlope: Infinity` 数值边界，candidate 的集中 `Number()` 入口现在精确允许 `Infinity` 与 `-Infinity`，同时继续拒绝 `NaN`、小写变体和畸形数值。新增 A16 正反控制已随 ProjectService Release harness 编译通过，0 warnings/0 errors。

新的 RunId `task185-comparison-20261029T065100Z` 使用同一封存输入执行一次 default 和一次 gated candidate，无重试、无 Unity、无 `F:` 重访。两侧均 `Complete/complete/CanCommit=true`，均为270 occurrences、2 Base facts、268 diagnostics；candidate 的265条 DeferredFields、Facts、diagnostics和identity均与default一致，comparison=`PASS / match`。输入hash、GUID和大小稳定，imported/pending=0。

证据：[修复后报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-comparison/task185-comparison-20261029T065100Z/comparison-report.md)、[comparison](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-comparison/task185-comparison-20261029T065100Z/evidence/comparison.json)、[最终清单](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task185-binding-animation-comparison/task185-comparison-20261029T065100Z/sealed-manifest.json)。PPtrCurve external仍 `OPEN`，事件非空external仍 `DEFERRED_BY_USER / NOT_VALIDATED`。

最新覆盖决策（2026-10-29）：用户在后续有界扫描未找到候选后决定先记录缺口、降低优先级。PPtrCurve external 真实样本覆盖现调整为 `DEFERRED_BY_USER / NOT_VALIDATED`，事件非空external继续暂缓，均不作为当前后续推进的阻塞项。“使用中可能不多见”仅是当前有限观察下的工作判断；最新扫描新增路径覆盖为0，不提供新增频率证据。完整决定见 TASK-183 文末；本任务已通过的 binding/Infinity 对照结论保持不变。

## TASK-186 后续内部接线（2026-10-30）

用户单独批准后沿用本任务封存副本和独立265路径预期，在新source/UUID下重新执行default/candidate各一次，并完成真实attempt→Base→snapshot→publish→query；RunId=`task186animationwiringreal20261030a`，2 Facts、268 diagnostics、270 occurrences、265 deferred全部匹配，原始身份贯通，首次/关闭重开完整query一致。三项新生成控制及既有Material六项先通过，两图构建零警告/零错误；零重试、历史结果导入0，无F:重访或新采集。

状态=`ANIMATION_BINDING_ORIGINAL_IDENTITY_DEV_WIRING_PASS`仅属于这一样本的内部开发链路，未改Provider/parser/Candidate数值语法，不以本轮结果重新宣称独立Infinity控制或生产验收。完整source/hash、执行次序和主会话限定只读复核见[TASK-186执行卡](TASK-186-animation-base-query-execution-card-20261030.md)第9节。两个稀少引用样本继续暂缓；外部目标解析、独立逐条诊断真值、增强、Unity/FullBuild、正式消费者/生产旧入口退出、性能和发布边界不变。

