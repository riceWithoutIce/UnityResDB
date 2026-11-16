# TASK-186：诊断无损存储修复执行卡

日期：2026-10-30。用户对齐后“同意”，本卡在实施前冻结；当前状态 `DIAGNOSTIC_LOSSLESS_DEV_STORAGE_PASS`。实施前原卡保存在attempt根的`execution-card.md`，以下范围不变，实际结果见末节。

## 范围与数据契约

仅验证构建修复Provider诊断到Base的保真。`ResourceBaseDiagnostic`显式保存DocumentIndex(int)、DocumentClassId/DocumentAnchor(long)、DocumentStripped(bool)，删除持久化拼接SourceDocument字符串；RawGuid/RawFileId/RawSerializedType均为nullable string，保留NULL与原始文本，不经TryParse。行列继续保持现有可空long契约，其他身份、顺序及资源关联规则不改。不改Provider/parser诊断产生规则，不接正式消费者、不重跑真实样本、不扫描F:。

Base开发版本18601→18602；staging/coverage/payload/active/manifest/query六项`task186-…-dev-v1`整体改为对应`…-dev-v2`。Provider的`resdb-base-facts-v1`/enrichment语义版本不变。SQLite原生user_version仍5。读取及ComputeHash在读取新列前检查Base版本/payload schema，拒绝旧开发库，禁止迁移、补默认字段或回退；旧历史库、证据和已冻结binary不改。legacy验证入口继续拒绝v1并拒绝v2。

允许修改：FactAggregator的`ResourceBaseContracts.cs`；ProjectService的`Task186MaterialBaseSnapshotQuery.cs`、`Task186AnimationBaseSnapshotQuery.cs`、`Task186AnimationWiringControls.cs`、`Task186BaseSnapshotContractTests.cs`、`ExternalGenerationQuerySession.cs`验证分支、`Program.cs`验证分支；`Run-Contract-Tests.ps1`仅同步TASK-186当前开发版本/schema断言。新增`Task186DiagnosticLosslessControls.cs`。既有fixture构造须显式提供新字段，不能加旧有损构造器适配。无需改SingleWriter、AggregatorDatabase、publisher或query协议；它们引用当前开发常量。

## 冻结输入、顺序与预算

attempt根=`.codex-artifacts/task186-diagnostic-lossless/task186diagnosticlossless20261030a/`。修改前备份、dirty清单、上一片442文件清单和生成旧库fixture的hash清单先封存。

旧版拒绝fixture只复制上一片**生成AW01控制**的candidate.sqlite及publication树，来源由`task186animationwiringcontrols20261030a` process-receipt固定；不读取封存真实资源或其真实数据库，不导入其PASS。复制前后及本片结束复核历史源与复制fixture的hash。

唯一build RunId=`task186diagnosticlosslessbuild20261030a`，沿用`focused-task184-material-controls`：两图各构建一次、既有生成控制6项。新controls RunId=`task186diagnosticlosslesscontrols20261030a`、selector=`focused-task186-diagnostic-lossless-controls`，仅前序成功后运行冻结harness一次。无真实解析/备用输入/预热/重试。

build hard≤300秒；controls work≤90秒、hard≤120秒；Working Set≤4096MiB，取消与精确自建进程handle闭合。任何非预期失败停止整个本片，不修复、不重试、不自行换RunId。全部停写后主会话限定只读复核，无子agent。只有文档可以在运行后补结果，source/binary不得漂移。

## 固定生成控制

| ID | 完整断言 |
| --- | --- |
| DG01 | 两资源Material/Animation，独立Provider DTO输入及独立Base预期，逐字段验证两个实际harness映射；每资源四诊断，覆盖NULL、32位零GUID、`+001`/`-0002`/`0003`/`+003`文本，四项对象字段及Stripped true/false。真实single writer/attempt/proof写入，每资源1 Fact、2延期路径；逆序发送诊断/延期，按ordinal恢复。完整snapshot及发布后首次/关闭重开query与独立预期一致，无增强任务；版本直接观察5/18602。 |
| DG02 | 七个单字段候选篡改子项：raw_guid、raw_file_id、raw_serialized_type、document_index/class_id/anchor/stripped；每个从合法候选单独复制、只改一字段。独立比较库内容确认准确修改，ComputeHash改变，ReadSnapshot与实际publish均拒绝logical hash，原G1完整持有/重开payload及发布树不变。 |
| DG03 | 两个发布副本单字段篡改子项：raw文本（数值等价）/Stripped。仅改独立复制的G1数据库，直接query拒绝logical hash，OpenActive拒绝文件hash；原G1及完整payload不变。 |
| DG04 | 六个具名拒绝子项：旧18601store读取、旧store发布、旧active打开、新库header版本漂移、新库payload schema漂移、旧query入口拒绝v2。都要求明确异常而非SQL缺列错误；旧生成fixture及源树hash不变，合法G1不受影响。 |

