# TASK-368：测试与维护并发冲突对齐

日期：2026-11-18。Parent: TASK-360 / TASK-366 / TASK-367。
状态：`CONFLICTS_ALIGNED / NO_PRODUCT_CHANGE / ROUTE_UNSELECTED`。

## 目标与边界

用户要求先对齐三个问题：Unity Test Runner 与 Recovery/Full 同时发生会破坏什么，
需要只在提交前避让还是整个执行期间互斥，以及现有锁、快照和发布校验已经保护了什么。
本轮只做仓库源码分析和设计记录；不修改产品实现、UTF、正式契约或配置，不运行 Unity/ZT/MCP、
真实 Service、Recovery、Full 或桌面操作。已有 dirty work 与旧 evidence 保持不变。

Execution mode: subagent。根 Planner 汇总；Recovery/Full 各由只读研究 agent 分析，无实现 Coder、
无独立开发 Verifier。实际 dispatch backend/model/reasoning 元数据不可得，不作假设性披露。

## 当前基线

- TASK-366 P1/P2 已证明测试状态两个候选快照都不能证明完整 idle；TASK-367 又排除了 launcher
  标记、末尾 callback、update/deferred snapshot 作为统一完成边界。产品仍发布
  `testing=unknown / test_provider=unavailable`，不能授予 READY。
- 正式 Recovery 由 Editor update 驱动；正式 Full 由 Service 调度并在 worker 中读取工程源和
  `.meta`。两条路径已有自己的 ResDB 锁和身份链，但没有 Unity Test Runner 共享锁或可信测试闸门。

## 结论一：并发测试实际可能影响什么

### 已有源码依据的风险

1. **阻塞 Editor 主线程会直接破坏观察连续性。**
   `UnityResDBFormalObservationHeartbeat.cs:15-19,21-47` 在 `EditorApplication.update` 中驱动
   `Capture.PollRecovery` 与 `Capture.Tick`。`UnityResDBFormalObservationJournal.cs:164-171,303-307`
   在连续心跳超过约 5 秒时锁存 gap。测试 API、编译、导入或 play-mode 期间占用主线程时，
   会使 Recovery 新 epoch 的 `starting` 握手错过时限或让 observing 变为 gap；这证明的是机制风险，
   不能仅凭源码归因某一次测试或某一次现场暂停。

2. **Recovery 与测试生命周期没有共享 owner。**
   `UnityResDBFormalObservationRecovery.EditorStep`（约 `:197-223`）只核对 claim/grant、
   editor session、PID/start、Service owner 和 producer；其 commit 在 Editor 主线程中写
   `editor-attempt`、替换 producer 并建立新的 producer/queue epoch。它没有检查 UTF 测试、编译、
   导入或播放状态。Service `ServiceStep`（约 `:134-193`）接收的 `idle` 在
   `ProductionProjectService.cs:857-867` 仅由 `pending == null && ActiveWorkers == 0` 计算，
   不含测试状态。因此测试仍运行时，Service 可能认为 ResDB 自身空闲并授予 Recovery。

3. **测试在恢复后继续改变工程会使新 epoch 或 Full 输入失配。**
   Recovery 本身主要更新 `Library/ResDB` 的观察控制/epoch；它不冻结 Assets、Packages 或
   ProjectSettings。测试运行可触发资源写入、导入、编译、play-mode/domain reload 或场景状态变化。
   这些行为可能造成新观察事件、主线程心跳 gap、Full 输入变化或 Editor 身份变化。当前没有证据
   表明每种测试入口都会产生这些效果，故仅记录为受支持保证必须覆盖的风险。

### 目前没有证据的推断

- 没有证据证明测试会直接改写 Recovery 的 control/claim/grant 文件；这些文件由 ResDB 自己的
  原子写入和锁保护。
- 没有证据证明任意测试都会破坏已发布 generation 或 active pointer；发布库是独立的持久代，
  只读查询与发布确认有各自身份校验。
