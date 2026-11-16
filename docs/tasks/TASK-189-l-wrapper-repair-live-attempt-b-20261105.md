# TASK-189 L 补充卡 B：修复安装 wrapper 后的新现场尝试

日期：2026-11-05。状态：`PREPARED / LIVE_NOT_AUTHORIZED`。本卡与 `TASK-189-l-meta-candidate-install-live-card-20261105.md` 共同生效；原卡的保全、时限、四调用顺序及首异常停止要求均保留。

## 当前事实与修复证据

上一轮 L 在安装 wrapper 的授权摘要阶段停止：PowerShell 将解析对象 `$candidate` 写入同名字符串参数 `$Candidate`，随后摘要函数收到错误路径。收尾确认451个采集文件无漂移，未开始备份、未执行正式 installer、未改目标指针。该 STOP 不续跑、不改判。

修复版仅将解析对象改名为 `$candidateRecord`，路径参数保留。旧 wrapper、产品源码、候选及旧卡均保持原样。18项完整入口隔离控制已通过，包含旧失败复现、两项完整安装成功（生成样本及实际分发包）、授权/清单/控制槽/worker/目标冲突拒绝、备份先于首次目标写入，以及正式 installer 失败和安装后漂移停止。只有进程清单及测试边界钩子被模拟，正式 installer 与 verifier 未修改。驱动自身两次本地失败记录保留。

候选仍为 `task189-recovery-meta-20261105`，package155项、runtime244项；本次不重建、不改变候选。修复版工具、校验器、预检/协议准备工具、10个执行工具、全部继承依赖、原卡/补充卡、候选closure、修复closure和旧STOP以忽略目录内的封存摘要为准。旧现场授权记录只作为历史证据；本片不得复用旧preflight、authorization、输出目录或phase gate。

## 待授权范围

这是一次新的现场尝试：一次备份安装、最多一次用户正常关闭与一次重开目标Unity、一次显式恢复观察、一次人工Full（stop budget=120秒）、一个stdio连接固定四调用；无重试、无重连。若目标仍关闭，重新核实后直接安装，无需重复关闭。历史累计仍为6次真实调用、2次显式Full；本片全部使用后上限为10次调用、3次Full。

原L卡全部时间限制保持：人工等待每段1200秒、恢复30秒加最多5秒采证落盘宽限、新epoch连续心跳至少10秒、Full观察180秒、工具每次30秒/累计120秒、第四调用后只读观察30秒。新epoch五秒失效及新gap/诊断首停不放宽；恢复前严格归属当前epoch的gap仅作为恢复起点。

## 执行顺序与绑定

1. 获得本片现场授权后，校验本地closure及两个执行卡摘要，记录绑定本片proposal/closure/修复wrapper/候选的授权凭据。再做新的目标只读进程与关闭状态预检；原451项快照不能替代当前检查。发现目标仍运行时只请用户正常关闭，不结束其他工程或未知进程。
2. 使用已通过完整入口验证的修复wrapper和原verifier。新的安装凭据绑定本次preflight、proposal、候选、原L卡和修复wrapper摘要；本片proposal另绑定补充卡及准备closure。先备份并校验，再运行候选内正式installer；保护原Base、scope/profile、注册、输入、旧runtime及诊断历史。新runtime、ownership、package/runtime/launcher指向的允许变化与原L卡相同。
3. 启动只读观察后再请用户重开原工程、确认Ready/Formal Base/五工具Validate。不得把安装时的closing producer直接用于协议准入：必须另读并准入当前session/owner/进程/epoch，分类正常包解析导致的锁文件变化，再生成本片独立baseline和协议配置。协议配置仍使用原L卡路径字段以兼容已验证准备工具；本片proposal/authorization/closure及补充卡必须额外纳入现场配置pins。
4. 沿用原L卡：先一次恢复及完整原文链核验，新epoch稳定后执行status和Material非fresh查询；再由用户提交一次Full，核验同epoch发布/applied后执行status和Animation fresh查询。只保存完整响应、逐字段比较及必要只读保全证据，不追加探针、UI Query、Pause/Resume、自动Full或注册AI验收。

任何异常按原L卡立即封存停止，不在该现场尝试中修改工具/候选后续跑。安装部分失败保留实际状态与备份，不自动回滚或删除runtime。本地18项PASS仅证明完整隔离文件安装；真实安装、Unity导入及freshness仍待本片实际结果。
