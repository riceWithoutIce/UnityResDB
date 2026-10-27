# 准备与解析重叠：已有诊断证据复核

状态：只读分析，2026-10-24。关联 `resource-outcome-lifecycle-design-draft-20261024.md` 第六轮。
没有读取 ZT 当前工程、启动 Unity、测试、重跑/解码 trace、修改调度或迁移数据库。
本文只保存新的派生分析，原始历史证据不变。

## 结论

保留重叠假设，暂不据此实施完整成果存储迁移。准备阶段 Worker 进程并未持续消耗两个 CPU 核，
部分解析区间接近两个核，因而存在值得验证的资源互补可能。但缺少同期整机负载、磁盘延迟与吞吐、
普通 YAML 输入就绪时间线，以及时间对齐的 Writer 成本，不能证明同时执行会加快完整发布。

当前证据足以提出有界重叠比较的设计动机，不足以给出提速幅度或宣称有确定的剩余 CPU/I/O 容量。
不再通过扩大同一批终态累计数据的读取来补造时间分布。

## 输入与绑定

- `.codex-artifacts/task153-animation-sample-diagnostic/task150-startup-prefix-diagnostics.json`
  - 保留的 TASK-150 startup receipt 副本；SHA-256：
    `fb7c245a95ffc12284558fa7f5393d10ffd0c947809b5868832d79cfbaaa04e1`。
  - 与同目录 `proposed-samples.json` 声明的历史 receipt 摘要相同。
- `.codex-artifacts/task150-zt-20261023-attempt6/sample-21.json`
  - 观察器已捕获的 candidate-cost、memory-incident 和 fast-result 内嵌 data；不访问它们记录的原工程路径。
- 同目录 `sample-01.json` 至 `sample-21.json`：只核对已有 candidate-cost 是否存在。
- `.codex-artifacts/task147-zt-20261022-attempt2-data-analysis.md` 与
  `.codex-artifacts/task147-ordinary-yaml-readonly-attribution.md`：较早同类观察，未当作等工作量控制。

startup、sample、candidate-cost、result 的 job_id 均匹配
`job-dc04091053914684ae69a566861c631c`；startup/candidate-cost/memory-incident 的 result_sha256
一致，且等于 sample 内 fast-result 捕获记录声明的摘要：
`e668aab36221d00d2f9a6d739a28d20f75a83b9f8c39992109101a386da6d052`。
没有重新序列化内嵌对象去冒充原文件字节级摘要复验。
权威历史终态为 cancelled / stop_budget_expired / published=false；以下不是完整构建验收。

## CPU：存在动机，尚无并行余量证明

| 观察区间 | 墙钟秒 | Worker 进程 CPU 秒 | CPU秒 / 墙钟秒 |
| --- | ---: | ---: | ---: |
| manifest_scan_started → manifest_ready | 121.618666 | 143.515625 | 1.180046 核 |
| traversal processed 43142 → 44205 | 90.490416 | 178.656250 | 1.974311 核 |

第一行由 milestone 相减：墙钟 `(181567935 - 59949269) / 1e6`，CPU
`(180109375 - 36593750) / 1e6`。该区间略宽于内嵌 Publish 的 121.616122s，不能混写为同一边界。
第二行来自两份已完成进度快照的 elapsed/process_cpu 差值，包含 Writer、GC 和其他 Worker 线程，
不是纯 Parser CPU。两个阶段没有同时执行，不能把它们相加作为新调度下的实际需求。

receipt 声明 16 个逻辑处理器，只描述机器拓扑；没有整机利用率、线程调度或外部进程竞争的完整记录。
`2 - 1.180046` 不能解释为调度器可保证的空闲核数。准备较低的进程 CPU/墙钟也不能单独定位 I/O 等待。

## I/O：大量元数据操作，不是完整 YAML 双读

Manifest 准备已观测内容：meta 168332974 bytes（160.535 MiB），源前缀 228548729 bytes（217.961 MiB）。
源前缀 opens/reads 各 79437，fingerprint entered calls 615407，attribute_success 3005223。
这些为已进入的代码操作次数，不是 OS syscall、物理磁盘读次数或缓存缺失次数。

