# TASK-189 A：隔离完整候选替换执行卡

日期：2026-11-03。状态：`A_GENERATED_FULL_REFRESH_PASS`，本片收口。
用户已同意[分片提案](TASK-189-formal-base-refresh-freshness-proposal-20261103.md)，本片仅实现A。

目标：生成小范围 Material / Animation 源及 .meta，经正式 scanner、实际普通构建 worker、
writer/publisher、正式查询验证修改/新增/移动/移出移入/删除/GUID替换及空候选。
最后一个资源删除后允许发布 expected=complete=0 的新完整Base，旧记录不得残留。
保留未变来源的原始引用，目标删除或出范围不剪掉来源Fact。每代重算完整身份与coverage。
并检查不变输入、相同长度/时间内容变化、读取期间换代、旧cursor、坏候选/取消及发布故障。

修改清单：

- 新增 `Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Task189FormalRefreshControls.cs`。
- 同目录 `Program.cs` 的 harness selector；`scripts/Run-Contract-Tests.ps1` 的直接接线、普通worker路径及证据导出。
- 若明确失败需修复：同目录 `ProductionProjectService.cs`、`IndexWorkerFormalBaseBuild.cs`、
  `FormalResourceBaseQuerySession.cs` 及页查询直接依赖；fact-aggregator 的
  `ResourceBaseStorageProfile.cs`、`ImmutableGenerationPublisher.cs`，仅本片直接回归。
- 本卡、提案、PROJECT_STATUS、ROADMAP；忽略证据目录中的准备与只读核验脚本/报告。

沿用所有正式类型/版本/预算、并发1、原子发布及旧入口拒绝。require_fresh 仍拒绝，
watermark仍not_observed；不接队列确认、自动维护、freshness新字段或五工具改动。
不访问真实工程，不启动Unity/Service/MCP，不真实Index、安装、发布部署或提交。

使用新的有界 RunId 和专用生成工程；单worker最多60秒，控制共享240秒，外层runner
300秒；输入最多数个资源/数KiB，输出最多4096文件/256MiB。保留首失败，在新attempt修复
重跑，不覆盖旧证据。所有实际worker由已有launcher负责取消及身份核对，不操作其他进程。
验证控制及普通构建通过后完成范围核对；本片不扩大到真实现场或性能验收。

## 交付与验证结果

新增隔离 selector `focused-task189-formal-refresh`。生成源经正式 scanner、普通构建的
实际 worker、现有 writer/publisher 及正式 v2/v3 reader 完成10组控制、17次worker执行。
13个成功generation分别检查完整资源身份、Facts、diagnostics、deferred、coverage、
搜索/出向/反查和状态；Material同长度同时间修改仍更新source_hash，旧reader保持旧代，
旧cursor在切换后拒绝。最后资源删除后可发布空Base，再次空构建也无残留。

坏YAML、取消、manifest后漂移和输入超限的准确失败均保持旧active；重复GUID在scanner
阶段拒绝，不启动worker。四个既有发布故障点均位于active切换前，旧active及旧代摘要
保持；本片没有注入切换后的故障，不将这四项外推为所有发布后恢复验收。

全部使用已有产品能力，本轮没有修改产品实现；新增控制及Program/runner直接接线。
Harness与Production构建均0 warning/error。离线开发自检复核238个导出文件、13个
成功数据库的完整表内容及源文本hash，确认SQLite原生版本5与正式Base自有版本1。
此为开发自检，不冒充独立审核或真实Unity/MCP、自动维护、freshness、规模/性能验收。

首轮在worker启动前因测试generation不是规范UUID v4而拒绝，原构建、失败和源码证据
保留；修正测试标识后新attempt通过。随后收紧runner对10组/17worker及普通二进制摘要
的receipt绑定，以最终源码重新完成一轮验证；未修改产品或放宽门槛。
具体RunId、日志、导出清单、离线报告与源码保护核对保存在忽略的TASK-189 A证据目录。
后续为B片的观察/应用确认契约，A的结果不意味着新自动维护入口已交付。
