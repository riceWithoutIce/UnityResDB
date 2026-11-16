# TASK-189 J：显式恢复观察本地执行卡

日期：2026-11-04。状态：`LOCAL_ISOLATED_PASS / LIVE_NOT_RUN`。

用户已同意[J草案](TASK-189-j-explicit-observation-recovery-proposal-20261104.md)，授权冻结
本卡、实施显式恢复及本地隔离验证。一次恢复仅新建观察epoch，Full仍由用户另行提交。
不安装、不访问真实工程、不启动Unity/真实MCP、不提交真实Full；I停止尝试不恢复。

## 冻结行为

- 保持五秒失效、同epoch锁存、现有双心跳握手、只读查询、五工具和Base版本职责。
- 共享canonical控制记录，固定request/claim/ack槽、每请求历史及独立协调锁。请求绑定
  项目/实例/config、旧producer/queue/session、Editor进程身份及命令UUID，有界期限。
- Service正式循环串行准入：无pending任务、活动worker或待认领其他控制才授权。等待
  Editor期间不领取Index/自动维护，不释放恢复边界；继续Service lease心跳。
- Editor在主线程捕获Sync及协调锁内再次核对请求、授权期限、Service进程/owner和旧epoch，
  结束旧entry并新建producer/queue epoch。原队列、诊断和发布凭据保持，不复制旧applied。
- 同一请求最多切换一次；重放/旧请求、错误身份、活动任务、退出/重载或超时拒绝。中途
  失败保持unavailable，不续用旧fresh、不自动重复创建epoch。Service重启先终结旧授权，
  不允许旧Editor授权与新worker并行。协调锁覆盖超时/终态与Editor切换以避免TOCTOU。
- 等待新epoch真正在线且baseline_required后，结果只表示观察已重新建立、仍需Full；
  不自动Full。总恢复窗口30秒，单次协调锁最多250ms；繁忙/失败结束本次操作。
- UI在Index区域提供显式确认入口、观察/基线状态与操作结果；服务Ready单独展示。

锁顺序：Editor capture Sync → recovery协调锁 → journal锁；Service recovery协调锁 →
observation store sync → journal锁。查询只持后两者，不获取recovery锁。不得引入反向路径。

## 允许修改范围

相对Packages/com.rice.unity-resdb：Editor/Watch中新增portable recovery协议/协调组件及
必要Editor主线程poll helper（含meta），FormalObservationCapture/Heartbeat必要接线；
Editor/Control/UnityResDBProjectWindow及UI必要直接依赖；Service正式循环及新增恢复
协调适配、csproj共享源链接；定向控制源码、Program选择入口及Run-Contract-Tests必要
selector/导出；必要共享fixture。docs对应契约、J两文档、PROJECT_STATUS与ROADMAP。
只在上述功能直接依赖内补充实现，不修改生产默认profile、实际安装或消费者配置。

## 验证与收口

先运行恢复定向控制，覆盖严格schema、身份、过期/重放、Service重启、worker竞争、
单次切换、旧证据保留、starting回调、未Full拒绝fresh和恢复后Full应用确认；复用现有
实际普通worker/发布路径完成必要新epoch基线与H后pending控制。原gap/诊断和查询控制
按影响回归，不重复全库审计。正式Service构建及实际Unity引用静态编译，不启动Unity。
单次定向控制上限600秒，静态编译300秒；失败原文保留，范围内修复使用新RunId验证。

冻结dirty及原文件摘要；成功后绑定最终源码快照、结果和局限，更新文档。隔离PASS
不代表Editor实际交互、现场恢复或freshness验收；候选/安装/现场卡在本片结束后另行对齐。

## 本地实施结果

显式恢复协议、Service调度屏障、独立于窗口的Editor Poll、一次性切换及Index页入口
已实现。旧gap不清除，旧队列/发布凭据保持；新观察成功的终态为baseline_required，
Full仍需用户另行提交。历史同项目/实例的旧config回执只作严格校验后的历史展示，
不参与当前请求准入；覆盖固定ack前另存旧回执，异主或损坏回执拒绝覆盖。

开发自检修正了正常协调锁竞争误作故障的问题：明确共享冲突返回BUSY并维持调度
屏障；启动撤销旧grant也必须先取得锁，有限等待后失败关闭。权限/其他IO不降级忽略。
编译时发现的命名空间接线错误已修正，初次失败日志保留。

最终新RunId通过119项恢复控制与31项既有观察回归。控制覆盖实际capture包装入口、
失败entry占位/部分写入、重复/旧请求、身份/严格schema、Service重启与单调超时、
超过250ms的锁竞争、grant后排队屏障和历史配置回执。生成工程的3次实际普通worker
分别验证新epoch Full建基线、H后pending及构建期间gap拒绝发布；其中2次成功发布，
1次预期拒绝，旧发布Base仍可读。实际v4 dispatcher的fresh查询在生成工程通过；
不是注册AI工具或真实Unity回调验收。

Harness/production构建零警告/错误；最终67源实际Unity引用静态编译通过，源码及引用
摘要前后一致。早两轮fixture的旧head修改及Windows启动目录过长失败均保留，修复
后用新RunId运行，不回填旧结果。源码摘要清单补齐本片直接Editor依赖，不以csproj
本身摘要代替链接源码字节；完整结果、源码快照和原文清单存于忽略的本地J证据目录。

本轮没有真实消费者访问、安装、Unity启动、真实工具调用或Full。I的STOP保持，用户
机器上仍是原诊断候选；下一步才是新候选分发准备及独立现场范围对齐。
