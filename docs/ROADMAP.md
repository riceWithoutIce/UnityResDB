# UnityResDB 路线图

> 当前产品基线使用项目外部只读解析 `.meta` 与 allowlisted Unity YAML 的
> source-visible reference graph。旧的逐资源 AssetDatabase 全量生产路线已停止
> 作为生产方案；其中已经验证的查询、SQLite、MCP、隔离和恢复能力只有在符合
> 当前外部源契约时才复用。

本文只记录通用产品边界、阶段和验收方法。具体消费者名称、资源路径、运行 ID、
哈希、进程或实例身份、端点和现场性能数据不进入版本库，统一保存在忽略的
`Library/ResDB` 报告或外部验收记录中。

## 1. 产品目标

UnityResDB 为大型 Unity 项目提供项目隔离、可维护的资源引用索引，使 AI 和编辑器
工具无需反复扫描资源即可完成：

- 按名称、路径、GUID、资源类别和覆盖状态搜索资源；
- 查询资源的直接与递归依赖；
- 查询资源被哪些资源直接或递归引用；
- 在后续版本与代码、脚本和业务配置索引联查动态引用。

v1 正确性定义为：在明确声明的 Roots、Excludes、源格式、字段和关系类型内，
100% 提取 source-visible 引用，并让不支持、不透明、缺失、排除和失败的输入保持
可观察。它不宣称与 `AssetDatabase.GetDependencies`、Importer 或运行时语义完全
等价。

首期不处理字段级查询、sub-asset 精确身份、字符串动态引用、Shader include、
Lua/配置引用、全文搜索或 embedding。上述能力需要独立的版本化契约。

## 2. 冻结架构边界

### 2.1 进程与所有权

```text
Unity Project Control Window
  -> explicit initialization and first-full authority

Project Service
  -> Manifest/Reconcile and Unity import-callback queue
  -> at most one external Index Worker
       -> Stable Reader
       -> one selected Parser engine
       -> .meta / Unity YAML Providers
       -> bounded FactBatch channel
       -> one Aggregator and SQLite staging writer
  -> validate and atomically publish one immutable generation
  -> one shared Query Manager and read-only SQLite connection

AI client
  -> lightweight fixed-project stdio bridge
  -> project-local IPC
  -> bounded read-only query tools
```

- 项目初始化和首次完整索引必须由可见的 Unity Window 显式触发。
- 初始化后，一个 checkout 只有一个重型 Project Service，并且同时最多运行一个
  Index Worker。
- Parser 并发是单 Worker 内的有界线程池，不按文件、工具、请求或客户端创建进程。
- 一个 Project Query Manager 统一拥有有界队列、数据库 worker 和一个已验证的
  只读 SQLite connection。
- 每个客户端可以有轻量 stdio bridge，但 bridge 不打开数据库、不扫描资源、不缓存
  generation，也不执行构建或修复。
- Unity 主线程不承担生产解析、SQLite 写入或 MCP 查询。

完整边界见 [External Source Reference Index v1](contracts/external-source-reference-index-v1.md)、
[Index Worker Control v1](contracts/index-worker-control-v1.md) 和
[Production Project Runtime v1](contracts/production-project-runtime-v1.md)。大型 Unity YAML
的分级时间预算见 [Large Unity YAML Budget v1](contracts/large-unity-yaml-budget-v1.md)。

### 2.2 项目与 checkout 隔离

- `project_id` 是版本控制内的稳定项目身份。
- `instance_id` 绑定当前 checkout，不提交版本库。
- MCP 和所有重型进程必须显式绑定并校验一个项目根。
- 数据库、staging、runtime、lock、log、report 和控制状态全部位于该 checkout 的
  `Library/ResDB`。
- 不在用户目录保存项目数据库，不运行全局 daemon，不监听网络端口。
- ResDB MCP 的默认传输保持项目绑定的 stdio，不因 Full Rebuild 性能或 Unity MCP
  版本引入 HTTP；本机 loopback HTTP 仅作为后续 Relay/Controller 的独立候选，
  需要单独验证项目路由、断线重连、端口生命周期、隔离和清理，不能成为 ResDB
  功能或性能验收的硬门槛。
- 项目级 MCP 配置只能由显式 Unity Window 动作管理；安装、查询和后台维护不能改写
  用户级配置。
- 不同 checkout 不能隐式发现、复用或清理彼此的数据。

### 2.3 源范围与图语义

- `.meta` 提供资源身份以及明确纳入契约的外部对象引用。
- 版本化 Unity YAML allowlist 的初始强制集合包含 `.prefab`、`.unity`、`.mat`、
  `.asset`、`.anim` 和 `.controller`。
- `.cs` 和 `.shader` 只读取 `.meta` 身份，作为可搜索且可接收入边的
  `reference_target`，不读取其源码或产生出边。
- 二进制资源在具有合格 `.meta` 时是可搜索的 opaque node；其出边覆盖必须明确标记。
- 文件夹不是图节点。缺失 `.meta`、缺失 target、Package 不可用、解析失败或明确排除
  都必须产生可观察状态，不能静默消失。
- 存储方向始终是 source 到 dependency；`References` 反向遍历同一组边。

Roots 和 Excludes 在文件进入 Parser 前应用。绝对排除规则无效，路径规则不能隐式
扩大到其他 checkout、PackageCache 或用户目录。改变支持格式、字段、关系类型、
Evidence、失败含义或 completeness 规则时，必须升级 coverage/schema 版本并完整重建。

## 3. 数据与协议

核心记录包括：

```text
AssetIdentity
  guid / logical_path / extension / resource_class / node_kind

ReferenceFact
  source_guid / target_guid / relation_kind / evidence

FileAttempt
  stable identity / coverage / outcome / diagnostics / provisional counts

IndexState
  project_id / instance_id / schema and coverage versions
  generation / sequence / completeness / freshness
  lifecycle / resource observations / last error
```

GUID 是文件级主身份，逻辑路径是可变属性。Provider 只产生临时 Facts；Aggregator
在 identity、coverage、Evidence、图结构、SQLite integrity 和 publication receipt
全部通过后才发布不可变 generation。失败、取消、hard pressure、source drift、receipt
不匹配或存储异常都不能暴露部分 Facts，旧 generation 必须保持可读。

生产默认只接受 `valid_complete`。任何 `valid_degraded` 或 coverage filter 都必须来自
显式、通用、版本化的产品策略，不能由某个消费者的 limits profile、一次超时或现场
数据临时启用。

## 4. 生命周期

### 4.1 初始化与首次完整索引

1. Unity Window 校验项目身份、Roots、Excludes、Provider 和项目级 runtime。
2. 用户显式初始化项目并启动首次完整索引。
3. Project Service 生成有界 Manifest，Worker 对每个 source/meta pair 做稳定读取。
4. Parser 和 Provider 流式产生临时 Facts，Aggregator 构建 staging SQLite。
5. 完整校验 candidate、receipt、数据库与项目身份。
6. 原子切换 active generation；旧读 session 继续固定在原 generation。

安装 Package、修改 settings、调用 MCP、打开 Editor 或收到 Unity 导入回调都不能替代
步骤 1-2 的显式权限门。

### 4.2 自动维护（Full Rebuild v2 目标）

- Unity 负责资源发现、导入时机、`.meta`、GUID 和导入回调；ResDB 只消费
  `AssetPostprocessor.OnPostprocessAllAssets` 产生的路径观察。
- Full Rebuild v2 不运行操作系统文件系统 Watcher，不轮询源树，也不从“没有收到回调”推断
  离线变化。Editor 未聚焦或关闭期间的外部变化，等待 Unity 重新聚焦或打开后的导入循环。
- Full Rebuild 期间，已收到的回调进入有界更新队列；Full Rebuild 拥有索引执行权，发布
  基线后再串行处理队列，不启动第二个 Worker 或多轮重建收敛。
- 修改、移动、GUID 替换和删除由 Unity 回调提供路径线索，最终 GUID、关系和删除语义仍由
  更新任务核对。
- 已知的回调写入/队列失败才进入错误处理；没有回调本身不产生 stale 或 unknown 诊断。
  用户怀疑遗漏时，显式手动 Full Rebuild 是 v2 恢复路径。

