# TASK-189 D：首次 observation_gap 诊断收口

日期：2026-11-04。状态：`ISOLATED_FIRST_GAP_DIAGNOSTICS_PASS`。
承接[发布后停止记录](TASK-189-d-post-full-evidence-stop-20261103.md)。

## 授权和实现边界

用户同意先补首因诊断及隔离复现，再据证据讨论行为修复。本片只修改仓库 Service 的
诊断及对应 harness/runner；不访问真实消费者，不关闭或重启 Unity/Service，不继续
MCP，不清现场 gap、不更换 epoch、不重新 Full，也不安装诊断版。

`FormalBaseObservationStore.CaptureSnapshot` 在原有 gap 分支增加独立首写记录，文件为
Service 自有目录下的 `formal-observation-gap-{producer_epoch}.json`；未知 epoch 使用
`unknown` 文件名并在载荷中保留 null。schema 为 `resdb-formal-base-gap-diagnostic-v1`。
字段包括首次标记、UTC 时间、阶段、原因、路径、异常类型/HResult，以及最后成功读取的
producer/queue/editor-session 身份和心跳序列。身份是诊断上下文，不冒充成功观察证明；
尚未读到 producer 时相应字段允许 null。

存在性失败记录 producer 路径；锁超时记录 `journal_lock` 和 `queue.lock`；producer
读取失败记录 `producer_read` 和 `producer.json`；心跳超时和显式 gap 记录各自分支。
head/链、应用绑定、发布代的组合校验记录其阶段及目录，不将目录级上下文宣称为内部
某个子文件的精确首错路径。坏 producer JSON 由既有解析层规范化为 InvalidDataException，
诊断记录该实际异常类型，不改变原始异常契约。

同 epoch 的后续 gap 不覆盖首条记录；已有文件也不覆盖，采用原子 create-new。
新 epoch 可产生独立诊断，旧证据保留。常规诊断写失败不掩盖原 observation_gap，
同一 epoch 不反复重试写盘。本片不改变五秒阈值、启动握手、内存锁存、拒绝结果、
ConfirmPublished 行为或查询协议，也不增加自动恢复。

## 隔离验证

标准入口为 `Run-Contract-Tests.ps1 -Selector focused-task189-observation-diagnostics`。
生成项目通过 45 项诊断检查和 31 项既有观察回归，共 76 项；harness 编译零警告、零错误。

| 控制 | 结果 |
| --- | --- |
| 已观察 producer 后删除正式文件 | 原 gap 返回保持，记录 producer_presence / producer_file_missing |
| 真实独占 queue.lock | 原 gap 返回保持，记录 journal_lock、IOException 及 Windows 共享冲突 HResult |
| producer JSON 损坏 | 原 gap 返回保持，记录 producer_read / InvalidDataException |
| Service 单调时钟注入超过五秒间隔 | 原 gap 返回保持，记录 heartbeat_interval / heartbeat_interval_exceeded |
| 同 epoch 再次查询 | 继续拒绝，首次诊断字节保持 |
| 新 epoch 和 producer 显式 gap | 既有新 epoch 准入保持，单独留证，旧记录保持 |
| 诊断目标被目录阻塞 | 写入失败仍返回 observation_gap |
| 12 轮真实 journal 心跳替换与读取并发 | 使用真实锁及 File.Replace，保持 baseline_required，无 gap 诊断 |

并发控制仅证明这组有界调度，不能覆盖所有 Windows 时序或反推真实现场首因。
生成运行绑定 source snapshot 和实际 harness 摘要；runner 核对并逐文件导出两个结果
及五份诊断原文，导出摘要验证后清理自有 work。失败的开发尝试单独保留，没有覆盖。
开发中修正了 JSON 异常类型预期、观察握手准备及重复断言名称导致的导出门槛拒绝；
这些是 fixture/验收工具问题，未据此调整 gap 产品行为。

正式 `ResDBProductionRuntime=true`、关闭 harness 的编译也已通过，零警告、零错误。
完整证据位置见本地诊断结论。本片没有构建分发包或修改消费者安装。

## 结论与下一步

首因留证能力已通过隔离验证；真实现场旧版本没有该记录，无法回溯本次首触发。
Full 发布成功、applied 有效与 Service 内存 gap 并存的事实保持，不能宣称 freshness
恢复或 TASK-189 D 现场维护验收通过。真实调用仍停在 4/13，显式 Full 1/1，自动 Full
0/2，UI 0/2，探针未创建；这些来自已封存的停止记录，本片未重新查询现场。

建议下一步先对齐诊断版分发/安装和新的有界现场观察卡：明确新进程/epoch、调用及
Full 预算、首异常停止和首因文件收集。安装、重启及继续现场验收均留待后续对齐，
不将原失败 attempt 改写为成功。
