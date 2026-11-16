# TASK-189 G：心跳诊断 v2 候选与新现场观察卡

日期：2026-11-04。状态：`LOCAL_CANDIDATE_PASS / LIVE_SCOPE_PROPOSED`。
承接[F片诊断实现](TASK-189-f-heartbeat-capture-diagnostics-20261104.md)。
本卡首先授权本地准备；现场 G1–G3 为待确认的新尝试，不延续已 STOP 的 E attempt。

## 本地准备

使用既有 Publish/Verify-Distribution 形成新的不可变开发候选，原候选和失败证据保持。
产品源码绑定 F 片三个文件摘要及88项诊断/31项观察回归，不增加产品修改。
核对 package/runtime 清单、许可证、无 Harness、正式 Service 的诊断 v2 标记和分发
源码快照；实际分发另做固定14次生成 SDK/8次显式 fake-pipe 控制。publisher 硬上限
600秒，生成控制硬上限90秒；首错独立 STOP，不重用 attempt。仅本仓库 dist/忽略
证据目录可写，不读写真实消费者、不启动真实 Unity/Service/MCP。

本片版本化修改限本执行卡、PROJECT_STATUS、ROADMAP。具体 release、摘要、资源、
消费者路径、原进程及 epoch 存忽略证据；本地完成结果以独立 conclusion 为准。

## 待确认的现场范围及预算

原实际工具累计4/13，显式 Full 已消耗1次；E获准的四调用和新增一次 Full 均未执行。
建议沿用这些未消耗额度：本轮最多四调用，累计最多8/13；本轮显式 Full 最多一次，
累计上限仍2。无自动 Full、探针、UI Query、Pause/Resume、重试或主动重连。

新增范围是：一次 v2 诊断候选备份安装、一个新的现场 attempt、用户一次正常重开
目标 Unity。旧 E 的安装已完成且该 attempt 已 STOP，不将旧授权解释为无条件续跑。
先提交校验完成的具体候选、安装影响和本卡供用户确认，再执行 G1–G3。

### G1：静默核对、备份安装及观察准备

用户此前已关闭目标 Unity；安装前重新核实唯一目标 Unity/Service/bridge 的精确
PID/start/path 已退出及 requests/claims 为空。其他工程保持，不按进程名称 kill。
核对绑定、scope/profile、原输入/meta、当前及历史 generation、17项保护和320项
历史控制及最近封存的不可变文件；非预期推进或漂移即停，不以旧快照覆盖现场。

备份本组件安装指针、package manifest/lock、注册及 launcher 和所有已有 gap 诊断。
只新增不可变 runtime 并切换本组件 package/runtime/launcher；旧库/包/失败证据保留。
不修改输入/scope/profile、journal/applied 或旧 active，不清 gap，不调整五秒规则。

安装完成后，从当时实际 producer 重新冻结最新关闭 epoch、状态、心跳和所有历史
诊断路径/原始摘要。它必须与最新关闭封存相符，禁止复用旧 preflight 的 epoch。
历史诊断允许存在但必须保持原文；新诊断、历史文件修改和新 epoch gap 均首异常停止。
缺少明确关闭基线或后台目标进程仍存活则停止。

工具先离线准备和定向验证，再新建本轮独立 observer/supervisor/driver/gate 根目录。
硬编码旧 release/根目录/epoch 的工具必须适配，不原样运行。离线控制须覆盖历史
诊断保留、新诊断停止、关闭旧 epoch 不当新启动、真正新 epoch 识别及超时边界。
当前 agent 工具若绑定 fixture，不能当作消费者现场工具；仅使用目标注册 launcher
和准确 cwd 的一次 stdio 连接，保存 initialize/catalog 与全部响应。

人工准备不消耗启动观察90秒：先建立可终止的只读等待器及就绪标记，再通知用户
重开。人工等待独立上限1200秒，未见新 epoch 超时则 STOP，不要求用户继续启动。
见到新 epoch 才开始启动准入90秒，持续采样保存 starting/observing 与诊断。若首次
已 observing，明确启动前段未覆盖，不补造证据。等待器停止后不得复用它放行。

### G2：新 epoch 准入及 Full 前两调用

用户用指定 Unity 版本重开，确认无编译错误、Ready、Formal Base、五工具 Validate。
随后绑定新 Unity/Service PID/start/path 和 producer/session/queue epoch；Ready 不代表
freshness。observing 后连续有界采样10秒，检查心跳/head/链及无新 gap 诊断；无新
epoch applied。与用户确认并行采集，若等待过久或任何首异常出现则停止。

精确准入后固定调用：1. resdb_status({})；2. 原 Material res_get_base，
require_fresh=false。核对完整 v4 data/freshness、原 Base、同 epoch 和 baseline_required。
status 不接受 require_fresh 参数。调用之前重新核实观察器仍健康和身份保持。

### G3：唯一 Full、发布链及后两调用

用户设置 stop budget=120秒，只提交一次 Full 并确认，不重复点击。发布观察上限
90秒，不等于主动取消或 kill worker 授权。保存 request/claim、worker/result/lifecycle/
ack、fence/prepared/applied、active 和诊断。仅正常发布、原资源完整载荷及覆盖保持、
同 epoch applied 追平新代且无首异常时，放行3. resdb_status({})；
4. 原 Animation res_get_base，require_fresh=true。完整核对新代和 fresh/caught_up，
接受的 build/generation 变化须由实际发布链支持。