当前已激活的 Full Rebuild v1 仍遵守其历史 Watcher、最终 Inventory 和有界收敛合同。
本节描述 v2 未激活的产品目标，不改变现有 Runtime 行为。

### 4.3 恢复与停止

- lock、heartbeat、PID/start identity、command slot 和 staging ownership 必须可验证。
- Editor reload、Service 重启、Worker 异常退出和 publication crash window 都必须幂等恢复。
- 只清理能够证明由当前 checkout、当前组件拥有的生成物。
- 取消、内存/CPU/磁盘压力、总阶段超时或单文件超时必须在有界时间内停止工作，并保留
  旧 active generation。
- 源资源、`.meta`、Packages、ProjectSettings、VCS 文件和用户凭据绝不属于恢复或清理
  目标。

## 5. MCP 契约

首期只读工具：

- `resdb_status`
- `res_search`
- `res_get`
- `res_dependencies`
- `res_references`

查询使用固定项目、批量优先、有界成员数、有界结果、有界深度、稳定排序和
generation-bound cursor。查询不能接收项目切换、绝对路径、SQL、shell、build、refresh、
reconcile 或 repair 请求，也不能调用或等待 Unity/AssetDatabase。

replacement build 期间继续读取旧完整 generation。`require_fresh=true` 是快速读前置条件，
不等待新 generation。队列溢出、超时和取消必须返回稳定错误，不能通过增加进程、连接、
线程或无界任务缓解压力。

## 6. 大型结构化 YAML 决策

批准一个有限的“大型结构化 YAML 独立处理通道” POC，边界如下：

- 普通通道和大型文件通道使用同一个 YamlDotNet Parser、同一 Provider、Fact/Evidence
  契约和临时提交边界。
- 大文件读取阈值只选择稳定读取和文本供给方式，不自动改变解析预算。只有独立、通用、
  版本化的 `large-unity-yaml-budget/v1` profile 可以为合格 Provider 类型选择更大的有界
  单文件时间预算。
- 分级预算只调整合格文件的时间边界；内存、CPU、磁盘、阶段、取消、正确性和共存预算
  仍是独立硬门禁。
- 大型通道通过一个强身份 handle 同时向 SHA-256 和 Parser 解码供给字节，并在 EOF
  复核长度、哈希及 handle/path identity。
- 当前不集成场景专用或大型文件专用第二 Parser，不提供 runtime Parser fallback。
- 只有当同一 Parser 基线违反已锁定的正确性、资源、取消或共存边界时，才评估严格
  Unity streaming Parser challenger；评估与集成必须是独立决策切片。
- POC 和生产代码都不物理切分、复制、重写、重导、预处理或修改大型源资源来制造通过
  结果。

[Unity YAML Document-Range Parallelism v1](contracts/unity-yaml-document-range-parallelism-v1.md)
完整 boundary-index POC 已按锁定门禁拒绝。它要求在任何 Parser lane 启动前顺序完成完整
SHA-256、UTF-8 校验和全部 document boundary index；锁定尝试在完成该前置索引后达到共享
deadline，未完成 range 解析并提交零 Facts。该结果不重试、不提高 deadline，也不通过改变
lane 数重新解释。

历史上默认关闭的
[Unity YAML Size-Targeted Document-Range Parallelism v2](contracts/unity-yaml-document-range-parallelism-v2.md)
有限 POC 已被其锁定代表性尝试拒绝。v2 把逻辑 range 数与并发 worker 数分离：达到 `256 MiB`
的 `unity_yaml_scene` 按 `128 MiB` 目标大小规划 range，每个候选切点只在前后各 `16 MiB`
窗口内校准到完整 Unity YAML document header。小于 `64 MiB` 的尾段仅在合并后不超过
`192 MiB` 时并入前段；逻辑 range 最多 `32` 个，同时运行的 worker 和 range 最多 `4` 个。

v2 不再保留全部 document boundary，也不等待完整文件扫描结束后才启动 Parser。一个顺序
完整性任务与固定 worker pool 在同一 120 秒 deadline 内并发运行：完整性任务通过同一锁定
handle 计算标准 SHA-256、校验 UTF-8/envelope，并在到达每个已规划切点时渐进发布全局
document ordinal 和物理行号基值；range 获得基值后即可进入有界队列。所有 Facts/Evidence、
诊断、range receipt、source/meta 身份和资源账本仍必须完整汇总，任一失败整文件提交零
Facts。source 上限、Working Set 上限和 spill 上限分别锁定为 `2047 MiB`、`1 GiB` 和
`1 GiB`，不按 range 或 worker 数倍增。

[Unity YAML Isolated Document-Range Parallelism v3](contracts/unity-yaml-document-range-parallelism-v3.md)
移除了 v2 的共享 runtime queue 与单 Aggregator：四个独立 worker 各自持有 Parser、source
handle、batch 与 spill，全部结束后才按 range 顺序汇总。锁定代表性尝试证明四路 Parser
真实重叠且无 peer/shared-queue wait，但未在共享 deadline 内完成全部 ranges，因此固定四路
配置被拒绝。随后生成数据 closure 通过，只证明隔离架构和确定性汇总成立，不改变代表性
失败，也不批准生产集成。

已接受新的设计合同
[Unity YAML Automatic Document-Range Parallelism v4](contracts/unity-yaml-document-range-parallelism-v4.md)，
其生成数据实现已完成 profile、Provider admission、自动 planning、capacity/start gate、回滚收据、
独立完整性与确定性汇总、校准及 fault injection。首个锁定 Scene profile 的一次性代表性尝试
在 bounded planning 阶段被拒绝，未启动 worker、Parser 或完整性通道，也未改变生产策略。
v4 只配置
`parallel_activation_threshold_bytes`、`target_range_bytes`、
绝对 boundary/tail/merged-range 限制及资源预算；不配置 worker 或 Parser 数量。最终完整
document range 数直接决定 worker 与 Parser 数，保持 `1 range = 1 worker = 1 Parser`。
`ceil(size / target)` 只用于预估，最终计划来自锁定 source 长度与 YAML document 边界，
不按百分比切片，也不修改、复制或物理拆分源文件。

v4 引擎保留不可配置的 `32` lane 结构上限；最终 range 数超过上限时明确返回
`parallel_capacity_exceeded`，不得静默压缩并发、改配置或退回普通 Parser。进程内一次只
允许一个大型并行 session，全部资源和 worker context 必须在一次性 start gate 释放前完成
admission/ready；释放后各 Parser 数据通道不得共享队列、Parser、stream、锁、semaphore 或
peer wait。独立完整性通道与 Parser 并发执行标准 SHA-256、严格 UTF-8/envelope 及全局坐标
校验，最终按原始 range 顺序完整汇总。任一失败提交零 Facts、保留旧 active generation、
完整 join/cleanup，并通过结构化 admission receipt 暴露根因、回滚和未释放资源。

该机制按 Provider capability 默认拒绝：首个候选仅为经校准 profile 显式启用的 Scene；
Prefab 预留为下一项独立证据候选但保持关闭，其他结构化 YAML、代码、shader、opaque、binary
和未知类型均不得自动进入。初始 Scene 阈值、target range、内存预留公式及共享资源预算保持
`OPEN`，必须先由生成数据校准和 fault injection 锁定，不能直接继承旧版本或按消费者调参。

当前已接受
[Unity YAML Document-Range v4 Scene Profile v2 Calibration](contracts/unity-yaml-document-range-v4-scene-profile-v2-calibration.md)
生成数据切片。它保留 v4 引擎和 32 lane 硬边界，按绝对 256 MiB 至 2047 MiB 来源大小、
64/96/128 MiB target、4/8/16/32 MiB boundary 窗口、稀疏 document、31/32/33 lane、
高 Fact/diagnostic 密度及 spill/取消/清理门禁分阶段筛选新的 `profile_version = 2` 候选。
它不读取代表性来源、不启用 Scene、不扩展 Prefab；生成通过只允许单独 profile 评审。

`.unity` 仍属于 v1 强制覆盖范围。普通场景使用 30 秒单文件预算；经校准并激活的
`unity_yaml_scene` profile 可以按锁定文件大小阈值选择更大的固定预算。场景达到其有效
per-file timeout 时，应记录为明确的项目覆盖边界：该文件提交零临时 Facts，不把资源归类
为缺陷，也不要求项目组缩小或修改场景。生产默认仍要求 `valid_complete`；预算扩展不
自动授权降级发布。任何 coverage filter 或 degraded publication 都必须来自独立、通用、
版本化且在 status/completeness 中可见的 policy。

