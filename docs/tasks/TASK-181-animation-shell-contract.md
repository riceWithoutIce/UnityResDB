# TASK-181 — Animation 常规外壳基础契约

日期：2026-10-28。状态：`PASS / GENERATED_CONTRACT_ONLY`。

父任务：TASK-179、TASK-180。本文只把真实形状调查转为生成契约，不授权生产路由、真实大文件解析、Unity 或 FullBuild。

## 目标

为已观察到的 AnimationClip 常规外壳定义最小 Base 支持表，避免候选策略因为合法空集合或常规元数据被迫拒绝，也避免把混合容器整体当成值语义跳过。

## 固定职责

### Base 必须处理

- 确认 class 74、root `AnimationClip`、`.anim` 和对象/文档边界。
- 对空 `m_CompressedRotationCurves`、`m_EditorCurves`、`m_EulerEditorCurves`、`pptrCurveMapping` 只接受显式空序列；非空形状仍单独判定。
- 对 `m_Bounds` 验证 `m_Center`、`m_Extent` 的 x/y/z 数值映射，拒绝缺字段、额外容器、PPtr-like 值和错误类型。
- 遍历 `m_ClipBindingConstant.genericBindings` 的每个条目；验证条目边界、字段类型和重复键。
- 对 `genericBindings[*].script` 做完整 PPtr 识别；保留 null/local/external 目标语义，不能按“当前样本全是 fileID:0”忽略非空引用。
- 对 `pptrCurveMapping` 识别空形状；非空形状在没有独立契约前返回 `Unsupported`。
- 对 `m_AnimationClipSettings` 分别处理 `m_AdditiveReferencePoseClip` 和已声明标量字段；引用字段必须扫描，未知字段/容器 fail-closed。
- 保持基础 Fact 的 source document、object、field path、坐标和顺序；观察到引用但父容器未完整分类时，结果不可提交。

### 不进入本任务

- 绑定 path 的详细解释、曲线重建、编辑器曲线语义、循环/姿态组合解释。
- 非空 `pptrCurveMapping` 的完整支持。
- 任意 Unity 版本新增字段的通用容错。
- EnrichmentJob、Snapshot、Query、数据库、worker、生产 ParserMode 和性能测量。

## 失败语义

| 情况 | 结果 |
| --- | --- |
| YAML 语法损坏或同级重复键 | `Invalid`，沿用原错误码 |
| PPtr 缺字段、类型不完整或对象边界不能确认 | `Incomplete` |
| 未声明容器、非空未支持集合、未知字段 | `Unsupported` |
| 已支持形状且 Base 引用闭包完整 | `Complete` |

失败结果不得进入 BaseSnapshot，不得生成延期描述或 EnrichmentJob。诊断可以保留已观察的合法 PPtr，但不可把它当作可发布事实。

## 生成 fixture 矩阵

最小矩阵建议固定为 16 个主案例、至少 28 个子控制：

1. 四种合法空集合及空 `pptrCurveMapping`；
2. Bounds 合法 x/y/z、缺组件、额外字段、错误类型、PPtr-like 注入；
3. genericBindings 单条、多条、顺序、重复字段；
4. script 的 null、local、external、partial PPtr；
5. Settings 的 null/local/external `m_AdditiveReferencePoseClip`、合法标量、未知字段；
6. 非空 `pptrCurveMapping` 和未知同名上下文；
7. 同一容器先出现合法引用、后出现未知结构；
8. 默认 Provider 与显式候选的合法/拒绝对照，确认默认行为不变；
9. 取消、identity drift、unknown strategy 和 malformed YAML。

每个子控制必须保存独立 fixture hash、预期状态、实际状态、ordered Facts、对象/文档身份、延期字段、CanCommit、终态和失败位置。预期结果必须独立声明，不能用候选自身输出作为 oracle。

## 执行边界

- 仅使用生成 fixture 和现有 POC harness；不读取三份 13–18 MB 真实副本正文。
- 一次 restore/build/focused runner；建议 runner 上限 300 秒，准备累计上限 900 秒。
- 新 RunId，历史证据只作 reference-only，不导入旧 PASS。
- 首个必要失败停止；保留 receipt/transcript/detail，不修复重跑、不缩减矩阵、不扩大字段支持。
- Coder 完成后停止写入；只有稳定快照形成后，才准入原只读 Verifier，且只复核本任务结果和紧邻默认行为对照。

## 通过后的含义

通过只说明生成数据下常规 Animation 外壳的 Base 分类契约成立。它允许继续讨论最小真实副本解析对照，但不意味着真实资源覆盖完成，也不证明任何 FullBuild 或性能收益。

## 当前决策

TASK-180 的三份真实 Animation 副本保持封存；真实 Material 和引用型 Animation 样本缺口保持显式。TASK-181 先解决规则支持表，再决定是否准入最小真实副本解析。

设计审查记录见 `docs/analysis/task181-animation-shell-design-review-20261028.md`。
结论是先做生成契约；该切片的主要收益是兼容性和基础完整性，不预设 Provider 或 FullBuild
性能收益。通过后才准入一次最小真实副本对照。

## Attempt D 结果

- Attempt A 因准备脚本解析失败停止；Attempt B 在 A03 旧诊断断言接线处停止；Attempt C
  因同类脚本解析失败停止。以上证据均保留，未导入当前事实。
- Attempt D 仅修正 `diagnosticControl` 接线，未改变候选规则、预期状态、默认行为或43控制集合。
- RunId：`task181-attempt-d-20261028T043500Z`；Harness/Production 0 warning、0 error；
  16/16 主案例、43/43 控制通过，executed=43、imported=0、pending=0。
- 43条detail/raw、7/7 stable-source hash保留并通过复核；单调准备+runner为168.9331559秒，
  在准备900秒、runner300秒预算内。
- 原只读 Verifier 已确认生成 Animation shell 契约切片 PASS；报告位于
  `.codex-artifacts/task181-animation-shell/attempt-d/verifier-review.md`。
- 本结论只覆盖生成数据和默认隔离。真实副本、真实Material、生产路由、数据库、Snapshot/Query、
  Unity、FullBuild、发布和性能仍未验收。