一次 stdio 连接，initialize/tools/list 各一次；tools/call 最多四次，单次30秒，查询段
合计120秒，人工等待另计。第4调用后仅观察文件30秒，再正常停止自有连接/观察器，
Unity 保持开启。本卡结束后不自动进入 D 自动维护或额外 AI 验收。

## 首异常与结论

新诊断/gap、sampling_gap 超界、身份/摘要异常、原输入漂移或意外 worker/代推进即
停止后续查询/Full；完整保留原文、时序及摘要，不补调用、不重连、不清 gap。工具
竞态与 Service 首因分别报告；权限/坏 JSON 不当作可忽略竞态。只读封存不影响运行
worker；预算结束仍执行的任务如实报告，不能自动重试或杀进程。

诊断 v2 区分序号推进/未推进过期并给出采样、推进和锁等待上下文；不能据单条诊断
重建全部调度历史，也不能直接证明根因已修复。无异常且四调用通过仅代表本次启动/
单次 Full 后有界 freshness 观察通过、原问题未复现；不代表长期稳定、自动维护、
全工程规模、性能或正式发布验收。出现首因则以取证 STOP 收口，再讨论行为修复。

## 本地准备结果

首次在线 publisher 因 NuGet 包下载持续超时达到600秒硬上限，已停止；日志及独立
STOP 保留，没有产出 release。随后用新 release/运行证据根和既有42个本地 nupkg
的摘要核对副本运行既有 Offline Publish；lock 文件未变，不修改产品或拼装候选。

离线候选150个 package 文件、244个 runtime 清单项及 manifest 校验通过，无 Harness；
731个 package 输入和1153个仓库基线文件在分发及开发自检期间保持，dirty 保持。
实际候选14次生成 SDK/8次显式 fake-pipe 控制在90秒硬预算内通过。正式 Service 包含
诊断 v2 schema，三个源文件摘要精确匹配 F 片88项诊断和31项观察回归封存。
相对已安装诊断版的150项 Editor package 内容完全相同，runtime 是完整重建。

具体候选摘要和新现场提案已封存本地 conclusion/live-proposal；当前真实访问、安装、
重开、调用及 Full 均为0，历史关闭记录未被当作当前进程核实。工具适配及离线控制
仍须在 G1 现场启动前完成。G1–G3 待用户确认；本结果不代表 freshness 或现场首因
已解决，也不清除旧失败预算。本文本地结果/状态增量在打包自检后记录，不改变候选。

## 用户授权及 G1 安装增量

用户随后明确“同意”G卡范围。观察器10组离线控制、准入14组、发布/监督9组及既有
四调用驱动的7组/4项参数负控通过；这些是仓库fixture，不冒充现场验收。

安装前真实静默、17项保护、320项历史控制、216项不可变及342项关闭封存核对通过，
31项备份完成。正式installer复制并激活新runtime后，开发wrapper因漏算正式安装器
产生的ownership标记而STOP；原脚本、日志及STOP保留。只读核对确认244个清单项、
manifest及精确ownership共246文件均匹配。新只读verifier六项本地控制及现场内容
核对通过；不是产品缺陷，不放宽任意额外文件、不清旧诊断。

该误报发生在尚未启动现场observer/MCP及Full之前。沿用已有G安装授权，在独立
补完记录中仅切换原定package依赖指针；没有再次运行runtime installer、回退、删除
或重试现场调用。原备份/STOP保持，保护清单和旧诊断保持，目标进程退出且请求为空。
安装后重新冻结最新closing epoch/心跳及诊断摘要为本轮baseline，不复用旧preflight。
具体旧状态、指针及补完因果保存在忽略证据。下一步启动只读等待器后通知用户重开；
尚无G2/G3、freshness或首因已修复结论，真实调用仍4/13、显式Full仍已用1次。

## G2 首因取证 STOP

新观察器就绪后用户重开Unity并报告Ready。保存证据捕获starting→observing，连续
10.125秒观察、12次心跳推进通过；随后出现该epoch的新v2诊断，观察器及supervisor
按首异常停止，没有执行阶段准入、MCP或Full。Ready只表明transport就绪，不代表
观察连续。该次诊断为`heartbeat_not_advanced_expired`：心跳35→35未推进5105.9ms，
距Service前次capture完成239.6ms，当前journal锁0.24ms、capture检查1.16ms。
证据指向当次producer未推进，不能直接套用前轮Service长时间不采样的隔离解释。
Unity随后依据自身规则也持久化gap；不清锁存、不重试。

483份观察原文摘要核对通过，工具记录0次sampling_gap；不据此证明连续/所有瞬态。
17项保护、320项历史控制、8项安装pins及216项不可变保持，旧诊断保持，当前无待
处理request/claim，原generation未变。收尾第一次worker集合检查遗漏了最新关闭
封存中的前轮Full请求，原失败保留；按旧清单与最新封存并集分类并核对其摘要后确认
没有新增worker。后续工具必须单独冻结完整启动前worker集合，避免历史计数口径混用。

新增真实调用/Full/worker均0，累计仍4/13调用、显式Full已用1次。Unity保持开启；
没有产品编辑或新现场尝试。用户不记得心跳停顿期间的操作，原因记为未知。下一片
建议先补Unity端update/前置检查/Capture及journal阶段耗时诊断，保持五秒/锁存/拒绝；
不能以后台线程续心跳代替import callback连续证明。本片以首因取证STOP收口。
