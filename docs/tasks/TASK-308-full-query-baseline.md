# TASK-308: 完整 Full 与查询基线

## Status / execution

LOCAL_BASELINE_AND_REVIEW_PASS。Parent: ENGINEERING_PLAN E2；E1 / TASK-307 已完成。
用户要求继续。Execution mode: subagent，Coder resdb.coder.deep、Verifier
resdb.verifier.deep，原生继承主会话模型／推理，无法确认的元数据明确披露。
Coder 独占写入；稳定结果触发窄范围只读复核及必要直接修复／复查。

## Objective

为 Material／Animation 交付可重复的完整构建、发布和查询基线，复用当前正式
分发实现，检查从支持范围输入清单到完整不可变代、读者／分页跨代及运行退出。
将已存在的模块接成能力验收，不按每个工具接线错误拆卡，不重写底座。

## Scope / authority

已有授权包括本模块实现、普通本地进程／隔离测试工程、离线编译与必要候选、独立
预期夹具、结果核对、调试、直接回归修复和比例相符验证。主要位置为已有
Tools~ 下的构建／查询集成入口、必要 host／控件、对应模块直接依赖及本卡／工程计划。
复用 TASK-300 矩阵、正式扫描／worker／publisher／query 及 TASK-307 集成边界；
不因本地新任务默认为全仓库回归或添加用户未要求的本地运行次数限制。

保留原 dirty、不可变候选、停止证据与用户资源。不读写 ResdbTest／ZT，不启动
Unity Editor 或 Unity/MCP、不安装／切换消费者、不触发真实工程 Recovery／Full，
不外部发布、永久清理或提交。普通本地隔离 fixture 的 Full 可执行；不能冒充
Unity 现场或代表性 ZT 工作量。新增重要外部影响或保证变化才确认其新增部分。

## Acceptance

- [x] 一个可维护入口绑定实际候选与源码，可重复调用最终发布包的生产构建／查询
  实现；不得只用另一份 harness DLL 把结果标成当前分发通过。
- [x] 从独立编写的 Material／Animation 输入与 meta／scope／hash 预期出发，完整
  枚举、稳定读取、策略解析、聚合及原子发布；准确核对覆盖、GUID 集合、事实／
  诊断／延期、source 身份和无孤儿资源表；不从实测响应倒推预期。
- [x] 初次 Full 及后续替换完整发布；旧代字节保留，已打开 reader 跨代一致；
  status/get/search、分页、一跳依赖／反向引用按预期读同代，旧 cursor 按契约拒绝。
- [x] 坏输入、重复 GUID、预算／取消、源变化和必要发布故障边界拒绝不完整候选，
  保留旧 active；按现有测试可复用性选最小直接场景集，说明未覆盖故障，不声称
  全部磁盘／崩溃情况。补齐必要正常空 Base／删出 scope 的无孤儿核对。
- [x] 所有自有 worker／查询句柄／子进程退出，测试产物有任务所有者和退役条件；
  失败首因及次级清理错误分开，环境保全与候选／输入绑定通过。
- [x] 必要直接修复和对应邻近回归通过；独立复核 PASS。区分生成输入／真实普通
  worker／打包协议与未执行的原生 Unity、freshness、性能及 ZT；不继承旧版本成功。

## Verification / delivery

先核对已有正式包与源码绑定，使用当前 TASK-305 最终候选及其正式依赖闭包；若有
必要产品修复则准备新的不可变离线候选并说明差异。生产库不得加测试后门或假发布。
SDK 调用必须使用既有 toolchain 环境 wrapper，禁止持久环境／global tools PATH
写入，仅用已有离线依赖。运行入口显式指定工具、候选和新输出根，验证自身输出
路径归属，不能碰真实消费者；每次错误保留后本地自主修正，不弱化判定。

交付可维护测试入口／用法、输入预期与实际完整结果、源码／包／运行身份绑定及
`.codex-artifacts/task308-full-query-baseline/` 收口。根据结果更新 E2 状态：局部
未通过项明列，不能把测试工具通过写成未运行的真实 Unity 成功。

## Result / Next

实现后记录实际执行、原始失败／修复、证据类别、剩余保证和资源生命周期。
稳定结果触发 Verifier；完成后进入 E3 的规模准入准备，不擅自扫描或执行 ZT。


### Coder result (2026-11-11)

维护入口：[full-query-integration](../../Packages/com.rice.unity-resdb/Tools~/full-query-integration/README.md)。
只增加外部工具／说明及本卡／工程计划，没有修改产品或原候选。
稳定证据根 `.codex-artifacts/task308-full-query-baseline/`，最终运行 `r05/`。

- 复用 `task305-mutation-clock-final`，release manifest SHA256
  `b57abe65b037856798e2ca0b28dc00e51fb474644f5241412749f54998d5077a`。
  精确 package/runtime 清单和 Editor 源匹配；五个实际生产 DLL 内嵌 portable PDB
  共281个 document 记录逐项验证当前手写源 SHA256，生成文件单列。
- 实际打包 scanner／manifest／formal v5 request → 9个真实打包sidecar普通worker。
  首次、替换、移出scope单资源、空Base四次发布；固定独立TASK-300文本语义预期核对
  完整source身份／事实／诊断／deferred／coverage/hash／meta；五个formal资源表及assets
  GUID集合无孤儿，不是另一份harness DLL通过。
- 打包query service／codec的status/get/search分页／一跳／反向完整payload通过。
  打开旧reader跨真实发布仍读原完整值，旧cursor拒绝generation_changed；四成功代全部文件字节保留。
- 坏YAML、预先取消、manifest封存后worker前漂移、source字节预算、重复GUID及真实
  pointer禁止delete-sharing故障保持旧active。最后一项保留现有index_worker_unhandled
  及IOException／CommitBaseActivePointer堆栈，不代表全部磁盘／崩溃故障。
- status PID／start ticks／launch-id和终态留档；九worker及host全退出，worker lock重取、
  reader/pointer/流关闭，输入与候选hash及环境闭包PASS。
- r01首次发布成功后工具误按PascalCase读取snake_case result；r02完整query通过后工具
  误查assets.logical_path（实际source_path）。均仅工具修正，失败保留。
  r03首次完整PASS；r04加实际包内嵌源校验及worker身份；r05绑定最终完整page/context预期和输出归属。

直接打包service方法＋真实codec不等于named-pipe/MCP／注册验收；没有Unity native保存／
import回调、freshness、自动维护、性能、安装或真实ResdbTest/ZT操作。源漂移是worker前，
取消是预先信号，不宣称活动解析race或全部取消点。输出由TASK-308管理至明确替代／退役。
独立窄复核 PASS，无实质发现；报告为
`.codex-artifacts/task308-full-query-baseline/review.md`。原始运行、冻结快照和 Coder
结果保持不变，随后仅更新收口文档。E2 按上述生成输入／实际打包 worker／直接
query-codec 的本地基线范围完成；下一项为 E3 规模准入准备，未授予真实工程操作。
