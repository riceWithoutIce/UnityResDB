# TASK-186 P4：真实 Unity 最小冒烟准入卡

日期：2026-11-03。当前状态：`B_BEHAVIOR_OBSERVED_WITH_EVIDENCE_LIMITS / SESSION_CLOSED`。以下 A、准备及失败阶段描述为历史记录，最新结果见第 7 节与收口报告。

本卡先依据用户“继续”完成仓库侧准备，随后依据用户“同意”完成 A 的有界目标只读核对。未修改或启动 ZT 工程。旧 P4-07 准入卡记载的 formal 启动参数缺口已由后续实现替代，本卡记录当前准入顺序。A 的实际结果见[只读报告](../../.codex-artifacts/task186-p4-target-admission-20261103/assessment.md)。

## 1. 已确认基线

- `task186p4recovery20261102d`：普通 production graph 构建 0 warning/error，38 项隔离控制通过。
- formal service 参数、v2 readiness、显式已发布 formal v5 full_index claim 恢复，以及当前 host worker 启动/取消问题已在隔离范围收口。
- 准备时复核该次冻结的 460 个源码输入，漂移为 0；仓库 dirty 为 92 项，本卡新增前统计，保持原样。
- 普通构建目录存在 `UnityResDB.Sidecar.exe`；这只证明本机构建产物存在，不证明 runtime 发布包、自包含依赖、manifest 或目标工程安装有效。
- 证据：`.codex-artifacts/task186-p4-readiness-recovery-20261102/attempt-d/{closure.md,frozen.json,execution-result.json,closeout-integrity.json}`。

## 2. 两步执行边界

### A：目标只读准入核对（已授权并完成采集）

候选工程固定为 `F:\work\ZT\Client`。仅读取下列明确路径及其直接解析出的文件，单文件控制文档上限 4 MiB；缺失记为缺失，不递归搜索工程。

| 范围 | 要确认的内容 |
| --- | --- |
| `ProjectSettings/ProjectVersion.txt` | 精确 Unity 版本；不把 generated fixture 的版本当作目标版本 |
| `ProjectSettings/UnityResDBSettings.json` | project/instance/settings hash、roots、excludes、正式生产协议 |
| `Packages/manifest.json`、`Packages/packages-lock.json` | ResDB 包来源及实际指向；只跟随已识别包路径，核对与冻结源码关系 |
| `Library/ResDB/runtime/active-runtime.json`、由其指向的 manifest、launcher、文件清单 | RID、版本、distribution 路径、文件哈希、入口和依赖；使用既有 runtime resolver 规则解释，不执行 launcher |
| `Library/ResDB/control/external-v1/project.json`、`editor-session.json`、固定 request/claim/ack 槽、`status/project-service.json` | 当前绑定、会话、未完成操作和错误；按源码确认实际文件名，缺失不创建 |
| `Library/ResDB/service/external-v1/service-owner.json`、`execution-profile/active.json` | owner PID/start time/入口、正式 profile 与 parser concurrency=1 |
| `Library/ResDB/service/external-v1/runtime/worker/index/active-generation.json` 及其当前 generation manifest | schema、generation、绑定及现有库类别；本步不扫描历史 generations、不整库读取 |
| 进程元数据 | 仅目标路径匹配的 Unity/service/worker 的 PID、启动时间、命令行；不停止或接管 |

A 的产物必须列出：精确 Unity exe、目标包来源、全部路径身份、当前 runtime/库/claim/profile 状态、需要写入的具体文件和备份方式、资源查询候选 GUID 的来源。任何这些事实在本卡准备时均未确认。

A 不执行 Unity、Sidecar、MCP 或 Provider；不改注册/配置、不安装/发布 runtime、不激活 profile、不读整个 Assets、不创建目标工程文件。现有 scoped 资源采集授权不扩张为整个工程或控制目录操作授权。

### B：安装准备与 Unity 冒烟（A 完成后再冻结实际操作）

只有 A 确认现有环境满足条件，或用户明确接受列出的必要变更后才执行。当前不预填安装命令或默认覆盖操作。

1. runtime 缺失/旧版：先审阅现有 `Tools~/resdb-mcp/scripts/Publish.ps1` 与 `Install-ClientRuntime.ps1` 的真实参数、发布文件清单及影响，冻结 distribution 哈希和目标写入清单，再安装。不能把普通 build 目录当成已验收发布包，也不能覆写正在被使用的 distribution。
2. binding/profile 不满足：列出具体差异；Initialize Project、adoption、roots/excludes 修改、profile 激活分别写清影响。现有默认 profile 不隐式改变。
3. 已有旧/dev/未知 active：保留原文件，停止本次准入，不迁移、不回退、不挪走以绕过拒绝。若另需空白工程副本或隔离 ResDB 根，先核对现有代码支持情况并单独冻结方案。
4. 已有 owner、残留请求/claim 或恢复待办：停止启动；不杀现有进程、不自动执行 Complete Published Command。首轮不注入真实崩溃状态。
5. `Assets`/包源码安装关系必须确认。Unity 编译与导入会修改 Library、Temp、Logs、obj、UserSettings 等工程状态；这些实际副作用必须在 B 授权中列入，不能称为纯只读启动。准备前快照需覆盖项目版本控制状态和指定配置文件。

