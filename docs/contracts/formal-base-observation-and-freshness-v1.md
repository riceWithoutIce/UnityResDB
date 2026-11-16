# 正式 Base：观察、发布确认与 freshness v1

日期：2026-11-03。B设计状态：`B_CONTRACT_PREPARED`。
[C执行卡](../tasks/TASK-189-c-maintenance-execution-card-20261103.md)已完成核心产品接线及所记录的
生成控制，状态为C_CORE_GENERATED_PASS。本文是实施依据；生成控制的实际范围以执行卡为准，
不代表完整Service循环、真实Unity捕获、安装或现场维护已经验收。

## 1. 证据职责

|证据|负责证明|不能证明|
|---|---|---|
|不可变 Base coverage|声明类型/范围内的完整候选及 expected/complete 集|生产者在线、回调连续或当前已追平|
|观察队列|同一绑定和观察 epoch 内，已持久提交的回调及其顺序|所有外部文件系统写入均已被 Unity 导入|
|发布应用凭据|指定完整 generation 覆盖了指定观察 fence，输入与发布身份经验证|比该 fence 更新的事件已应用|
|查询实时证明|本次选定 generation 与前后稳定的在线观察/应用状态相符|响应送达后仍无修改，或整工程原子文件系统快照|

fresh 的含义固定为 **相对于 Unity 已持久观察回调的追平**，basis 为
`unity_import_callbacks`。磁盘写入尚未形成回调时可能不被此证明察觉；fresh 不是
文件系统即时一致性、AssetDatabase 全语义一致性或所有范围外依赖已解析。
类型仍为 Material / Animation，事实、诊断、延期及范围外 unresolved 语义保持。

保留 SQLite 原生 user_version=5、正式 Base 自有 schema_version=1、现有 Base
payload/coverage/active/manifest 格式。coverage.watermark_state 仍为 `not_observed`，
新证明独立存储、独立版本化，不能原地修改已发布库或把存储 coverage 当在线水位。

## 2. 观察身份与生产者连续性

新建正式专用 `Library/ResDB/control/formal-base-observation-v1/`，不消费、确认、
清空或迁移旧 import-queue-v2。保留旧文件作为历史数据，不维持双写/双消费后端。
C 接线时 Formal Base capture 显式切到新队列；旧 schema 不能隐式映射成新 schema。

每份正式记录绑定 project_id、instance_id、config_hash 和 queue_epoch（UUID v4）。
生产者另绑定 editor_session_id、Editor PID/启动时间及 producer_epoch（UUID v4）。
producer_epoch 在 capture 重新挂接、domain reload、Editor 重启或连续性中断后更新。
同一个 PID、同一个配置或相同路径都不足以沿用旧 epoch。序号仅在该 queue_epoch 内比较，
使用非负 JSON safe integer；新 epoch 的0不能与旧 epoch 的已应用序号相等比较。

新增严格 canonical JSON schema，分别使用以下名字，不借用旧 v2/v3 outcome：

|schema|必要绑定及内容|
|---|---|
|resdb-formal-base-producer-v1|上述绑定、生产者身份、heartbeat_sequence、state、updated_utc、head_sequence、continuity_revision|
|resdb-formal-base-observation-v1|上述绑定、sequence、imported/deleted/moved；移动保留 from/to|
|resdb-formal-base-head-v1|上述绑定、high_watermark、chain_sha256、continuity_revision|
|resdb-formal-base-fence-v1|上述绑定、job_id、parent_generation（首次可null）、high_watermark、chain_sha256、producer快照摘要|
|resdb-formal-base-prepared-v1|fence摘要、job/build_epoch、successor_generation、输入manifest/封存摘要、完整候选coverage/逻辑内容/数据库摘要|
|resdb-formal-base-applied-v1|prepared摘要、parent/successor generation、已验证active/manifest/database摘要、确认到的水位及链摘要|

