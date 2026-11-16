# TASK-189 D：Full 发布后的取证停止与续跑边界

日期：2026-11-03（续跑收尾为北京时间2026-11-04）。状态：`CONTINUATION_C_FIRST_CALL_OBSERVATION_GAP_STOP`。
承接[协议计划修正](TASK-189-d-protocol-plan-correction-20261103.md)。
本片只读封存现场、离线修复取证工具和准备续跑方案，不启动新真实连接或提交 Index。

## 已完成与尚未验证

用户按卡提交一次显式 Full，job 为 `job-94a896a2470040daa1a3b8a606f1878b`。
worker 为 published / valid_complete，lifecycle 为 terminal / published。
新 generation 为 `6f7f6852-1a90-4674-90dd-fd0e642419ea`，build epoch 为
`e04e0e99-496f-4a97-8bed-dc67fa8a0801`。当前 epoch 的 applied.json 已生成，
head、fence、applied 水位均为 0；同一 producer 仍 observing，心跳递增。

发布后的精确文件封存完成 51 项核对：applied→prepared→fence、active、数据库、
发布 manifest、输入 manifest descriptor、result/lifecycle/ack 的身份及摘要对应。
prepared.manifest_sha256 指输入描述，applied.manifest_sha256 指发布代 manifest，
两者职责不同。17 个保护文件中只有 active 按预期变化；320 个历史控制文件中
319 个保持，index.ack.json 按本次 Full 更新，且摘要匹配 lifecycle。
协议运行时固定的 10 个配置/工具 pins 保持，原 Unity/Service PID、启动时间与路径保持。
无待处理 requests/claims；探针及其 meta 均未创建。

封存的旧、新 SQLite 已离线逐行比较：原两资源的源身份（除新 build_epoch）、
results、2 条 facts、7 条 diagnostics、2 条 deferred 完全一致。
原 generation 与数据库保留。本次新 build/attempt 摘要变化不混同于源内容漂移。

这仅证明发布文件和应用凭据相互绑定，不代表尚未执行的 v4 require_fresh 查询通过，
不补造停止观察器缺失的时间段，也不将 worker 内部耗时作为全链性能证据。

## 两个取证错误与人为停止

publication-watch-b-2 因读取 project-service.json 时 FileNotFoundError 停止，最后采样
仍为旧代、0 新 worker；不能据此判断此次 Full 的中间状态或 90 秒发布观察门槛。
maintenance-observer-b1 因正式 service-owner.json 的 WinError32 停止，已保留准确路径、
阶段和已有原文。源码 WriteDescriptor 使用独占暂存文件后 File.Replace 正式文件，
不能仅凭 FileShare.None 那一行就认定正式 owner 冲突的具体来源。这两项均为取证缺口，
当前没有据此确认产品发布失败。

protocol-b 第一阶段 2 次调用完整响应通过，之后未发送任何 tools/call。
为正常关闭 owned launcher，在仓库 gates-b/phase-2.json 写入明确的 operator_abort，
驱动在 gate 校验处停止，result 中 gate_keys_or_phase 是人为终止机制结果。
它不是第二个产品拒绝，也没有伪造目标 journal。launcher 正常退出码 0；
旧 gate、驱动、transcript 和 STOP 原样保留，不能覆盖后重新沿用该 attempt。

封存工具初次误用安装前 preflight-a 的 package manifest 摘要，已留下独立 STOP；
正确基线为已获准安装、且 protocol-b 固定的运行 pins。修正后新目录封存通过，
未改目标文件。该本地断言错误不增加现场工具或 Full 次数。

证据在 `.codex-artifacts/task189-startup-repair-20261103/`：
`protocol-b/`、`gates-b/phase-2.json`、`publication-watch-b-2/`、
`maintenance-observer-b1/`、`post-full-stop-b/STOP.json`、
`post-full-stop-b-2/result.json` 和 `post-full-stop-b-2/sealed-resource-comparison.json`。

## 取证工具修订要求

新工具放独立 tool-repair-c 目录，保留旧脚本及失败证据，不改产品/安装内容。
明确路径的短暂消失/替换与正式 owner 共享冲突作为 sampling_gap 记录路径、阶段、
错误和时间，在下一常规采样继续；连续缺口超过有界限制即停止。不能将权限拒绝、
坏 JSON、身份或摘要不符当作可忽略竞态，不得因此宣称连续观察无缺口。
使用真实 Windows 独占写入、消失/替换 fixture 和负控验证。
新驱动提供显式本地停止信号，不再依靠无效 gate 表示人为停止。

离线修复已完成：12 项采样控制通过，包含真实 Windows 独占句柄和删除/替换 fixture，
以及缺口超限、权限、坏 JSON 与身份负控。9 个实际假 stdio 场景覆盖完整 12 调用、
仅续跑 10 调用、坏 catalog 零调用、人为停止零调用/两调用后不追加、epoch 不符、
代未推进、旧 gate 摘要不符及无效停止信号。另保留 5 项解析、6 项参数负控。
旧三个工具摘要保持，未修改产品或访问真实目标。

