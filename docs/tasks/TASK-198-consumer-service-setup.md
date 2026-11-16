# TASK-198: Consumer initialization and Service readiness

## Status

DONE / ATTEMPT B PASS — 2026-11-05. Initialization identity, one Formal Base activation and screenshot-backed Service Ready are verified. The first shared-file STOP remains preserved. User initialized once overall; attempt B did not repeat initialization or restart Unity. Parent: TASK-197.

## Execution Profiles

- Execution mode: session. User owns both Unity actions; operator performs bounded read-only file/process checks and records evidence.
- No product implementation, Coder/Verifier dispatch or build is proposed. Actual runtime model/reasoning metadata is not independently verified.

## Objective and scope

- Establish a fresh project-local binding and lightweight Service in the user-created ResdbTest_0 consumer, then explicitly activate `formal_base/v1`. Do not transfer identities or generated state from previous projects.
- Exact target, Unity session, installed release and input hashes are bound in `.codex-artifacts/task198-consumer-service-setup-20261105/`. Evidence remains inside the development repository. The installed candidate is `task191-owner-repair-20261105`, package 0.3.0-preview.1, with Unity 2022.3.62f3.
- User clicks Initialize Project once, reports outcome; operator reads only the selected project's ResDB settings/control/status/owner/session/profile records and exact related process metadata. Once initialization passes, user selects Formal Base and submits Request Profile Change once with confirmation; selection alone is insufficient.
- Initialization may create authoritative ProjectSettings/UnityResDBSettings.json, a new project/instance/config binding, observation/import queue and lightweight Service state under Library/ResDB. Profile activation may create its project-local request/claim/ack/active records. These declared new-target effects are authorized; operator does not write those records directly.
- Automated readiness observation totals at most 60 seconds across both phases; human response time is separate. Snapshot-based readiness evidence is not continuous freshness proof. Stop at first unexpected error/identity drift; no retry/restart/recovery or reset.

## Protected boundaries

- No installation, test-asset creation, scope transition, source changes, Index/Full, Pause/Resume, recovery, MCP registration/connection/query or tool-driven Unity action. No external project/global settings changes or reads of the old production target.
- Preserve original errors and partial generated state on failure; no cleanup/delete/termination to manufacture readiness. Installed runtime, package dependency, original assets and Unity version remain protected. Unity remains owned by the user; the initialized Service remains project-owned until normal Unity shutdown.
- Existing TASK-195 STOP is unchanged; no historical acceptance or unused budget transfers here.

## Acceptance

- [x] User authorized the target/actions; one matching Unity session and installed package/runtime admission bound before prompting Initialize.
- [x] One user initialization succeeds; settings, binding, Unity session and Service owner identities agree and no unexpected worker/index request exists.
- [x] One user profile activation acknowledged successfully; active identity is formal_base/v1 and consistent with Service state.
- [x] Bounded readiness check confirms Service Ready and idle controls, with exact evidence/limitations and protected input comparison recorded.

## Verification and result

Use only scoped file JSON/hash and current related-process metadata checks. No test suite or live query. Readiness observation <=60 seconds in aggregate; user UI wait excluded. No owned background monitoring helper is required. Record actual actions, identities, first error if any, input drift and remaining resources. User-level no-compilation-error confirmation and screenshot from TASK-197 remain the separate compilation/UI evidence.

Functional verdict: PASS for authorized attempt B. Evidence status: COMPLETE for initialization identity, profile activation and user-UI readiness. Terminal first-attempt STOP is retained; Base publication/query and freshness acceptance remain NOT RUN.

### First attempt result — 2026-11-05

- User reported one Initialize Project click with no error. Initial read-only inspection found new authoritative settings, a formal project binding, an open Unity session, a Service owner and status. These records agreed on the newly created project/instance identity; status showed no active generation, no completed first Full, worker_phase none and no last_error. The matching Service process was a child of the admitted Unity PID and ran the installed executable with the selected project and --formal-base. These initial observations are tool-output snapshots, not a completed structured acceptance or continuous-readiness proof.
- During structured snapshot capture at 10:17:06.0398398 UTC, .NET File.ReadAllBytes failed on control/external-v1/status/project-service.json with a sharing violation. The check stopped at 10:17:06.1133487 UTC after 0.0721049 seconds; no retry, reconnect, profile request, recovery, Index, target write or process termination followed. Settings, project binding and editor-session byte snapshots preceding the error remain retained in the initialize/ evidence directory; the original result.json and original check-state.ps1 remain unchanged.
- The initial inventory command also reported the absent requests directory; before any commands this absence is expected and does not indicate an initialization failure. It did not cause the structured STOP.
- Local reader diagnosis: the task helper used File.ReadAllBytes with restrictive default sharing. Product atomic-file code uses replacement, and existing production readers explicitly permit delete sharing. A small repository-local held-writer fixture reproduced the old read's IOException and passed exact-byte/JSON capture with a one-open FileStream using ReadWrite|Delete sharing. This proves the local reader-sharing limitation; it does not identify the exact live lock holder or establish a product defect.
- Prepared check-state-sharing-v2.ps1 plus read-shared-record.ps1 and validated syntax and one local sharing control. No consumer reread was used for this fix. The new helper keeps one read attempt, the existing one-MiB bound, snapshot JSON parsing, identity/protection checks and finally-disposed streams; it adds no retry/wait/recovery behavior. New attempt output is distinct (attempt-b-*). Evidence: local-sharing-control-result.json and local-sharing-control.json; original errors remain intact. No helper remains running; the project Unity/Service remain user/project-owned.

