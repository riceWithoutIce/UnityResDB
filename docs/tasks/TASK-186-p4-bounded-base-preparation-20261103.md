# TASK-186 P4：真实有界 Base 构建准备卡

日期：2026-11-03。状态：`BOUNDED_REAL_BUILD_PUBLICATION_UNITY_QUERY_EXIT_PASS`。

最终收口：本轮两项真实资源的正式 Base 构建、发布、Unity status/get_base、Int64 wire 和正常退出均已有证据。Material 返回 2 facts / 3 null diagnostics / 2 deferred；Animation 返回 0 facts / 4 null diagnostics / 0 deferred、descriptor=null；两者同 generation 且逐项匹配封存数据库。独立只读复核 PASS、无新增发现；退出观察 EXIT_PASS、0 stop calls，已发布数据和配置保持。详见[收口报告](../../.codex-artifacts/task186-p4-scope-a-20261103/closure-c.md)和[独立复核结果](../../.codex-artifacts/task186-p4-scope-a-20261103/bounded-closure-verification-c/result.json)。结论仅限当前窄 scope 两资源，保留 freshness/UI readiness/瞬时 request 取证边界；不构成非空动画引用、全 Assets、MCP consumer、性能或生产发布验收。以下阶段状态保留为历史。

最新：修复版真实重试51b5360d-a172-401c-9d5e-7c1332b170ac已发布generation18f68bbc-0770-41bf-a12c-6aadcf50998f；一个worker、732ms、完整candidate、coverage2/2。观察器C正常结束，raw claim及worker/manifest/lifecycle/audit/ack/active原文已封存；瞬时UI request未直接捕获，如实保留。数据库副本只读核对正式v1/主库user_version5、2facts/7null diagnostics/2deferred和源身份通过，见 `real-build-publication-c/`、`real-build-storage-c/`。用户4份Unity IPCv2 status均available=true且同generation；尚未提供两资源get_base（返回仍status），正在逐步完成UI查询。原首故障及证据未删除。最后退出、两get_base与Int64 wire仍待验证；不扩大性能/MCP/全Assets范围。下文状态均为历史记录。

最新收口至修复安装：零延期完成消息一处参数已修正；隔离ordinary worker发布/查询3资源及descriptor负例4/4，owner4/4、预算6/6，存储guard未变，只读复核PASS。新分发task186-p4-formal-descriptor-20261103验证通过；用户正常退出本轮Unity/service后安装完成，14文件备份及scope/profile/首失败原字节保持，见 `descriptor-delivery/installation-a/result.json`。当前等待重新Ready；未执行第二次真实Index，尚未建立真实Base发布/查询验收。历史首故障及取证缺口继续保留。

2026-11-03首次真实Index：用户设置120秒并一次提交命令c014370d-bb40-4962-b18b-67516490dd58。一个worker、373ms后failed，未发布/无active，预算未触发。错误来自正式worker对0延期Animation仍携带descriptor，存储守卫按合同拒绝；两个Provider输出及4源/meta摘要均符合冻结预期。原始15文件及hash、缺失request/claim取证说明见 `.codex-artifacts/task186-p4-scope-a-20261103/real-build-failure-a/`。观察器因文件替换短暂缺失提前停止，已独立修复并以4项隔离控制验证；旧失败与缺口保留。worker一处消息修复、隔离ordinary-worker复现/验证和下一唯一分发正在进行；真实第二次Index尚未执行。下一运行准备卡为 `real-build-execution-card-descriptor.md`，不允许通过重复Index填补首轮缺失证据。

