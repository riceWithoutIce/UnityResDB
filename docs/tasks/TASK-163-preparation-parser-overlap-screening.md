# TASK-163: 准备与解析重叠的保守机制筛选

## 状态与授权

2026-10-24：用户对已展示的三分支比较方案回复“同意”。实施/生成数据比较范围已批准；
本次 Coder 与稳定快照后的只读 Verifier 启动待单独确认。未派发跨会话任务。
依据：`../analysis/preparation-parser-overlap-comparison-draft-20261024.md`。
本文冻结本次范围；不授权真实项目访问、Unity、安装、Full Rebuild、生产迁移或提交/push。

## 目标与三分支

A=当前准备完成后解析及当前 Aggregator；S=串行准备/解析+实验成果暂存/导入；
O=提前解析+与S相同的暂存/导入。比较整体净变化O/A，并用S区分新增开销和重叠效果。
必须真实复用准备、稳定读取/Provider和当前Aggregator，不以假Parser/人工延迟代替。
先核对能否仅通过Harness helper复用；需修改生产接口、正式schema或发布协议时停止报告边界。
现有整套Worker执行会包含发布，不能直接把其全过程当成冻结方案的A。

## 允许修改的范围

- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`
  下新增Harness条件编译的 `PreparationParserOverlap*` helper与紧邻机制检查。
- 同目录 `Program.cs` 的Harness专用选择器/子进程入口接线。
- `Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1` 的专用选择器与输出绑定，
  如确需专用包装脚本，仅在同目录新增 `Run-PreparationParserOverlap.ps1` 并沿用支持的隔离构建/SDK工具链。
- 本任务文档及 `.codex-artifacts/task163-preparation-parser-overlap/` 内自有报告、冻结输入/输出与快照。
- 共用runner修改不得改变其他选择器；不得修改FixtureProject、既有快照/证据、生产默认配置。

## 输入与共同容量

仅生成数据：固定种子与路径顺序，语料一次生成后六格共享同一只读输入。
在第一份语料生成前冻结生成配方/期望/摘要规则。配方选择不得基于先跑性能再挑选结果。
包含大量小文件、数值密集低/零引用和正引用三类，覆盖同目标多处证据、合法缺失目标，
并用既有Material上下文模板确保重复data语义未改变。保留Animation Default，不添加新profile。
上限：8192个source/meta对，正文≤128MiB，声明引用≤100000处，工作目录峰值≤1GiB，单格暂存≤512MiB。
确切配方由Coder在测量前一次冻结，不扩大语料或重新排序挽救结果。

A/S准备最多2任务，随后Parser最多2任务；O共享最多2个准备/解析活动槽，
共存时各最多1个，另一阶段无工作时可用2个。队列/批次/Writer限制固定一致。
已准备描述排队不持有输入会话；队列满不阻塞Manifest等候准入后才能释放的容量。
所有结果均经完整归属、终态计数/读取证明与必需槽位匹配；无自动重试/静默重读。

## 时间、次数与首失败

- Coder准备/实现/编译及紧邻功能检查的累计有效执行预算≤1800s，等待人工不计；
  计时从Coder开始实际工作记录，超时停止。不是授权不限时实现一个新系统。
- 比较总预算≤600s，从首次生成主语料开始，到六格闭合、清理与证据写入完成；预留10s收尾。
  固定且仅一次 `A1 → S1 → O1 → O2 → S2 → A2`，每格新子进程，同一冻结binary与输入。
- 生成/比较前先完成新隔离边界的紧邻功能检查。首个编译/功能/绑定/预算/容量失败停止，
  保留首失败，不修复后偷偷重跑。未进入比较则次数未消耗，但新准入不自动产生。
- 不运行其他相邻大套件；仅新的机制检查与共用入口所需的紧邻回归。
  具体命令必须写入执行计划并冻结，不能在报告中虚构已存在的selector。

## 完成与判定

组合计时从初始Inventory到Manifest接受、全部Provider终态、暂存导入、Writer排空、
候选验证/关闭、临时正文和句柄清理全部闭合。另报首次解析与Manifest就绪里程碑。
不做active发布；闭合候选后比较完整引用证据/图/覆盖/目标状态/Manifest/逻辑摘要，
并匹配独立生成的正引用期望，不能仅比较总数或仅两组互比。
预热一致、输出比较成本独立记录，禁止清空页缓存、强制GC、替换样本或增加测量块。

紧邻功能：未封存不可准入、零Fact完成证明、串流/漏批拒绝、重复GUID/输入漂移、取消隔离。
每秒有界聚合供给数量/字节、活动槽、封存/导入进度、队列/Writer及CPU/内存；
终态由子进程序列化回执与输出关闭证明确认，不以父进程观察器推断通过。

Functional PASS与性能筛选分开。继续信号：O1/A1及O2/A2均≤0.90且各改善≥1s，
A1/A2漂移≤10%；Manifest增加>10%时即使组合改善也返回用户讨论。
不足/波动/过短=DEFER或INCONCLUSIVE，不补跑；违反语义/上限/闭合=FAIL并停止。
任何生成输入结果不构成ZT冷态、完整发布或≤600s性能验收。

## 交付与审核

Coder交付稳定源快照/清单、dirty前后界限、配方与输入身份、支持的精确调用、准备计时、
首失败或六格原始回执、输出等价/独立期望与容量/闭合记录、限制说明及Functional/性能分别结论。
只能清理已关闭的本RunId临时数据，保留证据；不得清理旧任务或控制外部进程。
只读Verifier在稳定快照后一次复核本任务、共用入口紧邻改动和已声明证据，不重跑比较，
不修改源码，不追加开发任务。Findings一次返回用户，由用户决定当前修复/延期/接受。
不因结果有希望自动扩成实际工程测试、schema迁移或新的POC。

## Coder执行冻结（2026-10-24，启动已获批准）

准备计时自 22:19:39.0427444 +08 开始，累计上限1800s；无人工等待。
静态准入：Harness-only IndexWorkerProcess partial 可复用 PrepareYamlRouteAsync、CompleteOrdinaryIdentity；
Inventory、Manifest scanner/Publish、Provider/Bridge、SingleWriter不改生产接口。A仅普通路由等价职责，不含active发布。

配方v1（首次生成前冻结）：无随机算法，固定数字序号即种子163；2048 source/meta对，路径按
`Assets/R{index:D4}.{asset|anim|mat}`，GUID=`(index+1).ToString("x32")`，LF/UTF8无BOM。
0..1023为零引用MonoBehaviour小文件；1024..1535为AnimationClip Default，2048行数值列表；
1536..2047为Material，8个顶级link_i PPtr（偶数指向GUID1，奇数指向固定缺失GUID900000），
并有32个m_Colors同级data和32个m_Floats同级data；数值字段无引用。所有meta无externalObjects。
声明引用4096；每处期望独立按生成位置记录：GUID/路径/目标/serialized_reference/Material.link_i/行列/fileID/type/文档。
输入清单按逻辑路径source后meta记录length和SHA256；aggregate=SHA256(UTF8逐行 path NUL length NUL hash LF)。
小预热固定3份（每类1份），各子进程同规则；主语料仅一次生成，不补跑不扩量。
共同Aggregator channel=8/open attempts=4，FactBatch count=64/bytes=65536，catalog count=64/bytes=65536；
FreshFullCandidateFast + FreshFullRebuild consumer；各Parser默认profile。O描述队列32，满则延后Manifest后处理，
共存时准备1/解析1；无共存时最多2（允许未用满）。暂存single-lock writer，单格512MiB，总目录1GiB。

精确入口计划（新建，尚未声称可运行）：
`pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-preparation-parser-overlap -ValidationRoot G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task163-preparation-parser-overlap/validation -RunId task163-20261024-a -HardTimeoutSeconds 1800`
Runner构建隔离Harness/Production。该selector先跑6组紧邻功能检查，成功后同一binary子进程固定A1/S1/O1/O2/S2/A2。
主比较从语料首次生成起≤600s，590s停止工作预留收尾；每格固定小预热在组合计时外但在600s内。
输出：runner既有build/log/evidence与专用overlap/{recipe,input-manifest,checks,cell-*,comparison,failure}.json，
每格stdout/stderr、serialized terminal和per-second samples。关闭后完整语义输出与独立期望对照。
首次编译/功能/绑定/容量/预算失败即停，不自动修复；只读定位命令拼写/语法错误单独记录，不算产品检查通过。

## 本次执行结果：首失败停止（2026-10-24）

用户已批准本次Coder和随后只读Verifier。唯一执行RunId=`task163-20261024-a`，命令如上。
Harness构建与Production构建均0 warning/0 error，图输出校验通过。runner用时104.681s。
机制检查仅第一组 `unsealed_outcome_rejected` PASS；随后真实普通准备入口拒绝helper固定project UUID：
`attempt_settings.project_id must be a lowercase RFC 4122 UUID version 4.`
触发点为 `PreparationParserOverlap.cs` 中固定值 `16300000-0000-0000-0000-000000000001`；
生产校验正确地拒绝该非v4夹具身份。未修改该值，未重跑，未绕过生产校验。

Functional：FAIL（precomparison capability，非Parser语义失败）；性能：NOT_RUN。
主语料尚未生成，600s比较窗口未开启，六格0/6；不能推断重叠收益或劣化。
预检查生成了3个source/meta对，尚未读取Provider正文，未执行原工程或Unity。
runner终态failure/cleanup_outcome=removed；本RunId运行目录已删除，原始失败及构建证据保留。
只读进程核对未发现残余本RunId dotnet进程；原有dirty的6个现存保护文件前后SHA256一致。

准备计时从22:19:39.0427444到封存记录为865.403s（含实现/restore/build/检查/封存，无人工等待），≤1800s。
不包含任何已执行的主比较时间，因为主比较未开始。
源码冻结：`.codex-artifacts/task163-preparation-parser-overlap/stable-source-manifest.json`，5个允许范围文件；
仅之后更新本任务结果文档。源摘要由runner记录为
`bfdf2ffe961c900af3d19144031c480e23e8c1a39ec65810e996cfc97222371d`。
完整回执位于该任务artifact下 `validation/evidence/project-service/task163-20261024-a/`，
包含`result.json`、`overlap/failure.json`、`overlap/recipe.json`、`build-outputs.json`、
`build-and-suite-transcript.log`和四份dotnet日志；总封存/保护记录在`coder-closure.json`。

后续仅按已授权只读Verifier复核稳定快照及失败证据。当前没有重新修复/执行准入；
即使主比较次数未消耗，也不自动重新进入。A的核心职责复用及完整公平性仍未获得运行证明。

## 只读复核闭合（2026-10-24）

已批准的只读Verifier完成稳定快照复核，仅返回F1/P1：Harness固定project UUID非v4，
最小修复为替换测试常量，保留生产校验。未发现第二项需要当前修复的确定问题；未运行机制不记PASS。
Functional=FAIL（前置能力），Evidence=PASS（仅首失败归属及停止闭合），Performance=NOT_RUN（0/6格）。
准备累计以`final-coder-receipt.json`含最终封存的932.5226144秒为准；865.403秒为较早中间记录。
1800秒中算术剩余867.4773856秒，不自动构成新的修复/执行授权。
报告见`.codex-artifacts/task163-preparation-parser-overlap/VERIFIER-REPORT.md`，
主会话闭合及建议见同目录`PARENT-CLOSURE.md`。原失败和稳定源码保留，当前审核停止，交由用户决定。

## 用户批准F1局部修复及限定继续（2026-10-24）

唯一源码改动：将Harness固定project_id改为`16300000-0000-4000-8000-000000000001`，保留生产UUID校验。
旧attempt-a证据与快照不覆盖。继续准备起点22:41:22.3744531+08；已用932.5226144s，剩余867.4773856s。
新唯一调用（执行前冻结）：
`pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-preparation-parser-overlap -ValidationRoot G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task163-preparation-parser-overlap/validation -RunId task163-20261024-b -HardTimeoutSeconds 800`
800s为更紧的runner整体上限；准备累计仍≤1800s、原定比较窗口仍≤600s，分别归账。
仅原定机制检查，全部通过才进入原定唯一六格；下一个编译/功能/绑定/容量/预算失败即停，不再修复重试。

## F1修复后唯一attempt-b结果（2026-10-24）

仅修正合法v4 UUID；原五文件中其余四份与attempt-a稳定副本一致，原失败证据未覆盖。
runner135.141s，success/exit0/cleanup removed；Harness及Production均0 warning/0 error。
原定6组机制检查PASS，固定A1/S1/O1/O2/S2/A2各一次全部完成，完整语义/Manifest/逻辑摘要和独立引用期望一致。
组合秒依次4.58738、21.6747785、18.7023059、18.8695474、18.4624434、4.0919359。
Functional PASS（生成普通路径机制）；性能INCONCLUSIVE：A漂移12.1078%>10%，O/A为4.0769和4.6114，未满足继续阈值。
O的Manifest相对A增加60.8721%/61.4471%；首Parser提前不等同组合净收益，不自动推进、不补跑。
2048对、正文15806976bytes、4096引用；各格2048资产/2048完成attempt/4096证据/1024边。
比较整体窗口95.3212042s≤600s；六个caller输出关闭，temporaries/Writer闭合，主语料已清理；原dirty哈希不变。
本次继续从22:41:22.3744531计准备，扣除已记录比较窗口；最终累计预算以attempt-b/final-coder-receipt.json为准。
完整交付位于`.codex-artifacts/task163-preparation-parser-overlap/attempt-b/`及新RunId证据目录。
后续只读Verifier仅复核F1及紧邻回归，不再改变源码或运行比较。

## 最终限定复审闭合（2026-10-24）

F1 CLOSED；限定只读复审完成，无新增需要当前修复的finding。
Functional PASS和Evidence PASS仅限本次生成数据普通路由及绑定/闭合证据；独立核对4096处引用差异0。
Performance INCONCLUSIVE / NO CONTINUE SIGNAL，保留原始六格，不补跑、不推进生产迁移。
最终累计准备1216.7208934/1800秒，比较95.3212042/600秒；剩余预算不自动产生新执行授权。
建议结束独立暂存/导入的本轮保守筛选；不能据此否定所有阶段重叠或尚未实现的同库封存设计。
报告与最终主会话结论位于任务artifact的`attempt-b/VERIFIER-REPORT.md`和`attempt-b/PARENT-CLOSURE.md`。
当前已授权开发、执行及限定复审全部闭合；未读取ZT、启动Unity或进行Full Rebuild/发布/提交。
