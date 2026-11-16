# TASK-189 K：显式恢复候选分发与有界现场提案

日期：2026-11-04。状态：`LOCAL_CANDIDATE_PASS / LIVE_NOT_AUTHORIZED`。

承接[J本地实施](TASK-189-j-observation-recovery-execution-card-20261104.md)。本片已授权的
范围是新候选、离线校验与可审阅的现场执行卡；不访问消费者、不安装、不启动真实
Unity/Service/MCP，不提交真实恢复或Full。I的STOP及历史调用计数不变，不续跑旧尝试。

## 本地交付门槛

1. 先保存本版本化卡，再冻结仓库文件/dirty、J最终快照及所有package输入。新release
   不覆盖旧候选；publisher只接ReleaseId和Offline，不接消费者路径，硬预算600秒。
2. 42个已缓存离线包逐项copy/hash；精确核对package和runtime清单、长度、摘要、无额外
   文件及无Harness。所有Editor源必须入包，安装脚本按源映射绑定，Service正式重建。
3. J最终产品源码与J的483项构建输入、67源静态编译证据及候选逐项绑定；与I候选相比
   的输入变化只允许J冻结快照中的产品/验证直接依赖，不扩产品修改。
4. 实际新候选完成14次生成SDK/8次显式fake-pipe控制，硬预算90秒；不访问真实pipe或
   工程。保留原文、工具摘要及输入保全，J的119项恢复/31项观察控制不重复包装为现场。
5. 汇总candidate/closure/conclusion，文档只增量修改本卡、PROJECT_STATUS和ROADMAP。
   任何失败保留独立STOP；范围内工具修复另用新RunId，不回填旧结果。

## 待授权现场范围

以下为新范围提案，当前不执行。一次备份安装、一次用户正常关闭/重开目标Unity，最多
一次显式恢复、一次人工Full、一个stdio连接四次工具调用；不自动恢复、不自动Full、
不重试或重连，不做探针、Pause/Resume、UI Query或注册AI验收。不使用I剩余预算续跑。
本次若四调用全用，历史累计为8次；若一次Full完成，历史累计显式Full为2次。旧阶段
13次历史上限不替代本卡的新授权，也不自动授权尚未使用的额度。

### 安装与启动

授权后才重新读取目标当前状态，冻结保护文件、输入、完整worker集合、原代/不可变
对象和旧诊断，校验scope/profile/注册/所有权及无pending控制。请用户正常关闭该工程；
确认精确PID/start/path已退出，旧MCP连接安全结束后，备份并安装此唯一候选。不得杀
用户的其他工程或未知进程；包指针/runtime ownership/manifest逐项核对，原代不改。

安装后先让只读观察器就绪，再请用户正常重开。用户确认无编译错误、Ready、Formal Base
及五工具Validate。人工等待每段最多1200秒，超时只停止等待，不自动关闭Unity。观察器
从新producer可见开始采样；首次已online则如实标记前段未覆盖，不声称完整启动通过。

恢复前允许当前启动epoch已锁存gap，目的正是验证显式恢复；它只能作为严格绑定当前
epoch的恢复起点，不得忽略坏JSON/权限/身份漂移、意外worker或代变化。旧诊断原文
先封存；人工准备期间的新gap也封存并标为恢复前状态，不能被算作新epoch通过。

### 恢复与Full门槛

1. Service空闲、控制槽空、精确Editor/Service身份及当前epoch重新核对后，建立只读
   恢复观察器，请用户仅点击一次Index页的Re-establish Observation并确认。服务Ready
   不代表观察有效；本次只允许这一个请求，不写控制文件模拟用户操作。
2. 按产品30秒恢复期限核对request/claim/immutable history/ack和owner，采证宽限最多
   5秒仅用于落盘读取，不能放宽产品期限。终态必须为baseline_required，reason为
   observation_reestablished_full_required，新producer/queue均不同于旧值，Editor/Service
   进程身份不变。旧epoch原文保持，固定槽的移除/ack替换必须与immutable history一致。
