# TASK-166：Worker输入准备归因结果

2026-10-26。状态：限定执行和只读复审已结束，无进一步运行/修复/优化准入。
目标仍为无旧成果的完整重建；此次仅warm生成资源、串行局部归因。

## 执行与证据判断

attempt-a/task166-20261026-a因冻结相对ValidationRoot在工作区建立前失败，
双构建/机制/采集未运行，原始错误及五源完整快照保留。
用户批准原Coder限修F1-F3，使用新RunId task166-20261026-b，之后原Verifier限定复审。
F1绝对根/b绑定、F2三构造移出P、F3实际祖先深度独立保存均CLOSED；
仅两个helper有预期变化，五源hash稳定，27项非任务保护记录一致。

Functional PASS仅指本切片：生产/Harness构建均0warning/error，机制5/5，
六组/18组轮，2592测量及864预热完成。runner133.917秒，主窗口至caller关闭11.5734204秒，
caller子进程exit0且关闭输出，cleanup removed，persistent environment unchanged。
未运行Provider/Bridge/Writer/候选/发布；未访问ZT或启动Unity。

Evidence WARNING，准备预算合规INCONCLUSIVE：
最终保守账=950.4226994+249.0815405+前锚估计30-主窗口11.5734204=1217.9308195秒，
相对1200秒超17.9308195秒。前锚真实起点缺少独立计时，不能称实际精确超限17.931秒；
也不能删去30秒、重复扣主窗口或倒推起点宣布合规。
Coder较早报告中“尚未扣主窗口”的文字以最终账和Verifier解释为准；原记录均保留。
E1/P2由用户决定接受偏差或仅保留探索资料；没有改写预算或源码来消除历史问题。
本结果不标整项TASK-166预算验收PASS。

## 局部观测

R=实际resolver整体（含root查找/规范化/两次路径链检查）；
P=实际PrepareYamlRouteAsync整体；F/M/S为P内指纹/meta身份/source打开子区间。
R/P顺序，F/M/S嵌套；禁止R+P+F+M+S相加。计时/计数接点开销包含其中。

下表每行范围为该追加深度的两种资源数、各三轮的“每轮每资源均值”最小至最大，
不是所有单资源的min/max或置信区间。均值由原始sum_ticks/count/Stopwatch.Frequency计算。

| 追加目录深度 | 实际共同祖先数 | R（ms/资源） | P（ms/资源） |
| --- | --- | --- | --- |
| 2 | 12 | 0.406–0.497 | 0.231–0.283 |
| 8 | 18 | 0.651–0.762 | 0.225–0.328 |
| 16 | 26 | 0.928–1.545 | 0.210–0.352 |

在本生成场景中R通常大于P，且随深度增加呈增长信号；P变化相对较小。
深16/256最后一轮R明显波动，原样保留，没有加轮次或删异常值。
实际共同祖先数包含synthetic project至深层资源之间的固定目录前缀，
不代表ZT的典型目录分布。

解释边界：这支持把路径解析/祖先检查列为下一讨论对象，
不证明R全部来自重复遍历，更没有测量共享遍历版本可省多少。
只记录托管API实际分支，不称OS syscall/物理读取；串行结果不证明生产并行关键路径。
不能将毫秒乘以ZT资源数推算完整重建收益，不声称<=600秒目标已接近或达成。

## 停止与后续选择

原F1-F3关闭、限定复审停止；E1行政预算证据限制明确返回用户，未派修复。
建议暂将数据保留为探索资料，用于讨论下一步成本验证的必要性。
未授权新增A/B实现、真实工程归因、安装或Full Rebuild。

证据相对repository root：

- .codex-artifacts/task166-worker-input-preparation/attempt-b/VERIFIER-REPORT.md
- 同目录final-budget.json、summary.json、actual-depths.json、limited-repair-manifest.json
- .codex-artifacts/task166-worker-input-preparation/validation/evidence/project-service/task166-20261026-b/result.json
- 该结果同层worker-input-preparation/attribution.json、recipe.json、mechanisms.json、caller-output-closure.json

以上均为本次保留原件，不依赖重复执行获得结论。
