# TASK-183 — 真实引用型 Animation／Material 输入覆盖准备

日期：2026-10-28。最新决策（2026-10-29）：真实 PPtrCurve external 与事件非空对象参数 external 样本覆盖均为 `DEFERRED_BY_USER / NOT_VALIDATED`；缺口保留，当前后续推进不以找到这两类真实样本为前置条件。下文保留各阶段历史结果。

用户对上一轮采集范围提案在本轮直接回复“同意”，已批准下文数量、复制大小/时间预算及
既定覆盖目标和停止边界。其后用户明确指定 `dy_amy` 精确目录并允许在其中寻找合适资源，
该次只读发现及局限保留在文末。随后用户明确扩展到 `Role` 下所有角色文件夹；首个Role阶段
在正文前报错封存，修复工具后继续已授权的第二真实阶段，在读取预算边界正常停止。
当前推荐1份Material，动画对象曲线/事件external缺口仍开放；失败与计数详见最新阶段记录。
该授权仍不扩及 `Role` 以外或整个 Assets，也不等于复制或解析准入；复制文件清单/执行卡
仍未冻结。不调用 Provider/YAML parser、Unity或构建，不改源码或旧封存；本次生成工具控制
另行明确获准，仅使用自有fixture，不沿用 TASK-182 授权。

## 目的与当前缺口

[TASK-181](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-181-animation-shell-contract.md)
已证明生成数据下常规 Animation 外壳契约；
[TASK-182](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-182-sealed-animation-semantic-comparison.md)
已完成正式控制、独立492路径清点和一份零外部引用事实 Animation 的单次差分。
这些结果不证明真实对象曲线/事件引用或真实 Material 的覆盖。当前不预设仓库或原工程中
已有合适样本，不以生成或人工修改副本冒充真实引用输入。

用户先说明尚无副本、先确定采集范围，随后以本轮“同意”批准该范围和复制预算。
先前提案由此转为已批准范围。目录发现各阶段分列文末；当前已有最小Material推荐，
目标Animation家族未补足。源扫描已停止，复制清单/执行卡、独立清点和解析尚未冻结准入。
不直接进入 Snapshot/Query、增强工作、生产采用、Unity、FullBuild、性能或发布验收。

## 待准入的最小覆盖

下表是待查明的覆盖目标，不是已有样本清单或已获准的测试次数。不同覆盖项可以来自
不同最小样本，不要求一份资源囊括所有情况；最终只纳入有来源且实际需要的输入。

| 类型/位置 | 需由真实输入证明的内容 | 支持边界与不能替代的证据 |
| --- | --- | --- |
| Animation `m_PPtrCurves` | 实际非空对象曲线中存在合法 external PPtr，并在成功 Base 结果中形成对应外部 Fact；保留完整字段路径、对象/文档、顺序与坐标；当前真实样本覆盖为 `DEFERRED_BY_USER / NOT_VALIDATED`（2026-10-29最新决定见文末） | 空集合、null/local 诊断或生成 external fixture 都不能补作真实 external 覆盖；未知曲线形状先停止 |
| Animation `m_Events.objectReferenceParameter` | 实际非空事件携带 external 对象参数，且外部 Fact 和来源位置可逐项定位；当前真实非空 external 样本验证为 `DEFERRED_BY_USER / NOT_VALIDATED`（2026-10-29决定见文末） | 无对象参数的事件不满足此项；不得把事件容器整体延期或凭零 Fact 判无引用；本项暂缓不阻塞后续 Material 等推进 |
| Animation `genericBindings[*].script` / `m_AdditiveReferencePoseClip` | 按实际出现情况记录 null/local/external，external 项只有实际观察并验证后才记为覆盖 | 沿用 TASK-181 已声明支持边界；不能要求所有真实 Animation 必然含非空脚本/附加姿态引用。非空 `pptrCurveMapping` 等未支持形状不因本草案获得支持 |
| Material `m_Shader` | 实际 external shader 引用及对应 Fact/字段位置 | 内置/local/null 状态单列，不冒充 external shader 覆盖 |
| Material TexEnv texture 引用 | 实际 external texture PPtr 及对应 Fact/字段位置；保留各属性条目顺序 | 空纹理槽不能补足 external texture 覆盖；不忽略值容器中的引用承载区 |
| Material 值集合形状 | 实际纹理 scale/offset、标量/颜色等值属性集合的外形、路径和延期边界 | repeated `data:` 仅在有来源样本实际出现时记录对应覆盖；不能按文本重复直接判损坏，也不能取消同级 duplicate-key 安全门槛 |

