# TASK-179 Attempt B — 限定修复提案

日期：2026-10-28。状态：`PASS / GENERATED_CONTRACT_ONLY`。

本提案落实用户批准的 F179-1/2/3 修复设计；已完成唯一 attempt-b runner。
attempt-a 继续保持 `PARTIAL / NOT ACCEPTED`，旧证据不变；原任务本轮生成契约已通过限定复审。

执行回执：`task179-attempt-b-20261028T000002Z`，49.547 秒，32 案 / 58 子控制
全部通过，executed=58、imported=0；清理前导出校验通过。完整记录见原任务卡
Attempt B 章节；原只读 Verifier 已关闭 F179-1/2/3 并确认 D01/D02，审核到此停止。
本状态为复审后的行政更新，不改封存快照或 manifest，不代表真实资源或性能验收。

## 目标与范围

只关闭三个已确认 finding：默认行为隔离、资源语义及原矩阵、逐案证据。
维持当前 POC/contract harness 范围。生成数据，不读 ZT，不启动 Unity、
Unity MCP、WPR、FullBuild，不安装、不提交，不接数据库、快照、查询或增强调度。
普通文件并行、单文件范围并行与本任务无关。

## F179-1：隔离方式

1. 移除 attempt-a 对共享默认 key 路径的无条件 `ValidateValueKey` 接线。
   只撤销本 finding 引入的行为，保留此前 Material 重复 data、ValidateOnly 等语义。
2. 新建明确命名的 POC 资源策略入口，必须由调用方显式调用；复用现有节点流、
   reader 和引用识别，不引入自有 YAML parser，不修改默认 selector 或默认参数。
3. 新策略可以新增独立内部文件；如需扩展共用 reader，只增加默认关闭的可选接线，
   不能让当前调用静默获得新语义。不得仅以“route 没改”证明行为没改。
4. 当前 focused run 直接检查 Default、MaterialHybrid 的既有期望及候选入口；
   这些是本轮执行的直接控制，不导入历史 PASS 或另建历史兼容验证体系。

## F179-2：语义闭合

### Animation

- class/root/extension 与 registry 明确匹配后才准入。
- 完整消费已支持文档范围；四类数值曲线及 m_FloatCurves、m_PPtrCurves、m_Events
  都保留引用扫描，禁止按 family 名称整体跳过。
- 合法、完整的 PPtr 即使位于数值曲线或未知嵌套字段，也进入 BaseFacts；
  不得使用旧 `animation_candidate_shape` 拒绝样本作为“已提取引用”的证明。
- 已扫描并通过已知数值形状的区域才生成延期字段。普通标量元信息可以保留；
  任意未知容器不能因为暂未发现 guid 就被当作已证明无引用。
- 未分类容器为 `Unsupported`；不能完成的 PPtr 为 `Incomplete`；语法损坏为
  `Invalid`；取消为 `Incomplete`。这些结果没有可发布事实或延期许可，诊断中可保留
  已观察事实，`CanCommit=false`，且不创建 EnrichmentJob。

### Material

- 支持 legacy repeated-data 和现代 sequence-entry 两种固定 fixture 形状。
- m_Floats/m_Ints：属性名与相应数值标量；m_Colors：属性名与固定 r/g/b/a 数值映射。
  允许已声明空集合；拒绝额外未知容器，不用 guid/fileID/type 名单代替 shape 校验。
- repeated `data` 仅在已识别集合上下文允许；同级重复四种 saved-property 字段仍 Invalid。
- Shader 与 TexEnv 的合法纹理引用保留；TexEnv 合法条目中已声明的 scale/offset 数值
  不得误判为未知引用容器。
- 值集合出现完整或部分 PPtr-like 结构时，均不得按纯值延期；本切片固定返回
  `Unsupported`。未知值容器同样 Unsupported，明确坏语法为 Invalid。

### 结果适配与延期描述

保留 TASK-178 兼容入口。候选入口必须接入真实语义判定，不能直接用其通用占位
`resource-specific detailed semantics` 宣称完成。只对实际存在且扫描证明安全的区域
输出具体文档/对象/字段描述，并绑定现有 resource/hash/epoch/strategy/schema identity。
纯引用资源允许无延期描述；无安全区域时不伪造延期字段。
不新增调度、存储或查询 DTO。所有结果 `EnrichmentJobCreated=false`。

## 固定 focused 清单：32 案

以下为固定 case ID；每案可以包含明确列出的多个 fixture/调用，不能用汇总名称省略
任一子控制。不得将 32 案解释成 32 次 Provider 调用。执行前在源码声明子控制清单及
实际预期调用数，报告 executed/imported，导入为 0。

