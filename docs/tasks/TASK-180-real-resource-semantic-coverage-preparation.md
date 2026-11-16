# TASK-180 — 真实资源语义覆盖准备

日期：2026-10-28。状态：`SHAPE_SURVEY_COMPLETE / STRATEGY_COVERAGE_GAPS`。

## 2026-10-28 本轮只读准入

用户在形状核对建议后明确要求“好的继续”。本会话主agent直接执行受限只读调查，
不启动子agent；原卡末尾的子agent安排仅为后续可选流程，不作为本次调查的前提。
RunId：`task180-shape-a-20261028T024757Z`。
唯一命令：`pwsh -NoLogo -NoProfile -NonInteractive -File .codex-artifacts/task180-real-resource-shape-inventory/attempt-a/Inspect-SealedShapes.ps1`。
工具：PowerShell/.NET StreamReader 与固定正则，逐行读取；不使用任何 YAML parser。
每个根字段最多保留96种词法形状，超限显式标记；前后重算asset/meta hash并核对meta GUID。
总扫描预算600秒，首必要失败即停，无重试。只读三份已列副本及其meta/capture，
输出仅写自有artifact目录，candidate调用0，不访问ZT、不运行Unity。

## 目的

TASK-179 生成契约通过后，先确认真实资源形状与候选支持边界，再讨论生产存储和查询接入。
本任务不声称全项目代表性，也不验证增强执行或性能收益。

初始阶段只完成元数据/hash核对；本轮已按下列准入读取三份副本，完成受限词法形状调查，
仍未执行候选或默认Provider解析。未访问 F:\work\ZT\Client。

## 已核实可用输入

以下路径均相对于工作区，来自 TASK-153 的既有采集；当前文件长度和 SHA-256 已重算，
与 capture 记录及旧 evidence manifest 匹配。这里只复用资源输入字节，不复用旧 PASS、
旧策略结果、旧 epoch 或旧事实。后续必须使用当前源码和新 RunId 重新计算结果。

| 副本 | 字节数 | SHA-256 |
| --- | ---: | --- |
| `.codex-artifacts/task153-animation-sample-diagnostic/real-attempt-01/sample-0.anim` | 17670128 | `59324c2262acf84c23bfae807cc2b273f46fb76800a926687e0c8817c58b9379` |
| `.codex-artifacts/task153-animation-sample-diagnostic/real-attempt-01/sample-1.anim` | 17538289 | `688d3e6a0a2b772ebdb35e02a0a62ca70fb5b8b827709313961971bfbe25fe1e` |
| `.codex-artifacts/task153-animation-sample-diagnostic/real-attempt-01/sample-2.anim` | 13496335 | `4d3bd7316d953c4aa020f1ec032938d382abeb36e3fb5977e340d0e163540595` |

来源元数据：同目录 capture-1.json、capture-2.json、capture-3.json；其中保存 logical path、
GUID、asset/meta hash。三个 sibling .meta 仍存在，正式准入时需重算并检查身份。
当前仅确认这些副本字节仍符合历史采集记录，不能据此声称它们与 ZT 当前资源一致。

## 样本限制与缺口

- 三份 Animation 原来按高 provider-core 成本筛选，历史均为零外部 Fact；它们是偏置样本。
  不能用它们证明带 PPtrCurves/事件引用的真实资源覆盖。
- 未找到可归属的封存真实 Material 副本。
  `FixtureProject/Assets/ResDBFixtures/Materials/Example.mat` 及历史 synthetic `.mat`
  仍为测试 fixture，不能补作真实 Material 验收。
- 仍需一份具有真实对象曲线或对象事件引用的 Animation，以及少量真实 Material：至少
  具备 Shader/TexEnv 与值属性；如声称覆盖旧 repeated-data 格式，还需对应来源样本。
  不因缺口扫描原工程、联网下载或随意替换；取得来源、精确路径与授权后另行固定。