## 3. 首轮冒烟检查顺序

先分配新 RunId 并保存前态；首个非预期失败停止，不在同一 RunId 修复重跑。

| 控制 | 合格证据 |
| --- | --- |
| U1：Unity 编译及空闲 | 精确工程/exe/版本一致，包已实际载入；无 ResDB 相关编译错误，非 compiling/updating，无意外升级或重导入要求 |
| U2：Project Control 启动/readiness | `Tools/Unity ResDB/Project Control`；用户可见 readiness 结果；项目本地入口命令含 `--formal-base`，owner/pipe/project/instance/config 一致，3 秒单次与 30 秒总体预算内完成；不触发索引 |
| U3：status | `Published resource Base` → Status only → Read Base；保留原始 v2 返回及 UI 结果；区分服务可通信与 Base available |
| U4：get_base（有基线） | 仅查询 A/B 冻结的一个 Material 和一个 Animation GUID、`require_fresh=false`；核对 generation、身份、coverage、事实/诊断/延后字段；无新 worker 或数据库写入 |
| U4-empty：get_base（无基线） | `available=false/reason=no_published_base` 属于合法 status；若使用已冻结候选 GUID，get_base 应明确 unavailable，不能标为成功读取资源。U4 成功读取记为 NOT_ESTABLISHED，留给后续有界构建阶段；不以生成库替换真实库 |
| U5：退出及状态保全 | 用户保存/退出 Unity；观察 editor-session closing 及本次 owner 正常退出，PID/start time 对应；退出预算暂定 15 秒，超时记失败并保留现场，不按进程名终止；查询前后 active/manifest/database 哈希不变，未新增 worker 请求 |

关闭 Project Control 窗口不等于 Unity 退出；supervisor 的进程句柄 Dispose 也不证明服务已退出。验收必须观察实际 PID 状态。本次不关闭用户原本打开的 Unity；若需利用已有会话或退出它，B 中明确该选择。

## 4. 写入与停止边界

首轮产品业务动作限定为 readiness、status、get_base、会话正常退出。允许的目标写入须由 A 后实际清单决定：Unity 自身导入/日志/编译缓存，ResDB 会话/owner/状态日志，以及用户批准的 runtime/binding/profile 准备项。查询不应新增 index worker、generation、active 或 DB 内容。

首轮不触发 Full Index、FullBuild、refresh、增量任务、资源改写、真实 claim 恢复或故障注入，不登记/修复 MCP。实际 MCP consumer 验收另开控制项；已有本会话 `mcp__unity_resdb` 工具可见性不证明它绑定到目标工程，也不准据此试调用。

停止条件：身份/包版本不一致、runtime 无法验证、待办 claim/owner 冲突、旧 active、任何非预期索引/worker、启动超预算、编译错误、协议/DTO 错误、目标外写入或退出未闭合。保留原日志和首因；只关闭本轮明确创建且身份核对成功的进程，异常终止动作需要另行明确方案，不误停外部进程。

## 5. 当前结论与授权点

本卡已完成 A，RunId 为 `task186p4targetreadonly20261103a`。旧 runtime 清单内 244 个文件和 manifest 哈希一致，现有 project/instance/settings/config 绑定独立复算一致，控制文档采集前后无漂移。目标仍使用 TASK-170 包/runtime、development_validation profile；固定正式路径无 active，精确 Unity exe 尚未定位。因此当前结论为 `REAL_UNITY_NOT_ADMITTED`，不能开始 B。

下一阶段具体差异、备份文件和切换预览已写入只读报告。随后用户“ok 继续”已授权仓库内 distribution 准备，`task186p4release20261103a` 已完成：新 release 为 `task186-p4-smoke-20261103`，144 个 package 文件、244 个 runtime 清单文件校验通过，706 个包内输入无漂移，目标安装未执行。见[发布包收口](../../.codex-artifacts/task186-p4-release-20261103/closure.md)与[安装预览](../../.codex-artifacts/task186-p4-release-20261103/install-preview.md)。

随后用户“好的 继续”授权继续安装准备：精确 exe 已定位为 `F:\unity\unity-2022.3.47f1\Editor\Unity.exe`，ProductVersion 与工程一致。激活调用链核对发现 Editor registry 缺少 formal_base，UI 无法选择或识别该 profile，故当前候选暂停安装。见[具体缺口、激活顺序和窄修复提案](../../.codex-artifacts/task186-p4-install-preparation-20261103/assessment-and-repair-proposal.md)。