输入封存摘要包含声明范围、manifest descriptor/scope、选定源的路径/GUID/source_hash/
meta_hash；保留可复核原记录。不能只保存 length/mtime 或用 summary 代替源/.meta 身份。
严格拒绝未知/重复字段、错误 schema、绑定不符、序号倒退、同序号不同内容、断链和越界。
延用4096路径/256KiB单观察、100000序号上限；心跳/控制单文件上限64KiB。
达到上限不静默丢记录、不自动删旧队列：进入 unavailable，等待显式恢复。

producer state 为 `starting / observing / gap / closing`。只有 capture 已挂接、队列校验
成功且未发生捕获失败时，才能写 observing。C实施常量定为1秒心跳、5秒有效期。
启动时先持久写starting；该阶段的真实回调仍按同epoch/队列/链提交，不能丢弃，也不能
据此提供在线证明、取Full fence或自动刷新。首次Editor心跳建立启动计时锚点，随后
同epoch心跳间隔不超过5秒才进入observing；启动期迟到的心跳只重新建立锚点，不把
尚未建立的运行期有效期判为过期。回调提交不替代这两个心跳。显式捕获错误仍锁存gap。
Service在starting阶段持续校验队列与序号，返回producer_unavailable，不建立在线租期；
进入observing后，原有5秒生产者/Service连续性检查及同epoch gap锁存规则保持。
Service 首次见到心跳时先核对进程启动身份，并需随后观察到同 epoch 的递增心跳才能
建立在线有效期；使用本地单调计时，不因重复读取同一文件、mtime或墙钟回拨续期。
普通心跳续期不增加 continuity_revision；epoch/连续性状态改变才增加该修订。

捕获错误须锁存 gap。若写 gap 也失败，停止 observing 心跳，使有效期自然失效。
捕获后通知失败不否定已持久观察；周期调度仍能读到它。未持久化的观察不能报告已录入。
生产者缺失、进程不符、重载、过期、关闭、损坏、锁超时、溢出均不能解释为“没有变化”。
现有 editor-session-v1 继续只负责生命周期；它不是本契约的 capture 心跳。

队列锁内先持久写观察，再提交 head，链摘要覆盖前序链和canonical观察字节。
head必须与生产者身份、epoch及continuity_revision一致；任何不完整/孤立提交按 unavailable
处理，不在查询中修复。队列与发布确认遵循相同绑定，锁顺序统一由 C 实现卡明确并验证。

### 2.1 AI 单次资源修改窗口（TASK-302，本地候选）

普通心跳仍为 1 秒、有效期仍为 5 秒。显式 arm 可为当前在线同进程生产者的一个
现有 `.mat`/`.anim` 资源声明最长 30 秒窗口，同时绑定 GUID、路径、类型、完整身份和
单调/UTC 期限，不自动续租。窗口仅覆盖一次目标修改回调；新鲜回调也消费窗口。
删除、移动、其他资源混批、身份/GUID不符、超时及重复使用均不能借窗口越过 fence。

Service 仅在普通租期尚健康时提前准入窗口；等待期间不提供 fresh。已准入窗口消费后，
必须核对固定 arm 身份、进程、时钟、terminal 序号及紧接 arm head 的唯一目标观察，
才能一次性续接该有界间隔。没有提前准入、已锁存 gap 或过期窗口不能自动恢复。
正常迟到的 Editor Tick 仍进入 gap；窗口不是一般运行期长暂停或 Full 的豁免。

窗口由队列 epoch 管理，保留引用到的 observation sequence。追加在队列锁内校验 GUID，
先把 token 置为 failed 预留，再写 observation/head/producer，最后置 consumed；这不是
跨文件原子事务，任何部分提交都必须 fail closed。正常关闭、gap 或过期终结 open，
崩溃遗留归旧 epoch 保留、固定期限失效，不能跨新 epoch 复用。公共 freshness schema
保持不变；候选未安装和现场验收之前，本节仅表示本地实现契约与离线证据边界。

## 3. 基线与合并完整刷新