最新执行状态：真实窄scope转换、archive与Formal Base epoch1激活已核实。正式host预算修复已开发/验证/安装；真实Index前又发现owner心跳原子覆盖与Windows并发读取不兼容，现存owner改为File.Replace，owner控制4/4、预算回归6/6，稳定快照只读复核无发现。修复版task186-p4-formal-owner-20261103已在用户正常关闭本轮ZT Unity后安装，保留scope/profile/ack。证据入口为 `.codex-artifacts/task186-p4-scope-a-20261103/progress.md`、`owner-delivery/installation-a/result.json`、`owner-replace-verification-a/result.json` 与 `real-build-execution-card-owner.md`。真实构建、发布、两GUID查询及完整正常退出仍未建立；旧service在本次退出观察前已异常退出，不能当作正常退出证据。

更新：用户随后选择 A（原 ZT），已授权范围内开发和验证；C0 已完成，8 项/4883B，4 个正文共2500B。当前执行边界见 `.codex-artifacts/task186-p4-scope-a-20261103/development/execution-card.md`。下文保留原准备阶段论证，涉及等待路线确认的文字仅为历史状态。

原准备阶段依据用户“好的 我们继续”完成执行卡准备、仓库源码及已有本地证据核对。没有新读 ZT 资源正文、枚举目标目录、修改目标 settings/binding/profile、启动 Unity、调用 Provider 或执行索引。上一片真实无 Base 冒烟及已知取证缺口见[收口报告](../../.codex-artifacts/task186-p4-zt-smoke-20261103/closure.md)。本卡是待确认方案，不能宣称真实构建已冻结或完成。

## 1. 已核实的执行约束

1. 正式 worker 只接受 Full reconcile，不接受 TargetPaths/SubtreePrefixes 等增量计划作为缩小范围的方法。生产 job 从 `configuration.Roots` 解析物理 roots，先为这些 roots 扫描/发布 Manifest，再将同一 roots/excludes 交给 FormalBase。worker 后续只选 Material/Animation 并不代表 Manifest 不扫描其他类型。
2. 目标当前绑定 roots=`Assets`。直接按现有 Index 按钮会沿当前配置 roots 构建，不能将它描述为两资源有界运行。
3. 正式 Provider 能力上限：单 source 1,048,576B，单 meta 65,536B，最多128资源，source合计33,554,432B。Formal Base profile UI 的输入4GiB/单源4GiB是外层worker护栏，不能覆盖这些更严格的Provider上限。历史 `dadian_jiesuo1.anim` 1,133,130B 超限；历史 sample-2 13,496,335B也超限。本卡不提议提高产品限额。
4. 改 `ProjectSettings/UnityResDBSettings.json` 后直接 Initialize 会因现有 formal binding 与 authoritative settings 不符而拒绝，提示使用 explicit reviewed transition。不能直接改写 project.json 或用反射绕过。
5. 已有 binding transition 核心不只是替换 roots：配置不兼容时可能重置开发队列/增量应用状态；按已有归属规则保留绑定历史、处置旧 ack/owner/status，并退役旧profile/激活ack。当前普通 Initialize 入口没有提供直接改变既有 formal roots 的用户流程。若走原ZT，应另冻结显式转换的开发清单、所有写入/归档/删除清单和回退语义，不能把它当成本卡已授权的普通配置修改。
6. 正常 UI `First Full Index` 实际提交 `full_rebuild_v2`，adapter 会将它准入 FirstFull/ManualFull，formal host 仍走正式 job；不是因为按钮标签而提交 `full_index`。既有显式崩溃后发布恢复只接受 full_index，不能承诺本轮 full_rebuild_v2 失败后可走该恢复通道。本轮首异常停止，不注入崩溃或自动恢复。

源码依据：`Tools~/project-service-poc/.../IndexWorkerFormalBaseBuild.cs` Validate/SelectFormalRecords，`ProductionProjectService.cs` ProductionIndexJob.RunAsync/ProductionSourceRootResolver/ProductionManifestScanner；`Tools~/unity-yaml-provider-poc/.../UnityYamlFormalBaseProducer.cs:27-30`；`Editor/Control/UnityResDBExternalControlStore.cs:225-252`；`UnityResDBProjectBindingTransition.cs:216-298,560-649`；`UnityResDBProjectWindow.cs:661-703`。完整源hash在本片 artifact 中冻结。