预算机制按 Provider 类型保持通用，但 v1 只授权 Scene profile 在校准后启用。
`unity_yaml_prefab` 和其他类型预留 profile 形状但默认关闭；启用它们需要独立的锁定证据
和版本化决策，也不能自动扩大 timeout degradation allowlist。

v1 拒绝已经使
[Manual Large Scene v1](contracts/manual-large-scene-v1.md) fallback 获得启用资格，但尚未
启用。当前 v4 Scene profile v2 的一次性代表性 `FAIL` 已拒绝该版本。该结果不自动改变
manual policy。fallback 仍需显式、版本化启用，默认
`large_scene_mode = automatic`，一次 timeout 或失败不能自动切换模式。`manual` 模式只把
达到锁定阈值的 Scene 在 Parser admission 前标记为
`manual_required`；它不是 `file_timeout`，不会自动重试。普通资产继续维护，旧 Scene Facts
标 stale，新 Scene outgoing coverage 标 unknown。该模式必须与只允许
`manual_required` 的窄范围 degraded publication policy 原子绑定，否则 `require_complete`
仍会阻止候选发布。手动解析只能由 Unity Window 或 Project Service control 显式触发，
只读 MCP 不获得控制能力；成功结果只在下一 generation 中恢复 freshness，Scene 再次变化
后重新回到 `manual_required`。

## 7. 分阶段路线

### Phase 0：协议、隔离与只读查询基础

- 冻结项目/checkout 身份、生成物所有权、Asset/Edge/State 与查询契约。
- 建立不可变 generation、SQLite read index、稳定分页、freshness 和恢复模型。
- 验证项目隔离、旧 generation 连续可读和只读 MCP 边界。

退出条件：协议能表达完整、失败、陈旧、移动、删除、GUID 替换和不支持状态；查询不会
修改项目或跨 checkout 读取数据。

### Phase 1：外部 Stable Reader、Parser 与 Provider

- 冻结 `.meta` 和 Unity YAML 的语法、字段、关系、Evidence 与 coverage 语义。
- 使用 managed Parser 基线完成合成 corpus、异常、取消和资源发现 POC。
- 建立同一 Parser 的大型结构化 YAML 独立处理通道。
- 保留已拒绝的 v1 完整 boundary-index 结果，不重试或调参。
- 执行 v2 固定字节目标、多逻辑 range、最多 4-worker 的 document-boundary POC，验证渐进
  坐标基值、共享 deadline、资源归零、完整聚合和语义等价。
- v2 通过后只进入集成规划；v2 拒绝后 manual fallback 仍只具备显式启用资格。
- 仅在已锁定多维预算失败时触发 strict Parser challenger 评估。

退出条件：声明范围内正确率 100%，所有失败可观察，临时 Facts 不会越过失败边界，
依赖和生成物保持项目本地。

### Phase 2：Aggregator、Worker 与不可变发布

- 建立有界 FactBatch、单 reader/single writer、SQLite staging 和完整 candidate 校验。
- 建立 Worker command、heartbeat、取消、hard pressure、staging recovery 和旧读连续性。
- 将 Parser/Provider/Aggregator 连接为一个外部生产管线。

退出条件：成功只发布完整且一致的 generation；任何 fatal failure 保留旧 active，
不会残留不可归属的进程、lock、staging 或 partial Facts。

### Phase 3：Project Service 与回调驱动维护（v2 目标）

- 建立显式 bootstrap、单 Service/Worker 所有权、Unity import-callback queue 和 Manifest/Reconcile。
- 完成回调队列的 tail coalescing、draining、idle stop 和恢复；不以操作系统 Watcher
  或离线源树扫描替代 Unity 导入。
- 统一 Query Manager、项目本地 IPC 与多个轻量 stdio bridge。

退出条件：首次构建权限不能被后台路径绕过；自动维护最终收敛；并发客户端不增加重型
进程、数据库连接或 writer。

### Phase 4：仓库自有夹具验收

- 通过合成合同测试和仓库自有 Unity fixture 验证首次构建、cold/warm、查询、自动维护、
  恢复、取消和旧 generation 连续性。
- 普通测试与显式 capacity test 分开；unexpected skip 失败。
- 具体次数、耗时和机器资源只进入生成报告。

退出条件：功能、隔离、失败原子性和项目级 MCP 边界通过；这不自动批准任意消费者或
代表性大型项目。

### Phase 5：代表性大型项目验收

- 先做只读 Manifest、资源分层和覆盖分析，再执行有界 Parser/Provider/Worker 验收。
- TASK-020 已完成一次脱敏代表性 Dataset capture：完整性、源不可变、取消/清理和结构化
  telemetry 均可用，但总耗时远高于用户 Full Rebuild 的 10 分钟目标，因此只记为“技术闭环完成、
  产品性能未通过”。后续先完成 Fast Full Rebuild 重构和投影门禁，不直接重复真实完整运行。
- 当前 External Worker 路线进入代表性工程前，必须先完成一次独立的分阶段耗时基线；该基线与历史 Phase 5/10A shadow measurement 分开，不得互相替代。
- 分阶段基线至少覆盖 admission/identity、Manifest 与 source-meta read、planning、Parser/Provider、integrity/reduction、Aggregator/SQLite publication、cleanup/recovery，并同时记录 inclusive 与 exclusive wall time，避免嵌套阶段重复计时。
- 只有在分阶段基线完成、生命周期证据和 runtime 版本 Gate 关闭后，才可进入代表性工程预评估；预评估通过后仍需用户明确授权一次完整运行。
- TODO（非阻塞）：记录代表性工程 Stage A admission 的独立墙钟与分阶段耗时，至少区分
  Runtime identity、control/profile binding、quiescence/lease、resource headroom 和 output
  containment；AI 会话、工具往返、人工等待与产品检查时间必须分开。先取得重复基线，再决定
  是否增加一次调用、只读、fail-closed 的批量 admission receipt；该工具不得枚举或读取资源树，
  也不得成为当前 Stage 4A、Dataset capture 或完整运行的前置阻断开发项。
- 按预先锁定的 cold/warm、内存、CPU、磁盘、超时、取消、查询和 Editor 共存矩阵执行。
- 分开验证首次完整索引、重新聚焦/重开后的 Unity 导入回调维护、Service/Worker 恢复和查询
  连续性。
- 记录大型场景或其他文件级异常为产品覆盖边界，不修改消费者资源来追求指标。
- 未完成、超时或人工停止的运行只能记为 `INCOMPLETE`/`DEFERRED`；不得根据中途百分比线性外推完整耗时，也不得把部分结果写成性能通过。
- 若 manual fallback 已按合同启用，任何仍为 `manual_required` 的 Scene 覆盖记为
  `DEFERRED`，不能写成完整 Scene coverage PASS。
- filter、degraded publication、严格 Parser 或搜索索引变更必须另行版本化设计。

退出条件：所有硬门和锁定预算通过，且遗留覆盖边界已明确接受；否则保持
`BLOCKED/DEFERRED`，不以合成成绩或缩小消费者数据代替。

### Phase 6：发布与长期维护

- 冻结支持矩阵、离线自包含分发、移除/清理流程和迁移策略。
- 将监控指标、诊断、版本兼容与弃用政策纳入发布门。
- TODO（非阻塞）：统一 SQLite 诊断与分发边界。只使用随 Runtime 发布并经版本校验的
  SQLite 引擎执行正式只读完整性检查；将不支持 `STRICT` 表的旧外部客户端明确分类为
  `inspection_client_incompatible`。离线发布前验证固定版本原生库可用；SQLite 升级或额外
  打包 `sqlite3` CLI 必须基于安全、兼容性或离线需求另行评审，不因外部客户端过旧而触发。
- 只把可跨项目复用的结论写回产品文档；现场证据保留在外部记录。

## 8. 验收指标

以下是通用目标，正式验收前仍需基于 bounded discovery 锁定绝对值、趋势阈值和机器
headroom；通过后不能为一次失败提高上限、删除样本或隐式缩小 coverage。

