# TASK-189 C2：生成工程普通 Service 生命周期

状态：`C2_GENERATED_HOST_PASS`。承接 [C核心](TASK-189-c-maintenance-execution-card-20261103.md)，
本片补完整普通生产 Service 循环证据。用户“继续”的授权覆盖本片必要实现、自检及直接修复。

## 范围

仅在独立生成工程创建正式绑定、支持类型范围内的小型 Material 输入、Formal Base profile、模拟
Editor session 与持久观察 producer。启动冻结构建的普通生产 DLL，经过实际控制槽、
Service 调度、普通 worker、发布后确认和 v4 pipe 查询，避免用函数调用代替完整 host。
模拟 producer 使用测试心跳，不视为真实 Unity callback。

验证无基线不自动构建、显式 Full 建立 fresh 基线、暂停积压与恢复合并、坏源失败保留旧代、
同一观察 head 不循环重试、新 callback 后恢复、新 epoch 需显式基线，以及正常退出。
在比例内验证重启读取已发布结果；不将正常重启解释为真实杀进程崩溃验收。

允许文件：新增 `Task189HostLifecycleControls.cs`；Program 与 Run-Contract-Tests selector、
普通 DLL 传入、证据导出；本卡、C核心卡、PROJECT_STATUS 与 ROADMAP 收口。
发现本流程直接问题时可窄修 host/adapter/observation 对应实现，并保留失败后新 RunId 重跑。
其他历史改动以本片起始1142文件字节基线保护，不统一旧文件行尾。

不访问真实消费者，不启动 Unity、真实 MCP 或安装分发；不 commit/push/删除旧证据。

## 有界执行与验收

每 attempt 最多3个 host、12次 worker，控制 deadline240秒、runner300秒；内部维护
沿正式60秒预算，显式 Full 使用明确 stop budget。证据最多4096文件/256MiB，单文件32MiB。
记录所启 host 的 PID/start 与 stdout/stderr。优先通过 closing 正常退出；异常时仅清理
本控制启动且身份匹配的进程树。超预算或断言失败停止，保存首失败，修复使用新 RunId。

普通构建与验证构建分别绑定源码摘要；保留完整 pipe 载荷、任务结果、应用凭据及
生成输入。收尾验证证据导出摘要、源码/锁未漂移、修改范围与进程退出。
只做与本片相称的开发自检，满足目标后停止扩测。

证据根：`.codex-artifacts/task189-host-lifecycle-20261103/`。
本片 PASS 只代表生成工程普通 host 生命周期，不替代真实 Unity、现场维护、崩溃窗口、
长期运行、规模、性能或发布验收。

## 收口结果

最终 attempt 的普通构建与验证构建均零警告、零错误。启动1个普通生产 Service，
实际启动5个普通 worker：2个显式 Full、3个自动来源的完整 Full；4个成功发布代、
1个坏 YAML 失败。每个 worker 的 request、launch ID、PID/start、持久 terminal lifecycle
和 result 摘要一致；正常 closing 后 Service exit=0、owner=stopped，5个 worker 均已退出，
没有遗留 Index 请求或 claim。

11次实际 v4 pipe 调用保存完整载荷，均无重试：无基线 status、4次 fresh 读取、
3次旧 Base 读取及3次 freshness 拒绝。暂停期间2个 callback 保持 pending，恢复只建
1个完整候选；坏源保持旧 generation 与 pending，同 head 在有界观察窗口内不重试，
新 callback 后自动恢复；新 producer epoch 即使有 callback 也要求显式 Full。
模拟心跳每150毫秒，不能解释为真实 Unity 心跳/回调验收。

离线开发自检核对156个导出文件摘要、4份实际数据库及prepared关联、5个 worker
生命周期，475个构建输入与10个锁文件无漂移。静态coverage仍not_observed，实时
证明独立返回。证据摘要、RunId、完整进程身份和响应见忽略目录的closure及原始导出。
本片只增加控制与runner接线，没有产品实现修复，也不是独立审核。

首轮编译发现控制构造参数类型错误；第二轮完整运行在最终自检误要求旧版可选性能
计时文件时失败；第三轮遇到控制读取active期间的Windows共享冲突。分别修正控制，
改核实际持久生命周期，并允许原子替换及最多20次明确共享冲突文件轮询；没有重试
pipe或放宽数据/终态断言。各失败保留，最终使用新 RunId 重跑全部控制。
旧版可选计时诊断未成为本片性能验收，也未扩展产品性能接线。

## 后续边界

本片是单host完整正常生命周期，没有执行重启、kill crash或启动恢复；前片函数级
确认恢复证据仍独立保留。真实 Unity 捕获、分发安装、现场自动维护、启动恢复现场、
长期与规模验证仍未完成。下一片可先冻结分发与窄范围现场维护卡，再按新增范围执行；
本片PASS不触发真实安装或真实工程操作。