| ID | 本轮直接控制 | 必须证明的结果 |
| --- | --- | --- |
| A01 | 纯数值 Animation | Complete；0 依赖；具体延期区域 |
| A02 | 数值区域前后引用 | 两侧引用完整有序；仅安全区域延期 |
| A03 | PPtrCurves 与 Events | 两类引用均为基础事实，含 null/local fileID 控制 |
| A04 | 四类数值曲线及 FloatCurves | 各 family 合法 PPtr 均保留；合法数值区域可延期 |
| A05 | 未知嵌套字段中完整 PPtr | 引用被观察，不得延期；容器仍未分类时整体 Unsupported |
| A06 | 部分 PPtr | Incomplete，不可提交、不延期 |
| A07 | 无 PPtr 的未知容器 | Unsupported，不能据零引用推断安全 |
| A08 | 坏数值结构及坏 YAML | 分别 Unsupported / Invalid，无延期许可 |
| A09 | 双文档、双对象 | ordered Facts、对象/文档及坐标准确，无延期跨界 |
| A10 | 扫描中取消 | Provider 终态与 BaseResult Incomplete，不可提交 |
| M01 | Shader、TexEnv 及前后引用 | 合法 scale/offset；完整有序基础引用 |
| M02 | Colors legacy 与 sequence | 合法值形状、上下文 repeated data、具体延期 |
| M03 | Floats legacy 与 sequence | 合法数值、具体延期 |
| M04 | Ints legacy 与 sequence | 合法整数、具体延期 |
| M05 | 空集合及纯引用 Material | Complete，延期描述只对应实际安全区域 |
| M06 | 同级重复 Colors | Invalid duplicate_key |
| M07 | 同级重复 Floats | Invalid duplicate_key |
| M08 | 同级重复 Ints | Invalid duplicate_key |
| M09 | 同级重复 TexEnvs | Invalid duplicate_key |
| M10 | 值集合完整/部分 PPtr-like | Unsupported，不当作值、不准入延期 |
| M11 | 未知值容器与坏 YAML | 分别 Unsupported / Invalid |
| M12 | 非法 Color 分量、Float/Int 值类型 | Unsupported，无延期许可 |
| I01 | resource GUID 漂移 | Incomplete resource_guid_drift |
| I02 | source hash 漂移 | Incomplete source_hash_drift |
| I03 | BuildEpoch 漂移 | Incomplete build_epoch_drift |
| I04 | strategy version 漂移 | Incomplete strategy_version_drift |
| I05 | Base schema 漂移 | Incomplete base_schema_version_drift |
| I06 | Enrichment schema 漂移 | Incomplete enrichment_schema_version_drift |
| I07 | 未注册 class/root/extension | Unsupported strategy_not_registered，不走 Default 兜底 |
| I08 | provider 失败及预取消 | BaseResult 非 Complete；无延期许可 |
| D01 | 默认 Material 既有合法与 lookalike | Default/MaterialHybrid 维持旧期望；候选独立拒绝未知值结构 |
| D02 | 默认 Animation 与普通重复键 | 默认引用/终态不变；普通 duplicate_key 仍拒绝 |

完整 Facts 预期必须从 fixture 人工定义的 golden 得出，不以同一待测入口输出充当 oracle。
比较现有 Provider 时也需独立期望；不得用另一个新策略输出证明等价。

## F179-3：证据在本轮生成、校验、持久化

- 每个 case/subcontrol 记录 fixture hash、实际输入文本或可重算生成描述、调用入口/
  profile、registry tuple、预期及实际完整 ordered Facts（包括路径、坐标、对象、文档）、
  resource/hash/epoch/schema identity、Provider terminal、BaseStatus/reason、延期字段、
  CanCommit、EnrichmentJobCreated、断言结果。
- 失败时先保存原始结果和错误，再判定退出；记录已执行/未执行项，缺项不能补成 PASS。
- runner 在 synthetic root 清理前导出自有明细到本 RunId 证据目录，并校验固定 case/
  subcontrol 集合、fixture/hash/身份、预期实际对比及明细 hash。明细不全则本轮失败。
- 不将常量 `no_production_routing_change=true` 当成证明；D01/D02 的实际记录和源码 diff
  是隔离依据。摘要、transcript、source-inputs 与明细保持不同证据职责。
- 清理仍按现有 runner 关闭自有输出；不因保留明细删除或改写 attempt-a。

## 执行和停止边界

待批准后复用原 Coder，由其完成上述实现；一份新的 RunId，执行一次 restore/build/focused
runner，沿用 `-HardTimeoutSeconds 300`。本提案不增加相邻套件、真实资源或性能测试。
准备阶段遇到首个必要失败或无法满足上述明确语义时即停止，保留证据，不调整期望、
缩减矩阵、自修重试或静默扩大支持范围。

源码允许范围：现有 provider POC、同一 contract harness 与其 runner，及任务行政记录；
修改既有 adapter/registry 只能为了候选语义接入并保留现有入口行为。新加依赖、全局 parser
重构、默认策略启用均不在范围内。

稳定后由原只读 Verifier 仅复审 F179-1/2/3 及 D01/D02 等紧邻控制；核验结果和封存，
不重跑 suite，不派生新全面审计。原 blocker 关闭且约定检查通过后结束复核。

验收只表示生成数据下的资源策略边界；真实资源、Unity、FullBuild、吞吐及收益均未验收。
