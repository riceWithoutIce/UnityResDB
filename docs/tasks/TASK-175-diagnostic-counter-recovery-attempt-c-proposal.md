# TASK-175：F175-2计数字段分类局部修复与attempt-c提案

日期：2026-10-27。状态：局部修复与限定复核完成。F175-2已关闭；attempt-c focused preparation PASS。真实管理员采样仍未授权。

依据：原TASK-175卡、attempt-b稳定报告与`verifier-review.md`。F175-1已关闭，43/43固定检查通过；Y01仅因common_run.SkippedValueEventCount高2/低0而首差异停止，Y02—Y06未执行。源码证实计数递增仅在测试宏中编译。Fact、Diagnostic、生命周期、终态、输入消费和其他common_run一致；本轮Y01仍保留失败，不重写为PASS。

## 唯一局部变更

原Coder在新attempt-c/RunId task175-preparation-c下，仅将SkippedValueEventCount从common_run移至预先声明的diagnostic-only counter字段，两图都保留原始数值；比较器明确豁免仅这一测试专属计数差异。保留其他字段严格比较，不扩大到整个common_run、不删除计数、不改生产Provider/计数逻辑。该schema变更与构建/命令/输入绑定随新输出更新，完整差异单列。保留attempt-a/b全部源码与证据。

## 限定检查与预算

重新构建受影响的两套host/依赖图，离线锁绑定沿用b已核实方案；Reader/Rules/编排不改动，复用冻结身份，不重跑已通过且无关的PS/编排/reader/B02检查。仅复核原B01、B03接线及新诊断字段位置/原值保留，运行Y01高低各一次完整比较；成功才按原顺序执行Y02—Y06（高低各一次）。原六对输入、语义预期、批次限制、生产参数不变。需要更大范围变更时停止报告。

累计guarded准备仍≤1200秒，已用26.6273841秒；新唯一guarded调用最多1173.3726159秒，不重新计满。源码编写与封存另记墙钟。首个必要构建/检查/语义差异立即停止，禁止自动修复/重试或改RunId。固定采样负载、WPR/ETL解码、ZT/raw/Unity/Service/MCP/Full Rebuild、并发调优、生产源码修改及网络均仍不准入。

稳定后原只读Verifier仅复核F175-2分类、未豁免生产字段、Y01及原定其余五对证据、紧邻绑定与保护/闭合；不开展全面审计。通过后真实管理员采样仍另行准入。
