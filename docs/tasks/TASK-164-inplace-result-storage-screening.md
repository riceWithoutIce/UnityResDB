# TASK-164：串行就地封存存储的保守筛选

状态：方案已按本文定稿。用户明确批准方案确定后按子agent流程执行；
本次一名Coder及稳定交付后的只读Verifier已获批准，不做跨会话派发。
依据：`../analysis/resource-outcome-lifecycle-design-draft-20261024.md`第九至十一轮。
不沿用TASK-163的剩余预算/次数，不覆盖其源码快照和失败/成功证据。

## 问题与结论范围

只回答：在相同确定输入、Fact事件、Writer策略和串行供给下，正文就地封存与绑定，
能否以较低的完整候选成本替代现有临时正文晋升复制。
A=当前AggregatorDatabase；B=实验成果头/正文/绑定布局，保留物化图边及等价逻辑投影。
不执行Parser/Manifest阶段重叠，不评价YAML解析性能；不读取ZT、启动Unity/Service/MCP、
安装、Full Rebuild、active发布、生产schema迁移、跨版本缓存、commit/push。

## 可复用入口与实施停止点

当前SingleWriterFactAggregator直接持有并构造sealed AggregatorDatabase，没有可替换接口。
允许仅在RESDB_PROVIDER_VALIDATION_HARNESS条件编译下增加显式实验后端选择和必要派发，
让A/B共享现有队列、消息归属/计数校验、事务收集循环、容量与终态责任。
不得为此引入生产存储接口重构、改变现有默认行为、另造简化Writer或复制一套调度循环。
需要修改的既有数据库方法/接线必须在首次编辑前由Coder列出并冻结；
若现有边界无法在准备上限内支持等价实验，停止并报告可实施性，不扩成完整迁移。

允许修改：
- fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/ 下新增Harness条件编译实验helper；
  AggregatorDatabase.cs与SingleWriterFactAggregator.cs仅必要的Harness选择/派发，
  如必须partial声明可做语义不变调整，不改变生产schema/SQL/默认协议。
- project-service-poc/src/UnityResDB.ProjectService.Poc/ 下新增InplaceResultStorage* Harness helper，
  Program.cs仅Harness selector/子进程接线。
- 现有Run-Contract-Tests.ps1仅专用selector/证据绑定，不改变其他selector；
  本文及`.codex-artifacts/task164-inplace-result-storage/`本任务文件。
不改TASK-163 helper、锁文件、FixtureProject、MCP配置或其他已有dirty状态。

## 输入与固定比较

仅确定性生成的协议合法typed事件，不读取真实资源、不运行YAML Parser。
每组1024个资产、每资产1个成功Provider槽位；三组分别0/2/64个引用Fact，合计67584处。
资源GUID=(index+1).ToString("x32")，来源Assets/R{index:D4}.asset。
每资源偶数位置目标GUID1，奇数位置目标固定缺失GUID900000；字段link_i、行i+1、列1、
fileID21/type2，其余可选证据字段按固定合法模板。重复同目标位置必须全部保留。
零引用必须有成功终态、准确输入/规则身份和明确覆盖；不能省略资产或完成消息。
所有header/hash/身份、catalog/source evidence和字节计数使用当前合法构造，
project UUID必须合法v4。完整事件模板及独立期望在首次生成前冻结到recipe。
按组、序号、位置有界生成/回放，不能把全部Fact事件或正文集中在内存。

固定组顺序：零引用、低引用、高引用；每组固定A1→B1→B2→A2，每格新子进程，共12格各一次。
共同相同小预热在每格组合计时外、比较总窗口内；无强制GC/页缓存清理、调参、换输入或补跑。
每格共同参数：channel8/open attempts4、FactBatch<=16条/65536bytes、catalog<=64条/65536bytes；
共享现有事务策略、FreshFullCandidateFast存储策略、FreshFullRebuild consumer，单串行Producer。
如果这些现有参数互相不兼容，功能准入失败即停，不临场换设置。

## 功能先行与容量

先完成最小机制矩阵：未封存不可选用、零引用替换非零、多Provider共享边、
串批/漏批/计数或输入不符拒绝、允许的stale及禁止降级、
取消/事务回滚及有效成果不被清理、目标解释与逻辑摘要。
其中旧成果保留只在实验候选内验证既定语义，不改生产增量或旧版库。
用独立期望逐处核对正文、输入归属、绑定、attempt/覆盖、图边和目标解释；
跨布局比较规范化逻辑内容，不能直接要求不同schema元数据的物理摘要相等。
完整候选校验与关闭是两支共同责任，不允许B通过跳过验证减少成本。

