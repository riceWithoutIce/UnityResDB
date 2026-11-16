# TASK-189 I：producer 诊断候选分发与下一次有界现场卡

日期：2026-11-04。状态：`LOCAL_CANDIDATE_PASS / INSTALLED / LIVE_STARTUP_STOP`。

承接 H 片 producer 阶段诊断实现及隔离验证收口。I 片只准备新的不可变开发候选、
离线分发核对和下一次现场采证工具；不自动安装、不启动真实 Unity/Service/MCP，
不提交 Full，不续跑 G 的 STOP。

## 固定产品与证据边界

候选必须绑定 H 片四个产品源及 meta、现有正式 Service 源和 H 的精确源码快照。候选
应包含 producer diagnostic 文件能力、诊断 schema、现有 Service v2 诊断和既有包/runtime
完整内容；不得混入 Harness、测试源码或未绑定的工作区文件。离线控制只使用本仓库
fixture、显式 fake pipe 和本地已缓存依赖，真实消费者访问数为零。

H 的隔离结果保持独立：95 项 producer 检查、31 项观察回归、88 项 Service 诊断回归、
18 项 Heartbeat 分支控制、Unity 实际引用静态编译和正式配置构建均不改写为现场结论。

## 本地准备门槛

1. 冻结候选输入、dirty/仓库快照、H 四源及 meta 精确摘要；候选发布和 runtime/package
   manifest 逐项校验，必须无 Harness，ownership、路径安全和可回退安装指针完整。
2. 使用本地离线依赖完成 publisher，硬上限600秒；另用独立生成控制完成14次 SDK调用和
   8次显式 fake-pipe 控制，硬上限90秒。首异常停止，不重试；所有失败原文保留。
3. 工具离线验证须覆盖：历史 producer/Service 诊断保留、新 epoch 诊断识别、错误 JSON、
   首条同 epoch 不覆盖、完整启动前 worker request 集合及新增/修改/删除分类、精确
   ownership 拒绝额外文件。工具不能硬编码旧 release、路径、epoch 或把 fixture 当现场。
4. 形成独立 candidate conclusion、manifest、pins、工具结果和现场提案。现场提案须
   先得到用户对新增外部影响的确认后才可执行。

## 待确认现场范围（建议，不在本片自动执行）

若用户确认，沿用 G 尚未消耗的窄范围：一次候选备份安装、一次用户正常重开目标 Unity；
新尝试最多4次工具调用（累计最多8/13）、显式 Full最多1次（累计最多2），不自动 Full、
不重连、不重试、不清 gap、不做 UI Query/Pause/Resume。启动前重新核对目标 PID/start/path
已退出、request/claim 为空、scope/profile/输入/旧 generation/保护文件和最新 closing epoch。

人工准备不占启动预算：先建立只读等待器和就绪标记，再请用户正常重开；人工等待最多
1200秒。见到新 producer epoch 才开始90秒启动采样，若首次已 observing 如实记录前段未覆盖。
新 epoch 观察连续推进10秒后，单次 stdio 连接固定执行：

1. `resdb_status({})`。
2. 原 Material 的 `res_get_base`，`require_fresh=false`，核对原 Base 和 baseline_required。
3. 用户设置 stop budget=120秒，仅提交一次 Full 后，`resdb_status({})`。
4. 原 Animation 的 `res_get_base`，`require_fresh=true`，核对新代及 fresh/caught_up。

initialize/catalog 各一次，每次工具调用30秒、查询段合计120秒，人工等待另计。Full发布链
观察最多90秒，不授权自动取消或杀worker；尚在运行如实报告。只有发布链、同 epoch applied、
覆盖和原文核对均通过且无新诊断，才放行第3、4调用。第4调用后只观察文件30秒，正常停止
自有连接和观察器，Unity 保持开启。此卡结束不自动进入 D 自动维护或另一次 AI 验收。

新 producer diagnostic 或 Service gap diagnostic、超出既有 sampling gap 规则、身份漂移或
意外 worker/代推进均为首异常，立即停止并保留原文。合法的单次原子替换读取缺失仅按既有
有界采样规则记证据缺口；坏 JSON、权限错误或诊断文件缺失不当作可忽略竞态。不重试同次
读取、不补造连续性；完整启动前worker集合只作精确起点，新增请求须绑定本次唯一Full。

