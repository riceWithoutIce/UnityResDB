# TASK-310: 目标版本兼容与升级准备

## Status / execution

LOCAL_COMPATIBILITY_AND_UPGRADE_PLAN_PASS / SCOPE_BLOCKED / REVIEW_PASS。Parent: ENGINEERING_PLAN E3 / TASK-309。
用户在范围准备交付后要求继续。Execution mode: subagent；Coder resdb.coder.deep、
Verifier resdb.verifier.deep，原生继承主会话模型／推理，未知后端元数据不作假定。
Coder 独占写入；稳定交付后窄范围独立只读复核。

## Objective

补齐目标 Unity 版本与现有候选的离线兼容证据，交付可审阅、可执行的候选升级与
scope 转换方案。复用 E1/E2 与已有正式安装／控制入口，不临场拼接未知参数，
不新建通用部署框架。安装及现场 Full 的新增效果在方案完成后再统一对齐。

## Scope / authority

本地：对现有最终候选在目标 Unity 2022.3.47f1 引用与 bundled Mono 上执行已有
runtime-integration 入口，核对全部 Editor 编译、入口签名及实际 Mono/.NET 协议。
读取既有正式安装器和 scope transition 实现／控制，准备精确参数、备份对象与
候选/protection 绑定；必要本地生成夹具验证及直接修复自主完成。
读取目标限定为 TASK-309 既有快照；若确需补一项缺失只读事实，明确记录读足迹，
共享可替换文件使用 READ|WRITE|DELETE；无需重扫全 Assets 或重哈希既有选集。

不写消费者，不实际安装或运行消费者脚本，不启动 Unity Editor、Unity/MCP，
不改变scope/profile/注册/资源，不恢复或 Full，不复制用户资源、清理历史、发布或
提交。只有独立本地 Mono/.NET 测试进程可运行。保留既有dirty和候选/evidence。
本卡不新增全局审批规则；现场外部变更尚不在本轮准备效果中，不假定历史单次授权
可复用或任务编号能授予新效果。

## Acceptance

- [x] 同一候选在目标版本的完整 Editor 离线编译、精确签名、实际 Mono/.NET
  恢复／admission／commit／拒绝／文件锁及退出有可重复结果，与已有 E1/E2 绑定。
  不将离线测试冒充真实 Unity 加载／导入／消费者可用性。
- [x] 升级方案明确旧安装与候选差异，使用正式 installer；列出确切目标文件／目录
  备份、唯一 package 引用修改、runtime ownership 与旧代保留，保护无关配置。
- [ ] scope 转换通过产品 Preview/Apply Reviewed Scope Transition 及正确入口，
  明确旧／新root、空excludes、profile保持、旧Base如何留存与新config基线如何建立；
  不手改runtime控制文件或清gap冒充恢复，不重复初始化项目。
- [x] 形成下一现场的具体操作／预期／预算和终态方案：至多一次备份安装、必要
  用户关闭／重开、一次scope转换、按产品状态需要的有界观察恢复、一次人工 Full
  及同连接有界只读查询；范围冻结前校对操作实际相容，不发明隐藏先决条件。
  Full只覆盖推荐自然范围的全部 Material／Animation，不改任何资源凑样本。
- [x] 准备执行的命令／签名／请求参数通过直接本地验证，用户审批最终面对具体
  结果；不能只交建议后又在批准后发现尚无可运行入口。可用的已有入口直接复用。
  若现场入口依赖 UI，则明确操作与预览内容，不假造可自动执行或UnityMCP可用。
- [x] 回退区分安装／配置与不可变数据：仅在目标正常退出且状态可核对时恢复准确
  备份，不能自动回滚运行中producer/queue/Base指针，不能删除旧或新证据。
- [x] 必要本地检查与独立窄复核完成，剩余现场版本／进程／语义／传输缺口明确，
  不隐含本地全通过等于 E3 现场完成。

## Verification / outputs

复用 Tools~/runtime-integration；参数化版本本已支持，不复制一套新 host。
所有SDK调用使用 toolchain环境wrapper，依赖只用已安装工具及现有离线缓存。
候选及源一致时不重复发布，源码必要修复才生成新不可变离线候选并窄复查。
计划预算为AI可调整计划，只有用户批准的现场effects／aggregate限制才是授权门槛；
本地调试失败保留后自主修复，不新增逐次审批。

产物 `.codex-artifacts/task310-target-upgrade/`：兼容运行、精确候选与安装/转换
接线、备份／保护清单、拟执行现场方案和回退／退出方案、结果与稳定复核绑定。
具体消费者路径／进程／root／hash留忽略产物，仓库文档只保留通用结论与入口。
TASK-310 管理这些测试进程／夹具／输出至明确替代或退役；结束时释放全部自有资源。

## Result / Next

本地准备已完成，待独立窄复核。目标 Unity 2022.3.47f1 离线兼容套件
`compat47-r01` 11 场景 PASS；候选升级命令、备份清单、UPM/runtime 允许 delta
及收尾边界见忽略产物 `upgrade-plan.md`。当前 ZT 已有 published active-generation，
产品 Scope Transition 入口的 `RequireNoPublishedBase()` 会拒绝转换，并会退役辅助
profile/ack 状态后要求重新激活；不得删除旧 Base 或绕过保护。因此 scope 现场标为
BLOCKED，未来需单独的 published-scope-replacement 产品任务，保留旧代/读者及所有权
后再进入现场。未执行消费者安装、Scope、Recovery、Full、Query、Unity/MCP 或真实进程。
兼容 PASS 不外推为 ZT 现场或 freshness PASS。

### Final closure

Independent narrow review PASS; report `.codex-artifacts/task310-target-upgrade/review.md`.
Unity 2022.3.47f1 compatibility, candidate binding, upgrade backup and rollback plan are
complete. Scope replacement is BLOCKED by the intentional published-Base guard; no bypass,
consumer write, installation, scope transition, Full or query occurred. Next is a separate
published-scope replacement capability and isolated verification.
