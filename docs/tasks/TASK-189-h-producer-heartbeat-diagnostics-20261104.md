# TASK-189 H：Unity producer 心跳阶段诊断执行卡

日期：2026-11-04。状态：`IMPLEMENTED / ISOLATED_VALIDATION_PASS / LIVE_NOT_RUN`。
承接[G片首因取证STOP](TASK-189-g-heartbeat-diagnostic-distribution-20261104.md)。
用户继续后已按本卡实现producer侧阶段诊断及隔离验证，未开始新的现场尝试。

## 问题及目标

G片首诊断已证明：producer心跳序号未推进超过五秒，Service当次仍近期采样，当前
capture和journal取锁没有明显耗时。其后producer自行持久化gap。用户不记得当时
交互，不能归因为后台、模态、编译或导入。Ready只代表query transport就绪。

目标是让下一次异常能区分：update回调没有到达、到达后前置检查返回或失败、Capture
同步锁等待、journal读取/校验/写入耗时。仅增加证据，保持现有五秒阈值、首次gap
锁存、启动握手和freshness拒绝语义。主线程停顿是否应被支持及如何重新建立基线，
属于后续产品恢复契约，本片不改变。

## 文件和职责范围

预计产品修改限：

- `Editor/Watch/UnityResDBFormalObservationHeartbeat.cs`：记录due Tick进入/退出、前次
  update回调和前次due Tick间隔；保留原一秒节流、配置/绑定条件和所有原return。
- `Editor/Watch/UnityResDBFormalObservationCapture.cs`：记录Sync等待及是否已有entry、
  entry失败返回和Heartbeat完成/异常；用实际已有entry的身份关联。
- `Editor/Watch/UnityResDBFormalObservationJournal.cs`：只为Heartbeat路径提供可选、
  不抛异常的阶段记录钩子，覆盖journal锁、producer读取、head验证及各次保存；默认
  无钩子行为保持。此源码亦被Service链接，不引入Unity API或改变生产序列化。
- 新的`Editor/Watch/UnityResDBFormalProducerDiagnostics.cs`及其meta：固定大小诊断
  上下文和一次异常落盘。使用现有JSON/原子文件及路径所有权机制，不新增依赖。

直接验证依赖限project-service Harness的csproj、诊断控制源、已有selector入口和
`scripts/Run-Contract-Tests.ps1`必要的结果导出；优先扩展既有诊断selector，避免
单独诊断分支或独立调度。正式构建只需编译共享journal的默认路径，测试代码仍限
验证构建。通用文档只更新本卡、PROJECT_STATUS、ROADMAP；具体路径/pins/epoch及
输出根保存在本仓库忽略证据，不写入版本化文档。

不修改Service的gap判断或已交付v2诊断，不修改IPC、DB schema、producer/head严格
字段集或已有generation。实现如需超出上述直接范围，先说明新增必要性。

## 诊断记录约束

1. 用单调时钟记耗时，UTC只供跨进程关联。区分前次update回调、前次due Tick和前次
   成功心跳写入；无法确认的值为null，不能把节流return当一次成功心跳。
2. Tick前置分支至少区分配置缺失/无效、非正式绑定、工程身份不符、capture禁用、
   绑定身份不符、异常及正常进入Capture。只记录分支标识，不保存完整配置或资源内容。
3. Capture/journal阶段包含进入/完成标记和耗时；尚未完成的阶段不填伪造的完成耗时。
   Capture.Sync等待与journal文件锁等待分开，保存producer/head前后分开。原业务异常
   仍按原路径传播或处理，诊断失败不替换原异常。
4. 用已知有效entry关联project/instance/config、producer/session/queue及进程身份；
   entry建立前无法证明身份的记录不得冒充当前epoch。跨epoch重置旧间隔和计数。
   旧entry身份不得与新配置条件拼接成同一份证明。
5. 诊断为单独的producer侧文件，schema和路径独立于Service的首gap文件。同epoch首条
   不覆盖，既有producer/head/applied内容不加字段；每条上限64KiB，内存只保留固定
   阶段槽、前次/当前上下文，不积累全量回调日志或资源列表。
6. 正常运行不增加周期磁盘日志或线程。检测到已有在线epoch的长间隔、失败或异常
   分支时才尝试一次异常记录，避免每秒记录。关闭/首次starting无在线间隔不能误报
   为运行期超时。通过finally完成诊断应在原状态判断之后，不更新原lease时钟。
7. 写入使用所有权路径及原子首次落盘。诊断目录、序列化或写入失败时保留原业务
   结果；不清gap、不自动Full、不通过刷新心跳来掩盖异常。不得改变原锁顺序、把原
   同步工作移到后台或把诊断计时作为新的准入依据。