用户随后“同意”批准窄修复与重新打包。Editor profile 注册已补齐；`task186p4profileui20261103b` 的 18 项 linked/production-registry/generated-activation 控制通过，新候选 `task186-p4-profile-ui-20261103` 分发校验通过。首次 driver fixture 漏建目录的 STOP 原样保留，不改写结果。见[修复收口](../../.codex-artifacts/task186-p4-profile-ui-20261103/closure.md)。

[B 最终具体执行卡](../../.codex-artifacts/task186-p4-profile-ui-20261103/B-install-smoke-card.md)已补齐 exe、实际新包/hash、显式 profile 激活顺序、目标写入备份和无 Base 冒烟边界。目标安装、profile 激活与 Unity 启动仍未授权；本次源码/隔离 PASS 不替代真实 Unity 验收。

准备来源中原有 P4 边界明确写道：真实工程 project-local settings/runtime/control 在准入时才允许读取，Unity/真实 IPC/MCP/Provider/FullBuild 需要独立控制。因此不把本次“继续准备”扩张为启动或修改真实工程。

## 6. B 已授权后的实际执行结果

用户随后“ok 继续”授权 B0–B3。`task186p4ztsmoke20261103a` 在 B0 误按 Git 采集版本控制身份时 STOP，目标写入/安装/Unity 启动均为 0；只读核对确认目标实际为 SVN 工作副本后，使用新 RunId `task186p4ztsmoke20261103b`，不扫描 Assets。

attempt b 已通过 B0，并安装且验证新 runtime 的 244 个清单文件，切换 runtime 指针。B1 切换包 manifest 时，执行脚本向 `File.Replace` 传入空备份路径，出现 `The path is empty. (Parameter 'path')`，已按首异常规则 STOP。本次未改写脚本或重跑，未启动 Unity、未激活 profile、未执行查询或索引。

当前 runtime 指针为新候选，包 manifest/lock 仍为 TASK-170，暂不满足 Unity 启动准入。profile/settings/control/旧 ack 保持备份值，旧 runtime 保留，无目标关联进程。已保存全部前后证据，并在仓库隔离文件验证显式备份路径的修正调用；下一次应以新 RunId 从部分安装状态继续，仅切换 manifest，不重复安装 runtime。详见[attempt b STOP 收口与具体续接方案](../../.codex-artifacts/task186-p4-zt-smoke-20261103/attempt-b/closure.md)。B 尚未完成，真实 Unity/status/get_base/退出验收均未建立。

## 7. attempt-c 实际最小冒烟与退出收口

用户讨论并同意执行脚本窄修复后，新 RunId `task186p4ztsmoke20261103c` 复核现场，复用已安装 runtime，以明确备份路径原子切换 manifest；真实 UPM lock 同步且仅 ResDB 来源变化。固定 Unity 已启动并载入新包、完成 ResDB Editor 程序集编译。用户提出代为操作界面后，Formal Base 的选择/提交/确认及查询/正常退出均由用户执行，agent 只读采集。

真实 active 与 ack 确认 formal_base/v1 epoch2、configuration SHA256 `ed85f7627aac8fd938415ed455066a1e4a321f15593b88c4a4fe7d5031fbd307`；服务进程使用新 runtime 且带 `--formal-base`。status 原始 v2 响应身份一致、available=false/no_published_base；两个历史候选 GUID 的真实 UI 均显示 query_unavailable。无正式 Base，未建立成功读取证据。

用户正常退出后，独立编号的只读退出观测 `task186p4ztexit20261103b` 观察 closing，约 2.95 秒内本轮 service 与 Unity 均退出，符合从首次 closing 观察起 15 秒预算。最终 owner/status stopped、无目标关联进程、固定 request/claim 或 active-generation；新旧 runtime 各 244 文件、390 发布文件、706 源码输入无漂移，原 95 项 dirty 状态清单保全。

本轮结论为行为已观察且会话已闭合，保留三类主要取证限制：激活瞬态 request/claim 未捕获；两个 get_base 缺原始 wire/request_id；readiness 的 3s/30s 实际时长未测。首次退出观测工具时间反序列化误报保留，以新观测编号修正，无业务重跑。故不声明执行卡全部证据齐全或完整 P4/生产发布 PASS。详见[本轮完整收口与证据限制](../../.codex-artifacts/task186-p4-zt-smoke-20261103/closure.md)。

## 8. 下一片有界 Base 构建准备

用户继续后完成[真实有界 Base 构建准备卡](TASK-186-p4-bounded-base-preparation-20261103.md)，只读核对源码和本地历史证据，未新读目标资源或启动构建。已确认当前Assets roots不构成两资源边界、旧Animation超过正式Provider每资源1MiB上限，且直接改settings再Initialize会被拒绝，显式绑定转换涉及既有状态重置/退役。已有历史metadata提供共同kun/tex root下821B Material和1303B Animation作为待重新准入候选；C0的具体只读范围/预算、原ZT转换与独立工程两条路线及C1待冻结项均已列明。当前状态为准备完成、等待构建环境路线选择，不自动进入配置修改或真实构建。