如果某类 external 覆盖仍缺，明确标记缺失；不能让其他字段或另一资源类型的成功抵销。
未知、不完整、歧义或当前不支持形状保留首次可定位证据，按原门槛停止，不自动扩大 candidate，
不改预期、不换输入继续，也不将 Unsupported/Incomplete/Invalid 记作语义 PASS。

## 来源、脱敏与最小输入

初次范围同意时尚缺准确路径；用户随后先授权 `dy_amy`，再明确扩展到
`F:\work\ZT\Client\Assets\GameResources\Art\Role` 下全部角色文件夹。
仅当前 Role 根内普通子目录的 `.anim`、`.mat` 和同名 `.meta` 只读发现获准；必要祖先仅核对
reparse 元数据。Role 以外、FBX/贴图/Shader正文和目标依赖未获访问授权。各失败attempt保留；
修复与第二真实阶段明确使用新根，不隐瞒重试。当前已到读取边界，不继续源访问。
后续若用户自行提供副本，也按下述来源类别准入。下表已批准的**复制**数量/大小/时间预算
与本次独立冻结的**发现**护栏分开记录；尚未复制，不扩大为未知目录或整个 `Assets` 的授权。

| 项目 | 已批准范围／尚缺执行条件 | 超限/缺失处理 |
| --- | --- | --- |
| 最终输入数量 | 最多2份 `.anim`、2份 `.mat` 及各自同名 `.meta`，即最多4资产+4meta | 是上限，不是必须采满；不同引用字段可分样本覆盖，不自动新增资产 |
| Animation 优先级 | 对象曲线/事件中实际 external 引用；可由两份样本分别覆盖 | null/local 或空集合不冒充 external；仍缺的覆盖明确保留 |
| Material 优先级 | Shader/TexEnv 实际 external 引用与值属性 | repeated `data:` 旧格式仅在拟声称对应支持时明确纳入；不因此自动额外采集 |
| 精确来源范围 | 发现根由 `dy_amy` 明确扩展到上述 `Role`；复制文件清单及执行卡仍未冻结 | 不将整个 `Assets` 视为默认授权，不全盘扫描，不据此自动复制 |
| 复制大小 | 单资产≤32 MiB；本次全部资产+meta累计≤128 MiB | 超限停止提请调整，不截断、不改写输入 |
| 复制时间 | 单次复制阶段累计≤300秒 | 超时停止提请调整，不自动延长、重试或换范围 |

**候选发现**与复制分开：每次按用户的明确目录授权先冻结保守计划/脚本后单次执行，
实际护栏见各阶段记录，不重复询问已获准动作。Role 前获准修复已知词法缺陷并进行自有
生成控制及本任务内必要修复继续；每个真实阶段按冻结门槛停止，阶段/启动重试分别记账。
当前读取预算已闭合，后续新尝试/扩目录须先固定新范围与预算，不能混入复制阶段形成无界
遍历；发现不等于输入复制准入或语义覆盖。

每个拟准入输入须区分以下证据类别：

- **来源可证明的原样副本**：有可归属的采集/用户来源声明、asset/meta 身份和字节 hash，
  保留原序列化字节。可在面向外部的报告中脱敏敏感元数据，但受控来源记录须保留 original
  logical path、GUID、asset/meta hash、origin attribution，以及可得的 Unity 序列化版本字段。
  测试 logical path 别名另列，不能冒充原路径；缺少的来源/版本字段明确标为未知，不回原工程补读。
  若资源或 meta 字节被编辑，不能继续标称原样副本。历史副本只能说明对应采集时刻，
  不宣称与当前原工程一致。
- **人工派生 fixture**：任何为脱敏或注入 external 引用而修改了资源字节的副本，以及生成
  输入，必须记录派生方式和 hash；可支持生成/回归契约，不能替代真实原样输入覆盖。
- **未验证 target 解析**：资源内 external GUID/fileID 的观察与 Base Fact，不等于目标文件
  实际存在、GUID映射正确、目标对象可解析或完整依赖闭包。未验证项须单列。

最小准入通常只需所选资源及用于其身份绑定的 meta 和必要来源说明；已批准范围不包含目标依赖树，
不要求目标文件实际存在才能观察 PPtr 身份。只有另行要求验证目标存在/对象解析时，才讨论
必要的最小目标材料与独立授权。
不能为了补目标解析擅自扫描原工程、复制依赖树或宣称 unresolved target 已验证。

## 后续分阶段准入草案