比较主事件<=100000引用，总任务临时目录<=1GiB，单格DB及侧车/临时数据<=256MiB，
不引入无限消息列表；保存容量观测/记账及其粒度，不把周期采样冒充瞬时峰值。
按每格输出关闭证明清理自有临时正文/DB，保留独立语义输出/原始回执；不清理其他任务数据。

## 预算、判定与停止

新准备累计上限1800s，含可实施性、实现、构建、能力/紧邻检查和封存；
比较总窗口<=600s，含首次主事件生成、12格、预热、等价检查、关闭清理及证据写入，预留10s收尾。
两者分别记录，不重置、不自动挪用；精确selector和唯一RunId在首次调用前冻结，
当前尚未声称存在可运行的新selector。
首个编译/功能/绑定/容量/预算失败立即停止，保留原始失败，不修复后重跑。

每组Functional与性能分开：A漂移>10%或时长不足以判断=INCONCLUSIVE；
候选继续信号要求高引用组B1/A1与B2/A2均<=0.90且各改善>=1s，
零/低引用组A漂移受控且B没有>10%的组合回退。短组无法可靠排除回退则不记继续PASS。
未达阈值/方向不一致=NO CONTINUE SIGNAL，不补跑；功能失败=FAIL。
这些是筛选规则，不把生成事件结果当作ZT或完整Full Rebuild提速。

组合时间从创建Writer/候选到完整供给、排空、目标解释、逻辑校验、
关闭及候选自有清理完成；输出等价核对另报且纳入总窗口。
记录AttemptComplete及可行的封存/绑定/图边/目标解释/摘要/清理子项，
区分嵌套时间、等待和事务边界；不能把整个完成操作都当可回收复制时间。
子进程序列化终态和caller关闭输出回执为准，不由父观察器推断成功。

## 交付与限定审核

Coder稳定快照、修改清单、前后dirty保护、生产/Harness构建证据、配方/源码/二进制/事件身份、
唯一调用、功能回执、12格或首失败、独立期望、容量/预算/清理与限制声明必须齐全。
稳定后原定一名只读Verifier集中复核冻结范围和已声明证据，不构建/重跑，不向Coder追加任务。
Findings一次返回用户决定修复/延期/风险接受。成功不自动准入生产适配或新的实测。

## 首次执行及只读复核闭合（2026-10-24）

已批准Coder与随后只读Verifier完成本次限定流程。唯一RunId为task164-20261024-a；
精确调用在任务artifact的invocation.md。Harness/Production均0warning/error，runner104.788s，
首个功能检查失败即停，未修复重跑；机制组0/12、比较0/12，主比较未开始。
Functional FAIL（Harness拒绝断言），Performance NOT_RUN；不据此评价存储性能。

F1/P1：InplaceResultStorageChecks.cs:15及同根因紧邻:138使用异常文本识别结构化Code，
导致正确生产拒绝未被预期断言识别。F2/WARNING：计时注记685.0应为685.966073秒；
最终累计准备890.608025/1800秒准确，比较用量0/600秒，无预算越界。
七份稳定源及保护文件核对一致，首失败/清理闭合；未发现生产路径/发布安全BLOCKER。
完整报告与主会话建议位于任务artifact的VERIFIER-REPORT.md与PARENT-CLOSURE.md。
当前原定执行和审核停止；修复及新RunId准入由用户决定，原启动授权不自动转为首失败后的续跑授权。

## 用户批准限修后最终闭合（2026-10-25）

用户明确批准F1两处断言及F2追加精确说明，新唯一RunId为task164-20261025-b。
仅InplaceResultStorageChecks.cs原两处断言变更；生产拒绝不变，原首失败/时钟原件保留。
两种构建均0warning/error；原定12项机制及12格完成，生成typed事件的功能与组内语义/逻辑核对PASS。
限定Verifier复审确认F1/F2 CLOSED、无新增finding，停止当前审核。

零引用A1/B1/B2/A2=0.4603560/0.5867462/0.6004855/0.4337178秒；
低引用=0.7300413/0.8737391/0.9207726/0.7165631秒；
高引用=3.8542015/4.0139968/3.8749180/3.8928423秒。
原始性能结论INCONCLUSIVE；冻结门槛下NO CONTINUE SIGNAL，不推进第二层生产迁移。
高引用局部AttemptComplete下降与B保留大小下降，不等于完整候选或真实FullRebuild净提速。

累计准备含封存1168.8390861/1800秒，比较25.0465457/600秒；runner126.006秒success/exit0/cleanup removed。
快照、旧证据、dirty保护及caller输出关闭已核对，无补跑、无ZT/Unity/生产发布。
完整结果见任务artifact的attempt-b/CODER-REPORT.md、VERIFIER-REPORT.md和PARENT-CLOSURE.md。
本任务执行和限定复审已结束，剩余预算不自动产生新准入；后续路线另行讨论。