新观察 epoch 初始为 baseline_required，即使head=0、没有pending、已有完整旧Base。
先启用 capture，再取 fence H，再做一次显式 Full：重新枚举声明范围、校验源/.meta 和
完整候选集，按 A 已验证的正式路径构建。成功应用凭据必须绑定同一 epoch 的基线。
因此0水位只有在该基线成功发布确认后才有意义，空目录或新建head不能建立 fresh。

离线、重载、缺口、绑定变更后的恢复同样需要显式 Full 基线；本片不定义静默自动补查。
恢复创建新epoch，保留旧证据。除显式domain/Editor重载后再Full建基线，J片增加同进程
显式恢复观察入口（本地验证范围，真实交互待单独验收）；捕获停用再启用也建立新epoch。
单独再次点击Full不会清除已锁存gap。旧 generation 在 require_fresh=false 时仍按原读取规则可用。
绑定变更时仍必须通过原身份准入，不能跨config借用旧Base。

基线存在且capture连续时，单个Service可合并多个pending观察，执行声明小范围的完整
候选替换；不是按变化量运行的delta算法。只确认构建前fence H：构建期间H之后的新观察
全部保留，哪怕候选恰好已经读到了对应新内容，也不能顺带确认。不得以构建完成时的head
替代已封存fence。epoch/连续性变化时不得生成当前epoch的应用确认。

同时最多一个worker，parser并发1；沿用资源/字节预算、取消、显式任务及所有权规则。
普通可恢复失败保持pending及旧代，停止本轮自动重试，等待显式刷新或明确的新观察；
持续不合法输入不能形成无界重建循环。query只读，不启动扫描、构建、确认或修复。

### 3.1 显式恢复观察的控制边界（J增量）

用户在Index页显式确认Re-establish Observation。该操作不触发Full或查询，不改变
项目/实例/config、scope/profile或不可变Base；完成仅表示新观察在线，仍需用户Full。
服务Ready、producer的observing以及最后一次恢复成功都不是本次查询的fresh证明。

恢复使用external-v1固定observation-recovery request/claim/ack槽和独立协调锁；原请求、
grant、Editor attempt/result、终态和原producer副本保存在正式journal的recovery/命令UUID
目录。JSON均canonical、严格字段及原绑定；schema前缀为
`resdb-formal-observation-recovery-`，类别为request/grant/attempt/editor-result/result，均以-v1结尾。
请求绑定预期旧producer/queue/session及Editor PID/start，grant绑定请求摘要和Service
launch/PID/精确启动ticks；ticks按Int64校验，不套用观察水位的JSON safe integer上限。

Service在没有pending任务、活动worker及其他待认领控制时，串行准入并授权；授权期间
暂停命令领取、自动维护和worker启动，继续lease心跳。Editor主线程在capture Sync及
协调锁内核对活跃grant、进程owner和旧epoch，先持久消费标记再新建epoch。保留失败
entry占位；切换中断或结果写失败不能由普通Tick/后续Poll再次创建epoch。新epoch沿用
starting握手和真实回调提交，Service确认在线baseline_required才完成恢复。

恢复窗口30秒，Service使用单调计时封顶，跨进程deadline同时校验；请求UTC回拨不续期。
合法协调锁共享冲突单次等待最多250ms：Service保持调度屏障，Editor暂不提交；权限、
损坏和其他IO错误仍失败关闭。Service启动在任何发布恢复之前，先在同一锁内终结前任
grant；拿不到锁不越过屏障，最多等待30秒。超时与Editor commit通过同一锁串行化。
锁顺序为Editor capture Sync→协调锁→journal锁；Service协调锁→observation sync→
journal锁；query不获取协调锁。终态/ack尾部恢复只复用同一不可变结果，不重新执行切换。
同项目/实例的旧config回执只作严格校验后的历史显示，不参与当前请求/授权；覆盖前
封存旧ack。异主、坏schema或不一致回执拒绝覆盖，不能当作可自动清理的历史。

终态为rejected、failed或baseline_required；新epoch字段成对出现。baseline_required只
代表观察已重新建立，旧applied不得复制到新epoch。过时/重复请求不能再次切换；恢复
期间再次gap、退出或失配则失败，不自动重试、换epoch或Full。用户新显式操作是另一请求。