主控制精确4项；DG02七个、DG03两个、DG04六个子项分别报告，不相加宣称19个主控制。每项首失败停，不继续剩余控制。receipt要求control_ids顺序DG01～DG04、passed=4、pending=[]、first_failure=null、imported=0、real_sample_reads=0、provider_calls=0。生成Provider DTO不等于调用Provider解析。

原始诊断字段预期先于被测映射构造；不得用映射输出生成expected。主会话复核独立计算新诊断表完整字段hash覆盖、SQLite列类型及实际raw文本，确认修改范围和普通分支隔离。生产PE元数据检查如没有运行则记NOT_RUN，不使用runner已清理输出作证。

## 完成边界

全部成功才记`DIAGNOSTIC_LOSSLESS_DEV_STORAGE_PASS`。仅关闭诊断字段/原文本在开发链路中无损存储与版本拒绝缺口；不证明Provider是否应产生某条诊断的独立语义真值，不重新验收真实Material/Animation、不导入历史分组成为当前source统一32/32。正式消费者/旧入口实际退出、Unity/FullBuild、增强、目标解析、性能和发布验收保持原边界。不得提交/push/部署。

## 实际结果与停写复核

唯一build=`task186diagnosticlosslessbuild20261030a`，两图各一次零警告/零错误，既有生成Material控制6/6；整体44.519秒，exit=0、cleanup=removed、persistent environment=unchanged。唯一新控制RunId=`task186diagnosticlosslesscontrols20261030a`，DG01～DG04精确4/4、pending=[]、first_failure=null、imported=0。DG02七个、DG03两个、DG04六个子项分别通过，未与主控制相加。

DG01两个生成资源共2 Facts、8 diagnostics、4延期字段，两个实际映射共16次逐字段对照；NULL、32位零GUID、正号/前导零/负数文本和Stripped true/false完整保留，候选snapshot及首次/同进程关闭重开query与独立预期一致。DG02独立库内容比较确认七次各只改一个诊断字段，独立重算logical hash均变化，实际读取/发布均精确拒绝。DG03发布副本的数值等价文本`+001`→`001`及Stripped篡改，直接query拒绝logical hash、OpenActive拒绝文件hash；合法G1完整持有/重开payload及树保持不变。DG04六项版本/旧入口拒绝均为预期异常，没有用SQL缺列失败代替版本拒绝。

SQLite原生5、Base/manifest/active18602直接观察；诊断表四项对象字段为INTEGER、三项raw为可空TEXT，数据库原文逐项匹配。旧18601生成fixture及历史源6个文件hash未变，没有迁移/默认字段补齐。控制进程exit=0、输出闭合，1.203秒，12次内存采样，峰值Working Set=66,285,568 bytes；无取消、强杀或重试。Provider解析调用及真实样本读取均0。

source=`ffc101659c9df05343d579ba187e08a310f8b8f7d4a4c353fdfada048bf4f387`，443个绑定文件漂移0；Harness DLL=`efc5d1f15ee1a3cdd183fbf67b2a6632d03d7804201e15a44038a97767203702`。新候选logical hash=`84ff8a575f2e3a700b18e1d52c439bb799995fce1ac4ba3431c6123f2f85a4a2`，候选/发布数据库hash=`79739e988e59113fab82b4812cfadb226d48ca869e31b67ceca13821173a10e2`；独立重算两资源Fact proof均匹配。

主会话停写后限定只读复核PASS，无独立子agent、无返修项。普通源码分支与修改前一致，新控制普通分支为空；两图build/输出验证通过，普通输出已由runner清理，额外PE元数据检查NOT_RUN。完整回执与证据hash见[只读复核](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/task186-diagnostic-lossless/task186diagnosticlossless20261030a/readonly-review.json)及[构建结果](G:/RiceProgram/UnityResDB-clean/.codex-artifacts/unityresdb-validation/evidence/project-service/task186diagnosticlosslessbuild20261030a/result.json)。

本片只关闭开发诊断字段保真缺口。原5/18601真实Material/Animation结果保留为历史证据，未重跑或升级为新schema PASS；独立诊断语义真值与正式消费者等完成边界仍如上。下一阶段需先冻结最小正式消费者及producer/发布契约，本片未进入该阶段。