1. **文件清单与复制卡准入**：目录发现结果及1份Material推荐见文末，动画缺口与补充binding
   线索单列，不因词法工具完成而自动解析。确定所选输入后，在上表已批准数量、复制大小/时间预算
   及停止边界内冻结精确复制文件清单、允许输出与来源核对步骤；复制卡尚未冻结，不复制。
   另一次发现须先明确其目录/扩展名/候选上限/读取预算及授权，不能以复制范围获批替代。
   超出已批准上限须停止提请调整；复制时检查来源类别、asset/meta 身份与重定向边界。
2. **独立清点**：对已获准的唯一输入分别拟定有界只读清点卡，记录真实引用位置和实际容器形状，
   独立生成候选延期预期。保留 document/object/class/anchor、完整路径、下标、顺序和定位信息，
   绑定输入 hash/GUID/strategy/schema；在候选调用前冻结，运行时再绑定新 epoch。
   已声明 Base 引用只定位、不延期；拟延期 payload 内出现 PPtr/未知/歧义先停止。
   清点不是完整 YAML、无引用、引用安全或 Provider 成功证明。
3. **单样本差分**：另行冻结新执行卡和授权，明确唯一输入、同一逻辑身份、新 RunId/epoch、
   独立延期预期、默认/候选计划2次调用（默认成功且闭合后才启动候选）、禁止预热/重试/备用样本，
   以及准备/单调用/runner 的时间、内存、取消归属与输出闭合护栏。实际数值和纳入样本数待审定，
   不能自动沿用 TASK-182 的数值或授权。
4. **稳定交付与限定复核**：完整保留双方 raw、Facts/诊断全字段和顺序、identity、lifecycle、
   Base状态、CanCommit、延期预期、实际 executed/imported/pending、输入前后身份与闭合证据。
   首个必要失败停止并保留现场，不修复重跑；Coder 停写后才由只读 Verifier 限定复核，
   findings 一次返回用户决定修复、延期或接受风险。

引用型 Animation 与 Material 各自记录哪些真实字段已覆盖、哪些仍缺、哪些不支持。
双方共用 parser/normalizer，差分一致不构成独立语法正确性或完整依赖闭包证明；
任何 elapsed 仅按其边界记账，不据此宣称 Provider/FullBuild 加速。

## 当前保留项与下一决策

TASK-182 的 C3.09 path 独立负控和 C5.05 未实际调用 Export 继续作为既有 FOLLOW-UP；
本阶段不强行修复，也不把已有通过口径扩大为这两项已获实际证明。

采集数量、复制大小/时间预算和既定边界已批准，不再列为待确认；目录发现的各次明确授权
与停止结果分列文末。元数据比较缺陷已在新根修复并经生成回归，Material texture已有正确
位置线索，目标动画家族仍缺。当前读取预算已闭合，不继续读取、扩目录或自动复制。独立清点、真实解析差分、
Snapshot/Query 及后续阶段仍须分别准入，不因范围同意或目录发现授权自动获准。

## 本次精确目录只读发现（2026-10-28）

授权直接来自用户：`F:\work\ZT\Client\Assets\GameResources\Art\Role\Daoyou_lod\dy_amy`
“你可以在这个文件夹里看下是否有符合需求的资源”。新 RunId：
`task183-discovery-20261028T143701Z`。先落盘 plan 与脚本，再单次执行；无重试。

本次自定保守发现护栏：累计≤300秒、候选资产≤512、单资产≤32 MiB、资产及对应meta实际
读取累计≤128 MiB、枚举条目≤20000。允许递归普通子目录，禁止跟随任何目录/文件reparse；
超限、IO异常、输入漂移、重定向或无法闭合首失败停止。它们不是扩大已批准复制数量的授权。

实际枚举308项，读取52资产（32 Animation、20 Material）及52同名meta，共104文件、
58,166,354字节。正文各读取一次，同批字节计算SHA-256并词法扫描；前后长度/mtime一致，
meta/GUID均存在。根及至F盘的祖先reparse元数据核对无异常。累计至回执闭合123.3275506秒，
源文件句柄已关闭，脚本退出0；未复制资产正文、未读目标、未调用Provider/parser/Unity/构建/测试。

原始脚本结果为 `COMPLETED_LEXICAL_DISCOVERY_NOT_SEMANTIC_PASS`。随后只核对自有inventory
发现**证据局限**：Unity同缩进sequence条目会使该脚本的section跟踪提前清空，故
`genericBindings.script` 和 Material `m_TexEnvs.m_Texture` 的0命中不能证明无引用，
这两类本次标记**未证实**。脚本未改、原结果未覆盖、未重读源文件或重跑。