## 4. 发布、应用确认及崩溃恢复

顺序必须为：

1. 持久 fence/intent，绑定parent、指定successor、源/.meta封存和manifest。
2. 完整构建并验证candidate；在active切换前持久 prepared，记录实际待发布数据库及
   逻辑内容摘要。publisher复制后的数据库必须与该凭据匹配，不能只信worker成功字样。
3. 沿原publisher发布并原子切换active；重新验证实际active、manifest、正式库、完整
   coverage、build_epoch、源身份和prepared对应关系。
4. 在单Service发布所有权下核对active未被另一发布替换，队列锁内验证原fence链、epoch、
   连续性和head未倒退；持久应用凭据，最后原子推进应用指针至H。head>H允许，仍为pending。

应用凭据与指针都是独立控制文件，不修改Base。凭据逐代不可变，应用指针可由旧值原子替换。
原观察、fence、prepared、应用凭据在本期不删除、不压缩；不以删除队列表示已处理。
查询只有验证完整应用指针及其凭据后才可使用applied水位。应用前先失败，不得预确认。

|中断窗口|恢复结果|
|---|---|
|观察已写、head未提交|连续性不可用；保留证据，显式恢复，不报fresh|
|构建/校验/取消失败，active未切换|保留旧代、pending；不写应用凭据|
|prepared已写，active仍为parent|无成功证明；不得确认或把intent当成功|
|active已切换，终态或应用凭据未写|只读验证successor及prepared/输入/队列全链；一致时补凭据，不重解析、不重发布|
|凭据已写、应用指针未换|验证同一凭据后幂等推进；不能重新发布|
|应用指针已换，Service随后退出|验证凭据链并重建在线观察有效期；不能凭磁盘旧心跳立即fresh|
|active既非parent也非指定successor，或凭据/摘要不符|unavailable，保留现场；不自动回滚或重发布|
|producer/queue epoch改变或发生gap|旧代可读；旧凭据不能确认新epoch，需显式新基线|

补凭据只允许身份一致、**已经发布**的正式完整候选，不延伸为未完成任务的自动续跑。
若active已切换但随后确认失败，应如实报告“已发布、未确认”，不能报告未发布或回滚。
旧 v2/v3 meta coverage outcome、只看到generation字符串、或空queue均不足以恢复。

## 5. 查询证明与放行谓词

查询在已有有界队列/单查询worker中执行，不等待重建。顺序为：观察快照A → 打开并持有
generation G → 物化结果 → 观察快照B → 在原预算内组装/编码响应。
A/B同时读取active与应用凭据、生产者/队列状态；单次快照也须读前后校验修订以避免撕裂。

require_fresh=true 成功当且仅当以下条件全部成立：

- G已按原规则验证为声明范围完整Base，active在A/B均为G。
- 生产者在A/B均observing且有效；进程启动身份、session、producer_epoch、queue_epoch和
  continuity_revision一致，无gap、损坏或溢出；B心跳序号可递增，不要求普通心跳字节相等。
- 同epoch的显式Full基线及完整应用凭据有效，applied_generation=G。
- A/B的head水位、链摘要和应用凭据身份保持，observed=applied=H；无构建后未确认观察。
- 捕获/epoch/应用/active变化不允许ABA掩盖；发布代UUID不重用，状态修订单调，
  最后状态检查时在线有效期仍成立。

最终检查点之后发生的新变化属于下一次观察；不能承诺网络发送期间或未来仍fresh。
若状态在组装期间变化，本请求不重试、不重新打开另一代；fresh请求返回
`freshness_required`。cursor绑定的generation已变化仍返回既有 `generation_changed`，
坏cursor仍为 `invalid_cursor`；准入、身份、预算及数据错误优先保留各自准确错误。