新阶段准入工具从已封存数据重建隔离目录，3 项控制通过：短暂状态缺失后仅发布新
phase-2 gate、权限拒绝不发布 gate、进程检查晚于截止时不发布 gate。进程查询为封存
身份模拟，不能宣称验证当前真实进程；30 秒准入上限在发布 gate 前再次检查，进程查询
使用剩余时间。相关证据为 `capture-offline-c3/result.json`。

最终准备文件为 `protocol-config-c.json` 和 `continuation-c.json`，固定原 phase-1 gate
及五个新工具摘要；它们只描述待确认运行，没有启动真实连接。
较早的 `*-c-prepared.json` 仅为准备中间稿，不用于执行。工具结果在
`tool-repair-c/result.json`、`sampling-fixtures-b/result.json`、
`driver-fixtures-d/result.json`。这些是离线开发自检，不能补全原观察缺口。

## 待确认的续跑方案

当前实际调用累计 3/13：protocol-a 失败 1 次，protocol-b 第一阶段成功 2 次。
显式 Full 已用 1/1；自动 Full 已用 0/2；UI 已用 0/2；探针未创建。

建议保持当前 Unity/Service 和已发布代，从发布后阶段开始，新建一次 stdio 连接，
只执行原 phase 2–6 的剩余 10 次，不重放已通过的 phase 1、不再显式 Full。
初始化和 catalog 各一次，沿用完整 data/freshness、准确拒绝与同 epoch 断言；
封存 phase-1 gate 固定摘要作为阶段衔接，当前文件身份准入后才放行 phase 2。
后续最多 2 次自动 Full、2 次用户 UI 读取和唯一探针范围保持。
首异常停止、无重试、无自动重连；累计调用上限仍 13。

本方案增加了原“单连接、停止后不重连”以外的一次明确续跑连接，需要用户只对该新增
边界确认。离线修复与控制先完成，再提交可审阅结果。没有确认前，不启动真实连接、
不继续查询/探针/Pause/Resume，也不清 gap、重启 Unity 或补跑 Full。

用户已明确回复“同意，按剩余10调用续跑方案执行”，授权上述一次连接修订。
当前51项精确文件/身份准入再次通过，原epoch、进程身份、新发布代与0/0水位保持，
固定工具/配置pins无漂移，无待处理控制或探针。续跑证据使用protocol-c、gates-c及
maintenance-observer-c，原attempt不覆盖。stdin准备wrapper第一次缺少本地import路径，
在任何snapshot目标读取或连接前退出；修正本地搜索路径后准入通过，该调用错误单列
continuation-c-prelaunch-note.json，不增加真实调用或Full次数。

## 授权续跑的实际结果

一次新stdio连接已执行 initialize/tools/list 和第1次 status({})，完整data与预期严格
一致；freshness返回unavailable / observation_gap，所有观察身份和水位字段为null。
驱动在本次第1工具调用后停止，没有发送Animation get(true)或后续任何调用，launcher
正常退出码0。累计实际4/13：旧失败1、protocol-b成功2、protocol-c停止1。
显式Full仍1/1、自动Full0/2、UI0/2，探针未创建；没有重试或再建连接。

maintenance-observer-c封存573份文件，0采样缺口/0消失竞态，收到本地stop请求后正常
退出。停止后再次51项精确封存通过，原Unity/Service身份、观察epoch、generation及
原资源保持，无新增worker或待处理控制。before/after非易变文件摘要一致。
这些是有界采样和当前快照，不能证明所有瞬态行为都被覆盖。
原始响应、transcript、STOP在protocol-c；核对在continuation-c-stop/analysis.json。

## 只读源码诊断与下一片建议

FormalBaseObservationStore.CaptureSnapshot有多条observation_gap路径：锁前producer
存在性检查失败；Service观察心跳推进间隔超过5秒；producer显式gap或已有内存锁存；
广泛的IO、权限、数据/参数/状态与JSON异常统一锁存。仅新producer_epoch清除锁存。
当前源码没有保存首次锁存路径、时刻或原异常，不能从本次响应确定真实首触发。

ConfirmPublished验证journal、fence和发布代，但不读取该内存continuityLost标志，
因此有效applied与Service查询gap可以同时存在。当前文件通过不能自动恢复该租期。
AtomicFile正常替换使用File.Replace，没有找到先删正式producer再写回的实现，
不能把先前取证竞态直接认定为产品首因。

建议下一片限定为首次锁存诊断和隔离复现：保留精确分支、路径、异常、时刻及相关
epoch/心跳；分别注入存在性失败、锁超时、读失败及Service采样延迟，并用真实并发
替换控制核对。先不放宽5秒阈值、不清现场gap或重启恢复，再据证据决定行为修复。
本片未修改产品、安装内容或任何目标配置；真实维护验收仍未通过。

## 后续首因诊断片（2026-11-04）

用户已同意后续窄范围诊断。[首因留证收口](TASK-189-d-observation-gap-diagnostics-20261104.md)
完成 Service 首次 gap 记录及隔离复现：45 项诊断检查、31 项既有观察回归通过，
五秒阈值、锁存和原拒绝保持。诊断和结果原文已导出，真实现场未操作、未重跑。
此增量不改变本卡的 continuation-c STOP，不能回溯旧现场首因，也不代表 freshness
恢复；诊断版尚未安装，后续现场范围仍需单独对齐。