- 声明覆盖内的身份、直接依赖、反向引用与 Evidence 正确率 100%。
- 任何失败、取消或 hard pressure 都不提交 partial Facts。
- 单资源变化在稳定后 2 秒内收敛；100 个资源批次在 10 秒内收敛。
- `search`/`get` p95 目标低于 50 ms。
- `dependencies`/`references` p95 目标低于 100 ms。
- Service 在已有可用 generation 且无 pending 时启动目标低于 2 秒。
- 代表性 100,000+ 资源的用户 Full Rebuild 正式目标不超过 10 分钟；约 5 分钟保留为
  后续优化目标。这是一个独立验收维度，不是自动 timeout，也不能抵消内存、CPU、磁盘、
  取消、正确性或 Editor 共存失败。诊断用 Forensic Capture 不受该产品时间目标约束。
- 构建与查询并行时，Unity 和 AI 工作必须保留已锁定的可用内存、CPU 和磁盘 headroom。
- 删除当前 checkout 的 `Library/ResDB` 后能够经显式权限门完整重建。
- Unity/Service 不在线时只能报告明确的 offline/stale 状态，不能声称 `fresh`。
- 索引、自动维护和查询期间，源文件、`.meta`、Packages、ProjectSettings、VCS 和
  用户级配置保持不变。

所有指标独立成立，不计算加权总分。更快的实现不能用速度抵消峰值内存、磁盘放大、
长尾或 Editor 干扰。

### 8.1 时间口径与发布层级

- `compile/build time` 只表示 Package、Project Service 或验证程序集的编译/还原时间；
  `index build time` 从 admission/Manifest 开始，覆盖读取、解析、聚合、SQLite、发布和
  cleanup；`end-to-end wall time` 还必须单独说明用户确认、Unity 操作和观察等待。
- 用户 Full Rebuild 的正式目标是 10 分钟以内，约 5 分钟是后续优化目标；诊断用
  Forensic Capture 必须独立标识，不能转化为产品性能承诺。正式发布仍需设置有界硬停止线，
  但该安全上限不等于目标耗时。开发验证 profile 的较长 timeout 也只用于诊断。
- 每个完整运行必须有逐阶段 receipt；缺少阶段边界、只记录总耗时或混入用户等待的结果，
  只能作为观测数据，不能作为性能 Gate 证据。
- 任一步骤预计或实际超过 10 分钟时，先通知 User，不启动额外检查；是否继续代表性运行
  由 User 单独决定，不能自动重试、切换 Parser 或放宽安全边界。

## 9. 硬停止条件

出现以下任一情况时停止当前切片并重新评估：

- 声明覆盖内正确率不足 100%，或不支持/失败输入被静默遗漏。
- 为通过验收而修改、物理切分、复制、重导、缩小或替换消费者资源；已批准 POC 的只读
  虚拟 document range 不属于物理切分。
- 生成物、runtime、cache、lock 或报告无法完全约束在当前 checkout 的
  `Library/ResDB`。
- 工作流必须改写用户级 MCP/认证配置、运行全局 daemon、监听网络端口或访问凭据。
- Worker、Parser、线程、队列、FactBatch、SQLite connection、返回数据或任务数量无界
  增长。
- 单文件或全阶段内存、CPU、磁盘、时间、取消或共存预算失败，且没有足够 headroom。
- 失败或恢复路径可能发布 partial Facts、删除旧 active、清理非本组件生成物或错误报告
  `fresh`。
- Unity 回调观察队列写入失败、证据损坏，或已收到的更新无法通过 authoritative reconcile
  收敛。ResDB 不以操作系统 Watcher 兜底。
- MCP 必须写数据库、扫描原始资源、调用或等待 Unity，或触发 build/reconcile。
- managed Parser 失败后自动切换第二 Parser，而没有独立评估、版本和全量回归。
- consumer-specific limits、coverage 或 degraded profile 被提交为通用默认值。
- tracked 文档、配置或报告包含具体消费者身份、资源内容或现场运行证据。

## 10. 当前决策状态

当前生产方向是外部只读 Stable Reader + 单一 managed Parser + Provider + Aggregator +
SQLite publication，由 Project Service 管理单 Worker 和共享 Query Manager。旧
AssetDatabase producer 不再作为大型项目生产路线。

大型结构化 YAML 采用同一 Parser engine 的独立处理通道；不批准第二 Parser engine 直接
集成。`large-unity-yaml-budget/v1` 保持已接受语义基线：普通 Scene 使用 30 秒，只有经锁定
校准的 `unity_yaml_scene` profile 可以获得更大的固定预算；Prefab 与其他类型保持关闭。
预算必须固定、有界且不放宽其他资源门禁，不能为一次失败临时提高。

`unity-yaml-document-range-parallelism/v1`、`v2` 与锁定代表性 `v3` 均已拒绝；v3 的
生成数据 closure 只确认独立 worker/Parser 架构成立。v4 已实现自动 range/worker 规划、
Provider capability filter、32 lane 硬上限、资源 admission、一次性 start gate、独立完整性
通道、确定性汇总、回滚与高风险收据。首个 2-16 MiB 生成矩阵、fault injection 和 profile
review 已完成，但锁定 profile 在一次性代表性 planning 中同时暴露稀疏 document boundary
与 GiB 来源容量不兼容，因此保持拒绝且不得重试。

为获得可比较的完整文件基线，已新增独立的
[`unity-yaml-document-range-v3-four-parser-completion-baseline/v1`](contracts/unity-yaml-document-range-v3-completion-baseline.md)。
它不重开 v3 的 120 秒 marker，不改变 4 worker/Parser、128 MiB target range、spill、内存、
identity、reduction 或 cleanup 边界；仅使用新 identity 将完成时间测量安全上限固定为 600 秒，
并保留 660 秒外层清理 guard。deadline 尚未开放为运行时参数，后续只能通过经过评审且有硬上限的
profile 配置化。generated contract 已以 9/9 通过；随后经提前通知和单独授权完成唯一一次正式
measurement。锁定来源共 1,969,754,613 bytes，完整 attempt 为 141,490 ms，其中 Parser 阶段
134,777 ms、4 Parser overlap 96,492 ms、reduction 3,924 ms；process CPU 439,062.500 ms，
平均约 3.103 cores。15 个完整 ranges、3,323,482 个 YAML documents 和 1,612,141 个 Facts
全部汇总提交，spill 736,396,544 bytes、Peak Working Set 73,121,792 bytes，资源归零且无残留
临时产物。source/meta identity 保持不变，Unity 未启动，正式 marker 已消费且不得重试。该结果
冻结为单次完整文件比较基准，不是性能 SLO，也不改变 v3 的正式拒绝或生产状态。

`unity-yaml-document-range-v4-scene-profile-v2-calibration-matrix/v1` 已完成两次正式生成校准。
首个 candidate 因把 worker 生命周期累计 allocation 当作同时驻留内存而被独立审查拒绝，
该 hash 保持不可修改、不可重试。修订实现已分离 allocation churn 与 per-lane Working Set
份额，并加入不可配置的运行时进程内存硬门禁。第二次 schema v2 校准分阶段覆盖 256 MiB 至
2047 MiB 来源、绝对 target/window、稀疏 document、31/32/33 lane、高密度输出和完整资源
故障路径；新 candidate 的 canonical hash 与资源算术已经独立复核，10,334,765,056-byte
process ceiling 同时低于固定 16 GiB 校准边界和运行时 GC 进程内存上限。该 candidate 仅获准
进入独立锁定切片。v2 profile 随后按 exact identity/hash 冻结，generated entry contract
以 6/6 通过，并使用包含 profile version 与完整 hash 的新 marker 路径；旧 v1 marker 保持不变。
绑定该 hash 的唯一一次代表性大型 Scene 验收已经执行并拒绝 profile v2：planning 成功产生
15 个完整 document ranges，15 个独立 worker/Parser 全部并行启动且无 peer/shared-data-path
等待，但 worker 8 在任一 range 完成前耗尽其确定性 worker-local spill 份额。其余 lanes 按合同
取消，零 Facts 提交。该失败发生在 80 秒 deadline 与进程 Working Set 上限以内，因此不能归因为
超时或内存压力，也不能把部分耗时解释为完整文件性能通过。15 个 worker 全部 join/dispose，
所有资源账本平衡，临时产物清零，旧 active generation 和 source/meta identity 均保持不变。
v2 one-shot marker 已消费，禁止同 hash 重试、调参或 fallback；当前仍不启用生产 Scene、不扩展
Prefab。