require_fresh=false 可以返回持有的旧完整G，附 pending/unavailable/not_observed，不能
为使证明成功而混入另一个generation。无发布库仍可返回status的available=false；该请求
若require_fresh=true则拒绝。fresh不是另一个资源Complete状态，也不创建增强任务。

分页每一页独立证明；沿用现有查询条件、顺序、generation cursor规则及上限。
同代两页之间出现pending时，第二页fresh请求拒绝；非fresh页仍可读。上一页证明不传递
到下一页，也不把多个页面合并成一个原子读取。

## 6. 新协议和兼容边界

新增 `resdb-query-ipc-request-v4` / `resdb-query-ipc-response-v4`，统一承载现有五操作
status/get_base/search_base/base_dependencies/base_references。请求外层字段与现正式
请求一致：schema、request_id、project_id、instance_id、config_hash、operation、
require_fresh、requests；每操作的requests结构和严格限制沿用v2/v3，不新增模糊可选字段。

成功外层仍为schema/request_id/ok/error/result；result固定为：

|字段|约束|
|---|---|
|schema|resdb-resource-base-observed-v1|
|data|原查询/状态/分页v1 payload，字段和语义完整保留|
|freshness|下述严格resdb-formal-base-freshness-v1对象|

freshness固定字段：schema、basis、state、reason、project_id、instance_id、config_hash、
selected_generation、producer_session_id、producer_epoch、queue_epoch、
observed_watermark、applied_watermark、applied_generation、applied_receipt_sha256。
除三个项目绑定字段外，身份/水位/凭据字段在无法验证时为null；selected_generation须等于
data.generation（未发布status可null）。未知或损坏时不能把null改成0，不暴露物理路径。

|state / reason|条件及字段|
|---|---|
|fresh / caught_up|完整满足谓词；所有证明身份、水位、凭据非null；G一致、两水位相等|
|pending / changes_pending|同epoch已验证应用凭据且applied<observed；身份与两水位有效|
|not_observed / not_observed|从未接新观察协议/无正式基线；证明身份、水位、凭据均null|
|unavailable / baseline_required|新epoch未建基线；保留已验证生产者/queue身份，其余证明字段null|
|unavailable / producer_unavailable、observation_gap、applied_binding_invalid、query_state_changed|无法完整证明；除selected_generation和项目绑定外的证明字段均null|

state互斥，先检查不可用/连续性，再判pending或fresh。非fresh数据读取成功不表示证明
成功；require_fresh=true不能以ok=true加state=pending降格返回。错误响应保持result=null，
`freshness_required`消息稳定，不通过错误响应泄漏未经验证的部分凭据。

v2/v3完整保留现有字节/字段契约及freshness_required固定拒绝；不偷偷添加freshness字段。
旧v1/退役操作继续明确拒绝。新客户端显式选择v4，版本不支持时准确失败，不fallback或
重连旧协议。原五个MCP工具名及参数保持；升级后的实现和Unity adapter使用v4并显示basis、
state及水位，coverage中的not_observed须标明是静态存储字段，不与实时证明混为一谈。
不能单独升级UI/bridge或仅删除dispatcher拒绝。

v4 codec、共享transport、pipe admission、dispatcher、五工具结果、Unity解码和呈现须
一起实施，严格拒绝未知字段/重复键/错误版本/不匹配的data及证明。相同输入的payload
仍受原有字节、行数、时间和分页预算约束，新增证明也计入预算。

## 7. C 的交付门槛

先在生成小范围工程实施本契约，维持128资源/单源1MiB/源总32MiB、单worker/并发1。
至少覆盖：0水位新基线、正常合并更新、H后新变化、回调失败/通知失败、重载/重启/过期、
断链/回退/溢出、构建失败/取消、active切换前后故障、补凭据幂等、错误代拒绝、A/B期间变化、
普通心跳续期、旧读者、跨页变化、严格v4及v2/v3回归、五工具/Unity adapter边界。

只有契约检查通过不能宣称freshness运行PASS。真实工程安装、重新Index、改变输入或自动
维护另需明确现场执行范围；C开发控制不能替代现场、长期运行、规模或性能验收。
