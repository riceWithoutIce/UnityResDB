# TASK-181 Attempt A — Animation 常规外壳生成契约提案

日期：2026-10-28。状态：`PASS / GENERATED_CONTRACT_ONLY`。

父任务：TASK-181。原 TASK-179、TASK-180 证据保持不变。本提案只准备用生成 fixture
验证常规 Animation 外壳的 Base 分类，不读取真实大文件正文，不接生产 Parser、数据库、
Snapshot、Query、Unity、WPR、FullBuild 或性能测量。

## 固定范围

- Coder 只修改 POC Provider、focused harness、runner 和本任务行政记录。
- 默认 Provider 路径必须保持原行为；新规则只能通过显式候选入口启用。
- 通用 reader 仍负责 YAML 语法、节点边界、重复键上下文和取消；Animation 策略负责
  资源上下文、引用承载字段和最小形状。
- 新 RunId；历史 PASS 只作 reference-only，`imported=0`。
- 一次 restore/build/focused runner，runner 上限 300 秒，准备累计上限 900 秒。
- 首个必要失败停止；保留 receipt、transcript、逐案 detail 和 stable-source，不修复重跑、
  不缩减矩阵、不临时扩大字段支持。

## 16 个主案例／28 个子控制

| 主案例 | 子控制 | 预期 |
| --- | --- | --- |
| A01 空集合上下文 | CompressedRotation、Editor、EulerEditor、pptrMapping | 四项明确空序列均 Complete；无延期任务 |
| A02 Bounds 合法 | center/extents 数值、对象边界 | Complete；无引用事实；无伪造延期 |
| A03 Bounds 失败 | 缺组件、额外字段、错误类型、PPtr-like | Unsupported；不可提交；无延期 |
| A04 genericBindings 结构 | 单条、多条顺序、重复字段 | 合法 Complete；重复 Invalid |
| A05 script 引用 | null、local、external、partial | 三种合法引用保留 BaseFacts；partial Incomplete |
| A06 pptrMapping 分支 | 空、非空、未知同名上下文 | 空 Complete；非空/未知 Unsupported |
| A07 Settings 引用 | additive null、local、external、partial | 合法引用保留；partial Incomplete |
| A08 Settings 标量 | 合法设置、错误类型、未知字段 | 合法 Complete；其他 Unsupported |
| A09 混合引用后未知 | 合法 script 后未知 binding 字段 | 保留诊断引用，但整体 Unsupported、不可提交 |
| A10 多文档/对象 | 两对象、跨文档边界、顺序 | 身份和 Fact 坐标准确；不跨文档延期 |
| A11 默认隔离 | Default 合法、Default lookalike | 既有终态/Facts 不变 |
| A12 候选隔离 | candidate 合法、candidate unknown | 只候选执行新规则；未知 fail-closed |
| A13 取消 | 预取消、中途取消 | Incomplete；无延期、不可提交 |
| A14 身份控制 | resource/source/epoch/strategy/base/enrichment drift | 各自 drift 码；不可提交 |
| A15 通用失败 | duplicate-key、坏 YAML、unknown strategy | 原错误码或 Unsupported；不被策略吞掉 |
| A16 逐案证据 | 预期/实际、raw/detail、清理前导出 | 28/28 明细完整，hash/identity/terminal 可重核对 |

A16 是证据控制，不代表额外 Provider 调用；总调用数固定为 28，执行前写入计划文件，
实际 executed/imported 必须与计划一致。

## 结果契约

每个子控制必须持久化：fixture 文本或可重算描述及 hash、入口/profile、registry tuple、
resource/source/epoch/schema identity、预期和实际 ordered Facts（路径、坐标、对象、文档）、
Provider terminal、BaseStatus/reason、DeferredFields、CanCommit、EnrichmentJobCreated、
诊断观察和断言结果。失败先保存原始结果，再终止；未执行项不得补成 PASS。

通过规则：

- 空集合、合法 Bounds、合法 Binding/Settings 且引用闭包完整时才 Complete；
- 所有合法 PPtr 都必须留在 BaseFacts；
- unknown、partial、非空未支持集合不进入增强；
- 默认入口与现有结果等价；
- detail、raw、receipt、source manifest 全部可校验。

## 观察性限制

这次只证明规则边界和默认隔离，不证明真实资源覆盖，不证明节点树/事件缓存可优化，
不证明 FullBuild、吞吐、内存或 600 秒目标。若生成契约通过，下一步仍需另行批准最小
真实 `sample-2.anim` 对照；若出现新结构，保留首个缺口并单开修复。

## 准入条件

本提案已完成执行细节整理，尚未启动 Coder。执行需要用户对“一次新 RunId 的 Coder，
稳定后原只读 Verifier 限定复核”单独授权；授权后不再改变上述范围、次数和停止规则。

执行记录：用户已批准并完成 Attempt D。A/B/C 的失败证据保持 reference-only；D 的生成契约
及限定只读复核已通过。此记录不授权真实资源或生产接入。
