# 历史证据准入与收敛约束

日期：2026-10-27。状态：已对齐的设计约束；尚未实施入口改造。

## 目的

UnityResDB 的诊断和性能任务会产生多个 attempt、快照和失败回执。由于源码、脚本、配置和二进制可能在每个版本发生较大变化，历史证据默认只能提供背景和回归参考，不能自动成为当前运行准入证据。

本规则用于防止证据跨版本扩散、无限 fallback、递归继承和预算失真。

## 证据等级

每份证据必须声明一个且只有一个用途：

1. `BACKGROUND_REFERENCE`：仅供设计理解和问题定位，不能进入任何 PASS 或运行准入判断。
2. `REGRESSION_REFERENCE`：可用于比较固定预期、检查历史失败是否再次出现，但不代表当前版本执行过。
3. `CURRENT_ADMISSION`：本次 RunId 直接产生，并由当前入口绑定、校验和封存，才可用于当前运行准入。

FAILED、FIRST_DIFFERENCE_STOP、INVALID_AFTER_STOP_BOUNDARY_VIOLATION 和未完成封存的结果，最多属于前两级，永远不能升级为当前准入证据。

## 默认与显式复用

- 新 RunId 默认从零建立当前准入证据。
- 历史证据只有在执行卡中按文件、hash、字段和用途显式列出时才允许读取。
- 不允许入口在当前字段缺失时自动读取任意历史目录、最近一次成功结果或父 attempt。
- 不允许通过 `imported PASS`、兼容字段或派生计数填充当前 `executed` 字段。

## 直接复用的硬条件

历史内容只有在以下条件全部成立时，才能减少当前检查：

- 源码、脚本、配置、二进制、依赖版本、输入和工具身份均符合执行卡声明；
- 封存快照成员的 path、bytes、SHA-256 全部匹配，而不是只读取快照顶部 hash；
- 历史结果不是失败、首差异停止、边界违规或未闭合状态；
- 当前入口实现能独立验证这些 hash、成员集合、schema、计数和输出闭合；
- 运行身份（RunId、nonce、PID、创建时间、instance、QPC窗口）全部重新生成，不能从历史回填；
- 复用范围仅限执行卡列出的检查，不得顺带复用其他检查或隐藏前置条件。

任一条件不满足，相关检查必须在当前 RunId 重新执行。

## 防止递归继承与扩散

- 一个当前尝试最多直接引用一个明确的原始稳定快照；禁止 `e→d→c→b` 的多级证据链。
- 被引用的快照不能再把其他历史 attempt 作为当前准入来源，除非执行卡逐项列出并重新完成同样的硬条件验证。
- 历史来源文件必须有封闭 manifest；目录扫描、最近文件、同名文件和 fallback 路径全部拒绝。
- 共享逻辑文件必须做精确字节比较；若只允许身份字段变化，必须声明字段白名单并比较规范化后的其余内容。
- 入口只接受一个明确的当前准入对象，不在多个 receipt、manifest 或目录之间择优。

## 失败、重跑与预算

- 首失败后不得在同一 RunId 修复、重写 hash、补写 receipt 或重跑。
- 新尝试必须使用新的 RunId，保留旧失败及违规证据。
- 所有尝试的实际墙钟都计入总预算；无效尝试也不能从预算中删除。
- 首轮日志被覆盖或无法独立复核时，按可证明的保守上界计入，并暂停精确剩余预算承诺。
- “未执行”必须显式记录为 `NOT_RUN`，不能由历史结果替代当前执行计数。

## 证据字段语义

当前 receipt 若引用历史材料，必须同时写出：

```text
historical_reference_used = true
historical_source_run_id = <source>
historical_source_snapshot_sha256 = <hash>
current_execution_count = <actual current count>
historical_reference_count = <imported count, if any>
```

`historical_reference_count` 不得写入 `current_execution_count`。只有当前执行结果可以生成 `CURRENT_ADMISSION`。

## TASK-175 当前决策

attempt-b 的 20 项编排结果保留为 `REGRESSION_REFERENCE`，不再作为 attempt-c/d/e 的管理员采样准入。attempt-d 标记为无效；attempt-e 的绑定 PASS 因入口和成员校验不足不具备准入效力。

后续回到 TASK-175 时，优先在新的 RunId 直接执行20项本地编排替身检查，让入口消费当前结果；不再继续 prior-control 导入链。真实管理员采样仍须在当前 RunId 的准备和只读复核通过后另行授权。
