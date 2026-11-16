# TASK-181 Attempt A — 执行前计数更正

日期：2026-10-28。状态：`AWAITING_COUNT_CORRECTION_APPROVAL`。

用户已批准原Attempt A及Coder/Verifier流程。主会话在派发、源码修改、构建与runner前，
发现原提案的固定28次与逐项列出的控制不一致。该错误来自Planner计数，非资源或实现失败。
原提案保留；本记录提出唯一无删减的明确展开，不隐式缩减或合并负控。

## 建议更正

保留16个主案例；A01—A15共43个具名执行控制，每项一次候选或默认入口调用；
A16是本轮证据校验，不增加Provider调用。executed=43、imported=0。

| 主案例 | 固定执行控制ID | 调用数 |
| --- | --- | ---: |
| A01 | compressed_empty、editor_empty、euler_editor_empty、mapping_empty | 4 |
| A02 | bounds_valid（同案校验两向量及对象边界） | 1 |
| A03 | bounds_missing、bounds_extra、bounds_type、bounds_pointer | 4 |
| A04 | bindings_single、bindings_multiple_ordered、bindings_duplicate | 3 |
| A05 | script_null、script_local、script_external、script_partial | 4 |
| A06 | mapping_empty_branch、mapping_nonempty、mapping_wrong_context | 3 |
| A07 | additive_null、additive_local、additive_external、additive_partial | 4 |
| A08 | settings_valid、settings_type、settings_unknown | 3 |
| A09 | binding_reference_then_unknown | 1 |
| A10 | two_documents（同案覆盖两对象、顺序、文档及坐标隔离） | 1 |
| A11 | default_valid、default_lookalike | 2 |
| A12 | candidate_valid、candidate_unknown | 2 |
| A13 | precancel、midcancel | 2 |
| A14 | drift_guid、drift_source、drift_epoch、drift_strategy、drift_base、drift_enrichment | 6 |
| A15 | generic_duplicate、malformed_yaml、unregistered_strategy | 3 |
| A16 | 校验43份raw/detail、预期/实际、身份/hash/终态和清理前导出 | 0 |

A01与A06的空mapping控制按原表独立保留：前者是专用容器识别，后者是带合法binding条目
的完整ClipBindingConstant外壳。没有历史PASS导入或隐式抵扣执行次数。

## 引用验收口径澄清

保持现有Provider/consumer契约：null与本文件local引用识别并保留相应诊断，
不伪造外部GUID依赖Fact。external PPtr进入BaseFacts。原表“三种合法引用保留BaseFacts”
的字面表述不准确；此处指各自完整的基础引用语义，不要求为null/local新建Fact类型。
两类partial引用分别执行，不能以同一输入的首个拒绝替代另一字段的控制。

## 原边界保持

- 原Coder/只读Verifier流程不变，继承主会话模型/推理等级，无跨会话派发。
- 准备累计≤900秒、唯一runner≤300秒、新RunId、首必要失败即停，不重试。
- 仅POC候选、生成harness、runner和任务行政记录；默认行为保持。
- 不读真实大副本/ZT、不Unity/WPR/FullBuild、不安装/提交，不接Snapshot/Query。
- 新增外壳不创建增强任务；逐案完整证据和稳定快照仍是必要交付。

## Attempt B 授权继续（2026-10-28）

用户在 Attempt A 只读复核后明确授权新的限定继续。继续范围仅为：

- 修复导致首失败的 PowerShell 准备脚本生成方式；优先使用逐文件 `Set-Content` /
  `Add-Content` 或安全参数传递，禁止嵌套 here-string 再次作为代码载体；
- 保留 Attempt A 已封存的 Animation shell 候选改动，先完成编译，再执行原 16 主案例、
  43 个具名调用；不扩大字段支持，不重写失败期望；
- 新 RunId，准备累计上限仍为900秒，唯一 runner 上限300秒，`executed=43`、
  `imported=0`；首个必要失败即停，不修复重跑、不重试；
- Attempt A 证据只作 reference-only，不导入当前事实；失败和稳定快照均需独立封存。