本次可保留的有限线索：32/32 Animation的 `m_PPtrCurves`、`m_Events` header均显式 `[]`，
32个 `m_AdditiveReferencePoseClip` 为null词法形状；20/20 Material各有1个非零GUID且非零fileID
的Shader引用词法线索，并记录值集合/scale/offset位置摘要。前者不能充当所需对象曲线/事件
external引用输入，后者尚未完成texture家族确认。因此本次完整推荐为0份，不挑纯数值Animation
冒充引用型样本，也不宣称没有其他引用或路径外target存在。

结果仅为有来源的候选发现线索，不是 Fact、Complete、语义PASS、独立YAML或目标解析证明。
本次遇到的section局限及未证实项一并保留；是否修复发现工具并开展新尝试由用户决定，
不据此扩大candidate支持或把Unsupported当PASS。原有C3.09/C5.05 FOLLOW-UP不变。

证据：[计划](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-discovery-20261028T143701Z/plan.json)、
[原脚本](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-discovery-20261028T143701Z/Discover.ps1)、
[文件元信息](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-discovery-20261028T143701Z/file-metadata.json)、
[定位线索](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-discovery-20261028T143701Z/lexical-inventory.json)、
[原始summary](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-discovery-20261028T143701Z/summary.json)、
[回执](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-discovery-20261028T143701Z/receipt.json)、
[原始报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-discovery-20261028T143701Z/report.md)、
[行政评估](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-discovery-20261028T143701Z/discovery-assessment.md)。
原始零命中及“完成”状态须与行政评估一起阅读，不作缺失引用证明。

## Role 扩展发现：元数据完成，正文前首失败（2026-10-28）

用户最新授权：`F:\work\ZT\Client\Assets\GameResources\Art\Role`
“你可以扩展检测一下所有的角色文件夹进行一个扫描，但是注意这个文件夹下的文件数量会很多”。
所需 Animation 线索是对象曲线或事件 `objectReferenceParameter` 中实际 external PPtr；普通
事件名称、字符串/数值参数及null对象参数都不能代替。只找到其中一种引用家族时可以单独推荐，
另一缺口仍须明确；Material只选最小充分1或2份，不要求凑满上限。

新 RunId：`task183-role-discovery-20261028T151538Z`。旧 dy_amy 封存原样保留。本次先在
新自有根修正词法section/sequence路径，24/24小型生成控制通过，涵盖TexEnv、genericBindings、
PPtrCurves/events、flow/block PPtr、null/local/external、字段/文档作用域和精确下标；
自有生成文件的锁定读取/hash/句柄与Working Set观察预检通过。以上是工具生成控制，不是源资源验收。

之后冻结脚本/plan，启动唯一一次Role真实发现。计划使用流式目录枚举，先有界元数据清单，
再优先小型普通输入；真实阶段总上限900秒（870秒停止新工作，保留30秒输出闭合），
枚举≤500000项、候选≤50000、单资产≤32 MiB、meta≤1 MiB、实际资产+meta读取≤2 GiB，
进程Working Set观察上限1 GiB。超大资产预先分类跳过，reparse不跟随；规模/时间/字节上限
保存部分覆盖后停止，IO/漂移/逃逸首失败停止，不重试。这些发现界限不改变复制128 MiB/4资产上限。

实际完整元数据枚举54700项，8079个候选（5086 anim、2993 mat），3份anim超过32 MiB而
预先跳过，8076个eligible资产大小合计7,519,962,806字节。没有reparse或缺meta记录。
这是候选元数据规模，不表示已读取全部正文或能够在2 GiB发现预算内完整扫描。

正文预检首个资产
`Role/monster/ly_04/fbx/Materials/default.mat` 报 `INVENTORY_DRIFT`，按冻结规则立即停止，
没有修复或重跑。真实源资产/meta正文读取0字节，完整扫描0，推荐0；不能据此断言任何
Role资源无引用。回执真实阶段1.734秒，外层入口1.9059896秒，exit=1；源句柄全部关闭，
Working Set峰值29,908,992字节，未触发时间/内存上限。枚举完整与内容扫描未完成分开记录。

### 原因定位的证据限度

冻结脚本比较 `length`、`mtime_ns` 和来自 `st_ino` 的 `file_id`，没有比较 `st_dev`。
已保存目录枚举metadata的首个资产期望file_id为0；抛异常前的源 `os.stat` current snapshot
未落盘，**无法确证该源文件是否真实变化**，也不补读或补造双方值。

