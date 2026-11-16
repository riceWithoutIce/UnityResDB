# TASK-187：首个 Base 消费入口与使用状态收口

日期：2026-11-03。状态：`DONE / BOUNDED_BASE_CONSUMER_ACCEPTANCE_PASS`。

## 目标与范围

承接首批真实有界 Base 收口，复用已发布的 Material / Animation generation，
验证真实 MCP 消费入口，并修正已定位的 readiness 标签回归。
总体进度见 [PROJECT_STATUS](../PROJECT_STATUS.md)。

不重新提交 Index，不扩大资源范围，不新增资源类型、搜索/图查询或增强执行器。
保持现有发布库、scope、绑定、profile 和用户其他配置。用户执行必要的 Unity UI；
工具验证不能用另一工程或隔离 fixture 替代真实项目证据。

## 已确认事实

- 当前会话的 `unity_resdb` 注册绑定仓库 fixture，工具目录仍是旧五工具。
  不调用它来声称目标工程已通过。
- 目标工程 managed `unity_resdb` block 原先使用旧工具白名单；当前产品注册器的
  正式工具列表是 `resdb_status` / `res_get_base`。使用已有 Unity MCP Repair/Validate
  路径修复，只处理本组件 managed block；不修改用户级配置或其他 MCP 表。
- 修复注册不改变已运行会话的工具绑定。真实 stdio MCP 协议验证与新目标工程会话
  中的 AI 工具曝光/调用分别记录，不把前者称为后者。
- 修复前 readiness 探测成功后置 `readinessEstablished=true` 与 `Service ready`；后续
  active-owner 轮询在存在 generation 时无条件改为 `Running`。presentation 只将
  `Service ready` 映射为已确认，因此会丢失已成功确认的界面状态。

## 实施与证据边界

readiness 窄修复只保留当前正常轮询中已建立的确认标签；未确认仍为 Running，
owner/绑定/异常/超时/恢复和无 Base 分支保持现有规则。先保存修改前快照并静态编译；
真实 UI 保持需要之后观察，不把真实 Unity 引用的编译等同于 Editor 运行验收。

调用前冻结目标注册、launcher/runtime、绑定、scope/profile、active/数据库摘要及
两份已有响应作为 payload 对照。MCP 会话仅启动轻量 bridge；不得启动 worker、
打开/写入数据库、重建或修复状态。协议验证计划为一次 initialize、一次 tools/list，
随后最多五次 tools/call：status、两资源 get_base、freshness 拒绝、范围外 GUID 拒绝。
每请求最多 30 秒，会话总限 180 秒；发现非预期结果保留原文并停止。

AI 已注册工具的现场验收必须在实际绑定目标工程、暴露新工具的会话完成；当前会话
没有该条件时明确记为待完成，不静默改写本仓库 fixture 的注册。

## 完成门槛

- managed 注册经既有 Repair/Validate 生效，两工具列表正确，其他 MCP 配置保持。
- 实际 MCP status 与两资源 payload 同已发布 generation/身份/覆盖/全部明细一致；
  freshness 与范围外错误准确，不产生新 Index/worker/增强任务。
- 真实 AI 会话暴露并调用对应目标工程工具，和协议客户端证据分别标明。
- readiness 源码修复及编译证据完成，后续真实界面持续显示与已确认状态一致。
- 收尾核对原发布数据、输入与配置；不要求补齐其他总体路线事项。

具体工程路径、会话绑定、原始配置和修改/运行证据保存在忽略的
`.codex-artifacts/task186-base-consumer-20261103/` 中。

## 当前开发交付

readiness 只替换一个正常轮询标签表达式；62 个 Editor 源文件以真实 Unity 引用静态
编译通过。新本地分发绑定 708 个输入、144 个 package 文件、
244 个 runtime 清单项，内容校验通过，无 Harness。

目标关闭状态下安装成功，19 文件安装前备份保留。scope/settings/binding/profile、
输入及 MCP 配置保持；active、generation manifest、publication marker 与数据库
均已直接核对原封存摘要一致。安装核对的路径分隔符遗漏及补充核验单独记录，
不把事后核验写成安装前备份。

用户已确认执行请求的 Unity 操作；提供的截图显示 `Service ready (query transport
confirmed)`、Registration=`Configured` 及注册有效。文件核对确认 managed 两工具
白名单生效，其他 TOML 表语义保持。此处为用户操作报告加单时点截图，不声称已有
自动多时点 UI 观察或长期稳定性验收。

实际项目 launcher 的独立 stdio 协议客户端在新 attempt D 完成五次工具调用：status、
Material、Animation 的完整载荷均与此前封存的真实 Unity 响应一致；freshness 和范围外
请求分别准确返回 `freshness_required`、`resource_not_in_scope`，bridge 正常退出。
原 A/B/C 停止记录保留：分别是驱动继承 PS7 模块路径、未解包 SDK 结构化输出及未识别
SDK 错误前缀；修正仅限验证驱动，没有追加产品修改。D 的拒绝断言使用完整精确错误
文本，并通过实际错误回放及错码、缺失 isError、额外内容负控。

收尾核对 17 个保护文件无变化，Unity session 与 Service PID/启动身份保持，未发现
新增持久控制文件、待处理请求/claim 或额外目标 sidecar。文件与进程快照不替代全程
瞬态事件观测。现有发布库、输入及其他源码改动保持，没有重新提交 Index。

## 真实 AI 注册工具验收与收口

目标工程会话已通过实际注册的 `mcp__unity_resdb` 完成五次调用，无重试。
三份成功响应的 structuredContent.result 和文本 JSON 均与封存载荷逐字段一致；
freshness、范围外 GUID 两次拒绝准确。五调用计划在约定的单次及总预算内完成，
具体调用时间与身份保存在忽略的 `registered-ai-a/`，不将协议客户端耗时混入本次结果。

验收前后 17 个保护文件、持久控制目录清单和目标进程快照保持一致，当前无待处理
请求/claim；原 Unity/Service 身份、绑定、profile、输入及 generation 保持。主任务
只复核保存的响应、封存摘要和保全快照，没有重复现场调用，没有追加产品修改。

本任务按约定的有界 Base 消费范围收口；协议客户端证据与真实 AI 注册工具证据分别
保留。readiness 为源码/编译、用户操作报告与单时点截图证据，不扩大为自动多时点或
长期 UI 稳定性验收。watermark 仍为 `not_observed`，拒绝 fresh 请求不代表 freshness
维护通过；文件/进程快照不覆盖所有瞬态行为。Unity 按用户报告保持开启，本任务不
要求为收口重复退出或 Index。搜索、图查询、其他类型、维护及规模工作仍属于后续任务。