### 排除项判断的更正

准备过程一度口头称当前 `**/AIWork/**` 会被 IsLogicalRoot 拒绝，逐行复核后确认此断言不成立：该函数没有拒绝 `*`，此字符串通过它的语法谓词。Manifest 排除使用 EditorCoverageMatcher，formal选择阶段使用路径前缀；不能仅由当前谓词推断通配符全链路支持或拒绝。本片不进行排除语法全面审计。建议候选窄 roots 采用 excludes=[]，无需解决现有通配排除含义即可定义本轮边界；原ZT配置不在准备阶段修改。

## 2. 候选资源与证据来源

建议共同逻辑 root：`Assets/GameResources/Art/Role/NPC/zongemn/kun/tex`。

| 类型 | root下相对路径 | 历史大小 | 当前结论 |
| --- | --- | --- | --- |
| Material | `Materials/kun_mat.mat` | source821B/meta188B | TASK-183原样封存、后续语义/开发接线有证据；当前源仍需重新核对 |
| Animation | `kun_youzou_anim.anim` | source1303B/meta188B | TASK-183历史metadata清单存在；未准入此新样本语义、无已确认GUID/hash/独立事实预期 |

历史Material source SHA256 `db9fb5c4639f50dd8701e526148fb90e2e7420640f9ad908034e2d3a7ec8f1ba`，meta SHA256 `2dff159d91be488ef24e00496a9b085e39d5d072fff0962d551f26aca3a23819`，GUID `182f5a4ec022cfe479726743102b2172`。这些是历史封存身份，不当作当前源确认。

来源：`.codex-artifacts/task183-reference-resource-discovery/task183-role-discovery-20261028T151538Z/metadata-inventory.json` 的精确两条记录，以及 `.codex-artifacts/task183-material-admission/task183-material-admission-20261029T090000Z/{admission-report.md,copy-admission-receipt.json}`。本片仅读取本地既有证据，没有重扫 Role 或 Assets。

## 3. C0：下一步可独立批准的有界只读准入

新 RunId、独立证据目录；先确认目标相关进程/待办为空、正式active仍缺失、包/runtime/profile/settings/binding仍与上片一致。先冻结工具与下面的确切边界，再访问资源。首次异常停止，不自动扩大范围/换样本/重试。

- 只读枚举上述 `kun/tex` 目录及后代的名字、类型、size/mtime，最大256项、最大深度4、120秒；所有普通文件声明长度合计不得超过128MiB。只允许此root及它的祖先安全校验，不枚举父/兄弟目录，不跟随reparse。
- 仅打开表中两asset及各自meta，共4个确定文件；每asset≤1MiB、每meta≤64KiB、合计正文读取≤2.125MiB。采集原始字节、hash/GUID、mtime，读取前后状态稳定且句柄关闭。Material若与历史封存不符即停止，Animation属于新准入身份，不假造历史hash。
- 候选目录内若出现任何额外mat/anim、缺失meta、重名/冲突GUID、未知/越界成员、目录超预算，停止并报告，不顺手加入构建。其他文件只做metadata清点，暂不读取纹理/模型/脚本或解析引用目标。
- 对新Animation和已知Material先冻结本地独立词法预期，明确facts/diagnostics/deferred及schema/策略，不能把未来candidate输出作为真值。小Animation允许事实为0，但必须明确这是基本读取/空引用样本，不能借此宣称脚本/PPtrCurve/事件引用覆盖。两个历史稀少引用样本继续用户延期。
- C0不调用Provider/candidate/parser，不写ZT、不复制资产进入ZT、不改变绑定、不启动Unity/Sidecar/MCP、不创建索引或Base。若后续独立词法清点需要开发工具，另列工具范围及生成控制；C0本身不自动授权真实语义调用。

## 4. 构建环境路线必须先选定