本卡不授权恢复 G，不放宽五秒阈值或 freshness 语义。现场成功也只代表本次有界启动和一次
Full 后观察，不代表长期稳定、整工程规模、性能或正式发布验收。

## 交付

本地完成后更新本卡、`docs/PROJECT_STATUS.md` 和 `docs/ROADMAP.md` 的状态增量，记录
候选/工具证据路径；具体 release、epoch、PID、资源和 dirty 细节只存忽略证据。未获得
现场确认前，最终状态保持 `LIVE_NOT_AUTHORIZED`。

该状态约束适用于授权前准备；用户后续授权及现场结果见文末增量，原提案和授权时卡片摘要独立封存，不回填原证据。

## 本地准备结果

新候选通过既有离线 Publish/Verify-Distribution：package 152文件、runtime 244清单项，
无Harness。734项包输入、1158项仓库基线无非授权漂移；与上一候选相比9项输入变化均属
H范围，实际分发只变化5个Editor产品文件（含新增helper及meta）。H精确源码/编译输入
和候选包逐项绑定，正式Service诊断源码保持，runtime按正式配置完整重建。

实际候选14次生成SDK及8次显式fake-pipe控制通过。初次MCP适配脚本路径错误发生在
run分配和进程启动前，0调用；日志保留，修复后新RunId通过。打包采用独立375字节本地
范围卡；版本化I初稿亦在仓库baseline中，随后仅在已允许文档中增量修订，原卡不回填。

采证工具离线通过14组observer、9组发布/监督、7组worker集合、6组精确ownership，
以及四调用driver的7组fake-stdio和4项参数负控。producer/Service新诊断均先保存原文
再STOP，历史摘要保持；worker集合单独冻结、不覆盖，compare本身不准入，新增请求仍
须绑定本次唯一Full。worker首轮fixture路径错误及修复后新尝试结果分别保留。

上述仅为离线组件准备。完整admission进程/数据库核对为继承适配源码，本片未重跑大型
完整fixture；真实baseline、当前launcher/cwd/身份pins、phase gate和安装包装还需在
获准后静默核对并生成。driver依赖的旧稳定parser也必须单独pin，不套用旧G epoch。
因此不称整条现场已就绪，不产生现场通过结论。

本地候选、工具及主任务摘要复核通过，具体证据在忽略的本地收口与现场提案中。消费者
访问/安装、Unity启动、真实MCP及Full均0；G的STOP保持。下一步仅对新增的一次安装及
新的有界现场尝试请求确认；未确认前不继续现场。

## 授权后的安装与现场停止增量

用户已明确授权一次备份安装、一次正常重开、最多四调用和一次人工Full，首异常停止。
正常退出核对后32项备份、353项保全及runtime精确清单通过，新候选已安装；原Base、
scope/profile和注册保持。观察器在请求用户重开前就绪，完整启动前worker集合独立冻结。

新启动观察到starting→observing，但在10秒推进窗口完成前新Service gap导致STOP。
Service记录序号未推进超过五秒，触发前仍约214ms采样；稍后producer首次诊断记录
本组件update入口间隔超过五秒，上次/本次心跳Tick仅个位至十余毫秒，各阶段均完成。
晚到producer诊断在停止后另行只读封存，不回填原observer连续性。证据将停顿缩小到
update回调未被及时执行，具体编辑器工作或调度来源仍未知，不认定根因修复。

本次未启动admission/driver，新增工具调用、Full、worker均0，累计仍四调用/一次显式
Full。停止后17项保护、320历史控制、8安装pins、216不可变文件、旧诊断及原代保持；
完整worker集合无漂移，无待处理请求。正常包解析仅更新本组件packages-lock候选路径。
自有观察器/监督器已退出，Unity保持开启；本次结束，不续跑或重试。保留本地收口脚本
路径/编码错误与修正记录，原文及正式最终报告分开。下一步先对齐update暂停的观察契约，
不放宽阈值、不清gap、不以Ready或本次采证替代freshness通过。