- 不能把“测试标签存在”“当前窗口看起来空闲”或几个安静 tick 当作测试完成证明；TASK-366/367
  已明确拒绝这种推理。

## 结论二：提交前避让还是执行期间互斥

### 可以由现有实现直接支持的最小判断

- **Recovery 授权前必须避让。** Service 只有在自身没有 worker/control 时才应进入 Recovery；
  这个判断需要再加可信测试状态，未知就 defer/stop。否则会在测试仍运行时建立新 epoch，随后
  由主线程阻塞或新观察变化使恢复失败/进入 gap。
- **Full 输入 fence 前必须再次避让。** Full 的正式路径在
  `ProductionProjectService.cs:904-907` 建立 observation fence，随后由
  `ProductionIndexJob` 重新枚举范围、生成 manifest 并读取 source/`.meta`。Recovery 完成并不
  自动保证此刻测试仍未运行，不能复用更早的门禁。

### 何时需要全程互斥

仅有提交前快照不能提供“测试整个期间不会干扰”的保证，因为当前没有共享测试 owner，且工程
输入不是原子快照。若产品承诺**任意受支持测试入口都不能与自动维护重叠**，必须在可靠框架边界上
持有从维护准入到 Full 输入封存、发布/应用确认完成的互斥，或让测试入口合作式获取同一锁。
现有源码尚未提供该边界，因此不能实现或宣称这一保证。

如果未来明确只支持合作式测试入口，互斥范围可以由该入口定义；未接入的 Test Runner/UI/API
必须被标为 unsupported/unknown，不得静默视为 idle。若只要求“尽量避免输入扫描冲突”，
可在 Recovery grant 与 Full fence 前各做一次门禁，但这属于较弱的 best-effort 语义，不能替代
完整测试空闲保证；测试可以在门禁之后启动，因此提交前检查本身不足以覆盖扫描和发布交接窗口。

## 结论三：现有保护已经覆盖什么

| 现有保护 | 能覆盖 | 不能覆盖 |
| --- | --- | --- |
| Recovery coordinator lock + journal lock | Recovery 控制文件、producer/head/epoch 的串行读写；Editor/Service 互斥 | Unity Test Runner、编译、导入、play-mode 或测试回调 |
| Service `ActiveWorkers==0` 与 claim/worker/launch locks | ResDB 自身命令不重复领取、Recovery grant 与 ResDB worker 调度屏障 | 测试仍运行、Editor 主线程是否可持续 tick |
| Fence 与 producer/queue/continuity identity | Full 起点绑定观察 head、epoch、generation；跨 epoch 错误拒绝 | fence 之后测试对工程源的修改；完整项目原子快照 |
| source fingerprint 前后检查 | 单个 source 在 bounded read 期间消失/长度/mtime 变化时失败关闭 | 文件在两次检查之间或其他文件在不同时间修改；全范围同时一致 |
| `.meta` bounded read / strong identity lease | `.meta` 内容/身份在该文件读取期间变化时拒绝 | 其它工程文件、Unity importer/native 状态、整个项目事务 |
| immutable generation + active/receipt/terminal/status/query 绑定 | 已发布代与凭据、指针、终态的一致性；避免把 worker 成功字样当发布成功 | 发布前工程输入是否一直稳定；测试生命周期与 heartbeat freshness |
| end-of-run ConfirmPublished / fresh query A-B checks | 发布后 observation head、applied generation、continuity、查询时点一致性 | 已经错过且未被正式观察记录的 Unity 主线程工作；测试完成边界 |

因此，现有机制主要保护 **ResDB 自身的控制/worker/publish 一致性** 和部分 **输入读期间的变化检测**。
它们没有构成测试互斥，也没有给出“测试完全空闲”的证据。

### Full 输入路径的具体窗口