只用自有、未改动生成fixture做停止后诊断：`DirEntry.stat` 与 `os.stat` 的length/mtime相同，
file_id分别为0和非零。由此直接证明比较器混用了Windows API口径，可产生假阳性；
这不等于已经证明那份源文件未变化。24个生成词法控制及读取预检未覆盖两种metadata API的
身份口径等价，不能拿它们覆盖本次失败。冻结脚本、原始receipt和旧attempt均未改写。

本attempt在上述停止点封存。随后父会话依据用户Role扫描授权，决定将常规工具修复和必要
继续留在当前Coder任务内，不重复索取授权；新根、生成回归、准备失败与第二真实阶段见下节。
不扩展candidate支持规则，不把词法线索称Fact/Complete/语义兼容，不验证路径外target。
复制、独立延期清点、默认/候选差分、Snapshot/Query及性能/发布均未准入本次执行。

证据：[冻结计划](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-20261028T151538Z/plan.json)、
[冻结清单](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-20261028T151538Z/frozen-runner.json)、
[生成控制](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-20261028T151538Z/generated-validation.json)、
[元数据清单](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-20261028T151538Z/metadata-inventory.json)、
[覆盖状态](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-20261028T151538Z/coverage.json)、
[原始回执](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-20261028T151538Z/receipt.json)、
[生成文件API诊断](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-20261028T151538Z/generated-metadata-api-diagnostic.json)、
[行政评估](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-20261028T151538Z/discovery-assessment.md)。

## Role 修复继续：部分内容扫描与最小Material推荐

前述首个Role真实阶段保持 `STOPPED_FIRST_FAILURE`、0源正文；其封存含48个成员，SHA-256为
`562dbfefbc1a30643085febf608f4bc68381b9986c4d4e35dee02887b363666d`，未改写为PASS。

新根先将inventory身份改为与pre/open/post一致的 `os.stat(follow_symlinks=False)`；缓存
`file_id=0`建模为unknown，已知非零fileID继续强制核对，已知转unknown也拒绝。打开后的路径
与实际handle metadata同时校验；预先建立read记录，所有身份比较的双方值/差异先保存再抛错。
24项词法控制及8项Windows身份集成回归通过，包括同文件scandir/os.stat差异、稳定读取、真实
length/mtime变化拒绝、pre/open/post的已知fileID漂移和已知转unknown拒绝。注入ID控制仅为
自有生成测试，不冒充真实源替换或证明首个源文件未变化。

### 准备/启动错误与真实阶段分别计数

`task183-role-discovery-retry-20261028T152440Z` 的准备命令遗漏UTF-8编码，读取中文授权plan
按GBK失败；Coder未先检查退出码又启动wrapper，因缺plan立即退出1。这是已披露的编排错误，
没有创建Guard或访问Role，不是有效冻结源扫描。原entry/错误/45成员封存保留，manifest hash为
`4fbb8b20ceac298438c2e4f29a5fe8601110feb3eb69bc8a9a628fcf593185c3`；未删防重入标记或覆盖失败。

父会话继续当前已授权开发任务，新根 `task183-role-discovery-source2-20261028T153032Z`
显式以 `utf-8-sig` 读JSON，重新运行既有32/32控制并绑定本次脚本hash；setup、freeze、check
逐步确认退出0及plan/冻结hash后才launch。该真实脚本hash为
`a1e5dee3a088c7aa9a0a3cfa396a95958d20ea66831c3b36e804c42171f0b816`。

Role合计是**2个真实源阶段、1次源重试，另有1次准备startup失败，共3次launcher**，不是
“唯一尝试无重试”。第二真实阶段上限898.266秒，加首阶段1.734秒仍受900秒总护栏；累计源读取
仍≤2 GiB。修复/准备单调耗时447.4953092秒另列，包含那次startup失败；不能加到或替换真实阶段
预算。更早初次准备/诊断仅有保留的工具/冻结时间，没有完整统一单调累计账本，不补造精确总数。

### 第二真实阶段的边界结果

元数据再次完整枚举54700项、8079候选、3超大anim预先跳过，8076 eligible总资产字节
7,519,962,806。本次完整读取/词法扫描3230资产（3214 anim、16 mat）及同名meta，6460个
源文件各读一次，实际2,146,727,884字节。在下一个完整资产+meta将超2 GiB前，以
`READ_BYTES_LIMIT_BEFORE_NEXT_ASSET`正常停止，exit=0；没有半读后标作全文扫描。

第二真实阶段183.344秒，两个真实阶段累计185.078秒；第二外层入口183.4902421秒，
与真实阶段起止不同。Working Set峰值100,065,280字节；25840个身份比较0失败，源句柄/输出
全部关闭。没有源工程修写、资产正文复制、Provider/YAML parser/Unity/构建或target访问。
这只是有界发现闭合，**不是语义PASS或性能结论**。