本次授权不包含真实副本解析、Unity、WPR、FullBuild、生产路由、数据库、Snapshot、
Query、安装或提交。Coder 停止写入后，原 Verifier 仅复核本次修复、编译/runner结果和
默认行为紧邻对照。

### Attempt B 结果（2026-10-28）

- RunId：`task181-attempt-b-20261028T040500Z`。
- Harness/Production Release build：0 warning、0 error；唯一 runner 64,736ms 后退出码 1。
- A01 四项和 A02 `bounds_valid` 通过，共5项；A03 `bounds_missing` 为第6项首差异，
  后37项未执行，`executed=6`、`imported=0`、无重试。
- 实际与预期 Status、Reason、Facts、Deferred、CanCommit、ProviderSuccess 和 FileFailed
  全部一致。差异只来自沿用 TASK-179 的 `diagnosticControl`，错误要求此无引用负控必须有
  两条 null/local 诊断；实际诊断为0是预期。
- Verifier 结论：`STOPPED / HARNESS FIRST DIFFERENCE`，
  `candidate_logic_difference=false`、`harness_assertion_difference=true`。
- 证据：`.codex-artifacts/task181-animation-shell/attempt-b/`，7份 stable-source live/snapshot
  hash 全匹配，首六行 detail 已保留。64,736ms 只代表 runner 到首差异的墙钟，不是性能证据。
- 本轮不接受 TASK-181；仅记录测试接线 finding。修复断言并继续剩余控制需要新的 RunId 和单独授权。

### Attempt C 授权继续（2026-10-28）

用户已针对 Attempt B 的测试接线 finding 授权限定继续。新尝试只允许：

- 在 `AnimationShellContractTests` 中移除 A03 无引用负控对 TASK-179 `diagnosticControl`
  的错误依赖；保留对实际引用控制的独立诊断检查；
- 不改变候选 Animation shell 规则、任何预期状态、失败码、默认行为或 43 控制集合；
- 新 RunId，一次 restore/build/focused runner，准备累计≤900秒、runner≤300秒，
  `executed=43`、`imported=0`；首个必要失败停止，不重试、不改期望、不缩矩阵；
- Attempt A/B 证据只作 reference-only，当前结果独立封存；不读取真实副本/ZT，不启动
  Unity/WPR/FullBuild，不安装、不提交、不接 Snapshot/Query。

Coder 停止写入后，原 Verifier 仅复核该断言修复、43控制结果及默认行为紧邻对照。

### Attempt C 结果（2026-10-28）

- RunId：`task181-attempt-c-20261028T042000Z`。
- 仅允许修复 `diagnosticControl` 的编辑命令再次因 PowerShell here-string 解析失败；
  command_entirely_unparsed=true，`source_modified=false`。
- Build、runner、Provider、executed、imported 均为0，无重试；Attempt B候选和快照未变。
- Verifier 结论：`STOPPED / PREPARATION FAILURE`，无新增语义、构建或性能 finding。
- 证据：`.codex-artifacts/task181-animation-shell/attempt-c/`。

### Attempt D 授权继续（2026-10-28）

用户在 Attempt C 复核后再次授权限定继续。新尝试只允许：

- 只修改 `AnimationShellContractTests` 中 A03 无引用负控的 `diagnosticControl` 接线，
  使其不强制要求 TASK-179 的 null/local 诊断；实际引用控制的诊断断言必须保留；
- 编辑必须使用 apply_patch、Python 文件写入或逐文件安全写入，禁止 PowerShell here-string；
- 保留候选规则、预期状态/失败码、默认行为和43控制集合不变；新 RunId，一次 build/focused
  runner，准备≤900秒、runner≤300秒，`executed=43`、`imported=0`；首必要失败停止，
  不重试、不改期望、不缩矩阵；Attempt A/B/C只作reference-only；
- 不读真实副本/ZT，不启动Unity/WPR/FullBuild，不安装、不提交、不接Snapshot/Query。

稳定后原 Verifier 仅复核该断言修复、43控制结果和默认行为紧邻对照。

## 当前状态

尚未启动Coder/Verifier、修改实现、构建或运行测试。等待用户决定是否接受43次的明确矩阵；
未确认前不开始依赖此矩阵的工作。原执行授权仍有效，但不能同时满足冲突的固定计数。
