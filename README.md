# ResDB

**English | [简体中文](https://github.com/riceWithoutIce/UnityResDB/blob/HEAD/README.zh-CN.md)**

ResDB indexes Unity project assets and exposes direct dependency and reference queries from a local SQLite database. It includes an independent file scanner and an optional project-local MCP service for AI tools.

## What ResDB provides

- Asset search by name, project-relative path, type, dependency count, and reference count.
- Direct dependencies and direct references for indexed assets.
- Unity Project ping and navigation from query results.
- Incremental updates through Unity asset callbacks, with an explicit rebuild path when a change cannot be handled incrementally.
- An optional MCP endpoint that runs inside the target Unity Editor project.

## Support and releases

- Supported environment: Windows x64 and Unity Editor 2022.3.
- Package type: Unity Editor tooling. ResDB does not provide Player runtime features.
- Stable release: [`0.1.0`](https://github.com/riceWithoutIce/UnityResDB/releases/tag/v0.1.0).
- Current development preview: `0.1.1-preview.11`, available from the [`v0.1.1-preview.11` release](https://github.com/riceWithoutIce/UnityResDB/releases/tag/v0.1.1-preview.11).
- Package identity: `com.ricewithoutice.resdb`.
- License: [MIT](LICENSE.md). Third-party components retain their own licenses in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

The published package includes the Windows x64 scanner runtime, fixed SQLite dependencies, and the files required by the Unity package. It runs without a separate installation of .NET, SQLite, or Python. Other operating systems, architectures, Unity versions, and arbitrary dependency combinations are outside the current support contract.

## Install and use ResDB

In Unity Package Manager, choose **Add package from git URL**, paste the URL for your version, and click **Add**. Git must be installed and available to Unity.

**Recommended · `0.1.1-preview.11` (preview)** adds Project window reference counts, MCP startup with Unity, and port conflict recovery.

```text
https://github.com/riceWithoutIce/UnityResDB.git#upm-v0.1.1-preview.11
```

**Stable · `0.1.0`**

```text
https://github.com/riceWithoutIce/UnityResDB.git#upm-v0.1.0
```

You can also download the full package and select it using **Add package from tarball**. [Preview .tgz](https://github.com/riceWithoutIce/UnityResDB/releases/download/v0.1.1-preview.11/com.ricewithoutice.resdb-0.1.1-preview.11.tgz) · [Stable .tgz](https://github.com/riceWithoutIce/UnityResDB/releases/download/v0.1.0/com.ricewithoutice.resdb-0.1.0.tgz)

1. Open **Tools > Rice > ResDB** in the preview (`0.1.1-preview.11`) or **Tools > ResDB** in the stable release (`0.1.0`).
2. In **Resources**, click **Build Index** for the first index. An existing compatible index can be used without a routine rebuild after a package version update.
3. Enter an asset name or project-relative path and click **Search**. Select a result to view **Direct Dependencies** and **Referenced By**, then use **Ping** to locate the asset in the Unity Project window. [Editor window guide (Chinese)](Documentation~/EditorWindow.md)

The indexed source is the project `Assets/` directory. Package assets can appear as read-only cross-directory dependency targets. Indexes, caches, sessions, and window state are stored in `Library/ricewithoutice/ResDB/`, while generated data is kept out of the installed package directory.

The window shows the loaded package version as `ResDB · <version>`. Click the title to inspect the version, author, and package name. Missing package metadata only changes the display to an unknown version and does not block indexing or queries.

## Connect an AI tool through MCP

The MCP service is optional. ResDB can be used entirely through the Resources window.

The steps below apply to the development preview. For `0.1.0`, open **Tools > ResDB**, then use **Initialize Codex for this project** and **Start** in the **MCP** tab. Start the service manually after reopening Unity on that version. [Stable MCP guide (Chinese)](https://github.com/riceWithoutIce/UnityResDB/blob/v0.1.0/Documentation~/Mcp.md)

1. Open **Tools > Rice > ResDB** and select **MCP**.
2. Click **Configure Codex** once for the current Unity project.
3. Click **Start service**. If the window asks for an index, open Resources and build or rebuild it first.
4. When the index is ready, click **Copy test prompt**. Open Codex in the same Unity project, trust its project configuration and paste the prompt to check the connection.
5. Use **Stop service** when the project should no longer expose its MCP endpoint.

Configuration is registered for the current project and is not written to a user-wide configuration. The credential is protected with Windows DPAPI and stored under the project `Library` directory. Do not commit credentials, authentication headers, or credential files. Multiple AI sessions can share the endpoint while the target Unity Editor is running.

After the first successful manual start, subsequent interactive Unity Editor sessions start the service automatically. **Stop service** pauses it for the current session. Turn off **Start with Unity** to disable automatic startup. Port settings are under **Connection settings**. [MCP service guide (Chinese)](Documentation~/Mcp.md)

## Troubleshooting

| Symptom | Action |
| --- | --- |
| No index or no query results | Build the first index explicitly and wait for it to complete. Starting MCP does not build an index. |
| `Rebuild needed` or `needs_rebuild` | Inspect the reported change, then run **Rebuild Index**. The last successful index may remain queryable while the new state is pending. |
| Scanner runtime is missing | Restore the complete package that matches the installed ResDB version. Existing compatible indexes can remain readable, but updates cannot run without the scanner. |
| Initialization, SQLite, or database errors | Keep the project data, inspect the Unity Console and the window diagnostic message, then repair the package or permission issue before retrying. |
| Scan exits before producing results | Use **Reveal Diagnostic Log** or **Reveal Scanner Stderr**. Build sessions are under `Library/ricewithoutice/ResDB/BuildSessions/`. |
| MCP start fails | Retry after checking the connection settings. If the fixed port is occupied, use **Change port and start**. |
| `invalid_view` | Start a new query from the first page using the returned view. |
| `missing_reference` | Inspect the unresolved-reference details. An error result is not an empty relationship list. |

When reporting an issue, include the ResDB version, Unity version, reproduction steps, the window error, and relevant log excerpts. Remove private project paths and GUIDs when appropriate. Never include access tokens or complete project credentials.

## Development

The repository root is the Unity package source root. The default branch is [`codex/resdb-development-26-11-27`](https://github.com/riceWithoutIce/UnityResDB/tree/codex/resdb-development-26-11-27).

- Package and version metadata: [`package.json`](package.json)
- Build scripts and package checks [`Build~/`](https://github.com/riceWithoutIce/UnityResDB/tree/HEAD/Build~)
- Editor and scanner source [`Editor/`](Editor/) and [`Scanner~/`](https://github.com/riceWithoutIce/UnityResDB/tree/HEAD/Scanner~)
- [Build instructions (Chinese)](Documentation~/Building.md)
- [Versioning (Chinese)](Documentation~/Versioning.md)
- [Release checklist (Chinese)](https://github.com/riceWithoutIce/UnityResDB/blob/HEAD/Documentation~/ReleaseChecklist.md)

The repository uses `package.json` as the single package version source. Keep local build output, test logs, caches, and reports under `Temp~/`.

## Scope and data model

Queries describe committed file-level direct relationships from the latest successful index. They do not claim complete Unity semantic references, transitive dependencies, or real-time consistency across the entire file system. Directory deletion and move operations can require an explicit rebuild. Long-term stress behavior, large-project throughput, and performance improvements remain outside the current release contract.

## License

ResDB source and first-party package content use the [MIT License](LICENSE.md). Preserve the copyright and license notices when redistributing it. Third-party content follows the notices in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
