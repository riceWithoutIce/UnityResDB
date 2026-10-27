# TASK-172：普通资源文件级并发参数设计审查

日期：2026-10-26。
状态：设计审查稿；不是生产实现或测试执行准入。

## 目标

把普通资源文件级两路上限改为用户可选 1／2／4 档，默认仍为 2。普通资源并发指同一个 Index Worker 内多个独立文件同时处理。大文件内部 range 并行、manifest 准备并发与顶层 Worker 数量分别建模。

前置依据：`docs/analysis/provider-core-attribution-and-ordinary-resource-concurrency-freeze-20261026.md`。TASK-171 用于识别 Provider 成本；本设计不以它证明精确 self CPU 为前提，但不得在同一性能对照中同时更改 Provider 和文件级并发。

## 当前耦合与设计取舍

`OrdinaryRouteScheduling.Width` 及其 width 校验最多 2；`GlobalCapacityLimits.From` 的 Metadata I/O 固定为 2；普通任务跨整条路由持有该 lease。`ProductionManifestScanner.PreparationWidth` 同时依赖 ParserConcurrency/MaximumOpenAttempts。session 的 attempt 上限来自 profile 通用 limits。

因此，不选择“仅把 ParserConcurrency 改为 4”的实现：它既不能完整解决所有两路限制，也会改变其他阶段的容量含义。

建议为注册 execution profile 增加独立的普通资源策略，包含文件级宽度及配套容量；它不能只是通用 ParserConcurrency 的界面别名。原 profile 通用 limits 和大文件 v4 快照保留原含义。旧 profile 的 canonical bytes/hash 与注册身份必须逐字节兼容，新字段缺省走旧实现；新档位使用新的注册身份，禁止重写旧 tuple。

## 建议容量矩阵，待设计确认

下表属于 ordinary/identity 处理区间的容量，不是大文件 range worker 数：

| 所选普通文件数 N | ordinary active 上限 | Metadata I/O | Content stream | Parser lease | open attempts 上限 |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 1 | 2 | 1 | 1 | 4 |
| 2，默认 | 2 | 2 | 2 | 2 | 4 |
| 4 | 4 | 4 | 4 | 4 | 8 |

ordinary task 每项仍请求 metadata/content/parser/memory 各一份；memory token 上限沿用本区间 open attempts 数，现有实际字节内存政策不放宽。一个普通文件可能同时有 YAML 和 meta 两个 attempt，所以不能只给 N 个 attempts。

identity-only 保留独立单 lane，共享本区间 metadata、memory 与 attempt 总量；不预留额外保底 token。N=2 保留当前可能等待的行为，N=4 不承诺四个普通任务与 identity 必然同时取得全部容量。测试必须证明等待可取消、无泄漏，不能为达到峰值而突破总额。

准备阶段固定使用旧基线 limits，目标宽度 2。大文件边界先 DrainAll；进入 v4/deferred 时使用原基线容量/attempt 政策及原大文件快照；回到 ordinary 时才重新使用表中区间容量。不得把 N=4 写进 v4 的 Parser/worker/range 规划或容量准入。

## 必须先闭合的工程设计点

上述矩阵目前不能直接套进现有单一 governor/session attempt 对象。实现前需要确认一个具体方案：

1. 由 session owner 在普通区间与 Boundary 之间切换容量域；每次必须先完成 DrainAll，并验证 lease、waiter、attempt 都归零。禁止活动任务期间改写同一个 governor 的容量。
2. 旧大文件域使用原对象或原 limits 的等价独立对象；普通域使用新策略对象。任何时刻只有当前域可授予资源；不可通过两个域同时发放 token 绕过全局上限。
3. Attempt owner 与 governor 的域选择必须一致。两域遥测分别保留，各自累计 requested/granted/released/wait/peak；终态检查全部域平衡，不用最后一个对象覆盖早期记录。
4. 不重置或放宽实际字节内存守卫、取消/失败传播、Writer 完成顺序和 publication gate。若域切换要求超出局部改动，应回到设计讨论，不由 Coder 扩展为调度框架重构。
5. 普通策略应从 Editor 注册 profile → canonical hash → idle activation → Worker handoff → session scheduler/capacity/attempt 快照完整贯通；大文件设置文件独立展示和记录。缺省旧行为、未知档位拒绝、运行中快照不变。

本卡推荐该域隔离方向，但尚未批准其实现；不能用“仅保证大文件设置文件没改”代替大文件实际准入语义不变。

## 后续实现卡应冻结的验收

- N=1／2／4 的选择、生效值、实际普通文件峰值分别可见；生成的充分并行输入可达 N，不超 N。identity lane 峰值不超 1，顶层 Worker 仍为一个。
- 默认 N=2 与原 profile 的结果、限制和旧 hash 兼容；新 tuple/hash 逐一注册，非法组合拒绝；idle 应用与运行中快照保持。
- 同一个生成 inventory 在三个档位的准备宽度均为 2；v4/deferred 的边界、range 计划、准入、deadline 和结果与原基线一致。
- YAML+meta 双 attempt、ordinary/identity 竞争、普通↔大文件边界、首失败、取消与终态全域平衡；正常引用及既有 Material/Animation 语义一致。
- 性能比较只改 N=2 与 N=4，Provider、输入、sink、Writer/channel、内存政策和输出语义相同。固定 equal-work 生成输入、顺序与次数；冷输出且不复用旧成果。比较墙钟、进程 CPU、分配/GC、峰值内存、容量等待、Bridge/Writer 反压和 canonical 结果一致性。
- trace 与未追踪比较分开；生成数据结果不外推真实 ZT，也不承诺翻倍提速。是否保留四路由结果与资源代价共同决定。

具体文件修改清单、schema/canonical 兼容方案、比较单元数、预算和首失败停止规则，必须在批准实现前形成补充执行卡；当前不让 Coder 自行补成运行计划。

## 顺序、交付与授权边界

先执行/评审 TASK-171 的能力结论，同时由主会话完成本卡容量域设计对齐。再冻结 TASK-172 的实现卡，批准后按本会话 Coder → 稳定快照 → 只读 Verifier 流程执行。两者不并行修改同一生产源码。

当前仅新增设计文档。没有生产改动、子agent、构建或测量准入；不读取 ZT 资源正文、不启动 Unity、不安装、不 Full Rebuild、不 commit/push，不修改 TASK-170 原封存及其哈希绑定任务卡。