若可安全读取Unity状态，可在due Tick入口记录当时的compiling/updating/active等
已观察状态；这些只描述回调发生时刻，不能推出整个缺失窗口的状态。不得为此另加
事件订阅、探针、Editor轮询器或实时采样线程。

## 有效性及局限

本片能把“最后执行到哪里”和“恢复后测得的间隔”留证，但主线程内代码不能在自身
完全停顿期间落盘。若未恢复、进程退出或域重载前记录失败，现场可能没有新诊断；
缺失不等于没有gap。不能承诺调用栈重建或精确区分所有Editor/OS调度原因。

独立存活线程的心跳只能证明线程活着，不能证明主线程import callback连续，本片
不采用该方式修复freshness。正常Editor停顿的恢复语义需后续单独讨论，不能默认
放宽阈值或解除同epoch锁存。

## 隔离验证与交付

先封存允许修改文件的原始字节和源码摘要，保留历史dirty；只使用本仓库生成fixture，
不读取真实消费者，不安装、不启动Unity/Service现场或MCP、不Full、不清理旧诊断。

必要控制覆盖：

- 正常/首次starting/节流不产生异常文件；due Tick长间隔与内部阶段耗时可区分。
- 各前置return及异常能保留真实分支，entry失败及无有效身份不伪造当前epoch。
- Sync和journal锁等待、读取/验证/保存阶段的完成/未完成时序正确；原异常保留。
- 同epoch首条不覆盖、跨epoch旧计时不复用、大小/路径/字段限制及诊断写失败。
- 共享journal未挂钩路径与原行为一致；既有31项观察和88项Service诊断回归保持。

真实计时控制和注入计时控制分开标注；注入结果不冒充现场延迟。Editor实际源文件
用既有Roslyn流程和安装的Unity实际引用做静态编译；另用实际Heartbeat源码配fixture
替代验证分支路由。两者均不当Unity编译/回调/模态运行验收。标准runner用
新RunId封存结果、诊断原文和摘要，并完成适当的正式配置构建。

完成后交付源码快照、控制结果、原文摘要、诊断无行为改变的定向开发自检及未验收
项。无新消费者分发/安装或现场预算消耗；如需再现场观察，另形成具体候选和有界
新尝试方案，不续跑G的STOP。

## 后续现场工具前置修正

下一次现场卡必须单独冻结“当次启动前完整worker request集合及摘要”，并使用该
集合计算新增worker；17项保护、320项历史、最新关闭不可变等清单分别承担其职责，
不能把某份较旧历史清单当完整起点。安装校验区分源分发清单与安装后精确ownership
标记，采用G片已验证的规则。旧工具错误和STOP保留，不把准备工具修正当作新现场
验收。上述工具工作不在本片偷偷启动真实尝试。

## 实施与隔离结果

已实现固定九个阶段槽、前次/当前Tick上下文、update/due Tick/成功心跳间隔、真实
entry身份及新建/复用/未进入Get的三态。配置与绑定早退保留独立outcome，未完成阶段
耗时为null。异常记录为独立的`resdb-formal-producer-diagnostic-v1`文件，同epoch首次
原子写入，大小上限64KiB；正常路径不增加周期磁盘日志或后台线程。毫秒输出为向下
取整的非负整数，内部单调时钟精度及原五秒判断保持。未添加可选Unity状态采样。

统一隔离runner通过95项producer诊断检查（含序列化、大小及字段检查）、31项原观察
回归及88项Service诊断回归。实际Capture/Get、entry失败、短时Sync竞争和journal
文件锁失败使用生成fixture；间隔归因使用注入单调时钟。另有实际Heartbeat源码配
fixture替代的18项分支控制通过。66个Editor源文件使用Unity实际引用静态编译通过；
正式配置构建零警告、零错误。上述控制数不是95种独立故障或现场运行结论。

开发中首轮暴露诊断浮点耗时不被共享JSON writer支持，已仅在诊断输出层修正，未
扩展共享协议；第二轮修正测试对新epoch首个update间隔的错误非null假设。两轮失败
日志、结果和源码快照均保留，第三轮通过。源码定向复核发现的entry新建/复用区分
缺口已补字段和实际Capture控制并关闭。导出原文摘要和最终源码摘要核对通过；既有
Service诊断源码保持。标准runner的旧source摘要未枚举全部Editor Watch输入，因此
另封精确H源码快照，并与编译输入及运行前后文件摘要关联，不混称同一摘要。

本片完成诊断实施和隔离验证；没有新消费者分发、安装、访问、Unity启动、MCP调用
或Full。G的STOP不变，现场停顿来源与freshness仍未验收。内存阶段钩子存在少量测量
开销，不承诺零扰动；异常落盘在原业务判断之后。主线程未恢复时仍不能即时落盘。
下一步需先冻结新候选与有界现场卡，采用完整启动前worker集合及已修正安装校验。