## 建议先执行的第一步：只读形状清单

待明确批准后，限以上三个封存 `.anim` 及其 `.meta`：

1. 重算输入 hash/meta GUID，保留来源与新执行身份。
2. 使用有界的流式只读检查，列出对象头、根字段、curve family、事件/PPtr 相关区域及
   数值/未知容器形状的证据位置。仅形状观察，不把文本搜索的零命中当作无引用证明。
3. 对照 TASK-179 已声明规则，输出“规则已声明覆盖／存在未知形状／尚需完整解析”。
   普通有效 Unity 字段被候选拒绝时记录为支持缺口，不将其归咎于资源损坏。
4. 以最小充分样本固定后续矩阵。若三份高度同质，优先最小的 sample-2，另外两份只保留
   清单；若存在独有结构，应明确理由后才纳入新的解析矩阵。

该步骤不调用完整候选入口、不重跑58子控制、不改 parser、不扫描其他目录、不接生产，
不复制整份资源到新增目录；只保存可定位的最小结构摘要与元数据，控制磁盘增长。
只读准备建议上限600秒；实际执行命令、工具与停止规则需在准入前固定。
首个必要检查失败即停，保留证据、不替换样本、不自动修复或重试。

## 后续解析对照的设计要求（尚未准入）

- 对同一固定输入，当前默认 Provider 与显式候选各执行一次，顺序与样本数事先冻结。
  两者共用底层 parser/consumer，等价只能作为回归证据，不能当作独立正确性 oracle。
  关键真实引用还需人工可定位的结构证据及已冻结生成 golden 支撑。
- 比较完整有序引用 Fact、目标 GUID/fileID、关系、坐标、对象与文档边界；null/local
  引用的诊断语义单列，不能用外部 Fact=0 推导其不存在。
- 区分默认 Provider 成功与候选 Complete：候选 Unsupported/Incomplete 是覆盖结果，
  不是 parser 正确性 PASS；发现后停止推进，记录首次未知字段/位置并由用户决定是否补规则。
- 当前入口保存节点树和事件列表，13–18 MB 文本可展开为大量对象；单次串行、按文件释放，
  不引入并行、不强行跑齐三份、不以完成度交换内存安全。执行前需单独设计有界宿主闭合。
- 所有状态、原始结果、具体延期区域及失败位置必须持久化，导出失败不能汇总为成功。
  不接 EnrichmentJob、数据库、Snapshot、Query，也不把 elapsed 当作性能结论。

## 下一决策

本轮形状调查已完成。下一步先讨论Animation支持规则补齐与真实样本缺口；
新规则实现、生成回归或真实解析对照均另行固定范围和授权。

## 本轮结果

- 唯一脚本成功，22.0445205秒；3份asset/meta前后hash一致、GUID匹配。
- 行数383090/436910/322304，均26个根字段、1个class74对象头；形状未截断。
- 本检查粒度的字段/容器外形同质，后续优先最小sample-2，未准入三份完整解析。
- 当前候选未声明支持空CompressedRotation/Editor集合、Bounds、ClipBindingConstant、
  AnimationClipSettings等；引用承载边界包括genericBindings.script和AdditiveReferencePoseClip。
- 这些是输入覆盖缺口；默认Provider或候选是否运行成功尚无证据。
- 报告：`.codex-artifacts/task180-real-resource-shape-inventory/attempt-a/report.md`；
  同目录含唯一脚本、receipt与3份形状清单。不复制整资源、未导入旧PASS、未修改生产源码。

## 2026-10-28 职责讨论草案

已整理 `docs/analysis/animation-base-enrichment-responsibilities-20261028.md`：
区分Base依赖证明、廉价已知元信息的最小校验和按消费者需要的可选详细语义。
混合Binding/Settings容器保留基础引用；空集合/Bounds不自动创建增强工作。
仍为设计讨论，尚未固定新runner或实现任务，不扩大真实输入访问范围。
