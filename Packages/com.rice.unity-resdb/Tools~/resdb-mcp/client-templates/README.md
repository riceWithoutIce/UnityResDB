# Project-scoped MCP templates

These templates launch the self-contained Unity ResDB runtime owned by one
Unity checkout. They never register an MCP server in a user profile.

1. Publish the sidecar so the Unity project contains
   `Library/ResDB/runtime/Start-UnityResDBMcp.ps1` and
   `Library/ResDB/runtime/active-runtime.json`.
2. Use `Tools > Unity ResDB > Project Control` to initialize the project and
   explicitly complete its first full external-source index.
3. Configure the managed MCP block from the Window, or merge
   `codex.config.toml` into the Unity repository's
   `.codex/config.toml`.
4. Keep the AI workspace root equal to the Unity project root. If the Unity
   project is nested, add only that project-relative prefix to the launcher
   path and `-ProjectRoot`.

Do not replace these paths with a user directory or register them through
`codex mcp add`. Each Codex session owns only a lightweight stdio bridge; every
bridge remains bound to the explicit checkout and shares the one project Query
Manager, bounded queue, database worker, and read-only connection. A bridge
cannot start the Project Service or trigger indexing. ResDB does not select or
configure a model provider and never reads or stores Codex credentials.