元数据枚举完整不等于内容完整：4846个eligible未读，另3份超大资产跳过；材质在找到最小充分
候选后停止继续读。不得由已扫部分推断整个Role无引用。已扫描动画捕获226个事件对象参数，
均为null；PPtrCurve external为0。普通事件非空不满足所需引用条件。

| 本次结果 | 精确线索与限制 |
| --- | --- |
| Material推荐1份 | `Assets/GameResources/Art/Role/NPC/zongemn/kun/tex/Materials/kun_mat.mat`，821字节；meta188字节，GUID `182f5a4ec022cfe479726743102b2172`；完整原样源读取/hash，尚未复制 |
| 文档/对象与引用位置 | document0/class21/anchor2100000/root Material；Shader行11，`Material.m_SavedProperties.m_TexEnvs[0]._MainTex.m_Texture`行23，均非零GUID/fileID词法线索；scale/offset行24/25、值集合行26/28 |
| Material输入身份 | asset SHA `db9fb5c4639f50dd8701e526148fb90e2e7420640f9ad908034e2d3a7ec8f1ba`；meta SHA `2dff159d91be488ef24e00496a9b085e39d5d072fff0962d551f26aca3a23819` |
| Animation目标缺口 | 当前已扫部分未找到PPtrCurve或event对象参数external；不推荐null事件动画替代，不对未读部分作否定结论 |
| 额外binding线索 | `Role/NPC/menpai/npc_heihuang/animation_lod1/dadian_jiesuo1.anim` 有1条 `genericBindings.script` external词法线索；在自有产物中单列补充，未改冻结推荐规则，也不冒充PPtrCurve/event覆盖 |

Material推荐仅证明这份源输入有可定位引用线索和身份，不等于Fact、Complete、target存在、
候选支持或语义差分通过。该文件呈现的值集合形状也不外推为旧repeated-data格式已验证。
下一步可先讨论这份最小Material的复制/准入卡及binding补充用途；目标对象曲线/事件缺口保留。
源读取预算已到边界，不自动续扫、扩预算、复制或执行解析。

证据：[第二真实阶段计划](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-source2-20261028T153032Z/plan.json)、
[冻结清单](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-source2-20261028T153032Z/frozen-runner.json)、
[身份生成回归](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-source2-20261028T153032Z/generated-identity-validation.json)、
[原始summary](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-source2-20261028T153032Z/summary.json)、
[覆盖](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-source2-20261028T153032Z/coverage.json)、
[回执](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-source2-20261028T153032Z/receipt.json)、
[Material定位与完整身份](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-source2-20261028T153032Z/material-input-candidate.json)、
[binding补充线索](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-source2-20261028T153032Z/animation-binding-supplement.json)、
[启动/真实阶段/准备账本](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-source2-20261028T153032Z/accounting.json)、
[行政评估](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-source2-20261028T153032Z/discovery-assessment.md)。

## 用户决策：暂缓真实事件非空对象参数样本验证（2026-10-29）

用户决定：“ok 如果没有找到 事件对象参数带非空引用 的anim 那这个类型我们可以暂缓，说明在我们的使用情况中很少。”
据此，仅将真实 Animation `m_Events.objectReferenceParameter` 非空 external 样本验证记为
`DEFERRED_BY_USER / NOT_VALIDATED`，不作为当前后续 Material 等推进的阻塞项。
此决定是基于当前发现排定较低优先级，不代表该功能已支持或已验证，也不把整个事件容器延期。

事实依据仍限于本次已扫描的3214份 Animation：捕获226个事件对象参数，均为null；
Role 还有4846个eligible资产未读，另3份超大Animation跳过。这不是抽取完整或具有代表性的
频率统计，不能据此断言整个项目极少使用非空事件对象引用，亦不改写前述历史发现结果。

`m_PPtrCurves` external 真实样本缺口独立保持 `OPEN`，不随本决定自动延期；
`genericBindings.script` 补充线索仍不能替代事件对象参数或PPtrCurve覆盖。
生成控制继续仅作为已有契约证据；本决定不删除检测、不改变既有策略或扩大合法输入形状。

本轮仅记录文档决定，没有读取源目录、续扫、复制、构建、测试或调用Provider，也未修改旧artifact或seal。
后续可讨论已推荐最小Material的精确复制卡；本轮不执行复制或下一阶段准入。

## Material 原样复制准入（2026-10-29）