当前 formal 调用链为 `ProductionProjectService.RunFormalBaseLoop:865-910`：Recovery
`ServiceStep` 后才 `ProcessOnce`，再由 pending/online/ActiveWorkers 条件触发维护；随后在
`ProductionIndexJob.RunAsync` 前建立 observation fence（约 `:904-907`）。worker 再由
`ProductionManifestScanner.Enumerate:1753-1870` 遍历目录、读取 source/`.meta` 并生成 manifest。

这不是原子项目快照。扫描期间测试新建、删除或修改范围内资源，可能得到缺项、invalid meta 或
不同时点的 manifest；worker 对选中的记录仍会再校验。`IndexWorkerFormalBaseBuild.cs:192-231,253-286`
会校验 manifest/config、source/.meta fingerprint、候选完整性、数据库、active drift、observation
fence 与 immutable input seal；`:304-330` 的完整读取也会复核长度/hash/身份。变化通常会失败关闭，
但 `LockedSourceTextSession` 使用 `FileShare.ReadWrite|Delete`，它不会阻塞 Unity 写入。

因此这些检查保护的是“读到的候选和已发布凭据没有明显漂移”，不是全程冻结。测试在最后一次
parser/fingerprint 检查后、发布交接前发生的工程变化，可能使已发布代对应较早输入；测试触发的
导入、编译、play 或 reload 也可能先造成 observation gap。只有变化被正式 capture 记录时，
末端 fence/freshness 校验才能将其拒绝为 pending/unavailable；不能宣称它覆盖所有未捕获主线程工作。

`FormalBaseObservationStore.ConfirmPublished` 与 `VerifyInputSeal` 主要核对 prepared、request/manifest
哈希、published DB 的 formal-base 元数据、active pointer 和 observation fence；它们不会在确认时
重新读取当前 Assets/Packages `.meta` 字节。于是最后一次 source/meta 校验之后、PublishFormalBase
之前的写入，可能留下一个内部发布链自洽但内容较早的 generation；只有该写入同时被正式观察记录，
后续 freshness 检查才有机会将其标为 pending/gap。若承诺与测试完全不重叠，互斥必须覆盖
admission/fence、manifest、worker parser、publish 及 observation confirmation 的整个窗口。

## 对齐后的安全语义

在没有可信测试生命周期来源之前，安全分支应为：

1. Recovery grant 前：Service 自身 idle 且测试状态明确为 idle 才能继续；testing unknown 时 defer/stop。
2. 新 epoch 在线后、Full fence 前：重新读取同一可信测试状态；Recovery 成功不直接启动 Full。
3. Full 期间：若要支持任意测试入口，必须有框架合作式互斥或完整 completion fence；否则只能声明
   best-effort 门禁，并在输入变化、heartbeat gap、身份变化或发布确认失败时停止。
4. 查询仍不启动维护；fresh 失败保持 `freshness_required`，已发布 stored generation 按原规则可读。

这套语义不等于已经实现了测试门禁，也不把 `testing=unknown` 改成 idle。它只是明确了当前
产品在未选择路线前应保持的保守边界。

## 路线决策尚未选择

| 路线 | 承诺 | 代价/边界 | 当前状态 |
| --- | --- | --- | --- |
| 锁定 UTF 版本并做框架协作补丁 | 可研究全入口的维护 owner/fence | 需要补丁分发、升级、回退和 Unity 实际验收 | 待用户选择 |
| 仅合作式测试入口 | 可在受控入口实现互斥 | 支持范围收窄，未接入入口永远 unknown | 待用户选择 |
| 保留人工 Recovery → Full | 保持当前可信语义 | 不解决自动恢复体验 | 现行后备 |

本卡不实现任何路线；下一步仍需先选择承诺范围，再形成可审阅的最小设计和拒绝条件。

## 证据与校验

本轮源码结论来自当前仓库文件与 TASK-367 保存的官方 UTF 源码证据；未访问 ZT/Unity/MCP/live
Service。Recovery agent 未改文件或运行测试；Full agent 的输入路径研究采用只读源码检查。
具体运行、安装版本和现场行为仍需独立证据，不由本卡源码推断。
