# TASK-311: 已发布 Base 的安全范围替换

## Status / execution

LOCAL_IMPLEMENTATION_AND_REVIEW_PASS。Parent: ENGINEERING_PLAN E3 / TASK-310。
TASK-310 已确认目标 Unity 兼容与升级方案，范围转换因 published Base 保护而阻塞；
用户要求继续。Execution mode: subagent；Coder resdb.coder.deep、Verifier
resdb.verifier.deep，原生继承主会话模型／推理，未知后端元数据不作假定。
Coder 独占写入，稳定结果后独立窄范围只读复核；复核已完成并为 PASS。

## Objective

设计并实现一个安全的 published-scope replacement 产品能力，使已有 active Base 的
项目可以在保留旧 immutable generations、已打开 reader、旧查询 cursor 归属、旧配置
和所有权记录的前提下，提交新的 reviewed scope。范围替换必须有明确的准备、提交、
失败和重启语义，不能靠删除旧 Base、清 journal、重用旧 epoch 或绕过现有身份保护。

## Scope / authorization

实现和隔离验证现有 Editor Control／binding transition／profile 与直接状态契约、
必要 Service 读取，以及对应本地 harness／fixture／文档；复用现有 lock、backup、
ownership、profile retirement、generation 和 query reader 原语，不新建通用迁移框架。
需要的直接回归修复、编译、隔离进程和比例验证在开发授权内自主完成。

不访问真实 ZT／ResdbTest，不安装、不启动 Unity/MCP、不转换真实 scope、不恢复、不
Full、不查询真实 consumer、不删除历史或提交。不得把新能力默认接到旧 UI 或现场，
除非相应入口和契约经本任务验证。所有失败证据和既有 active／旧代在 fixture 中保留。

## Required semantics

- Preview 必须绑定旧 project/instance/config/profile、旧 scope、当前 active generation
  和待处理控制状态，以及新的 roots/excludes/type/profile 目标；不接受过期 preview。
- Prepare 阶段写入拥有者明确的 replacement transaction／backup／intent，不能改变
  active pointer、旧 reader 或旧 Base；pending controls、worker、writer、query reader
  冲突必须拒绝或等待并有终态，不能静默清理。
- Commit 在 queue／binding lock 下原子提交新 binding/config generation identity；旧
  immutable Base 和 reader 继续可读，旧 cursor 按已有 generation 规则处理；新 scope
  必须要求后续显式 Full，不能把旧 Base 宣称覆盖新 scope。
- Profile 退休／重新激活必须是有绑定的同一事务结果；失败前后各阶段可恢复，重启不
  重复提交、不留下无人管理的 intent／backup／profile ack。
- 失败、取消、锁冲突、旧 reader、坏／缺失 receipt、身份／scope/config mismatch 均
  fail closed，并保留旧 active；清理失败与首因分开记录。新 transaction 不能绕过旧
  Base 的保留策略或使旧资源变成孤儿。

## Acceptance

- [x] 现有 published Base 的正向 replacement fixture：preview→prepare→commit→新
  binding，旧 generation／reader／配置保留，新 scope 明确 baseline_required。
- [x] 失败矩阵覆盖 active reader、pending control、lock/owner mismatch、过期或重放
  preview、坏 receipt、commit 前／后故障和重启恢复；每项旧 active 与所有保留对象
  可核对，transaction 有终态与 owner。
- [x] 新旧 profile／scope／config 身份和 profile reactivation 结果严格绑定；不能
  复用旧 profile ack 或把旧 Base 当作新范围完成。
- [x] 直接调用入口与现有 UI preview/apply 语义保持一致；必要 UI 接线只在真实
  Editor 可验证的边界内完成，不把隔离 host 冒充 Unity UI 验收。
- [x] 编译、邻近 transition/recovery/query 回归和独立只读复核通过；所有自有资源
  退出，生成物有 owner/retirement 条件。结果不扩为 ZT、Full、freshness 或安装通过。

## Result / Next

已交付显式 `PreviewPublishedScopeReplacement`／`ApplyPublishedScopeReplacement` 与
`CompletePublishedScopeReplacement`。Preview 绑定旧 identity、scope、target、active
generation 及 active-pointer SHA；Apply 在 destructive boundary 前重新核对 receipt。
Commit 保留旧 immutable active pointer／reader，返回 `RequiresFullBaseline` 与
`RequiresProfileReactivation`，并复用现有 profile retirement/archive 机制；未伪称自动
重激活。旧 `PreviewScopeTransition`／`ApplyScopeTransition` 仍保留 published Base guard。

隔离 harness `focused-project-binding-scope` 已编译 0 warnings/0 errors，13/13 PASS：
旧 transition 回归、published replacement 正向保留 active、pointer drift/bad receipt、
pending/lease/archive/backup/source/target/non-scope refusal。独立窄范围只读复核同样为
PASS，报告见 `.codex-artifacts/task311-published-scope-replacement/review.md`。
未触达真实 consumer、Unity、MCP、安装、scope、Recovery、Full、Query、删除或网络。
结果和变更绑定见 `.codex-artifacts/task311-published-scope-replacement/`。

本任务的本地实现与独立复核已收口；下一步可进入新的现场执行卡，但必须另行明确
备份／安装、published scope replacement、Formal Base 重新激活、一次人工 Full 和
有界只读查询。该本地 PASS 不授予这些真实外部操作，也不宣称 ZT、Full 或 freshness
通过。