用户随后授权“好的继续”，本次仅将已确认的 `kun_mat.mat` 与同名meta原样复制到新自有根
`task183-material-admission-20261029T090000Z/inputs/`。实际UTC启动为02:01:53.6275890Z；
RunId时间标签不代表实际启动时间。一次执行退出0，复制阶段0.2760164秒，资产821B、meta188B，
合计1009B；状态为 `COPY_ADMISSION_IDENTITY_PASS_NOT_SEMANTIC_PASS`。

原始logical path保留为 `Assets/GameResources/Art/Role/NPC/zongemn/kun/tex/Materials/kun_mat.mat`；
测试logical path别名为 `task183-material-admission-20261029T090000Z/inputs/kun_mat.mat`，两者不混用。
源/目标大小、SHA256、mtime及meta GUID已核对，和此前候选一致；源前后稳定，目标位于本任务根内，
均为普通非reparse文件，全部源/输出句柄关闭。GUID为 `182f5a4ec022cfe479726743102b2172`；
asset/meta SHA256仍分别为上述推荐的 `db9fb5c4639f50dd8701e526148fb90e2e7420640f9ad908034e2d3a7ec8f1ba` /
`2dff159d91be488ef24e00496a9b085e39d5d072fff0962d551f26aca3a23819`。

准备时只读预检及精确源目录两文件列表先于plan落盘；初稿asset hash誊写错误在复制前发现并原样保留，
修正版从已有候选JSON结构化取值后冻结，才执行唯一一次复制，无失败重试。完整差异、计划和回执见新根。
没有Provider/parser/Unity/构建、目标依赖访问、其他资产复制、语义差分或旧artifact/seal修改。
本次仅完成复制身份准入，不等于真实Material语义覆盖；Coder封存停写后交只读Verifier。
下一阶段需另行冻结Material比较执行卡、独立预期及最小隔离harness接线范围，不直接运行现有Animation入口。

证据：[复制准入报告](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-material-admission/task183-material-admission-20261029T090000Z/admission-report.md)、
[冻结计划](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-material-admission/task183-material-admission-20261029T090000Z/copy-admission-plan.json)、
[复制回执](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-material-admission/task183-material-admission-20261029T090000Z/copy-admission-receipt.json)、
[封存清单](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-material-admission/task183-material-admission-20261029T090000Z/sealed-manifest.json)。

Material 后续比较准备另见 [TASK-184](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-184-sealed-material-comparison-preparation.md)。
TASK-184 已完成已准入副本的静态支持修复和一次受控真实对照，状态为
`SUPPORT_GAP_REPAIRED_GENERATED_CONTROL_PASS / REAL_COMPARISON_PASS`；不改变本任务的复制身份结论。
真实对照只使用该封存副本，详见 TASK-184 及其独立 comparison artifact；不表示其他 Material、
target 解析、Unity 或生产路由已验收。

## Binding Animation 后续准入（2026-10-29）

用户已授权 TASK-185 精确复制 `dadian_jiesuo1.anim` 与同名meta及独立本地清点。
复制身份准入及只读复核PASS后，唯一一次独立清点于行622、`m_RotationCurves[6]`
遇到 `unknown_numeric_curve_shape` 首停，无重试；仅保留7条局部payload位置与3个Base null指针，
未形成完整延期预期或 `expected-input.json`，尚未走到binding external线索。
复制后未重访F:，没有Provider/candidate/parser/build/Unity调用；不声称候选支持或真实比较通过。
详情与封存凭据见 [TASK-185](G:/RiceProgram/UnityResDB-clean/docs/tasks/TASK-185-binding-reference-animation-comparison-proposal.md)。
本轮不回写旧发现或seal；PPtrCurve external仍OPEN，事件非空external仍DEFERRED_BY_USER / NOT_VALIDATED。

TASK-185 随后获得一次窄清点器修复授权：修复长路径续行后，新清点越过第622行，在
`m_FloatCurves` 的 `- serializedVersion: 2`/`curve:` 序列形状第23636行再次首停。
该修复 attempt 仍未创建完整延期预期或 `expected-input.json`，只保留264条局部payload、3个Base null，
generic binding=0；无重试、无Provider/candidate/parser/build/Unity/F访问。详见TASK-185修复报告；
不据此判断源文件损坏或候选不支持，也不改变事件/PPtrCurve未验证边界。

TASK-185 最终在第三个独立清点 attempt 中仅补齐已定位的 FloatCurve 序列形状，随后完整扫描封存副本：
1 document/class74/anchor7400000、265条有序payload、7个空集合排除、270个Base引用（均不延期）、
265条generic binding，binding[93] external script行24505已独立复核。asset/meta各一次读取共1,133,318B，
0重试，调用及F重访均0，已生成不含未来BuildEpoch的独立expected-input。该结果仍只是词法/身份预期，
不改变PPtrCurve OPEN、事件非空external DEFERRED_BY_USER / NOT_VALIDATED，也不表示候选或真实对照通过。

