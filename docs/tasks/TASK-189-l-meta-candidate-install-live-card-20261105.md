# TASK-189 L：meta 补齐候选安装与有界现场验收卡

日期：2026-11-05。状态：`LOCAL_PREPARATION / LIVE_NOT_AUTHORIZED`。

用户已授权补齐唯一脚本 meta 并验证新候选；该本地阶段已通过。当前“继续”用于完成可审阅的后续执行卡和本地工具准备，不执行真实安装、启动、恢复、Full 或查询。此前 K / pathfix B / E 的 STOP 均保留，未用额度不构成续跑授权。

## 候选与范围

唯一新候选为 `task189-recovery-meta-20261105`。package155项、runtime244项（另有manifest），正式离线重建及14次生成SDK/8次fake-pipe控制通过。相对旧154项package清单只新增 `UnityResDBExternalQueryRunner.cs.meta`，GUID沿用已封存值；不改变脚本行为。正式重建后5个产品DLL摘要不同，必须按新runtime清单校验，不复用旧DLL摘要；旧已安装runtime与新候选的身份分开绑定。

本地准备仅适配一次性采证/安装工具及生成fixture验证，不修改产品源码、默认profile或消费者配置。冻结本卡、候选closure、meta修复证据、旧STOP、实际工具和全部依赖摘要。旧154项package常量、旧ReleaseId、旧generation、旧进程或旧phase gate不能用于新操作。额外meta不作为通配排除。

## 本地工具准入

1. 安装wrapper接受显式preflight、authorization、candidate、proposal、output和baseline路径；只允许新候选、155项package、244项runtime以及新卡摘要。绑定wrapper/verifier摘要，备份先于写入，不覆盖旧runtime/输出/备份；缺失、额外、重解析输入和候选身份不符均拒绝。
2. 关闭状态预检保留17项保护、320项历史控制、8项旧安装绑定、216项原不可变对象。此前唯一Full导致的active/index ack更新仅接受封存收尾摘要；新增12th worker及其终态、恢复历史、新代和已应用凭据逐项对照旧收尾。正常关闭的session/owner状态按当前产品源码核定，不能靠猜测接受任意状态。新增旧epoch gap须严格归属并封存，不能算新epoch通过。
3. 生成fixture覆盖真实预检路径、候选/文件数/额外文件/漂移/待处理控制拒绝，以及安装关键调用的绑定。明确完整流程与局部helper证据边界；不以语法或helper PASS代替真实安装验收。
4. 协议配置准备绑定新driver、admit、observer、`committed_inventory.py`、sampling policy、恢复采集/门槛、publication watcher、supervisor、worker inventory及继承的I读取/parser依赖。模板与封存数据库逐字段比对；缺失或改变helper pin拒绝。仅准备配置，不生成阶段gate、不连接MCP。现场恢复前另做当前session/owner/进程/epoch准入。

## 待授权新现场范围

一次备份安装、最多一次用户正常关闭及一次重开目标Unity、一次显式恢复、一次用户人工Full、一个stdio连接固定四次工具调用。当前若仍关闭可直接核验，无需多关一次。不得自动恢复/自动Full，不做探针、Pause/Resume、UI Query或注册AI验收，不重试、不重连。新片若全用，历史真实调用从6增至10，显式Full从2增至3；本片上限不借用旧I的13次额度。

授权后才读取目标当前状态。具体目标路径、GUID、进程身份及候选摘要只放忽略证据。旧收尾的generation仅是准入期望，必须重新核验，不能当作当前已确认事实。

### 备份安装与用户启动

确认精确目标Unity/Service/MCP已退出、无pending请求/claim、无活动worker。不得结束其他工程或未知连接。校验旧完整worker集合、诊断/恢复历史/所有generation不可变对象、绑定/scope/profile/注册/输入及当前Base；任何未分类变化停止。备份原包/runtime指针、launcher、锁文件、用户配置、输入、动态关闭记录、原Base、诊断与恢复回执，并逐项验证备份摘要。

先校验新候选155项package和244项runtime，再执行候选内正式runtime installer，并更新该组件package指向。仅允许新runtime及ownership/active-runtime/launcher/package pointer变化；不改Base、scope/profile、注册、输入、旧runtime或旧诊断。锁文件只允许用户重开后正常包解析变化，须分类记录。安装后逐项保全验证。

就绪只读观察器后，请用户用指定Unity版本打开原工程，确认无编译错误、ResDB Ready、Formal Base、五工具Validate。人工等待每段最多1200秒，超时停止等待，不自动关闭Unity。观察器首次见到online/gap则明确启动前段未覆盖；不声称完整启动连续性。恢复前gap可作为严格绑定当前epoch的恢复起点；坏JSON、权限错误、身份漂移、未知worker/代变化不允许忽略。

### 一次恢复与一次Full

重新核对空闲Service、空控制槽、精确Editor/Service PID/start/path及当前epoch，启动恢复采集器并绑定arm，再请用户点击一次 Re-establish Observation。产品恢复期限30秒，采证读取宽限最多5秒，仅用于落盘可见性；完整request/grant/editor-attempt/editor-result/result/旧producer/previous ack链均按原文核验。终态必须 `baseline_required / observation_reestablished_full_required`，producer/queue均新建，进程身份不变，不自动Full、不沿用旧applied。

新epoch自创建起适用五秒失效与新gap/诊断首停；online且心跳推进至少10秒后才进行phase1准入。前两次查询通过后，另请用户设stop budget=120秒，仅提交一次Full；观察最多180秒，不擅自取消或kill worker。仅允许由此命令绑定的一个新worker；核对完整发布链、同epoch applied、输入/coverage及数据库语义后才能执行后两次查询。

| 次序 | 固定调用 | 期望 |
| --- | --- | --- |
| 1 | resdb_status({}) | 原Base可读，新epoch为baseline_required，不声明fresh |
| 2 | 原Material res_get_base(require_fresh=false) | 完整Base与封存匹配，baseline_required |
| 3 | Full后 resdb_status({}) | 新代、正确覆盖、同epoch applied、fresh/caught_up |
| 4 | 原Animation res_get_base(require_fresh=true) | 新代完整Base匹配、fresh/caught_up |

stdio初始化/catalog各一次，四调用各30秒、工具累计120秒；保存完整响应与原始stdio，逐字段比较，动态generation/build_epoch/expected_hash/水位按独立准入关系核对。第四次后仅只读观察30秒，不追加查询，正常结束自有连接和采证进程，Unity保持开启。

## 首异常与交付

任一工具、样本、身份、配置、文件、原文链或预算异常先保存证据再停止；不在本轮改候选或工具后继续，不补读失败样本，不补造连续性。已有worker只做必要只读收尾，保留失败及实际终态，不擅自终止。候选安装失败保留备份和实际状态，不自动回滚journal/active-generation或删除新runtime。

通过仅表示本次安装、显式恢复及Full后freshness的窄范围门槛。文件/进程快照不能覆盖所有瞬态行为；本地fixture或生成bridge PASS不能替代Unity、真实freshness、独立审核、自动维护、全工程规模、性能、长期稳定或正式发布。

本卡及本地准备完成后才请求新的现场授权；确认应明确本次新候选及一次恢复/Full/四调用，不是继续旧STOP。
