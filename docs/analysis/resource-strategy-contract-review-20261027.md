# Resource strategy contract static review

日期：2026-10-27  
范围：TASK-176；仅源码/测试/契约文档静态核对，未启动 Unity、FullBuild 或运行时采样。

## 证据对照

- `YamlResourceProfilesContractTests` 的 Animation golden 明确要求 `m_PPtrCurves[*].curve[*].value` 和 `m_Events[*].objectReferenceParameter` 两类基础引用。
- `AnimationSubtreePolicyContractTests` 覆盖曲线 family、`m_FloatCurves`、`m_PPtrCurves`、`m_Events`、未知嵌套结构和跨文档边界；因此数值 payload 的延期不能等同于整个曲线子树跳过。
- `UnityYamlAnimationSemantics` 当前只对四类数值曲线 family 做 opt-in shape guard；它不是完整的 Animation 引用策略证明。
- `UnityYamlMaterialSemantics` 将 `m_Colors/m_Floats/m_Ints` 置为 `ValidateOnly`，并仅允许值集合或 `m_TexEnvs` 内部的 `data` 重复；同级重复字段仍由通用 duplicate-key 规则处理。
- 外部查询契约已经识别 `large_yaml_policy_disabled`，并要求 deferred 成员带显式不完整原因；这与新 `ChunkedBase` 的准入证明是不同层次。

## Findings

### F176-1 — Animation 专用策略仍需补“引用扫描与数值延期分离”的实现证据

现有 shape guard 只覆盖数值曲线形状，不能单独证明 `m_FloatCurves` 或未知嵌套区域不含 PPtr。契约已经要求先完成结构扫描，再决定是否延期；实现任务必须补充曲线内部 PPtr、事件引用和未知结构的基础状态测试。当前分类：`FOLLOW-UP`，不阻塞文档冻结。

### F176-2 — Material 值集合的合法形状边界尚未成为生产失败契约

当前 `ValidateOnly` 路径会验证结构并抑制引用投影，但生成 fixture 中的嵌套 lookalike 只证明“不产生 Material Fact”，不能证明所有未知值形状都可接受。实现任务需要决定并测试：合法值形状、PPtr-like 结构和未知容器分别返回 `Complete`、`Incomplete/Unsupported` 或 `Invalid`。当前分类：`FOLLOW-UP`，不降低既定集合语义。

### F176-3 — Legacy large-YAML deferred 与 `ChunkedBase` 已正确分离

现有 `large_yaml_policy_disabled` 只表达覆盖不完整和查询不完整原因；没有证据支持把它升级为安全分块或自动 Enrichment。当前分类：`CLOSED FOR THIS REVIEW`。

### F176-4 — 查询线协议字段名尚未冻结（设计层已收敛）

`BaseOnly`、`AllowPending` 和 `RequireEnriched` 的一致性语义以及草案字段已写入契约表，包含基础/增强状态、身份字段和错误码。当前分类：`DESIGN CLOSED / IMPLEMENTATION FOLLOW-UP`；旧 query schema 的兼容映射、分页和批量 envelope 仍需在生产 API 实现任务中单独冻结。

### F176-5 — 现有 Profile selector 不能直接充当资源策略注册表

`UnityYamlResourceProfileSelector` 的 `Default` 是当前 Provider 的兼容语义，并且未知 class/root 会回到 `Default`。新契约要求未注册资源策略返回 `Unsupported`，因此实现时必须保留现有 profile selector 的兼容边界，另外建立显式 `ResourceStrategyRegistry`；不能把 `Default` fallback 直接解释为新策略已注册。当前分类：`IMPLEMENTATION DESIGN FOLLOW-UP`。

## 结论

静态契约方向一致，未发现需要回滚或放宽基础发布门槛的 blocker。TASK-176 证据状态为 `PARTIAL`：资源策略边界可进入下一轮接口设计；F176-1、F176-2、F176-5 仍需要实现证据，F176-4 已完成设计层收敛但不代表生产 API 通过；真实大 YAML 仍未获得 `ChunkedBase` 准入。

