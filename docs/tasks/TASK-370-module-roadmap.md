# TASK-370：产品化路线模块拆解

日期：2026-11-18。状态：`ROADMAP_ALIGNED / MODULE_HANDOFF_STARTED / PRODUCT_INTEGRATION_NOT_STARTED`。
Parent: TASK-350 / TASK-360 / TASK-369。

## 总体路线

采用“先真实跑起来，再按模块处理”的产品开发路线：先用真实 ZT 路径建立有限基线，遇到首个
真实阻断就停止并定位；离线合同、Unity 行为、ZT 现场和性能证据严格分层。当前 Goods Full
基线已经通过，但 freshness、可信测试生命周期和自动 Recovery→Full 仍未完成，因此不宣称
整工程支持、持续 fresh、性能改善或发布就绪。当前优先级已调整为 TASK-379 Goods 最小产品
闭环；M3 UTF/native 与 M5 自动协调器后置，不阻挡人工 Full→查询→变更→刷新→查询流程。

当前会话是唯一统筹者：负责任务拆分、依赖、授权边界、跨模块语义和最终验收。模块会话只处理
一项声明范围并回报；不得自行改变总路线、扩大现场影响、切换端点或把局部 PASS 升格为产品结论。
同一文件或同一集成边界禁止并发写入；跨模块实现使用独立 worktree/分支后由统筹会话整合。

## 模块和顺序

| 模块 | 任务内容 | 当前状态 | 依赖 | 交付证据 |
| --- | --- | --- | --- | --- |
| M0 统筹与契约 | 总目标、授权、状态语义、证据分层、任务卡和依赖图 | 本卡 | 无 | 任务卡、路线决策、汇总报告 |
| M1 真实基线 | ZT 正式入口、Goods Full、发布/查询/收尾绑定 | 有限完成：TASK-351/353 | M0 | 新鲜准入、单次现场证据、首异常 STOP |
| M2 Editor readiness/freshness | heartbeat gap、Editor activity、epoch、fresh 查询和后台恢复准入 | TASK-364 已有 managed slice；真实能力未完成 | M0/M1 | 合同、离线验证、必要 Unity/现场验收清单；unknown 保持 unknown |
| M3 UTF lifecycle fence | 精确 UTF 1.1.33 的统一测试生命周期 owner、全入口、完整收尾、重载、远端和维护 fence | TASK-377 Player/remote托管切片独立复核46/46；原生Player/连接/reload、worker结算及M3总体未完成 | M0/M2 边界输入 | 精确版本离线 POC；不得用 RunData/TestRuns/quiet ticks 代替 |
| M4 发布/查询契约复核 | fence、manifest、input seal、active、receipt、terminal、applied、freshness 和 crash 矩阵 | 源码边界已对齐；正式整合未开始 | M0/M1 | 集成契约、失败矩阵、保留现有 fail-closed 语义 |
| M5 Recovery/Full 协调器 | Service 唯一 owner、父子 attempt、M2 readiness、M3 fence、现有 Recovery/Full 串行编排 | 未开始，首个跨模块实现 | M2+M3+M4 | 隔离实现、持久状态/崩溃矩阵、独立复核；一次 attempt 最多 Recovery+Full |
| M6 Unity/ZT 现场验证 | 成对发行、重新准入、有限一次尝试、人工界面提交、查询和收尾 | 未开始 | M5 稳定分发 | 精确 Name@hash、路径、Unity、包/runtime、五工具、scope、预算及证据根 |
| M7 性能和范围扩展 | 性能对比、Material/Animation/整工程或其他资源类型 | 后置 | M6 正确性证据 | 独立 scope、等量工作、预算和性能证据；不从 Goods 外推 |

## 并行和串行边界

- M2、M3、M4 的离线只读研究或隔离 POC 可以并行；各自不得改同一生产文件或接入现场。
- M5 是第一个跨模块写入任务，必须由单一 Coder/会话持有集成写权限，完成后再由独立只读
  Verifier 检查；不与 M2/M3/M4 的 writer 并发。
- M6 只在 M5 稳定分发和现场准入条件通过后启动；每次现场尝试有独立证据根、预算和首异常
  STOP，不自动重试、重连、换端点或切换 scope。
