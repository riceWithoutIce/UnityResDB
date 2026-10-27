# TASK-165：源身份与 Parser mode 索引契约筛选

状态：设计切片草案，用户已同意方向；尚未授权 Coder、源码修改或测试执行。

## 目标

验证一个候选本地索引能否准确判断资源是否需要重新解析，并为资源选择稳定的 Parser mode。
本切片只回答身份、失效和模式选择语义，不接入生产 Full Rebuild，不评价完整项目速度。

## 索引职责

索引只记录当前候选对 source/meta 的观察与处理计划，不承担已接受成果、发布版本或查询服务职责。

最小记录字段：

- source_path、meta_path
- source_sha256、meta_sha256
- GUID、resource_type
- parser_mode、rule_identity
- pair_state
- parse_state
- input_identity

逻辑身份：

```text
input_identity = H(
  source_path, meta_path, source_sha256, meta_sha256,
  guid, resource_type, parser_mode, rule_identity)
```

`parse_state` 只能表达 unchanged、needs_parse、completed、rejected 等处理状态，不能表示候选已接受或已发布。
第一版不做跨作业成果复用，不引入租约、垃圾回收或跨版本缓存。

## Parser mode

首版固定以下模式：

- `OrdinaryYaml`
- `MaterialContext`
- `AnimationNumeric`
- `ValueDenseNoReference`
- `OpaqueOrUnsupported`

Material 的 `m_Colors`、`m_Floats` 等上下文重复字段必须按 Unity 语义处理；值密集且明确无引用关系的属性可以跳过引用投影，但仍必须完成输入读取、结构合法性和完成证明。
资源分类和 mode 选择必须进入 `rule_identity`，避免旧规则成果被错误复用。

## 固定验证矩阵

| 场景 | 预期 |
| --- | --- |
| source/meta 均未变化 | unchanged，允许跳过完整解析 |
| source 变化 | needs_parse，重新解析 |
| meta 变化 | needs_parse，重新确认 GUID/type |
| Parser 规则变化 | needs_parse，即使文件内容不变 |
| 路径或 GUID 冲突 | 当前候选拒绝，不静默复用 |
| source/meta 缺失或不匹配 | 不形成可准入成果 |
| 上一次成果未完整封存 | 不复用 |
| Material、Animation、值密集、普通 YAML | 选择对应固定 mode |

## 证据与边界

每个样本都要独立核对 input_identity、mode、失效原因、是否重新解析和最终完成证明。
跳过解析仍需保留输入身份；重新解析必须进入正确 mode；旧成果不得跨规则、GUID 或不完整状态复用。
目标 GUID 继续允许合法缺失，不引入强制 assets 外键。

性能只记录扫描字节数、跳过数、重新解析数、各阶段耗时和候选输入规模；生成数据结果不能宣称 ZT 或完整 Full Rebuild 提速。

## 实施边界（待另行批准）

若进入执行，优先使用 Harness-only 生成数据和只读索引判断；不得改变生产默认配置、发布 schema、Unity 工程、TASK-163/TASK-164 证据或既有 dirty 状态。
首个编译、功能、绑定、输入身份或预算失败即停止，保留原始证据，不自动修复或重跑。
稳定交付后再由只读 Verifier 复核；任何生产接入或真实 ZT 验证另行授权。

## 首次执行及限定复核闭合（2026-10-25）

用户批准开始后，Coder与只读Verifier完成限定流程。唯一原RunId为task165-20251025-a，
原拼写保留不覆盖。两构建0warning/error；helper内部33/33，但runner证据路径绑定失败，
Functional FAIL（绑定），Performance NOT_RUN。未修复重跑，不以内部输出替代完整验收。
F1/P1为helper写RunRoot、runner期望RESDB_SOURCE_IDENTITY_INDEX_EVIDENCE目录；
限定复核未发现第二项确定finding。原失败及稳定三源保留。

准备上限1200秒、runner上限300秒已在执行前冻结。428.144460秒只到runner停止；
主会话保守将原final receipt封存文件时点计入，续跑预算基数530.8235633秒，
剩余至多669.1764367秒。依据与限制见任务artifact的PARENT-CLOSURE.md。
此补充不改原回执，不自动产生修复或新RunId准入；交用户决定，限定审核停止。

## 路径限修获批后暂止（迟到交付补充，2026-10-25）

用户批准仅路径修复后，迟到Coder最终回执与限制说明到达。父会话暂止依赖旧预算基数的操作；
Coder确认仅只读核对，未编辑源码、未启动新runner。原Verifier对新披露材料完成补充复核。
早期“唯一路径问题”及530.8235633秒基数不再用于继续准入；历史记录保留不覆盖。

新增确定问题：环境变量双前缀破坏身份绑定；completed先于内容/规则比较导致错误跳过变化；
变更不重算InputIdentity、冲突写死样本、完成证明与mode缺乏独立核对。
内部33/33不足原索引契约验收。Functional仍FAIL/未验收，Performance NOT_RUN；
这些为静态可证问题，不虚称新运行失败。

迟到回执保守计958.1181783秒，至多剩241.8818217秒且需计本次实际准备；
区间包含行政/等待，不能称准确净工作量，也不能擅自扣除或重置。
原路径授权不覆盖扩大的语义修复。建议停止本次实现尝试并回到验证设计；无新运行。
详见任务artifact的VERIFIER-ADDENDUM.md和continuation-held.md。补充审核停止。
