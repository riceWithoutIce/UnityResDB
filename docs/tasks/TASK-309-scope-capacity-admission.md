# TASK-309: 大工程范围与容量准入准备

## Status / execution

LOCAL_PREPARATION_AND_REVIEW_PASS / OVERALL_WARNING。Parent: ENGINEERING_PLAN E3；E1／E2 本地基线及独立复核已完成。
用户在 E2 交付且明确下一步 E3 后要求“继续”，覆盖本次只读范围／容量核对。
Execution mode: subagent；Coder resdb.coder.deep、Verifier resdb.verifier.deep，
原生继承主会话模型／推理，不另设覆盖，不假定无法确认的后端元数据。
Coder 独占实现和结果写入；稳定后 Verifier 做比例相符的只读复核。

## Objective

交付可实际执行的首轮 Material／Animation 测试范围推荐，依据目标已有配置、
安装版本、候选能力上限、文件大小与类型分布，明确只读准入与后续变更的边界。
优先扩大有代表性的自然子目录，不继续只测旧两资源，也不直接扫全类型或放开上限。

## Scope / authority

只读访问已知 ZT checkout 的项目版本、安装配置／清单、已有 ResDB scope/profile、
Base 元数据及 Assets 目录的资源路径、文件长度、必要 meta／YAML 头部和候选小范围
稳定哈希。目录统计尽量单次遍历，跳过 reparse 与不可读路径并明确不完整性。
不得把旧静态／现场成功当作当前可运行或 freshness 证据，不调用查询／Unity MCP。
写入仅仓库任务产物、必要可复用只读准入工具／说明、本卡及工程计划。

不写目标文件，不初始化／安装／切换scope/profile，不创建目标缓存，不启动目标
进程／Unity，不恢复或 Full，不复制用户资源到夹具、不删除、提交或发布。
保持原 dirty、已安装runtime／Base、历史停止证据。用户请求覆盖自主只读清点与
本地工具调试验证；本任务不新增安装、构建等重要外部效果授权。
身份／运行参数／消费者具体路径只写忽略产物，通用文档保留可复用结论。

## Acceptance

- [x] 明确当前安装与 E1／E2 候选的关系、Unity版本、scope/profile，动态文件使用
  共享删除兼容的只读方式；不将不完整读取猜为正常，不输出用户秘密配置。
- [x] 单次有界目录元数据清点支持类型数量、单源／meta大小、source总量、类型比例、
  大文件分布及自然目录聚合；记录跳过／读取失败／扫描中变化与复核时点。
- [x] 对候选自然范围核对完整支持资源集合及meta GUID唯一、存在性、长度和稳定
  内容哈希，必要浅层YAML身份；不以扩展名和大小通过冒充解析可接受。
- [x] 推荐一个规模明显超出旧两资源且符合正式数量／字节／scope限制的代表性范围，
  说明两类型覆盖和未覆盖部分；自然可用范围不足时据实说明，不改资源凑样本。
- [x] 给出未来人工Full＋只读查询的建议预算／磁盘余量与失败保留、退出、保留资源
  归属；估计标为估计，不从生成夹具推导ZT耗时／内存保证。无可靠估计即说明需测量。
- [x] 明确准入 PASS／WARNING／BLOCKED 与可执行下一步，区分静态大小准入、语义
  解析上限、当前安装状态、真实进程准入和待授权重要外部效果，不误报ZT验收完成。

## Verification / delivery

复用现有正式Provider／handoff限制与 TASK-308 的实际包／源码绑定。
若编写可复用工具，用小型独立夹具验证目录归属、reparse／错meta／重复GUID／超限
与只读拒绝等直接分支，避免又建通用扫描框架或全仓库回归。
产品现有128资源／1MiB source／64KiB meta／32MiB source总量不在本任务扩容。
只读统计报告只代表扫描时点；后续变更前必须重新核对目标版本、身份和选择集合。

产物根 `.codex-artifacts/task309-scope-capacity/`，由 TASK-309 管理至明确替代／退役。
输出推荐范围、输入清单／哈希、限制对应表、安装差异与所需操作清单、完整结果和
稳定复核材料。只做任务必要本地检查；任何现场Full等待其适用既有或新增授权，
不因为创建本卡逐项申请已有只读授权。

## Result / Next

本地准备及独立窄复核完成。整体为 WARNING：选择的完整自然子目录41项支持资源
静态容量／meta GUID／浅层YAML及稳定哈希通过；全Assets 49,780项且2,439项单源超限，
不能直接Full。当前旧安装不同于E1/E2候选，现场前需要升级／scope转换及新准入。
具体root、输入／安装清单、哈希、磁盘数据、Full和10调用建议、只读偏差及工具修正
详见忽略产物 recommendation.md、installation.json、inventory.json、selected-manifest.json、
closure.json、result.json、focused-checks.json、source-freeze.json。
不宣称语义解析、当前运行进程、Unity 版本兼容现场或freshness通过，不新增现场授权。

实现仅新增 Tools~/scope-admission/{admit.py,checks.py,README.md}，更新本卡／工程计划；
无产品代码改变，无consumer写入或目标进程启动。8项生成夹具直接分支检查通过。
元数据初探共享方式和inode比较误判的偏差、额外探索遍历及未保留初次工具输出均已
在产物公开，最终单次有界清点／选择闭合仍可独立核对。产物由本任务管理至明确退役。
独立复核 PASS，无实质发现，报告为
`.codex-artifacts/task309-scope-capacity/review.md`。只读核对冻结及保存产物，未重读
消费者或重跑扫描；正式输入、选集完整性及闭合均可对应。原始结果和冻结保留，
随后仅更新收口文档。下一片先补当前 Unity 版本的离线兼容检查并准备升级／范围转换
方案；未执行或授权实际安装、转换、现场 Full／查询，E3 现场里程碑仍未完成。