- M7 严格等待 M6 的正确性结果；性能、资源范围和整工程能力另立具体任务，不夹带进 M5/M6。

## 每个模块的统一回报格式

模块会话必须回报：任务 ID、基线/版本、实际修改文件、允许和未执行的外部影响、验证命令与
结果、原始错误、证据路径/哈希、已知限制、依赖的下一模块。`PASS` 只表示该模块的声明范围；
不能把 managed harness、静态源码或单次现场结果改写为整工程或发布结论。

## 当前下一步

2026-11-18 进展：用户确认独立模块会话模式并要求继续。已建立长期 M3 测试生命周期、M2 编辑器
状态与新鲜度会话，只读接手；会话标题用于识别模块，不冒充既有 Coder/Verifier profile。
本轮先行 TASK-371 使用子 agent 完成策略模型控制；独立复核发现 Idle reload 准入缺陷后，原 Coder
在新目录窄修复，定向独立复审29/29通过、F1关闭。真实UTF hooks和耐久lease未实现，M3不能完成。M4只读复核已返回，其
[汇总](../../.codex-artifacts/task370-m4-publication-query-review-20261118/Result.md)沿用现有发布/查询契约，
确认UTF grant必须补充而非替代fence/prepared/applied/freshness。M5继续等待稳定上游。
M2、M3 模块会话只读接手已完成，[统筹交接记录](../../.codex-artifacts/task370-module-handoff-20261118/Result.md)
记录实际会话标识及所有权。可信 UTF 来源归 M3；M2 消费其状态及绑定 Editor/capture 身份；M5 才消费两者。
该交接阶段模块会话没有写任务；后续TASK-373至376已由统筹逐片委派给同一M3会话，未建立竞争writer。

TASK-371 模型修复和定向复核已收口；TASK-372 的有限实际入口切片10/10已由长期M3会话独立复现。
默认scheduler/RunJob和command-line Executer仍被替代，完整runner/cleanup纵向目标NOT_ACHIEVED。
下一缺口明确为真实任务泵和外层终态；未接触安装包或产品源码，不授予READY。
TASK-373 已由长期M3会话完成真实托管双泵及外层终态、收尾异常修复和独立窄复审14/14，
统筹没有竞争writer。下一缺口为真实command-line路径，之后仍需原生重载/持久互斥等能力；不启用M5。
TASK-374 已由同一长期M3会话接通真实命令行Executer及设置/回调至已验证的EditMode任务链，
补齐maintenance预持有准入负例后独立20/20通过。仅托管链达标，后续原生重载/持久互斥等仍未实现，
不进入产品或现场，不启用M5。
TASK-375 已由M3完成实际持久文件/跨进程互斥与托管入口绑定；独立修复复核关闭新session旧Idle、
重用epoch旧callback两项finding。失效撤销授权不释放未结算排他；原生重载、真实worker结算和M3总体仍未认证。
TASK-376 已由M3完成实际官方PlayMode托管任务/launcher/controller/回调/退出恢复路径；独立修复
复核38/38、零警告/错误，关闭旧controller事件跨session通知及reload后旧协程改写Unknown两项缺陷。
M0核对419项文件哈希/大小均一致；[最终收口](../../.codex-artifacts/task376-coordinator-closeout-20261118/Result.md)
绑定repair及最终独立review。下一独立切片为Player/remote准入和完整收尾；原生reload重建另有缺口，
不把managed事件/场景/pump fixtures当原生验收，不启用M5。
M2/M4 本轮只读接手不等于各模块完成；在上游能力未完成前不修改产品协调器，也不进入 ZT 现场。
M3 POC 若无法证明所有入口和完整 completion
fence，则返回 unknown，保留人工 Recovery → Full 后备，不降低门禁标准。

本卡固化计划及交接；TASK-371至376均为隔离离线证据，TASK-376本轮已封存。产品/安装包集成、
下载/安装、Unity/ZT/MCP/Service、Recovery/Full和桌面操作均未启动。
TASK-377 已完成单一target的Player/remote managed lifecycle：
prebuild/build/launch失败、五类远程消息、heartbeat、quit/disconnect、postbuild/restore异常
和旧事件隔离，独立复核46/46、零警告/错误。正常Player完成保持Unknown；真实设备/Player进程、
原生连接/domain reload/场景重建另立验收；不启用M5。
