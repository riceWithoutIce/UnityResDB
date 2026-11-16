# Optional precompiled MCP automation

This independent Editor package exposes the narrow tool
`resdb_automation_v1(request_json: string)`. The request is JSON data, never C#.
It contains six actions: `qualify`, `inspect_assets`, `copy_material_once`,
`get_result`, `query_submit`, and `query_result`.
The only asset mutation is one synchronous `AssetDatabase.CopyAsset` for a
Material. There is no save, refresh, rollback, delete, compiler or generic dispatch.

## Prerequisites and enablement

Use an already installed Unity 2022.3 Editor, the matching ResDB formal-observation
protocol, Newtonsoft JSON 3.2.1, and the separately installed MCPForUnity Editor
10.3.1-beta.11 (`e2fd09c71644d1d9fa1ae134526ce913cbf97536`). The qualified Python
metadata was `10.3.1b20261019184847`. There are no automatic dependencies or
downloads. The core ResDB package does not reference this adapter, and this adapter
reads copy control files directly. Queries use a fixed reflection bridge to the
existing internal product runner; no public core API or core assembly changes.

The Editor-only assembly references `MCPForUnity.Editor` and `Newtonsoft.Json.dll`.
Install only after those existing prerequisites have been checked. Tool metadata is
`AutoRegister=false`, `Group="testing"`, `RequiresPolling=false`. No adapter source
writes EditorPrefs. Existing MCP discovery can itself initialize the shared
`MCPForUnity.ToolEnabled.resdb_automation_v1` preference to false. Enabling the tool,
client visibility, global metadata collisions, actual installation and transport
behavior need separate live qualification. Global definition lookup is not project
authorization; every request independently checks the exact Editor target.

## Strict request contract

Every request is an object with `schema: "resdb-automation-request-v1"` and `action`.
UTF-8 input is at most 32768 bytes, nesting at most 12; duplicate/unknown/missing
fields, comments, non-JSON quotes, trailing input and invalid scalar types reject.
Paths use forward slashes, stay below the exact canonical project root, and reject
traversal, drive/device names, alternate streams and existing reparse ancestors.
The caller obtains all identity values and digests from its own authorized target;
the adapter contains no fixture paths, resource GUIDs or machine paths.

`qualify` has only `schema`, `action`, `target`. Its target has `root` (absolute),
`unity_version`, `process_id`, `process_start_unix_ms`. It returns those checked
values, an independent adapter `domain_id`, and a `qualification_id`. Qualification
means identity only, not freshness or permission to copy. Exactly one qualification
is retained in memory per adapter domain. It expires after **120000 ms monotonic**
time; issuing a new qualification supersedes the previous one. Reload invalidates
it. This allows ordinary AI orchestration delay while preserving the existing
observation fence. No qualification auto-extension or heartbeat exemption exists.

`copy_material_once` has exactly these fields:

| Field | Content |
| --- | --- |
| `schema`, `action` | As above; action `copy_material_once` |
| `target` | Qualification target plus exact adapter `domain_id` |
| `qualification_id` | Current UUID from qualification |
| `operation_id` | 1–64 lowercase ASCII letters, digits or hyphens |
| `expected` | Fields listed below |
| `assets` | Fields listed below |
| `destination` | New `.mat` path below existing `Assets/` parent |

`expected` fields are `project_id`, `instance_id`, `config_hash`, `producer_epoch`,
`queue_epoch`, formal producer `editor_session_id`, `head_sequence`, `generation`,
`active_sha256`, `applied_sha256`, `head_sha256`, `deadline_unix_ms`. UUIDs use
lowercase D form; digests and resource GUIDs are lowercase hex. Domain identity is
independent of the formal producer's Editor session ID. A UTC deadline and the
monotonic qualification lifetime must both pass after durable reservation and
immediately before the native effect; a UTC clock jump cannot extend qualification.

`assets` has `material`, `animation`, `texture`, `sample_property`, `sample_value`,
`event`. Each asset has exactly `path`, `guid`, `file_id`, `sha256`, `meta_sha256`.
File IDs are Material 2100000, Animation 7400000, Texture2D 2800000. All paths and
GUIDs are distinct. Material `.mat`, Animation `.anim`, and Texture2D png/jpg/jpeg/
tga/psd/tif/tiff/exr/bmp paths are accepted. Serialized asset files are bounded to
8 MiB and meta/control records to 32768 bytes. `sample_value` is a finite float.
`event` has `time`, `function`, `string_parameter` (empty allowed), `float_parameter`,
`int_parameter`, `message_options`, `reference_guid` (the expected texture GUID).
The clip must have exactly this one event and all three assets must be clean.