3. 新epoch自创建起即适用原五秒失效，任何新gap/producer诊断即STOP。新epoch在线且
   持续推进10秒后才准入工具调用。未Full前只允许baseline_required，不能沿用旧fresh；
   不得因恢复而出现worker或代推进。
4. stdio初始化/catalog各一次，同一连接先执行下方1、2调用。通过后才请用户设置
   stop budget=120秒，单独提交一次Full。观察Full最多180秒，不擅自取消/kill。
   只准一个由本次命令绑定的worker；未知新增、自动Full或额外提交立即STOP。
5. 发布链、同新epoch的applied、输入/覆盖和数据库内容核对全部通过后，才执行3、4
   调用。Full不得继承旧epoch applied。任何新gap、身份/配置漂移、采证超出既有缺口
   规则、原文不一致均为首异常；不重读同次失败样本，不补造连续性。

### 固定四调用

| 次序 | 工具及参数 | 期望 |
| --- | --- | --- |
| 1 | resdb_status({}) | 原Base可读；新epoch仍需基线，不声明fresh |
| 2 | 原Material的res_get_base，require_fresh=false | 与封存旧代完整Base一致；baseline_required |
| 3 | 人工Full发布后的resdb_status({}) | 新代、正确覆盖、同epoch已应用及caught_up |
| 4 | 原Animation的res_get_base，require_fresh=true | 新代完整Base匹配、fresh且caught_up |

每调用30秒、查询累计120秒；人工等待/Full观察不计入查询预算。完整JSON和原始stdio
必须保存，不能只比数量或部分字段；动态身份/代/水位按本次封存关系严格核对。第4调用
后仅只读观察30秒，正常结束自有连接/观察器，Unity保持开启。不追加status或补调用。

### 保全、停止与证据分类

scope/profile、binding、注册、资源输入、原代所有不可变对象、旧控制和旧诊断保持；
允许变化仅为已安装的包/runtime指针及ownership、组件正常包解析记录、精确归属的新
会话状态、一个恢复协议历史/新epoch，以及唯一Full的worker/发布/应用凭据和新代。
安装前后、恢复前后和Full前后分别留快照；保护集合新增/修改/删除逐项分类，不将所有
控制目录笼统排除。进程身份在重开前后不同属预期，恢复/Full期间必须精确保持。

首异常保存完整原文后停止，不自动恢复、清gap或再次Full，不主动重连。若已有worker
尚在运行，只报告实际状态并持续必要只读收尾，不擅自终止。不得在本轮内修改候选后
续跑。最终只能报告本次窄范围恢复/Full后freshness结果；不能代表自动维护、长期稳定、
全工程规模、性能或正式发布。具体消费者、GUID、进程、release和摘要仅存忽略证据。

授权后还需在任何外部变更前生成并离线验证恢复阶段gate/四调用driver与安装pins，
绑定本卡摘要；失败不得推进现场。现有I工具不能原样套用其启动即gap首停逻辑。

## 本地准备结果

离线publisher及Verify-Distribution通过：154个package文件、244个runtime清单项
（另有manifest本身），无Harness。737项包输入、1164项仓库基线保持，允许文档增量
单独记录。相对I候选11项输入变化精确属于J快照，实际入包的5项Editor变化均逐字节
绑定；正式Service重建包含恢复request/result schema和既有v2 gap诊断。

J最终快照、483项构建输入、67源静态编译输入与候选关系核对通过。实际新候选14次
生成SDK/8次fake-pipe控制通过，未新增产品修改或重跑J隔离worker。版本化本卡初稿
在publisher前即保存并冻结；当前结果增量另存摘要，不替换原冻结卡。

本片证据仅为本地分发和生成bridge控制，非独立审核或现场恢复验收。无消费者访问、
安装、Unity启动、真实MCP/恢复/Full。当前未读取真实进程状态；上次现场STOP及其局限
保持。下一步仅为本卡现场范围请求授权；工具适配与当次目标pins仍须在外部变更前完成。
