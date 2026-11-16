# TASK-189 F：心跳与采样首因诊断

日期：2026-11-04。状态：`ISOLATED_HEARTBEAT_CAPTURE_DIAGNOSTICS_PASS`。
承接[E片首因取证](TASK-189-e-diagnostic-distribution-observation-card-20261104.md)。

## 目标与范围

用户在只读原因分析及具体提案后回复“继续”，授权补齐诊断及隔离验证。该授权不包含
消费者安装、Unity/Service重开、真实MCP、Full、清理gap或调整freshness准入规则。

已有正式DLL隔离复现表明：producer及时心跳、Service不读取超过五秒时，同样会记录
`heartbeat_interval_exceeded`。旧诊断不能区分读到新序号时过期与序号未推进时过期，
也未记录前次采样间隔。现场具体停顿来源尚未确定，不能直接按误报解除锁存。

修改限`FormalBaseObservationStore.cs`和`Task189ObservationDiagnosticsControls.cs`；
直接依赖runner只将导出诊断数量由5改为7，以封存新增的分支及跨epoch原文。原代码
修改前字节另存忽略证据目录，不覆盖历史dirty或旧attempt。无新selector或双轨诊断实现。

## 实现

诊断文件名与同epoch首写规则保持，新增记录使用`resdb-formal-base-gap-diagnostic-v2`。
原stage/reason、路径、异常和producer身份字段保留；旧文件不迁移、不覆盖。新增
`capture_context`包含：

- `heartbeat_branch`：`heartbeat_advance_expired`或`heartbeat_not_advanced_expired`；
  非心跳过期分支为null，不能据此将producer显式gap归因为Service超时。
- 前次Service接纳的producer epoch/序号/状态，本次已读producer状态/更新时间及同epoch
  序号差。`producer_read_in_capture=false`时，不将缓存producer冒充本次成功读取。
- 距前次推进、前次capture进入同步区、前次capture完成的单调时间差；这些capture是
  调用边界，不等于成功在线证明。跨epoch不计算序号差或前次推进间隔。
- 当前capture请求至检查、同步锁等待、journal锁等待及取锁后至检查的耗时。
- Service PID/启动时间、capture请求UTC及5000ms阈值上下文。UTC仅供关联，不用于续期。

诊断时钟与`lastAdvance`分开；所有原五秒表达式、continuityLost锁存、返回结果及
发布/查询路径保持。每次capture只保留固定大小的上下文，不增加周期磁盘日志或采样
线程；首错时一次写诊断。没有使用可选的历史采样环，本片不承诺重建连续时间序列。

## 验证与边界

标准selector为`focused-task189-observation-diagnostics`，本次结果：

| 检查 | 结果 |
| --- | --- |
| 新诊断及原首错控制 | 88项PASS，覆盖两心跳分支、身份/时序、锁超时、读取失败、跨epoch空值、首条不覆盖及写失败保持拒绝 |
| 原观察控制 | 31项PASS，包含启动握手、producer过期、Service过期和同epoch锁存 |
| 真实计时fixture | producer六次及时心跳保持observing，Service延迟超过五秒后准确记录advance_expired及前后序号/间隔 |
| Harness及正式配置编译 | 零警告、零错误 |
| 证据导出 | 两份结果及七份诊断按runner逐项摘要复制，运行work正常清理，持久环境保持 |

真实计时fixture调用实际journal和Service store，使用隔离目录；这不是普通host循环、
真实Unity或现场停顿复现。另一个未推进超时控制明确注入`lastAdvance`，不能把注入
结果当现场耗时。跨epoch控制避免将旧时钟和序号组合为当前epoch证据。

首次runner调用误传了其禁止的ProjectRoot，在分配运行/编译前拒绝，原日志保留；
去掉该参数后以新RunId完成上述标准控制，没有目标访问或现场预算消耗。

当前仅完成诊断能力与隔离验证；未生成新分发、安装或开始下一轮真实验收。原现场
首因无法由新增字段回填，freshness和现场具体行为修复仍未通过。下一片如需分发和
真实观察，须形成新候选及执行卡，明确人工等待与观察起点、当前关闭epoch基线、
历史诊断保全、一次连接/调用预算和首异常停止。