generated-only
[spill capacity/observability](contracts/unity-yaml-document-range-v4-spill-capacity-observability.md)
切片已经完成。每个 worker 的 terminal receipt 现在即使
没有完成 range result，也会保留 spill budget、尝试/成功 reservation、实际写入、item count、
失败 reservation、exhausted 状态与根因；超限明确返回
`parallel_spill_capacity_exceeded`，不再压缩成 `io_error`。generated contract 在
1/4/15/32 lanes 上覆盖 exact 与 one-byte-over 边界，分别覆盖 Fact/diagnostic 热 lane，并以一个
128 MiB generated range 验证 4096 Facts、4096 diagnostics 和 262144-byte exact spill。
capacity 14/14、rollback 12/12、integrity/reduction 16/16、fault matrix 88/88 均通过，零 partial
commit、完整 join/dispose、资源平衡与 generated-artifact 清理保持成立；未读取代表性来源，也未
启动 Unity。

v4 replacement profile 的历史 generated-only `/v1` 合同与正式拒绝证据保持不可修改。当前合同和
矩阵已分别版本化为
`unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration/v2` 与
`unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration-matrix/v2`。逐 lane calibration receipt
与独立 replacement proposal 已实现，compact generated contract 通过 9/9，历史 profile v2 matrix
保持 13/13、capacity admission 保持 14/14。reviewed deadline 与不可配置的 600000 ms engine 上限
也已实现，replacement contract 通过 12/12、profile schema/promotion 通过 11/11；正式 calibration
矩阵进一步冻结为已评审的 128 MiB 候选轴、256 MiB/1 GiB/2047 MiB 三阶段，以及独立 16 MiB
绝对 range 的 1/4/15/32-lane 四类 density/skew 单元。formal harness contract 现通过 18/18，
绝对 byte density segment、精确生成 oracle、固定 planning、88-case fault、spill capacity、
三阶段执行、独立双性能门禁与 v3 report/candidate 路径均已实现；`/v2` compact policy checkpoint
为 `20260805T104750607Z`。正式 generated fail-fast 校准
`20260805T101307925Z` 在 clean commit `8711469d4caaabe44f436d6dc4747a21620ddea8`
上完成 planning 12/12、fault 88/88、density 16/16、capacity 4/4 与 source release 34/34；
`semantic_256m` 两类 workload 的 warm ratio 几何均值为 0.958978，高于历史 `/v1` 固定 0.95 门禁，
因此合法返回 `reject_document_range_v4_scene_profile_v3_calibration`，未物化 1 GiB/2047 MiB
阶段，也未产生 candidate/hash。该报告及决定不追溯改写。`/v2` 将性能合同修订为每个 workload
ratio 均不高于 1.00，且同阶段几何均值不高于 0.97；两个包含边界必须独立通过，其余语义、容量、
资源、故障与清理门禁不变。只有新的 clean formal run 可以产生 `/v2` candidate。独立 5 Parser
实验尚未到达。新的 clean `/v2` formal run `20260805T105039279Z` 在 commit
`adbaa921c28ac962ef83712c60cdfea7299ad952` 上完成 planning 12/12、fault 88/88、density
16/16、capacity 4/4 与 source release 34/34；low-density ratio 为 1.136296，high-density
ratio 为 0.874335，几何均值为 0.996746。因此单项 1.00 与均值 0.97 两条门禁均失败，正式返回
`reject_document_range_v4_scene_profile_v3_calibration`。该 run 耗时 353.419 秒，未物化
1 GiB/2047 MiB 阶段，corpus 清空且未产生 candidate/hash。`/v2` identity 保持拒绝证据，
不在原 identity 上重试或调参；5 Parser 实验仍未到达。
热 lane 证据已经
证明“最大成功 total spill × 2”无法约束单 lane 偏斜，因此后续公式必须基于成功样本的 per-lane
峰值与不可变 32-lane 结构上限；合同固定 2/1 headroom、1 MiB per-lane rounding，并以 checked
`32 × reviewed_per_lane_spill_bytes` 得到 session 值。不能根据单个现场失败直接提高
32 MiB。`TODO(document-range-v3)` 的 deadline 配置化已在该 replacement-profile 切片完成：
reviewed deadline 只能由正式 first-touch 证据推导并写入验证后的 profile，600000 ms engine 上限
不可配置。非法或超限 deadline 返回 `parallel_profile_invalid`、保留旧 active profile 且启动零
Parser；未增加裸 CLI deadline 参数，也未修改 v3 的 120 秒或 completion baseline identity。
只有最终 profile version/hash 同时通过语义、容量、资源与性能门禁后，
才可再次申请代表性读取授权。当前 `/v2` formal calibration 已因上述双性能门禁正式拒绝，
没有产生 replacement candidate。
下一步已改为独立、非裁决的
`unity-yaml-document-range-v4-crossover-measurement/v1`：保持现有 128 MiB v4 轴，按
256 MiB、512 MiB、1 GiB、2047 MiB 和 low/high-density 两类 generated workload 形成 8 个
cell，对应约 2/4/8/16 lanes。每个 cell 先记录一次 first-touch pair，再以
`AB / BA / BA / AB` 记录四组 warm pair；保存全部原始 attempt、paired ratio、median、min/max、
MAD 与 relative span。该 identity 不使用性能阈值，普通退化或 route failure 只进入结果并继续后续
cell；仅 source/meta 变化、partial commit、清理失败、超过 32 lanes、resource/storage guard、
固定 600000 ms deadline 或 telemetry 失真可中止。结果只允许
`measurement_completed`、`measurement_completed_with_route_failures`、
`measurement_aborted_by_safety_guard`、`measurement_invalid`。该任务不产生 candidate，不选择
activation threshold，不进入 5 Parser，也不读取代表性 Scene 或启动 Unity。完整 generated baseline
记录后，才评审是否需要独立 5 Parser 实验。compact generated contract 已通过 8/8，正式 8-cell
measurement `20260805T125507353Z` 已在 clean commit `18e27cc` 上以
`measurement_completed` 完成：耗时 916.607 秒，8/8 cells、80/80 attempts、32/32 warm pairs，
2/4/8/16 lanes 全部匹配，route/safety/telemetry failures 均为零，storage 9/9、source release
8/8 且 corpus 为空。low/high-density paired median 从 256 MiB 到 2047 MiB 依次为
0.881247/0.840031、0.892226/0.835202、0.898346/0.878877、0.947046/0.941209；最后一个
high-density cell 保留一组 1.112576 的较慢样本与 0.192472 relative span。最大 Peak Working Set
为 1316409344 bytes，最大 v4 logical source-read amplification 为 2.468981。该结果只建立基准，
未选择 threshold 或 Parser 数量；该基准自身不能隔离 4 到 5 lanes 的边际影响。报告 SHA-256 为
`868e46535e05c6024267e4e07f67e29d64ef52f448b535218206f079a8ee69eb`。
后续评审已接受独立、非裁决的
`unity-yaml-document-range-v4-four-to-five-lane-measurement/v1`。该合同在每个 pair 内固定同一
640 MiB generated source、workload、Parser/Provider、boundary/tail/merged-range、batch、spill、
deadline、integrity、reduction、环境与遥测；唯一外部 treatment difference 是
`target_range_bytes`：160 MiB 必须产生 4 个完整 range/worker/Parser，128 MiB 必须产生 5 个。
range 大小、增加的 worker-local data path、planning probes、调度、CPU、I/O、内存、spill、
reduction 输入数和 wall time 均作为 4 到 5 的因果结果记录，不作为额外实验轴。每类 low/high
density workload 先执行 first-touch `AB`，再执行 warm `AB / BA / BA / AB`；主结果为
`five_lane_wall / four_lane_wall`。性能不设通过阈值，只有正确性、source/meta 稳定、partial
commit、资源与清理、32-lane 上限、storage/deadline 和 telemetry 可以中止。
compact generated contract `20260806T023902234Z` 已通过 8/8：同一 20 MiB source 上 10 次
attempt 精确产生 4/5 lanes 与相同的最大 Parser 并发，语义、source/meta identity、终态 ownership
和 generated cleanup 全部通过。正式 640 MiB measurement 尚未执行，未读取代表性来源、未启动
Unity、未产生 candidate 或 threshold。
经提前通知后，clean commit `cf67d7f` 上的正式 generated run `20260806T024306816Z` 已以
`measurement_completed` 完成 2/2 cells、20/20 attempts 与 8/8 warm pairs；4/5 lane 规划和
最大 Parser 并发全部精确，route/safety/telemetry failures 为零，storage 3/3、source release
2/2 且 corpus 为空。low/high-density 的 `five_lane_wall / four_lane_wall` paired median 分别为
`1.017763` 与 `1.016555`，对应范围 `0.996541..1.029285` 与 `1.008622..1.026693`。在这两个
固定 640 MiB generated workload 上，5 lanes 均未降低完整 wall time，但该 identity 不以性能
裁决，也不据此选择生产 lane 数。low-density Parser span 中位数从 `3.820680s` 降至
`3.041078s`，high-density 从 `3.189748s` 变为 `3.473318s`；第五个 planned boundary 使逻辑
source-read amplification 从约 `2.30` 增至 `2.40`，独立 integrity lane 仍约 `6.1s`。这说明
内部因果链已被完整记录，不能把结果推广为“4 lanes 全局最优”。报告 SHA-256 为
`94cd5398300f18998c5500f6b9a986cdd2412b0980ded364d55989144dfc5cd2`，未读取代表性来源、
未启动 Unity、未产生 candidate、threshold 或 publication。
该测量数据已接受，当前版本后续开发与验收比较回归到精确 4 range/worker/Parser 作为参考基线；
5+ lanes 的性能优化移入后续独立版本迭代。该决定不把 4 lanes 写成引擎上限或生产最优值，
不激活 profile，也不改变 `target_range_bytes` 自动规划和不可配置的 32-lane 安全边界。
用户参数边界现已冻结为 `unity-yaml-document-range-v4-user-settings/v1`：处理模式与 Provider
触发大小属于普通设置，`target_range_bytes` 与有界 deadline 位于默认折叠的 Advanced 区域。
高级 override 可以产生 5+ lanes，并继续受正确性、安全、32-lane capacity 与完整失败合同约束，
但当前版本不提供对应性能承诺；原始 `worker_count`、`parser_count` 与内部资源参数仍不开放。
`manual-large-scene/v1` 已具备资格但仍默认关闭，持续暴露
`manual_required`、stale/unknown 和最后手动结果，并把未完成 Scene 覆盖记为 `DEFERRED`。

