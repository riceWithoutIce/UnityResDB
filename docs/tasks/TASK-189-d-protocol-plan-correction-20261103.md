# TASK-189 D：协议验收驱动修正及新尝试计划

日期：2026-11-03。状态：`PHASE_1_PASS / FULL_FILE_BINDING_PASS / EVIDENCE_STOP`。
承接[启动观察修复](TASK-189-d-startup-observation-repair-20261103.md)。本片无产品代码、
分发或目标配置变更；已安装修复版保持。

## 本轮现场边界与直接原因

用户重开并确认编译、Ready、Formal Base和五工具Validate正常。精确文件准入通过，
新epoch采到starting→observing、心跳持续递增，无gap，原库保持且无新worker。
这覆盖启动准入，不等于已发布fresh基线或持续维护通过。

一次stdio连接成功initialize/tools/list后，第一次resdb_status传入require_fresh=false，
被MCP参数过滤层准确拒绝invalid_arguments。实际工具schema与GetStatus源码均表明
status无参数；驱动及初版D执行卡误把wire层status参数映射到该MCP工具。源过滤顺序
支持本次拒绝未进入bridge的Service查询。已停止，无重试；累计1次tools/call，0次
Index/新worker/探针，17保护文件和320历史控制保持，launcher退出码0。完整原响应、
catalog、transcript与保护快照保存在忽略证据protocol-a，不覆盖为成功。

取证观察器在此后另因WinError32停止；旧错误未包含准确路径，因此不推断该次失败
文件。修复后的取证工具只采集提交目标，明确排除源码规定且FileShare.None写入的
.tmp-加16位小写hex暂存名及queue.lock，正式文件权限/共享冲突仍停止；补充失败路径、
阶段和winerror。12项离线控制通过，不意味着旧记录已被补全或完整瞬态覆盖。

## 已完成的离线修正

新驱动保留旧文件与证据，status均传空对象；严格核对实际五工具的properties、
required、JSON类型及只读注解。每次查询在计数/发送前校验参数，完整data/freshness、
阶段identity/epoch/代及准确拒绝断言保持。

实际新驱动已在本地假JSONRPC stdio完成6阶段/12调用和2次准确拒绝；篡改catalog时
在任何tools/call前停止。5解析负控、6参数负控通过。未访问真实工程、Service、
命名管道或真实MCP；生成验证不能替代现场。

## 具体新尝试计划（已确认新增调用额度）

新stdio会话固定12次tools/call，不复用上轮gate或响应。若当前Unity仍为同一有效
epoch，重新只读准入后执行；若身份/连续性异常则停止。无需为驱动修正重新安装或
重启Unity。保留前次1调用，累计上限改为13；新尝试本身仍最多12，无重试/主动重连。

|阶段|调用|核对|
|---|---|---|
|Full前|status({})；原Material get(false)|baseline_required、旧Base与原payload|
|显式Full后|status({})；原Animation get(true)|fresh/count2与完整证明，Animation fresh成功|
|Pause并导入探针后|status({})；原Material get(true)|pending、旧代与准确freshness_required|
|Resume自动发布后|探针get(true)；探针dependencies(true)|fresh/count3、引用保真|
|Pause并由Unity删除探针后|status({})；原Material get(true)|pending、旧代与准确freshness_required|
|Resume自动发布后|status({})；精确探针path search(true)|fresh/count2、空结果|

status无require_fresh请求参数，须逐字段核对返回证明。表内其他false/true才表示
实际MCP require_fresh参数。原最多1显式Full/2自动Full、2次用户UI读取、资源范围、
保护文件、预算和正常退出要求不变；此前尚未消耗这些写入/UI预算。首次异常继续停止。
本计划不追加产品接口，不放宽freshness断言，不将错误调用计作成功。

用户已回复“同意，按修订计划新跑”，批准上述新会话12次、累计13次的具体新增范围。
其他已有D授权持续有效，不逐操作重新确认。真实结果按独立attempt继续记录。

新尝试第1阶段已通过：重新文件准入确认同一有效epoch、原代，status空参数和原
Material get(false)两次完整data/freshness响应严格匹配。随后用户提交唯一显式Full，
发布新generation并写入applied凭据；发布后文件/摘要核对及封存库逐行对比通过。
取证观察器分别因状态文件消失、正式owner共享冲突停止；protocol-b在任何后续工具
调用前人为终止，owned launcher正常退出。累计仍为3/13，显式Full已用1/1，自动Full、
UI及探针未用。fresh基线查询尚未执行，不能报D2通过；详见
[停止与续跑边界](TASK-189-d-post-full-evidence-stop-20261103.md)。
