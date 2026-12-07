# Third-party notices

## Window icon

ResDB 的窗口图标源图为维护者提供的 Streamline Ultimate 图标 **Greek God Head Wreath 2**。界面按主题调整其颜色。

## SQLite

SQLite 3.54.1 Windows x64 官方二进制，以 ResDB 专属名称分发，内容不改写。SQLite 核心属于公共领域，详见 <https://www.sqlite.org/copyright.html>。

来源：<https://www.sqlite.org/2026/sqlite-dll-win-x64-3540100.zip>。构建身份见 [SQLite 说明](Documentation~/SQLite.md)。

## .NET

Windows x64 扫描器随包携带 .NET 10.0.15 自包含运行文件；.NET runtime 使用 MIT 许可，包含的第三方组件以其各自许可为准。

随包保留 `Tools~/Scanner/Windows/x64/LICENSE.TXT` 和 `THIRD-PARTY-NOTICES.TXT`；对应原始文本来源为 <https://github.com/dotnet/runtime/tree/v10.0.15>。扫描器构建不改变其原生平台依赖；首轮目标为受支持的 Windows x64 Editor 环境。

## Model Context Protocol C# SDK

ResDB MCP 服务使用官方 `ModelContextProtocol.Core` 2.4.0 的 .NET Standard 2.0 运行文件及其传递依赖。SDK 包元数据声明 Apache-2.0；上游许可正文同时说明 MIT 到 Apache-2.0 的过渡，保留该完整正文，不扩大其授权。随包携带的依赖使用 MIT 或 Apache-2.0，逐文件版本、哈希和许可表达式见源码专用 `Build~/McpDependencies.json`。随包保留 `ThirdParty~/Mcp/` 下逐包上游许可正文及包内第三方声明；来源提交、下载 URL、许可和文件哈希保存在该清单。NuGet 规范化内容哈希与原始 ZIP 的 SHA-512 分别记录，不相互替代。

上游源码提交：`4cbf42ef107763f0bc75c358af8cb2dfe47a769a`。项目地址：<https://github.com/modelcontextprotocol/csharp-sdk>。NuGet 包元数据来源：<https://api.nuget.org/v3-flatcontainer/modelcontextprotocol.core/2.4.0/modelcontextprotocol.core.nuspec>。