当前开发阶段将大型 Scene 路线标记为 `development_accepted`：已有的完整文件基线、
同一 Parser 的独立 range/worker/Parser 安全合同、4 range/worker/Parser 比较基线以及
4 到 5 lane 的控制变量测量足以支持回到主线开发，不再要求新的独立 Scene 性能实验。
该标记只接受开发路线和当前验收策略，不等同于 `Acceptance B PASS`、生产 profile 激活、
性能 SLO 或正式 `0.3.0` 发布批准。后续代表性工程验收只需在完整流程中验证正确性、资源
归零、失败原子性、恢复和 Editor 共存，并记录耗时；只有明显的资源、截止时间或完整性异常
才重新打开该边界。新的 strict Parser challenger 保持 deferred，除非出现新的、可复现的
正确性证据触发它。

用户设置 storage/schema、effective candidate 合成、Unity Window 与生成/EditMode 覆盖已经完成；
`resdb-index-worker-request-v3` 已在 Manifest 工作前同时固定 execution profile 的 ID/version/hash/epoch/完整
limits 快照，以及 settings hash/epoch 与独立的 effective-profile hash。automatic admission、planning、
单 session gate、integrity/reduction、单次原子 Provider attempt
与有界收据现已接入 Worker：`off`、`manual_only`、阈值以下和 Provider capability 未授权均保留普通
路线且不启动 v4 Parser；一旦准入，planning、执行、取消、cleanup、receipt 或 Aggregator 失败均以
零 v4 Facts 终止 Worker，不允许退回普通 Parser。`resdb-index-worker-result-v3` 保留固定形状的
settings identity、路由/终态计数、有限 reason counts 和顺序无关摘要；只有成功准入的来源写独立
详细收据，单份硬上限为 256 KiB。新增生成合同与既有回归在接入端到端发布用例后通过 78/78，
未读取代表性大型来源，也未启动 Unity。

当前完整 Worker 在 v4 admission 前仍先通过 Stable Reader 完整读取并封存 source/meta pair，随后
v4 执行自己的 planning、Parser、integrity 与 reduction 读取；详细收据以 `identity_read_bytes` 单独
记录前者。因此独立 v4 measurement 不能直接视为完整 Worker 耗时。完整 external Worker 到
immutable generation publication 已通过有界 256 MiB 生成输入接通：两个完整 YAML documents 精确
规划为 2 range/worker/Parser，2 个 Parser 并发完成后汇总为单次 `unity_yaml_v1` Provider attempt，
发布一个 `valid_complete` generation。result-v3、详细收据、零 fallback、source/meta identity、
SQLite integrity、终态 ownership 与进程退出后的及时删除均通过，生成大型来源残留为零。

当前执行顺序固定为：先完成生命周期修复及 focused recheck，再完成一次更新 runtime 的
Fixture focused recheck；随后建立当前 External Worker 的分阶段耗时基线，基于数据决定校验、
重复读取或 I/O 的优化；最后才进行代表性工程的只读预评估和一次手动授权运行。该顺序不授权
在前置 Gate 关闭前重复 Full Index、部署旧 runtime 或启动大型工程。

下一主线继续仓库 fixture 与代表性工程的覆盖、资源、自动维护和恢复验收。任何代表性大型来源读取
仍需提前通知并单独授权，且功能通过、性能通过和已接受的覆盖边界必须分别记录；合成或仓库 fixture
结果不能替代该阶段结论。

代表性工程完整构建前的 Stage 4A 入口现冻结为
`resdb-representative-project-entry/v1`。它只消费预先锁定的脱敏 JSON，绑定产品/runtime/settings
identity、数据集聚合锁、`target_range_bytes` 驱动的自动 lane 预估、不可配置的 32-lane capacity、
执行 profile、memory/disk/deadline headroom、rollback/freshness 与单次授权。4 lane 仍只是当前比较
基线，不是固定 worker/Parser 数；任何 capacity、资源、identity、freshness 或授权失败均返回明确的
fail-closed reason，不 clamp、改 target 或 fallback。该合同本身不扫描工程、不读取大型来源、不启动
Unity/Worker 或完整构建。离线 harness、严格 codec、canonical aggregate/profile hash、项目本地原子
报告与 11 个入口合同用例现已接通。

Stage 4A 的私有数据集准备器现按
`resdb-representative-dataset-manifest/v1` 接通：调用方显式提供非重叠 root 与 production exclude，
pre/post inventory 经有界外部排序后必须逐字节一致；每个 `.meta`/source 以单一活动内容流和强 Windows
file identity 完整哈希，indexed pair 在 source 后再次复核 `.meta` seal，最后逐路径重新打开并比较强
identity。失败、取消、reparse、同长度漂移、越界或既有输出均清理 owned staging 且不替换最终目录；
成功只通过同卷目录 rename 发布 `manifest.json` 与 `records-by-path.jsonl`。该命令不推导 settings、
routing、profile、资源余量或授权，也不启动 Unity/Service/Worker/Parser。

8 个纯生成、项目本地 fixture 已覆盖确定性、聚合、missing/orphan、源不可变与句柄释放、identity drift、
取消清理、containment/nonreplacement 和 reparse 拒绝。独立的
`resdb-representative-project-entry-composition-request/v1` 现已把同一 capture 下的锁定 dataset、显式审核
输入、生产 Project Control/parallel settings 和不可变的 `ProductionIndexJob` Worker limits 只读 observation
合成为 `entry.json`：composer 只推导 Provider/routing/lane projection、canonical dataset/profile lock、精确
资源需求/非负余量和 freshness expiry；不读取 project source，不猜 database estimate、safety、authorization
或 execution limits，不 clamp 33-lane estimate，也不覆盖既有 entry。request 中完整的 reviewed locked profile
必须先通过自身 canonical hash；entry 数值来自实际生产 limits 和 settings。现有 4 GiB Worker input limit 等
阻断会原样进入 entry 并由 preflight 返回稳定 reason，而不是被 composer 自动抬高或写成已激活 profile。

