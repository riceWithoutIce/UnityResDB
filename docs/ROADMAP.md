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
  -> Manifest/Reconcile and bounded Watcher hints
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

安装 Package、修改 settings、调用 MCP、打开 Editor 或收到 Watcher hint 都不能替代
步骤 1-2 的显式权限门。

### 4.2 自动维护

- Project Service 启动时对离线区间做权威 reconcile。
- Watcher 只提供有界提示；溢出、丢事件、目录变化、高事件率或不确定状态升级为更宽的
  reconcile。
- 变化在 quiet window 内合并；Worker 活跃时最多保留一个有界 tail，不并发启动第二个
  Worker。
- 修改、移动、GUID 替换、删除和恢复都以最终稳定身份为准。
- 失败文件保留 last-known-good Facts 并显式标记 stale；`require_fresh` 快速失败。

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

已接受一个默认关闭的
[Unity YAML Document-Range Parallelism v1](contracts/unity-yaml-document-range-parallelism-v1.md)
有限 POC，但尚未批准集成。它先使用一个锁定的只读 handle 顺序完成 SHA-256、UTF-8
校验和完整 Unity YAML document boundary index，再把相邻完整 document 组成虚拟 range。
它不创建物理 YAML 分片；每个 lane 使用同一 Parser engine 的独立 Parser/Provider 实例，
共享一个 120 秒完整文件 deadline 和同一组资源门禁。POC 只运行 `1/2/4` lanes，同一时刻
最多处理一个大型 Scene，并要求所有 Fact/Evidence、全局 document ordinal、行号、class
ID、anchor 与 source byte 坐标完整汇总。

任一 lane 失败都会取消、drain、await 并释放全部 sibling，整文件提交零 Facts；同一次
attempt 不自动回退到单流。可完成样本的 `1/2/4` lanes 必须产生完全相同的规范化
Facts/Evidence digest，锁定的最大 Scene 必须在 4 lanes 下连同索引、聚合、身份复核和清理
一起落在共享 120 秒内。否则拒绝该路线，不提高 deadline、不继续增加 lanes，也不拆分
单个 document 或 Scalar。

`.unity` 仍属于 v1 强制覆盖范围。普通场景使用 30 秒单文件预算；经校准并激活的
`unity_yaml_scene` profile 可以按锁定文件大小阈值选择更大的固定预算。场景达到其有效
per-file timeout 时，应记录为明确的项目覆盖边界：该文件提交零临时 Facts，不把资源归类
为缺陷，也不要求项目组缩小或修改场景。生产默认仍要求 `valid_complete`；预算扩展不
自动授权降级发布。任何 coverage filter 或 degraded publication 都必须来自独立、通用、
版本化且在 status/completeness 中可见的 policy。

预算机制按 Provider 类型保持通用，但 v1 只授权 Scene profile 在校准后启用。
`unity_yaml_prefab` 和其他类型预留 profile 形状但默认关闭；启用它们需要独立的锁定证据
和版本化决策，也不能自动扩大 timeout degradation allowlist。

并行 POC 的决策树已经冻结：`PASS` 只进入独立的 integration planning；`FAIL` 才使
[Manual Large Scene v1](contracts/manual-large-scene-v1.md) fallback 获得启用资格。fallback
仍需显式、版本化启用，默认 `large_scene_mode = automatic`，一次 timeout 或失败不能自动
切换模式。`manual` 模式只把达到锁定阈值的 Scene 在 Parser admission 前标记为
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
- 按 `1/2/4` lanes 执行完整 document-boundary parallelism POC，验证共享 deadline、资源
  归零、完整聚合和语义等价。
- POC 通过后只进入集成规划；POC 拒绝后才评估显式启用 manual fallback。
- 仅在已锁定多维预算失败时触发 strict Parser challenger 评估。

退出条件：声明范围内正确率 100%，所有失败可观察，临时 Facts 不会越过失败边界，
依赖和生成物保持项目本地。

### Phase 2：Aggregator、Worker 与不可变发布

- 建立有界 FactBatch、单 reader/single writer、SQLite staging 和完整 candidate 校验。
- 建立 Worker command、heartbeat、取消、hard pressure、staging recovery 和旧读连续性。
- 将 Parser/Provider/Aggregator 连接为一个外部生产管线。

退出条件：成功只发布完整且一致的 generation；任何 fatal failure 保留旧 active，
不会残留不可归属的进程、lock、staging 或 partial Facts。

### Phase 3：Project Service 与自动维护

- 建立显式 bootstrap、单 Service/Worker 所有权、bounded Watcher 和 Manifest/Reconcile。
- 完成 startup offline reconcile、tail coalescing、draining、idle stop 和恢复。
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
- 按预先锁定的 cold/warm、内存、CPU、磁盘、超时、取消、查询和 Editor 共存矩阵执行。
- 分开验证首次完整索引、启动 reconcile、Watcher 自动维护、Service/Worker 恢复和查询
  连续性。
- 记录大型场景或其他文件级异常为产品覆盖边界，不修改消费者资源来追求指标。
- 若 manual fallback 已按合同启用，任何仍为 `manual_required` 的 Scene 覆盖记为
  `DEFERRED`，不能写成完整 Scene coverage PASS。
- filter、degraded publication、严格 Parser 或搜索索引变更必须另行版本化设计。

退出条件：所有硬门和锁定预算通过，且遗留覆盖边界已明确接受；否则保持
`BLOCKED/DEFERRED`，不以合成成绩或缩小消费者数据代替。

### Phase 6：发布与长期维护

- 冻结支持矩阵、离线自包含分发、移除/清理流程和迁移策略。
- 将监控指标、诊断、版本兼容与弃用政策纳入发布门。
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
- 代表性 100,000+ 资源完整构建目标约为 5 分钟；这是一个独立验收维度，不是自动
  timeout，也不能抵消内存、CPU、磁盘、取消、正确性或 Editor 共存失败。
- 构建与查询并行时，Unity 和 AI 工作必须保留已锁定的可用内存、CPU 和磁盘 headroom。
- 删除当前 checkout 的 `Library/ResDB` 后能够经显式权限门完整重建。
- Unity/Service 不在线时只能报告明确的 offline/stale 状态，不能声称 `fresh`。
- 索引、自动维护和查询期间，源文件、`.meta`、Packages、ProjectSettings、VCS 和
  用户级配置保持不变。

所有指标独立成立，不计算加权总分。更快的实现不能用速度抵消峰值内存、磁盘放大、
长尾或 Editor 干扰。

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
- Watcher 丢事件、溢出或频繁变化后无法通过 authoritative reconcile 收敛。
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

下一决策切片是执行默认关闭的 `unity-yaml-document-range-parallelism/v1` POC。它只允许在
完整 Unity YAML document boundary 上建立虚拟 range，不修改或物理拆分 Scene。最大 Scene
在 4 lanes 下必须于共享 120 秒内完整通过，否则路线被拒绝。通过只进入独立集成规划；
拒绝后 `manual-large-scene/v1` 才获得显式启用资格。manual fallback 默认关闭，持续暴露
`manual_required`、stale/unknown 和最后手动结果，并把未完成 Scene 覆盖记为 `DEFERRED`。

完成该决策后再继续代表性大型项目的覆盖、资源、自动维护与恢复验收，并把功能通过、
性能通过和已接受的覆盖边界分别记录。合成或仓库 fixture 结果不能替代该阶段结论。