The guard checks exact producer tuple/PID/start, observing state, head/revision,
head/applied/active digests, caught-up watermark and chain binding, active successor
and database digest, current gap absence, consumed-or-absent valid mutation window,
empty requests/claims and file/meta/catalog destination absence. It rereads the
decisive producer/head/applied/active/gap/window/deadline/dirty/destination guards
after reservation. Legal heartbeat progression is accepted; heartbeat sequence
regression or same-sequence content drift rejects. It does not recompute the full
observation chain, scan a database, establish the Service monotonic lease, or equate
`observing` with fresh. The Service's five-second gap latch is unchanged.

## Single effect and owned outcomes

The exact UTF-8 bytes of the incoming `request_json` string define
`request_sha256`; whitespace and key order matter. Preserve the original string
and operation ID. Journals live only at
`Library/ResDB/mcp-automation-v1/operations/<operation_id>/`:

1. Hold an exclusive handle on the retained, adapter-owned `gate.lock` file.
2. Create/flush a new `reservation.json` with target, operation hash and destination.
3. Reread the complete final guard, record effect entry **in memory**, then copy once.
4. Check the result and create/flush `result.json`.

Reservation is intent and is **not** evidence that the effect started. No write,
await, compiler discovery or fallback runs between the final guard and CopyAsset.
Files and Unity are separate systems: this is not a distributed atomic transaction,
and external file races cannot be eliminated by a final reread.

Results are `completed`, `rejected_not_executed` or `outcome_unknown`.
Any false/throw/response loss/post-copy mismatch/terminal persistence failure is
conservative. A reserved/partial/corrupt/missing-terminal operation never replays;
the exact destination stays attributable to its owned directory. A conflicting
payload for an existing ID rejects. A same-ID/same-hash completed request returns
its history. Any unresolved operation blocks a new operation in that target.
There is no compensating delete, rollback, save or refresh. A caller timeout is
not cancellation; do not automatically replay or reconnect after an unknown result.

The fixed journal retains at most 128 operation directories and one lock file;
capacity, foreign entries, reparse paths or ambiguous ownership fail closed.
The adapter never silently evicts evidence. Successful records remain owned;
capacity cleanup/reconciliation must be an explicit later maintenance operation.
File handles are scoped and disposed on every path. Domain/process reload closes
the OS handle but retains operation records, so recovery never infers no-effect
from the absence of a running caller.

`get_result` has exactly `schema`, `action`, current `target` (including current
adapter domain), `operation_id`, original `request_sha256`. It verifies the caller's
current exact target and the stored root/ID/hash binding. Stored domain/producer may
be historical. It performs no health query, copy, lock/directory creation or repair;
an offline producer does not prevent disclosure of a historical result.

## Evidence and remaining work

TASK-335 checks compile these exact sources against actual existing Unity/MCP
assemblies. Offline controls use the actual parser, guards, hashes, paths, durable
files, reservation, result and reload logic; only the explicit Unity/time native
boundary is substituted. Those checks do not establish installation, discovery,
main-thread runtime behavior, callback maintenance, performance or fresh queries.
Guard hashing and CopyAsset are not proven to fit five seconds.

The adapter now provides precompiled qualify/inspect/copy/result/query routes.
Existing TASK-331 client scripts still need to select this route instead of their
earlier native snippets. No live client routing or installation was changed here.
Run `python Tools~/verify_package.py --output <new-output.json>` for the isolated
package inventory/metadata/source seal. It does not install or contact Unity.

## Readonly inspection

`inspect_assets` has exactly `schema`, `action`, `target` (current domain), `assets`
and `destination`. Asset and destination fields have the same contract as copy.
It shares the actual clean/GUID/fileID/semantic/event/source/meta checks and verifies
file/meta/catalog destination absence. The result attests the validated inputs,
exact target and request SHA256. It does not qualify freshness, inspect a database,
read producer health, create a journal/directory, start a query or copy an asset.
It does not require or renew a copy qualification token.

## Nonblocking product queries

