# Editor 初始化与生命周期

## 唯一初始化入口

`ResDbBootstrap` 在每次 Editor 程序集加载时注册延迟初始化。宿主适配可以在自己的 `InitializeOnLoad` 静态构造函数中调用 `RegisterHost(owner, initialize)`；初始化在 `EditorApplication.delayCall` 执行，为宿主注册保留时机。此入口按 Editor 主线程顺序使用，不提供并发注册或运行中热切换。

没有宿主注册时，使用 `ResDB.Standalone`：通过 `ResDbPaths.Discover()` 定位安装与数据目录，创建 `ResDbStandaloneSetup`，以独立 SQLite 连接工厂配置 `Assets` 范围。初始化只恢复已有索引，不自动首次建库或全量重建。

同一所有者和同一初始化委托的重复注册是幂等操作。不同所有者、不同委托或初始化开始后的新注册明确报错。宿主必须将同一 owner 传给 `ResDbService.Configure`；已有所有者时，其他所有者的配置和释放请求被拒绝。

## 独立安装预检

`ResDbStandaloneSetup` 检查固定原生 SQLite，并读取已有索引；扫描器缺失只标记构建/重建能力不可用，不阻断已有兼容索引的读取。SQLite 默认位置为安装根下 `Editor/Plugins/Windows/x64/ricewithoutice_resdb_sqlite3_3540100.dll`，构建身份见 [SQLite 支持](SQLite.md)。内存数据库探针验证加载与基本查询，不生成磁盘探针库。

已有 `active-index.txt` 时，只接受不超过 4 KiB、指向同一索引目录内 `.sqlite` 文件的单个文件名；空指针、路径穿越或目标缺失均报错。没有活动指针时使用默认 `resdb.sqlite`，不会为初始化创建空索引。已有索引由 Store 读取元信息，读取失败则关闭连接。

SQLite、索引指针或数据库读取预检失败进入 `Failed`，通过 Bootstrap、Service、Console 和窗口 HelpBox 暴露错误，不自动重试、不替换已有索引、不回退到宿主 SQLite。先保留并备份已有工程数据，再修复具体安装或配置问题，之后重新加载 Editor 程序集或重启 Editor。扫描器缺失时已有索引仍可读；用户点击 Build/Rebuild 后该次操作失败并提示恢复匹配运行文件，保留最近成功索引。已创建的扫描会话另提供诊断文件位置。初始化预检不等同于扫描器可运行、完整索引校验或安装发行验收。

## 资源与包回调

全量扫描从同名 `.meta` 枚举实际存在的资源文件，并按现有 GUID 校验与资源收录规则生成索引记录。没有同名 `.meta` 的文件直接跳过，包括作为插件内容随宿主导入的文件。文件获得有效的 `.meta` 后，可通过正常的 Unity 导入回调或全量重建入库。

增量校验发现已收录资源的 `.meta` 缺失或 GUID 变化时，要求全量重建。扫描遇到无法解析的有效引用 GUID 时，在引用源上记录 `UNRESOLVED_REFERENCE`。已有索引可继续使用，下次成功全量扫描会生成采用本规则的诊断日志。

- `Editor/ResDbAssetPostprocessor.cs` 接收 Unity 的四组资源导入、删除与移动数组，统一交给 Bootstrap，再转发到已有增量服务。不增加文件系统监听器，也不通过 AssetDatabase 执行首次扫描。
- Editor 与扫描器共享资源收录规则，排除 .cs、.js、.boo、.dll、.asmdef、.asmref、.lua、.rsp、.hlsl、.cginc 文件。纯代码导入、删除和同类移动不提交资源增量；混合回调仍保留有效资源变化。代码与资源类型之间的移动按跨收录边界处理，要求重建；目录、跨范围和包变更保持原有边界。
- 普通文件夹导入通知不作为新增资源文件提交；同批次的文件新增、修改及成对移动仍正常处理。仅对当前磁盘上确认存在的目录过滤导入通知，不据此忽略目录移动、删除或无法确定的路径。
- 启动扫描时，Editor 通过 UPM 已注册包信息提供包名与实际目录快照；独立扫描器以只读方式定位包依赖，不调用 Unity 资源扫描 API。排除的包在来源解析和诊断前跳过。已注册目录需存在且 manifest 包名匹配，重复来源明确报告，不猜测旧缓存目录。
- 离线请求的 `registeredPackages` 是可选字段，条目格式为 `{ "name": "com.example.resources", "resolvedPath": "<absolute package directory>" }`。没有快照的旧请求继续使用原有 embedded/local/registry/git 解析；local-tarball 必须提供已注册目录，否则保留来源不可用诊断。正常 Editor 调用自动提供快照，不增加安装前置要求。
- 初始化前最多保存 128 批资源事件，并复制输入数组；初始化成功后按顺序回放。超出上限会记录观察缺口并要求重建，保留旧索引查询，避免将缺失事件当成完整增量。
- Bootstrap 在初始化成功后订阅一次 `PackageManager.Events.registeredPackages`。包变化沿用服务的 `Needs Rebuild` 规则，不修改包资源。
- 初始化失败或停止后不继续转发事件；不自动换用其他初始化所有者。

## 状态与回收

状态依次为 `Pending`、`Initializing`、`Ready`，失败为 `Failed`，停止为 `Stopped`。`Owner`、`State`、`Error` 可用于诊断；Service 提供对应配置所有者和错误信息。

程序集重载前及 Editor 退出时，Bootstrap 取消延迟初始化、解除包回调、调用当前所有者的服务释放入口，并清空待处理队列。服务复用扫描会话的终止/释放和 Store 关闭链路；重复停止不重复释放。下一次程序集加载重新选择并初始化所有者。

既有版本已验证初始化幂等、竞争所有者拒绝、单次回调订阅、初始化失败无回退、独立配置预检、已有索引重开及真实 Editor 程序集重载恢复。测试工程安装与使用、卸载后的包本体和扫描进程清除检查，以及保留本地数据的重新安装恢复属于既有结果。当前通用程序集为 `RiceWithoutIce.ResDb.Editor`，引用限制为 Unity 与标准库，并排除 Player。命名统一后的 `0.1.0-preview.10` 已获限定测试工程的人工安装、首次建库、查询及增量验收；未逐项记录的中断与生命周期组合不视为已通过。

`0.1.0-preview.10` 使用新的 UPM 身份及 `Library/ricewithoutice/ResDB/` 数据根，不自动发现、迁移或删除旧身份的数据目录。旧离线请求的路径配置版本 0 仍保留历史 Assets 布局兼容，仅用于该旧请求；当前 Editor 始终发送版本 1 和显式路径，不生成旧布局请求。

卸载包不主动删除工程本地的索引、缓存、历史会话和窗口状态；这些内容不是包代码残留，重新安装可用于恢复。永久清理工程数据是独立操作，不作为正常卸载的隐含步骤。
