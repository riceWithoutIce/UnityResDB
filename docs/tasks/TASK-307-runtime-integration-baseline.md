# TASK-307: 跨运行时集成基线收敛

## Status and execution

LOCAL_INTEGRATION_AND_REVIEW_PASS。Parent: TASK-306 / ENGINEERING_PLAN E1。用户在工程计划交付后要求“开始”。
Execution mode: subagent；Coder resdb.coder.deep，Verifier resdb.verifier.deep。
模型／推理原生继承主会话，不另设覆盖；不可获取的后端元数据不作假定。
Coder 独占实现写入，稳定交付后 Verifier 窄范围只读复核。

## Objective

将已有 Editor／Service 的跨运行时控制与磁盘协议收敛成一个可重复执行的最小
集成基线，提前发现身份、时间、schema、状态、入口签名和资源退出的真实接缝问题。
复用实际打包 Editor 源与 Service 产物，在独立 Unity Mono 与 .NET 进程之间交换
真实磁盘记录；同一个 .NET harness 内自洽或时钟 helper 探针不足以完成本任务。
本任务交付集成能力，不扩展为完整 Full、性能或现场验收。

## Scope and authorization

主要位置：既有 Tools~ 下可维护的集成测试入口／host、协议相关产品模块的必要直接
修复、对应精简文档与本卡。优先复用既有控制协议、Journal、Recovery、ObservationStore、
adapter 和正式打包，不新增通用控制平台、传输层、依赖或无关重构。
运行路径、工具链参数和 consumer-specific 值使用显式输入；不拷贝冻结现场驱动
到产品中，不将 task-local 适配脚本视作稳定产品 API。

已有授权覆盖本模块实现、技术选择、隔离夹具、自检、编译、普通本地子进程、必要
离线候选及直接回归修复／窄复核；无用户新增本地运行次数限制。AI 的执行估算
不构成审批门槛。原现场单次授权和 STOP 记录不因本卡改变。
保留所有无关 dirty、旧候选、历史证据、已安装消费者与用户资源。
不访问或操作真实 ResdbTest／ZT 工程，不启动 Unity Editor、连接 Unity/MCP、安装、
恢复或 Full，不外部发布、删除历史或提交版本控制。需要这些新增效果再明确其范围。
仅实际缺失的决定性信息、目标／语义变化或未覆盖重要外部影响需要用户决策。

## Acceptance

- [x] 一个有文档的可重复入口可选择实际一致包／Unity Mono 及本地输出根；输出
  绑定源码、Editor 编译来源、Service 二进制、运行时版本及完整用例结果。
- [x] 编译实际包的完整 Editor 到离线 assembly，并核对必要入口构造器／方法的精确
  签名和结果；需要 Unity API 的真实效果明确保留为后续现场，不用 stubs 代替它声称通过。
- [x] 独立 Mono Editor-side 与 .NET packaged Service-side 使用实际共享产品实现完成
  至少一个有状态往返：写入→Service 读取校验／准入→Editor 读取／推进→终态核对，
  覆盖身份／epoch／schema、正常时序与过期；优先包含恢复／控制的公共基础和
  mutation window 的真实 admission／callback commit 边界，不能退化成另一个时钟探针。
- [x] 错身份／错误或旧协议／不匹配结果、重复或过期操作正确拒绝；原始失败可定位；
  实际跨进程共享／替换、锁竞争及拥有者退出有比例相符的验证。
- [x] 自有子进程、流、锁和句柄在成功、失败和取消时均关闭；夹具与保留输出由
  TASK-307 管理至替代／退役，不留无人管理的后台资源。
- [x] 必要直接修复及邻近回归通过，窄范围独立复核通过；结果准确区分真实运行时
  集成、生成输入、离线 Editor 编译与未执行的 Unity／Full／现场效果。

## Verification and delivery

优先使用现有 TASK-305 最终候选；核对是否与当前相关源码一致。若本模块修复了产品，
准备并校验新的离线不可变候选，不能对旧包结果沿用新源码标签。现有工具链环境
wrapper 适用于每次 SDK 调用，强制防止全局 tools PATH 注册；仅使用既有离线依赖。
最小用例矩阵和明确结果优先于检查数量，不默认重复完整仓库测试或新增审核阶段。
本地失败保留后自主定位修正；不弱化检查、不无进展循环。

交付：可维护的集成测试入口及使用说明、边界／签名清单、本模块必要修复、
`.codex-artifacts/task307-runtime-integration/` 下的完整本地结果与稳定源码绑定。
独立复核只针对本任务及必要回归。E1 完成后更新工程计划，不以本地通过宣称 E2、
真实 Unity 原生保存／回调或 ZT 已通过。

## Result / Next

Coder 完成后附实际改动、验证、初始失败与修复、剩余边界及资源归属。
稳定交付触发 Verifier；范围内发现自动返回 Coder 修复并窄复核，无需逐补丁询问用户。

### Coder local result (2026-11-11)

维护入口：[runtime-integration 使用说明](../../Packages/com.rice.unity-resdb/Tools~/runtime-integration/README.md)。
本任务只增加独立离线工具、说明及本卡／工程计划；没有修改产品实现或旧候选。
复用 `task305-mutation-clock-final`；其 release manifest SHA256 为
`b57abe65b037856798e2ca0b28dc00e51fb474644f5241412749f54998d5077a`。
最终完整本地结果位于 `.codex-artifacts/task307-runtime-integration/run07/`。

- 完整实际包 Editor 全部 C# 编译，源与包 Editor 集合／逐文件一致；无 stub／harness 条件。
- Unity bundled Mono 6.13.0 与 .NET 10 独立进程使用真实磁盘和产品实现；真实
  ServiceLease、Recovery grant／新 epoch／终态、ObservationStore admission 及
  Mono Journal callback commit／Service consumed。显式窗内实际 5.3 秒停顿通过。
- 11 个集中场景 PASS：正常往返；错身份；未知／旧 schema；实际过期；错 callback
  GUID；共享替换、拒绝 delete-sharing、实际锁竞争与 snapshot cancellation；
  success／injected error／cancel／EOF 退出。严格结果身份拒绝及 consumed admission replay 拒绝包含在往返内。
- 精确构造器、参数及返回类型通过；22 个自有进程退出，Service stopped owner 回执、
  queue/lease 重取、流与读取线程关闭有记录；输入绑定、候选完整清单及 persistent environment 闭包 PASS。
- run01–05 保留入口开发失败：runtime 嵌套 manifest、PowerShell 参数拼接、Unity
  Facades 引用、Mono stdout BOM、Recovery 必须有真实 ServiceLease 身份记录。
  这些是测试工具接线问题；run06 为首次完整 PASS，run07 绑定最终工具并补齐退出检查。
  未以工具失败断言产品缺陷，也未更改产品语义。

原生 Material/AssetDatabase 保存和真实 import callback 没有执行；调用的是实际 Journal
callback 边界，GUID resolver 来自隔离夹具。健康终态仍为 `baseline_required`；未做 Full、
数据库发布、freshness、consumer 安装、Unity/MCP 或 ZT。产物由 TASK-307 管理至明确替代／退役。
独立窄复核 PASS，无实质发现；报告位于
`.codex-artifacts/task307-runtime-integration/review.md`。复核核对稳定源码、输入／输出
绑定及真实拒绝／退出证据，没有重跑测试或现场操作。随后 Planner 仅更新本卡和工程
计划的收口状态，原始 run07 及被审核快照保留不变。E1 按上述独立运行时边界完成；
下一项为 E2 完整 Full／查询基线，不把本任务通过外推到未运行的 Unity／Full／freshness。