5 个 composition fixture 已覆盖 100k-resource 投影、源文件独占时零 source access、实际 4-lane 与保留的
33-lane 估算、settings/profile drift、input/resource pressure、严格 request/JSONL、manifest lock、canonical
顺序、同 capture containment、nonreplacement、staging cleanup 与 CLI dispatch。完整 Project Service 合同
通过 102/102，Sidecar 离线生产嵌入回归通过 44/44，编译为 0 warning/0 error。独立授权的私有 dataset
capture 仍保持本地且未被 composer fixture 消费；真实 entry 组合与完整构建仍是分离步骤，并继续服从
各自的 observation、通知、授权和 fail-closed 边界。

当前切片冻结 `resdb-production-execution-profile/v1`：package-owned registry 中的每个 ID/version/hash/完整
Worker limits tuple 均不可变，项目本地只保存原子 active binding 与单调 epoch，Worker request 固定完整快照，
Composer 与生产 request creation 必须解析同一个 active tuple。当前 `acceptance_pending/v1` 保持原值作为
bootstrap；开发阶段允许通过新的审核 profile 放宽累计 input、单 source、candidate database 与完整构建
deadline，以先跑通 package 完整链路，但不得放宽单 Worker、lane capacity、实时 memory/disk、取消、句柄
释放、staging ownership、源不可变、原子发布和回滚边界。未知、损坏、漂移或激活失败必须保留旧 profile
并明确失败，不允许静默回退。

package registry 现已加入默认不激活的 `development_validation/v1`：其 canonical hash 为
`f3ba4c90ae76950ec804ae4f40a74d0c661a69f62f6ef51689b3090eebc0a9b9`，只把累计 input 提升到
128 GiB、candidate database 提升到 8 GiB、完整构建目标提升到 30 分钟、hard elapsed 提升到 2 小时；
单 source 仍为 4 GiB、Working Set 仍为 2 GiB，其余并发、内存、磁盘、取消、发布边界与 bootstrap
逐项相同。缺失 active binding 时仍严格选择 `acceptance_pending/v1` epoch 0。生成 Composer fixture 与
生产 external Worker fixture 均通过 activation kernel 观察并固定同一个 development tuple；注册本身不
激活 profile。Representative Entry 与 composition request 的时间协议上限已同步到 2 小时，避免 Worker
接受而 evidence 拒绝同一 tuple；该 registry 切片本身不提供实际激活入口。
完整 Project Service 生成合同通过 114/114，发布编译为 0 warning/0 error；测试中的 Composer 与 external
Worker 均未读取代表性大型来源、未启动 Unity 或 AssetDatabase。真实工程 profile 激活和完整构建仍需独立入口、
通知与授权。

正式 profile 激活现已接入独立的一深 Project Service request/claim/ack channel，不扩展既有三个普通命令槽。
request 固定 expected active ID/version/hash/epoch、目标 ID/version/hash 与完整项目/config/package identity；
Service 按 Editor observation、cancel、run control、profile activation、index admission 的顺序处理，并复用既有
idle、双 Worker lock、空 staging 与原子 active binding gate。stale CAS 与 running Worker 均写明确 rejected ack
且保留旧 profile；同目标返回 unchanged 且不改文件或 epoch；active binding 已发布但 ack 未写的恢复只接受精确
`expected epoch + 1`，不得产生第二次激活。畸形、foreign、未知或 hash 不匹配的 request 在原槽保持未 claim，
由 bounded status fail closed。Unity Window 后续只能生成该 request，不能直接写 `active.json`；CLI 与 MCP 仍无
激活权限。新增 7 个生成 fixture 后完整 Project Service 合同通过 121/121，编译为 0 warning/0 error；未启动
Unity、AssetDatabase、真实 Worker 构建或代表性来源读取。

Project Control 的 production producer 现已接入同一 channel：Setup 默认只显示 active tuple/epoch、queued 或
applying target 与最新 ack，固定 registry 选择和容量明细收在默认折叠的 Advanced；变更前显示当前与目标容量
确认。configuration、service status、control slot 或 profile 状态错误、running/draining、request/claim 已占用
或目标未变化时禁止提交。一次确认只 create-new 写 request，Window 不写 `active.json`。Supervisor 在首次完整
generation 前可由合法且项目绑定的 activation request 或 claim 启动；畸形、noncanonical、unknown、hash
mismatch 或 foreign 状态在启动前 fail closed，ack 本身不是启动原因。CLI 与 MCP 仍不获得激活权限。

该 producer slice 已通过 Unity 2022.3 实际 Bee/Roslyn 编译、0 error/warning Console 检查、39/39 个不读取资源的
EditMode 控制面回归和 121/121 个完整生成 Project Service 合同；Project Control 可从正式菜单打开。验收未发出
索引命令、未打开 Scene、未运行真实 Worker 构建，也未读取代表性来源。

### 10.1 Fast Full Rebuild 重构路线

TASK-021 的规范合同已冻结于
[Fast Full Rebuild Contract v1](contracts/fast-full-rebuild-v1.md)。该合同只定义
Fast/Forensic 边界、Evidence、Source Epoch、容量、迁移和投影门禁；实现与真实运行仍按
后续任务和单独授权推进。

现行 Fixture Runtime 已激活 v1；后继
[Full Rebuild v2](contracts/fast-full-rebuild-v2.md) 统一承接 Unity 导入回调和
`.meta` 覆盖的新语义，仍未激活。以下历史 v1 设计与验收数字保持原口径；
v2 的执行范围以自身合同及 TASK-066、TASK-065 的当前任务定义为准。

TASK-020 的一次脱敏代表性 capture 共耗时 `3295.344s`，其中 `stable_capture` 为
`3009.985s`（`91.34%`）。receipt 记录读取 `72.581 GiB`，平均吞吐
`22.554 MiB/s`；opaque source 约 `41.961 GiB`，占 source bytes 的 `58.66%`。
该证据说明主要问题不是外围复核门槛，而是当前稳定读取策略对不需要正文解析的资源仍执行了
完整内容读取。TASK-020 自身已完成且数据可信，但不能作为 Full Rebuild 性能 PASS。

产品运行模式拆分为两条明确路径：

- **Fast Full Rebuild** 是默认用户路径，必须保持完整索引语义、源不可变、失败原子性和
  generation publication 正确性，并满足 `<=600s` 目标。
- **Forensic Capture** 是显式诊断路径，可以执行更强的逐文件内容封存与复核；其耗时不得
  混入或替代 Fast Full Rebuild 的产品指标。
- 两条路径必须拥有不同的 command/profile/result identity，禁止静默从 Fast 降级到 Forensic。

第一版 source route 与 Evidence 冻结如下：

- `.meta` 单次流式读取，同时完成解析和完整内容 SHA-256；最终稳定性只复核强身份。
- allowlisted 普通 Unity YAML 使用一个 source 流同时完成严格 UTF-8、Parser、SHA-256 和
  稳定性确认，不再由 Stable Reader 与 Provider 重复完整读取。
- `.cs`、`.shader`、`.lua` 属于 `code_target`，仅记录强身份，不读取正文；不解析 Lua 动态、
  配置或字符串引用。
- `.luac` 与普通二进制资源属于 `opaque`，默认只记录强身份。无法取得完整强身份时只允许
  版本化的有界 prefix probe 降级，并必须显式标记 Evidence 类型。
- 大型 Unity YAML 第一版继续复用现有 v4 独立策略，只补统一 route、容量与 telemetry；是否
  重构大型 YAML 数据路径由新 benchmark 决定，不作为 Fast 路线首个实现的前置条件。
  当前 Full Rebuild v1 已进一步冻结为 `full_rebuild_coverage_v1`：大型 YAML
  只保留身份并明确暂缓解析；其引用覆盖不被伪称完整。下文早期 v4 路由投影描述
  是历史设计输入，不能替代现行 v1 覆盖合同。

