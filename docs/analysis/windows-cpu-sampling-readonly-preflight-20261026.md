# Windows CPU采样：本机只读准入核对

日期：2026-10-26。范围：元数据、命令帮助、profile声明、权限与当前WPR状态；未采集或解析trace，没有构建/Provider/Unity调用。

前置：`provider-core-low-overhead-attribution-screening-20261026.md`；TASK-171继续保持Functional PASS / Evidence PARTIAL / self CPU INCONCLUSIVE，本记录不重开其已结束审核。

## 已确认的本机能力

| 项目 | 本轮证据 | 结论 |
| --- | --- | --- |
| 当前权限 | WindowsPrincipal.IsInRole(Administrator)=false | 当前进程未提升，后续kernel CPU采样不能假定可启动 |
| 当前WPR状态 | 系统WPR的`-status`返回`WPR is not recording` | 查询时默认WPR实例未录制；不代表全部ETW会话为空或未来不会变化 |
| 系统WPR | system32/wpr.exe，10.0.19041.6093 | 与WPT目录版本不同，不能混用PATH推断工具身份 |
| WPT目录WPR | 10.0.26100.8249 | 建议后续冻结这个绝对路径及其哈希，尚未作为采集工具运行 |
| WPR profile | `-profiles`存在CPU与DotNET | profile可用；不等于CPU方法归因已验证 |
| CPU.Verbose.Memory | SampledProfile及其stack、进程/线程、Loader，以及其他调度事件；保存时有DotNETRuntime/DotNETRuntimeRundown | 有方法映射所需的设计依据，实际还原未知 |
| CPU.Light.Memory | 有SampledProfile keyword，未列System Stacks及对应CLR映射provider | 不能依靠Light档直接得到方法热点 |
| WPR临时位置 | `-help start`支持`-recordtempto` | 可以设计仓库内显式临时目录；实际merge/cache全部路径仍需能力验证 |
| WPR实例归属 | `-help advanced`要求所有后续命令使用同一`-instancename`且置最后 | 可设计独立实例；不授权停止或cancel其他实例 |
| 离线导出CLI | wpaexporter帮助有`-profile`、`-outputfolder`、`-range` | 有显式输出路径与窗口筛选入口；未执行实际导出 |
| ETW导出插件 | `-listplugins`成功列出Event Tracing for Windows；插件help正常 | 本机ETW插件可发现，不保证实际ETL/CPU表导出成功 |
| 符号控制 | ETW插件help提供`-symbols`和`-symcacheonly` | 可以设计限制符号来源；没有实际方法解析或网络隔离证明 |

CPU Memory档系统collector声明1024KB×1632 buffers，约1632MiB，另有event collector。此为配置容量，**不是本轮实际分配或working set**。Verbose还开启CSwitch/ReadyThread等工作，首轮仅定位on-CPU方法热点时不宜直接照搬整个默认配置。

WPAExporter版本11.7.395.48728。help与插件枚举均返回exit0，但都输出`wpaexporter.deps.json`不存在的warning；插件仍成功加载。保留此现象，实际导出能力尚未证明，当前不修安装、不补文件、不把warning直接认作不可用。

## 本轮命令与行政异常

仅执行`wpr -help`、`-profiles`、`-profiledetails CPU`、`-profiledetails CPU.Light`、`-status`、`-help start/stop/advanced`，以及wpaexporter的`-help`、`-listplugins`与ETW插件help；读取安装的WPR XSD/样例和已有reader源码。

首次把WPR profiles查询与status查询并行，profiles返回`Duplicate instance ... Control library ... 0xc5580601`；错误发生在本轮两个WPR命令交叠期间，不能据此归因于用户已有采集。随后串行profiles查询成功。后续WPR操作必须串行；这个行政错误不涉及任何trace运行，也不恢复TASK-171诊断。

本轮没有调用`-start/-stop/-cancel/-flush/-setprofint`，没有变更系统采样间隔、注册表、环境或安装。命令帮助中出现这些参数不表示执行过这些操作。所有已执行CLI已返回；没有打开WPA GUI或浏览器。

## 推荐的后续小型能力验证

方向维持Windows ETW on-CPU采样，但先验证工具链，不直接采ZT或真实副本。

1. 采用自定义最小profile：CPU采样栈、进程/线程与映像身份、必要CLR JIT/loader/rundown及少量窗口标记。调度CSwitch/ReadyThread、分配tick等先不并入；实际keyword/buffer/文件上限需在执行卡冻结。
2. 用生成的已知CPU热点正控与sleep负控证明on-CPU采样含义；CPU样本必须绑定自有PID、创建时间、线程和测量窗口。正控可以使用独立机制控制，不能把其编译设置推广到生产Provider。
3. 验证生成helper的方法真实身份和已知模块，而非接受qualified-type占位。明确leaf/caller/missing/unresolved分母、样本数、丢失与采样权重；恢复不了就报告能力不足。
4. 目标进程在测量结束后保持受控存活，直到本次CLR capture-state/rundown与自有录制停止完成，再正常退出。不能预先假定目标退出后仍能补齐所有JIT方法映射。
5. 离线导出固定CPU Sampled表/栈，显式绑定工具版本、profile、ETL、过滤窗口、输出位置与符号策略。没有方法名时保留地址/模块和未知，不用人工重分类填满占比。
6. 准入通过后，才对同版本Provider做生成输入的低开销调用；完整语义fingerprint独立验证，测量调用关闭完整fingerprint/document summaries，不新增逐事件计时。

本记录只确定验证顺序，不冻结运行次数或授予POC。准确生成输入、调用上限、profile、预算和首失败停止需进入下一张执行卡；TASK-171的余预算不继承。

## 仍需用户与执行卡决定的边界

- **权限**：后续需由用户以管理员权限运行已审阅的独立启动入口，或明确选择其他可行权限方案；当前未授权/尝试提权。
- **采集范围**：kernel CPU采样包含短时系统活动元数据；离线只选自有PID不等于采集时完全排除了其他进程。具体范围与输出规则在采集前明确。
- **会话闭合**：独立instance、独立output/temp、创建/停止身份回执；只关闭本轮成功创建的录制。已有会话无法排除冲突时停止准入，禁止通用`wpr -cancel`清场。
- **本地解析**：CLR映射和本地符号为先；禁止自动符号下载。仅有help/插件并不保证本地导出方法热点成功。

当前决定：CPU主线具备继续设计的依据；当前非管理员与实际方法映射/导出未验证仍是执行前条件。下一步应形成并审阅最小能力验证执行卡，随后才进入本会话Coder→稳定快照→只读Verifier，不直接重跑Full Rebuild。