`query_submit` has exactly `schema`, `action`, current `target`, `operation_id`,
`binding`, `query`. `binding` has `project_id`, `instance_id`, `config_hash` and
`record_sha256`, all exact expected values. The last digest covers the complete
canonical product configuration record, not just its compatibility projection.

`query` always has all eight fields, including explicit JSON nulls for unused ones:

| Operation | guid | query / resource_type | limit / cursor |
| --- | --- | --- | --- |
| `status` | null | null / null | null / null |
| `get_base` | 32 lowercase hex | null / null | null / null |
| `search_base` | null | nonblank text ≤512 / null, Material or Animation | 1–200 / null or base64url ≤4096 |
| `base_dependencies` | 32 lowercase hex | null / null | 1–200 / null or base64url ≤4096 |
| `base_references` | 32 lowercase hex | null / null | 1–200 / null or base64url ≤4096 |

The remaining fields are `require_fresh` (boolean) and `expected_generation` (null
or lowercase UUID). The product's `Start` handles status/get; `StartPage` handles
the three page operations. Expected generation is a **response relationship check**,
not a server-side generation pin. The adapter checks it for status/get; the product
also checks it for pages. A mismatch is a fault, never successful evidence.

The fixed bridge resolves only the unique loaded `RiceWithoutIce.UnityResDB.Editor`
assembly and these known internal types/members:

- `UnityResDBExternalControlStore(string,string)`, explicitly `(root,null)`, and
  `TryReadConfiguration(out UnityResDBExternalProjectConfiguration,out string)`.
- Configuration readonly getters `ProjectId`, `InstanceId`, `UnityVersion`,
  `ConfigurationHash`, `RecordSha256`, `IsFormalBinding`, and
  `MatchesProject(string root,string actualUnityVersion)`.
- `UnityResDBFormalBaseQueryRunner.Start` and `StartPage`, returning `Task<string>`
  with exact qualified argument types, cancellation token and null optional transport.

Missing/ambiguous/changed signatures refuse. No caller chooses an assembly/type/
member. No old `UnityResDBExternalQueryRunner`, UI window/field/method, adoption,
supervisor, service startup or runtime C# compiler is used. Reflection qualification
is lazy on the query route and never runs inside copy guards. Configuration read
is the product's pure read path; actual Unity version must match. The complete
record binding is checked on submission, duplicate disclosure and result disclosure;
missing/malformed/changed binding refuses without repairing or adopting it.

Submission reserves a domain-owned slot before the sole core Start call and returns
pending state with `operation_id` and exact original-string `request_sha256`.
There is one in-flight query and at most **8 retained slots**. Capacity refuses;
no old result is silently evicted. A same-ID/same-string request returns its owned
state, a conflicting request refuses, and no fault or pending outcome automatically
retries. Query slots are separate from durable copy journals and never mutate assets.

The observer awaits the actual task off the Editor context, captures the complete
original successful response string (maximum **8 MiB strict UTF-8**, up to 64 MiB
across slots, with additional UTF-16/runtime overhead), and settles/disposes its CTS
without requiring polling. It never blocks the Editor with Wait/Result. Core wire
validation and its 15-second linked query budget remain authoritative. Task failures
retain the original exception full type/message. This core seam does not expose the
original failed wire bytes; `wire_response` is null when no response was supplied.
An adapter generation fault retains the complete bounded successful wire for diagnosis.

`query_result` has exactly `schema`, `action`, current `target`, `operation_id`,
original `request_sha256`, and `binding`. It never starts/retries a query or creates
files. It rechecks current full binding before exposing pending or terminal data.
States are pending/completed/faulted/cancelled; `generation_matches_expected` is
null until the relationship is known or when no expectation was supplied.

Before domain reload or Editor quit the tool closes submission, requests cooperative
cancellation for every outstanding owner, and disposes its CTS. The existing task
observer still observes eventual faults if execution continues. Reload discards
domain slot ownership; an old token cannot be adopted by a new domain or re-submitted
by a result read. Cancellation/reload never proves a readonly query was not sent.

TASK-336 offline controls execute this actual parsing/inspection/ownership logic with
explicit native/core-edge substitutes. Separate checks exercise the real fixed bridge
against exact-signature contract fixtures, and qualify actual installed core assembly
metadata without invoking a constructor or method. Those are distinct evidence classes;
no named-pipe query, actual core execution, live result or end-to-end timing is claimed.
