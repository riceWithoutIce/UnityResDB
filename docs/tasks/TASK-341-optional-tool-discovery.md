# TASK-341: Optional tool discovery gate

## Status

CLOSED_NO_GO — the optional custom-tool discovery attempt is retained as stopped
evidence, and the user decided that MCP for Unity custom tools will not be part
of the final workflow.

Parent task: TASK-340; target `G:\RiceProgram\Test\ResdbTest\ResdbTest_0`.

## Authorized scope

The user authorized one discovery/enablement/metadata check for
`resdb_automation_v1`, with no Full, Recovery, resource edit or product query.
The installed package remains `AutoRegister=false`; core five-tool registration
is unchanged. The final workflow decision is to leave this custom tool
unregistered/disabled and use the formal core ResDB interface instead.

## Evidence

- Unity 2022.3.62f3 window for ResdbTest_0 was present and its MCP for Unity pane
  was visible through native UI inspection.
- The current Codex tool inventory contained no Unity MCP namespace or callable
  Unity execute/list/enable operation. MCP resources exposed only AIServer.
- Native window capture/geometry was unavailable for the custom Unity panes, so no
  UI click was made and no claim about discovery or enablement is made.
- A later connection check exposed Unity MCP and selected
  `ResdbTest_0@756321b28ad34287`; `editor/state` reported Ready, idle and not
  compiling. The available tool list still contained no `resdb_automation_v1`.
- `manage_tools(action=sync)` returned `Failed to sync tool visibility from Unity
  (No tool data returned from Unity)`. This is the first anomaly for the connected
  discovery attempt; no retry or reconnection followed.

## Result / next

No optional-tool discovery or enablement evidence was produced. The stopped
transport/sync evidence remains immutable, but it is no longer a release gate.
Future work must use the registered core ResDB tools and formal Service/Editor
interfaces; it must not revive this custom registration attempt. The installed
optional package is a separately owned dormant candidate and requires an explicit
later retirement decision if it is to be removed.