| 路线 | 具体影响 | 能证明的范围 |
| --- | --- | --- |
| A 原ZT工程 | roots改为上述窄root、excludes=[]，保留project_id但settings/config hash改变；需要显式reviewed transition入口，完整审阅旧状态处置并备份，之后重新通过UI激活Formal Base。应先做最小入口设计/允许文件清单与必要验证，再重新打包安装；当前准备不实施这些工作。 | 原ZT身份下的真实生产构建/发布/查询；验证期间必须保持窄配置，新Base不能在悄悄恢复宽配置后继续当作可用库 |
| B 独立最小Unity验证工程 | 新目录、新project/instance身份，沿原逻辑路径复制准入的4个文件，只安装同一ResDB候选/runtime，用固定Unity启动、真实UI初始化/激活/构建。须明确新建文件/runtime安装/Unity缓存副作用；不克隆整个ZT、不接触ZT历史状态，不把它伪装成原ZT。 | 真实资源经正式安装/Unity/worker链路，但原ZT带数据验收仍保持NOT_ESTABLISHED |

推荐由用户按验收目标选择：若坚持本阶段关闭原ZT的数据链路，采用A并接受明确的绑定转换工作；若优先低维护成本地验证正式管线，采用B且保留原ZT数据验收缺口。两条不能混称同一验收结果。不得通过换Library/ResDB根、删除原绑定、手造active/claim来绕过决策。

## 5. C1构建卡的待冻结内容

在C0成功且路线确认后，再将下面各项填成精确值并冻结，当前不执行：

1. 固定工程/exe/包/runtime/hash、实际roots/excludes、新settings/config身份、源目录全metadata清单、两source/meta hash/GUID、独立预期、profile和所有写入路径。发布根使用该工程正式 `Library/ResDB/service/external-v1/runtime/worker/index`；新manifest/worker job/staging/generation由真实入口创建，不手造。
2. exactly一次UI First Full Index；建议显式配置stop budget 120秒，整体外部观察上限180秒（需要核对该命令到formal host的预算传播后才能冻结）；profile仍parser1，Provider能力上限不改。Manifest总枚举限额依据C0清单，预期正式资源恰2、无额外类型被当成Base。
3. 从用户准备点击前到实际终态保持可等待人工操作的被动观察器，start timestamp使用原始ISO字符串；采集原始index request/claim、manifest receipt、worker request/result/audit、lifecycle/ack、process identity和generation manifest/active，观察过期不要求重复提交。明确有限等待期和缺失证据状态，避免重演上片180秒窗口过早结束。
4. 要求完整候选、恰一worker、UUID BuildEpoch/源hash/逻辑路径/schema贯通、published generation一致、coverage.ExpectedCount=CompleteCount=2及roots/excludes一致。主SQLite user_version=5，Base自有schema按正式v1，两层职责不混淆。
5. 同一generation下status available=true，两个GUID的get_base require_fresh=false成功；保存原始v2与UI，逐项核对事实/诊断/延期和int64身份，不只看ok=true。watermark未观察时如实报告，不声称fresh。
6. 正常关闭本轮Unity，按真实PID/start identity观察closing及service/worker退出，从首次closing观察起15秒；保留证据缺口。失败不自动杀进程、恢复claim、重跑、改预算或放宽能力。若成功发布后终态记账失败，保留库和claim另行对齐恢复，不能重复构建。
7. 运行前后输入hash、settings/binding/runtime/库hash、定向VCS状态及原工作区改动保全。没有旧正式库的缺失状态不得通过导入fixture或改写active绕过。MCP consumer、全Assets FullBuild、性能及生产发布仍独立。

## 6. 本片交付与下一决策

本片交付可审阅的C0范围、候选来源、正式入口限制、两条环境路线及C1待冻结检查表。仍需选择A或B；选择同时可以批准先执行C0有界只读准入。目标配置变更、真实构建或Unity启动应在对应路线具体卡冻结后执行，不能从本片“继续准备”推导出授权。
