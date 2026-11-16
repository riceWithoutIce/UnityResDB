# TASK-345: freshness proof bounded attempt

## Status

FUNCTIONAL FAIL / STOP — `STOP_FIRST_ERROR`; `Evidence COMPLETE_FOR_ATTEMPT`。本次未证明 fresh，未修复或归因具体 observation gap。

## Execution Profiles

- Execution mode:现场最小只读 freshness 尝试。
- Coder: `resdb.coder.standard`；Verifier:独立 `resdb.verifier.standard`（待执行）。
- Model: `gpt-6.1-sol`；reasoning 继承，确切后台等级不可确认。
- Target: `ResdbTest_0@756321b28ad34287`；路径、Unity `2022.3.62f3`、`idle/ready_for_tools` 匹配。

## Authorization

- 本轮“同意授权”只覆盖这一最小只读 freshness 尝试；不推导维护授权。
- 唯一写入为本任务卡及计划进展；除已列 4 次资源读取及 1 次受限 `set_active_instance` 路由选择外，未执行 Unity、Service 或 MCP 后续操作。该路由选择仅为必要身份绑定，不是产品或配置写入；未修改产品、配置、资源、包、manifest 或现场证据。
- 未执行 Full/Recovery、资源、scope/profile、Custom Tools、Service 或 Unity 操作；未重试、重连、切端点或启动/停止进程。

## Acceptance and stop rules

- 核心调用边界：2 次（`resdb_status` 成功；`res_get_base` 对 exact GUID `5a91c87dea0c4a638cfdf2cd5fc08b14`，`require_fresh=true`）。
- UnityMCP 核对：4 次资源读取 + 1 次受限 `set_active_instance` 路由选择；该路由选择是必要身份绑定，非产品/配置写入。目标身份与路径匹配后执行核心调用。
- 首个完整 tool envelope 出现 `isError=true` 即停止；不追加末次 status、重试、重连或端点切换。
- 源码契约中的 `freshness_required` 仅用于解释现有证据，不延伸现场操作授权。

## Result

`resdb_status` 返回：`project_id=70c8159b-a5f8-4eb2-bbc7-ee1f8eee8e1b`，`instance_id=367f2a05086801109d69dbbced27bea6ab67b48e8235cfb46b278554a12dcbdb`，`config_hash=d0f498099b7e6e738de9e35c104eae61f7996e1e97d5119e0418ce2e06f05b09`，`generation=d445e1a3-94cc-4734-af29-c7ae51cf1024`，`available=true`、`published/BaseOnly`；`Assets/ResdbSmoke` 的 Material/Animation coverage `complete=expected=2`。Freshness 仍为 `unavailable/observation_gap`，`watermark_state=not_observed`。

`res_get_base` 的完整返回为 `isError=true`，content text：`An error occurred invoking 'res_get_base': freshness_required: Base freshness is not observed.` 无 `structuredContent` 或 freshness object。未观察到 HTTP 502。该失败只证明本次未取得 fresh 证据，不证明或修复具体 gap。

## Evidence

原始证据完整保留于 [`task344-freshness-attempt-20261114T081732366Z`](../../.codex-artifacts/task344-freshness-attempt-20261114T081732366Z)：`Result.md`、`summary.json`、`FIRST-ERROR.json`、`manifest`、`all-raw-responses` 及完整响应文件。调用边界和首错停止均以该目录为准。

## Next

等待独立 Verifier；后续任何 Full/Recovery、producer/gap 归因、资源或配置操作须另行明确授权。TASK-343 与 TASK-344 结论保持不变。