TASK-185 随后执行一次真实 Animation default/candidate 对照：default Complete/CanCommit=true（270 occurrences、2 Base facts、268 diagnostics），candidate 在 gate 后返回 `semantic_shape_unsupported`，因此首必要失败停止，无重试、无Provider/parser/build/Unity/F额外调用，不代表候选或语义PASS。详情见 TASK-185 comparison report；PPtrCurve 与事件非空external边界保持不变。

随后针对该样本中的 Unity 合法 `Infinity`/`-Infinity` 曲线数值完成窄修复：candidate 集中 `Number()` 入口精确放行这两种拼写，`NaN`、小写变体和畸形数值继续拒绝；A16 正反控制与 Release harness 编译通过（0 warnings/0 errors）。新的 `task185-comparison-20261029T065100Z` 真实对照以同一封存输入执行 default1→candidate1，无重试、无Unity、无F:重访，双方均 Complete/CanCommit=true，270 occurrences、2 Facts、268 diagnostics，265条Deferred与Facts/diagnostics/identity一致，结果 `PASS / match`。详见 TASK-185 修复后报告；PPtrCurve external仍OPEN，事件非空external仍DEFERRED_BY_USER / NOT_VALIDATED。

## PPtrCurve external 有界资源扫描（2026-10-29）

用户授权一次新的有界只读扫描，范围固定为 `F:\work\ZT\Client\Assets\GameResources\Art\Role` 下 `.anim`，目标仅为寻找真实 `m_PPtrCurves` external PPtr 候选；本轮不读取 `.mat`，不复制资源，不调用 Parser/Provider/Candidate/Unity，不追踪目标依赖。

RunId `task183-role-discovery-pptr-20261029T072000Z` 完成元数据枚举：54,700 entries、5,086 `.anim` candidates、5,083 eligible；按文件大小从小到大完整读取1,451份动画及同名meta，共536,697,791 bytes。因读取上限 `READ_BYTES_LIMIT_BEFORE_NEXT_ASSET` 停止，仍有3,632份eligible未读，3份超限资产跳过；句柄全部关闭、身份检查失败0。

本轮未观察到 `m_PPtrCurves` external，未形成推荐输入；该结果明确不作Role-wide absence claim，也不关闭PPtrCurve external `OPEN`。事件external仍按既有决定保持 `DEFERRED_BY_USER / NOT_VALIDATED`。后续若要继续，需新的有界授权或用户提供已封存真实副本。

封存后对照历史路径清单发现：本轮1,451份路径全部已在 source2 阶段扫描，asset/meta hash也全部相同，因此新增路径覆盖为0，不得与历史数量相加。原因是新队列沿用小文件优先排序而未排除历史路径。本轮为重复观察，不构成未读区间的继续覆盖；原始seal保留，更正另见 [postseal-correction.json](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-pptr-20261029T072000Z/postseal-correction.json)。该更正也记录扫描评估Markdown中RunId行的插值显示错误。

证据：[扫描评估](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-pptr-20261029T072000Z/discovery-assessment.md)、[摘要](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-pptr-20261029T072000Z/summary.json)、[回执](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-pptr-20261029T072000Z/receipt.json)、[封存清单](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-pptr-20261029T072000Z/sealed-manifest.json)。

## 最新用户决策：记录并暂缓 PPtrCurve external 真实样本覆盖（2026-10-29）

用户决定：“先把缺口记上，如果当前没有发现，也说明这个情况可能在我们的使用中不多见。”据此，PPtrCurve external 真实样本覆盖从待继续寻找的 `OPEN` 调整为 `DEFERRED_BY_USER / NOT_VALIDATED`，保留缺口、降低当前优先级，不阻塞后续阶段；事件非空对象参数 external 继续保持同样的暂缓状态。当前停止继续寻找这两类真实样本，待实际遇到合适资源时再单独准入验证。

“使用中可能不多见”记录为基于当前已扫范围的工作判断，不作为项目使用频率统计或不存在证明。尤其本次1,451份全部与旧扫描重合、新增路径覆盖为0，不能增加该判断的证据强度。现有生成控制仍仅证明相应契约；没有真实样本通过不等于功能不支持，也不等于功能已验证。本决定不删除检测或放宽未知形状、引用完整性及失败拒绝边界，不修改旧artifact或seal。