### New attempt B — authorized 2026-11-05

- Recheck the same selected consumer with the locally validated sharing-aware reader, into new attempt-b-* evidence. Do not reinstall, restart Unity, repeat initialization, reset or change scope. Fresh process/identity admission must still agree with the original selected consumer and Unity session.
- If initialization checks pass, continue the originally proposed single human Formal Base profile request, then capture its active/ack records and ask the user to confirm displayed Service Ready. Total new automated observation allowance <=60 seconds, no inherited unused time; first anomaly stops this new attempt without retry. User wait is separate.
- No additional control action beyond that one profile activation, no MCP, worker/Index/Full or freshness acceptance. A future PASS cannot replace the first attempt's STOP.

### Attempt B initialization identity result — 2026-11-05

- Pinned sharing-aware check ran once and returned INITIALIZATION_IDENTITY_PASS in 0.7148817 seconds. No new initialization, restart, target write, MCP call or index submission occurred. New grant and evidence are `attempt-b-authorization.json` and `attempt-b-initialize/` under the task evidence root.
- Recomputed instance from the selected checkout and newly created project ID matches the binding. Settings scope, project/instance across binding/session/status/owner, session/config consistency, exact Unity PID/start/path and exact installed Service executable/parent/command/start all pass. Service owner lease was active and its sampled heartbeat age was 1.1600591 seconds. Exact identities remain in ignored evidence.
- Protected package manifest, package lock, Unity version and active-runtime pointer match the pre-initialization hashes. No pending requests/claims, active generation, first-Full completion, worker phase or last_error was observed. The status record's idle `stopped` value is not used to infer Service transport readiness; UI confirmation remains required. This is snapshot evidence, not continuous freshness acceptance.
- User has now been asked to select Formal Base and submit Request Profile Change once, then report its result and displayed Service Ready. Remaining new automated observation budget is 59.2851183 seconds; human interaction time is separate. No separate permission is requested within the accepted attempt-B scope.

### Attempt B final result — 2026-11-05

- PASS. User supplied a screenshot showing the selected ResdbTest_0 path, Service ready (query transport confirmed), no first index / Idle, Current Formal Base (formal_base/v1), activation epoch 1 and Last result Activated. It also shows completion 2026-11-05T10:22:01Z. Screenshot is retained byte-for-byte in `attempt-b-service-ready-formal-base.png` with SHA-256 in `attempt-b-conclusion.json`.
- One sharing-aware profile snapshot check completed in 0.7568814 seconds. Together with initialization checking, total automated observation was **1.4717631 seconds**, below the new 60-second budget. Human interaction time is excluded. Full phase snapshots and process identities are in `attempt-b-initialize/` and `attempt-b-profile/`.
- Active record and acknowledgment both resolve to formal_base/v1 with registry configuration SHA-256 `ed85f7627aac8fd938415ed455066a1e4a321f15593b88c4a4fe7d5031fbd307`, epoch 1. Ack disposition is activated with no error; its target/active/project/instance/config/package fields match the captured binding and active record. Raw active and ack JSON match their compact UTF-8/LF canonical serialization. Exact command identity stays in ignored evidence.
- Across both phases, project/instance/config/settings, Unity PID/session and Service PID/launch identities remained equal. Owner heartbeat sequence advanced 1581 to 2021; final sampled age was 1.5377829 seconds. This supports sampled owner liveness, not continuous observation/freshness. Status is idle, worker none, no generation, first_full_complete false and last_error empty. No pending requests/claims or project MCP registration was present.
- All four protected package-manifest/package-lock/Unity-version/active-runtime hashes match pre-initialization admission. Operator made no target writes. Attempt B used zero new initialization, restart, MCP, query, Index/Full, retry, recovery or reset; one user profile activation completed. Original attempt STOP and reader/local-control evidence remain unchanged.
- Service Ready is screenshot-backed user UI evidence; operator performed no independent query/transport probe. No Base publication, functional query, representative assets, continuous freshness, performance or release acceptance is claimed. No owned helper/connection/stream remains running/open. User Unity and its project-owned Service remain running under normal project lifecycle ownership.
- Result: `.codex-artifacts/task198-consumer-service-setup-20261105/attempt-b-conclusion.json`. No broader tests or independent review are required by this session-mode operational card; no product source changed.

## Next

Actor: User/Planner. Action: align minimal independent synthetic Material/Animation test inputs and expected Base facts, then the bounded first-index/query acceptance scope. Do not submit Index before that input/scope agreement. No legacy fixture or production data is migrated implicitly; keep ResdbTest_0 solely a consumer-test project. TASK-198 is complete; leave Unity open unless the user chooses normal closure.