准备 worker 的 source_prefix_open_read_close 累计 56.0103374s，meta bounded_buffer_read 累计
21.9678968s；它们跨并行 worker 累计，并嵌套在父计时内，不是额外墙钟或纯磁盘服务时间。
后续 candidate-cost 的 source_read 累计 55.025115s 同样不是纯磁盘时间。

现有证据没有对应时间窗的磁盘繁忙率、队列长度、延迟、物理吞吐或页缓存命中信息。
不能以内容字节量较小或逻辑读取较快，推断提前正文读取不会拖慢 metadata 操作。
普通路径已有 meta 投影复用和正文单流解析/摘要，不重复计算这些既有优化的收益。

## Writer：有背压，也有等待输入，分布未知

TASK-150 部分运行的终态累计：

| 指标 | 数值 | 能说明什么 |
| --- | ---: | --- |
| Aggregator queue wait | 100.190964s / 14632次 | Producer 曾经受到背压；不等于可独立扣除的墙钟 |
| Writer inclusive operations | 104.835946s / 280817次 | 已执行 Writer 工作；含不同生命周期操作 |
| Commit inclusive | 13.016450s / 8782次 | 与 Writer 其他计时存在嵌套，不叠加成总阶段耗时 |
| Writer collection wait | 346.251799s | 等待后续输入，可能覆盖准备、解析及排队行为；不能当作可用 I/O 余量 |
| Capacity wait | 2.111293s / 200次 | 原阶段划分下 governor 的等待；不能预测重叠后等待 |

candidate-cost 在 sample 1–20 不存在，仅 sample 21 终态可用。
startup milestone 在 first_route_dispatch 的 queue_wait 为零、capacity requested 为零；
它只确认此前尚未派发受该 governor 计数的路由，并不构成整段 Writer 完全空闲的独立测量。
没有准备期间加入解析后的 Writer 压力数据，也没有时间对齐的 Writer 服务曲线。

## 任务供给：总量清楚，就绪曲线缺失

准备宽度 2，started=finished=accepted=136152，failed=unaccepted=0；records=133989，excluded=2163。
其中最终分类 yaml_candidate=79127、opaque=43265、code_target=11597。
yaml_candidate 分类数不是可提前执行的普通路由数，仍须遵守实际路由、Boundary 和完整输入条件。

整个 Manifest milestone 区间平均产出约 `133989 / 121.618666 = 1101.714` records/s。
这是均值，不能证明任意时间窗中有足够的普通 YAML 或足够解析工作量。
当前只有总量与 worker累计/有序等待等聚合计时，没有每段准备完成的 eligible 普通资源数、
正文体量、估计成本或被边界阻止的任务分布。

preparation worker cumulative=221.3741121s、scheduler lifetime=115.1483539s、
ordered result wait=112.6178725s。比值接近两份活动工作并非 CPU 饱和证明；
有序等待已经嵌套在 collection 迭代器中，也不能再作为可回收等待时间加一次。
top12耗时/top12字节的完成样本并集有选择偏差，不提供全项目准备就绪时间线。

## 内存：历史未触限，不为新重叠作保证

历史 fast-result Worker 峰值 working set 为 600.28125 MiB，启动派生的有效上限为
1121.052734375 MiB。memory incident 的周期采样峰值是另一种观察，不能覆盖/替代进程峰值。
历史结果未记录内存压力 stop，仍由预算取消闭合。
分开的准备/解析阶段峰值不能证明合并后仍有同样余量，正文、投影、GC 与暂存会叠加。

## 决策与下一项交付

已有证据既不支持立即否决重叠，也不支持完整 schema 迁移、提高 Parser 并发或承诺回收 121.6s。
首资源更早开始不够：必须观察固定工作量的准备完成与组合处理完成，未来仍须另验完整发布。

下一项若继续，先形成最小比较设计：等输入/规则/输出、有界的共同容量、明确的准备完成与组合完成边界、
就绪任务数量和 Writer 背压；用可实现的最小存储隔离验证机制，而非先建设完整缓存或迁移全部消费者。
需要明确样本/工程访问、实现、运行次数和预算后才执行；本文没有开启新诊断。
不另做一轮宽泛 Parser trace，不从记录比例外推全项目完成时间。
