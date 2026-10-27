# TASK-175：F175-1局部修复与attempt-b限定继续提案

日期：2026-10-27。状态：用户已批准局部修复与限定继续；原Coder已获准在attempt-b执行。真实管理员采样仍未授权。

依据：原TASK-175冻结卡，以及`.codex-artifacts/task175-generated-provider-oncpu-attribution/attempt-a/verifier-review.md`。原attempt-a及快照保持不变：SHA-256 `87b4c7ded22c7a52433cbcde0bbb30f780848d9069343f0f4d8072c70b2acdf0`。

## 已确认原因

唯一guarded准备在首个low-restore报NU1005；命令行全局`RestorePackagesWithLockFile=false`覆盖依赖项目设置，与原Provider/StableReader已有锁文件冲突。不是生产Parser、方法映射或性能结论。实际guarded1、restore1，其余build/43项/语义/Provider/WPR/decode均0。首失败已停，输出闭合；58项声明及166项保护输入均匹配。

## 建议准入的唯一局部修复

由原Coder在`.codex-artifacts/task175-generated-provider-oncpu-attribution/attempt-b/`仅调整离线restore与锁文件路径绑定；RunId为`task175-preparation-b`，未来runtime为`task175-provider-b`及独立nonce/命名实例/输出。不要复制旧bin/obj/cache或覆盖attempt-a。原源码仅作明确文件复制与局部差异；当前生产项目及锁文件只读。

移除引发冲突的全局关闭锁文件设置，为两图及每个参与项目分别配置自有锁文件副本/输出路径，不允许多个项目共享一个锁文件路径。生产依赖版本、contentHash与已有锁定承诺保持；自有host/reader新图需要的锁文件只能生成于本轮目录，保留新图依赖及与生产锁的对应证据。具体MSBuild属性按项目分别绑定，在执行前冻结；不能以关闭锁定/放宽版本/下载依赖规避冲突。必要接线一致性检查纳入原B01/B03，不增加检查ID、Provider调用或试探restore。

除身份和路径随新尝试更新、上述局部锁文件接线外，不修其他潜在问题。若发现还需变更范围，停止报告，不借此全面修补未执行的诊断源码。

## 预算、执行与复核

累计准备仍≤1200秒。attempt-a保守已用3.5368208秒，attempt-b唯一新guarded调用最多1196.4631792秒；父/子所有单调deadline使用同一剩余预算，不重置为1200秒。源码编写/封存另外记录实际墙钟。

原必要构建→4项PS→20项编排→16项reader→3项绑定→六对语义保持不变；合计43项与12次Provider调用，无已通过套件需补跑。首失败立即保存原文、停止，不自动修复/重试。真实17次负载、WPR/管理员采样/ETL解码仍NOT_RUN。ZT/raw/Unity/Service/MCP/Full Rebuild/并发/生产默认/网络/外部进程终止均不在范围。

稳定交付后由原只读Verifier仅复核F175-1、锁文件绑定与原定紧邻检查证据；不重新开始全面审核。Findings一次返回用户决定。准备与复核通过之后，真实管理员采样及本轮有限清理仍另行准入。