新 generation 统一使用 `source_evidence_kind`、`source_evidence_digest` 和
`source_length`。YAML 使用 `content_sha256_v1`，identity-only/opaque 使用
`strong_identity_v1`，有界二进制探针降级使用 `strong_identity_prefix_v1`，`.meta` digest
仍是真实完整内容 SHA-256。旧 generation 只读兼容；新旧 Evidence schema 不做混合增量，首次
新 schema Full Rebuild 通过完整 candidate 原子切换。

正确性与并发边界保持不降级：

- Facts 先写入 provisional staging，只有 source/meta 最终验证通过后才允许事务提升。
- v2 Unity import-callback queue 必须早于唯一初始轻量 Inventory 接入；Manifest/candidate
  复用该 Inventory，构建期间已收到的事件持久排队，发布后串行更新。每个源的稳定性
  失败仍 fail closed，未收到回调不被 ResDB 解释为源状态。
- v1 历史最终轻量 Inventory 只比较路径与紧凑强身份，不重新完整读取 opaque/code
  source；v2 不执行该最终 Inventory。
- 引入 Worker 进程级 Global Capacity Governor，统一管理 `metadata_io`、`content_stream`、
  `parser` 与 `memory`。普通 source-heavy lane 与大型 YAML session 第一版互斥。
- 保留单 SQLite Writer、有界 FactBatch/backpressure、单 Worker publication ownership；不向
  用户暴露 Worker 或 Parser 数量。

性能判断先走合成与投影门禁：identity-only 并发比较 `1/2/4/8`，ordinary YAML 比较
`1/2/4`，大型 YAML 只回归现有四 Parser 路线，并增加 mixed synthetic benchmark。允许只读
现有 Dataset JSONL 生成脱敏的后缀与大小桶 histogram，但不得为投影重新打开 source。预测
`<=600s` 才进入一次人工授权的真实 Full Rebuild；`>600s` 且 `<=750s` 继续优化最大卡点；`>750s`
停止真实运行计划并返回架构优化。这是旧严格投影合同；TASK-064 已另行实现
明确不确定性的 v1 advisory 风险判断，未改变旧严格 Stage B 的历史语义。
v2 的真实运行准入改由 User 基于正确性、资源余量、可观测性、取消和停止边界作有依据
的风险判断；`<=600s` 仍是完成后实测的产品目标，不是预测数值硬门槛。
正确性合同始终是硬门，不因投影或速度放宽。

当前路线按能力里程碑维护；TASK 编号只在任务卡实际创建时分配，不再为未来 backlog 预占编号。临时插入的
修复或验证任务不得迫使已完成任务改号，也不得改变产品能力的依赖顺序。状态统一使用 `DONE`、`NEXT`、
`PLANNED`、`CONDITIONAL` 和 `DEFERRED`。

已完成的合同、数据通道与验证基础设施：

1. `TASK-020-representative-stage4a-observability-attempt`：`DONE`，技术闭环完成、性能未通过。
2. `TASK-021-fast-full-rebuild-contract`：`DONE`，Fast/Forensic、Evidence、Epoch 与失败合同已冻结。
3. `TASK-022-rebuild-measurement-foundation`：`DONE`，建立可比较的分层 measurement 基础。
4. `TASK-023-source-evidence-schema`：`DONE`，新 Evidence schema 与 generation 迁移边界已完成聚焦验收。
5. `TASK-024-identity-only-lane`：`DONE`，code/opaque 强身份通道已完成聚焦验收。
6. `TASK-025-ordinary-yaml-single-stream`：`DONE`，普通 YAML 单流读取、解析、哈希、稳定验证和超时边界已完成聚焦验收。
7. `TASK-026-validation-storage-lifecycle`：`DONE`，作为临时插入的跨任务验证基础设施，已完成共享缓存、
   run 隔离、容量准入、严格 ownership、终态清理和有界 evidence；它不替代 Source Epoch 产品能力。

后续产品主线保持以下能力顺序：

1. **Source Epoch Convergence**：`DONE` 于当前生产主线。TASK-027 的 kernel、TASK-029 的生产路由
   集成和后续 TASK-031/052 闭合共同承接此能力；TASK-028 的早期失败历史不被追溯改写。
2. **Global Capacity Governor**：`DONE`，由 TASK-030 完成生产集成；用户界面仍不暴露
   Worker/Parser 数量。
3. **Full Rebuild v1 Production Activation**：`DONE` 于 Fixture 范围。TASK-052 激活用户入口，
   TASK-059/060/062 完成 v1 覆盖、查询和计时闭环；TASK-063 的真实 Fixture 操作获得功能 `PASS`，
   User 已接受其证据 `WARNING`。这不等于代表性工程 Runtime 或性能通过。
4. **Representative Projection Admission**：`DEFERRED`。TASK-064 的 v1 source-free advisory
   机制及生成夹具验收已完成，但未对私有 Dataset 执行，未取得代表性工程的实际投影结论。
   TASK-033 Stage A 已通过；旧严格 Stage B 缺少同一 capture 的 route/settings evidence。
   TASK-055 的集成捕获能力已验收，但 TASK-056 的唯一代表性 capture 在 3,600 秒
   deadline 取消，未发布新 Dataset。旧严格 Stage B 保持原有 BLOCKED 语义。
5. **Representative Full Rebuild v1 acceptance**：`DEFERRED`，TASK-064 已收束一次失败的有界尝试。
   TASK-064 已完成 Stage A advisory 与受控 Runtime 发布、准入；User 在 Project Control
   中只点击一次 `First Full Index`。该 external `full_rebuild_v1` 于约 131 秒后以
   `source_epoch_route_failure` 失败，未发布 generation，未进入 query-ready。
   这是正确性/覆盖路径的失败，不是完整重建耗时证据；`<=600s` 目标仍未验收，
   TASK-064 不授权重跑。当前 Runtime 仍执行 `full_rebuild_coverage_v1`。
6. **Full Rebuild v2 Unity import and meta coverage**：`NEXT`，设计合同见
   [Full Rebuild v2](contracts/fast-full-rebuild-v2.md)，尚未完成或激活。TASK-066
   的回调队列/单次 Inventory 尝试为 `PARTIAL`，无稳定实现快照；TASK-065 的
   `.meta` 覆盖已有未提交源码，最后一次 focused 结果 `6/7`，尚无 Verifier
   准入。先闭合 TASK-066 的跨进程持久队列与 v2 Inventory 边界，再将 TASK-065
   的缺失/冲突 `.meta`、发布、增量、查询完整性与 Project Control 提示接入同一
   v2 合同并做冻结验证。v1 历史行为及已发布 generation 保持兼容。通过后再分别
   授权 Runtime 部署和新的代表性运行；TASK-064 的操作授权不自动延续。
7. **Productization And Release**：`PLANNED`。在代表性验收通过后收敛 Unity UI、高级配置、文档、
   package 验证、一次完整回归和发布候选验收；约 `300s` 继续作为后续优化目标，不阻断首个 `<=600s` 版本。

每个实现切片默认只运行直接相关的 focused synthetic 验收；组合 synthetic 只在 Integration Closure 执行，
并发矩阵只在 Projection Gate 执行，完整回归只在发布收敛阶段执行。Coder/Verifier 不主动启动或创建 Unity 工程；
需要 Unity、Runtime 部署或真实资源读取时必须先通知 User 并取得该阶段的单独授权。

以下内容保留为非阻断 `DEFERRED` 队列，不抢占当前产品主线：validation run 的 colliding-RunId 分配竞态、
deadline 配置化、外部 SQLite 诊断工具兼容性、Stage A admission 耗时、独立的大型 YAML v4 后续优化，
以及 extension policy/高级 UI。只有它们成为当前阶段的实际阻断，或由 User 明确提升优先级时，才创建任务卡并分配 TASK 编号。

当前任务同步：TASK-063 已由 User 接受为 Fixture 功能 `PASS` / 证据 `WARNING` 并关闭。
TASK-056 保留 `PARTIAL` 的 60 分钟 deadline 结果，不重试、不采用部分 Dataset。
TASK-033 旧严格 Stage B 与 TASK-054 旧 Dataset backfill 仍未解除。TASK-064 已收束为
一次代表性 v1 `FAIL`，不得按原任务重跑；下一能力门是 TASK-066 回调/Inventory
边界和 TASK-065 meta 覆盖的完整 v2 集成与冻结验收。v2 合同落盘不改变当前
Runtime，也不授权新的真实资源运行或部署。
