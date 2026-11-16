# TASK-214: Recovery live acceptance

## Status

STOPPED / PRECONNECTION PARENT LAUNCH ERROR — 2026-11-06. Parent tasks: TASK-212 (stopped) and TASK-213 (local tooling PASS). Local wiring/review and fresh read-only admission passed. Parent used a relative observer output argument instead of the sealed absolute argv; observer refused path_not_absolute. No connection/call/recovery/Full occurred. Collector closed cooperatively; protection closeout passed. This attempt cannot resume its unused budget.

## Execution Profiles

- Execution mode: subagent.
- Coder: resdb.coder.standard, only for task-owned local wiring if executable paths need rebinding.
- Verifier: resdb.verifier.standard, read-only review of changed local wiring after stable Coder handoff; reuse TASK-213 review for unchanged code.
- Reasoning: inherit owning main session at dispatch; disclose unavailable backend metadata, no silent model substitution.
- Parent coordinates user-operated live sequence, canonical gates and closure. No delegated role accesses the target or starts Unity.

## Objective

Under a new evidence root and fixed budget, validate that explicit observation recovery preserves the admitted Service, requires a new baseline, and one subsequent manual Full establishes same-epoch applied/caught_up freshness. Use TASK-213 canonical phase1 derivation and repaired final snapshot comparison. Evidence class is `LIVE_STDIO_PROTOCOL_NOT_REGISTERED_AI`; this is not registered-AI acceptance.

## Exact target and installed candidate

- User-created target: `G:/RiceProgram/Test/ResdbTest/ResdbTest_0`; Unity 2022.3.62f3. No ZT/FixtureProject operation.
- Expected project_id: `70c8159b-a5f8-4eb2-bbc7-ee1f8eee8e1b`.
- Expected instance_id: `367f2a05086801109d69dbbced27bea6ab67b48e8235cfb46b278554a12dcbdb`.
- Expected config_hash: `08aebaac62c2ebc8c662c10a16d70b797cbf63d265adc0fcb340b3c5c152294c`.
- Old generation: `3961a07f-e1df-4485-acd3-1ac97de947af`; old build_epoch: `175b66d8-e607-454e-9e8d-d7952dbd0ccf`.
- Already installed candidate: `dist/0.3.0-preview.1-task209-recovery-reader-path-20261106`; installed by TASK-212. No install, activation, package/config change or backup/install cycle is included here.
- Release manifest SHA256: `23ce1b453827a89875da2d89a6f2176571bf24960168706470b14e548fb6b764`; runtime manifest SHA256: `35ac4da0f9423fd636d0af86a36c7c1f8fbd38f0df694371a57eaf1de2642635`; shipped Recovery.cs SHA256: `a43f226ced9b486b93f9d59e569b3147b15825992dbcf743d350384be4845f47`.

These are historical admission expectations, not claims of current target state. Recheck exact identity, full installed inventory/ownership, package binding and old payloads before connecting. TASK-211 historical publisher evidence warnings remain; this task cannot retroactively repair them.

## Scope and immutable evidence

New sole evidence root: `.codex-artifacts/task214-recovery-live-acceptance-20261106/`. No reuse/overwrite of TASK-212 or TASK-213 configs, gates, snapshots, responses, STOP records or conclusions. New local generated outputs must use a new run-owned root, with create-new semantics and explicit source/config pins.

Reuse the TASK-213 reviewed prepare/snapshot/prior helper and TASK-212 reviewed driver/parser, observer, read-shared adapter and required recovery collectors. Pin source and all direct dependencies before execution. Driver SHA256 remains `570c20439c798d672b7fb0b5aff03113a9548110d482ba0a45fe68d13713a59e`; parser `466d5ec902c41df6242294bb5bda27d7a0e65c8fd21cabbc7f4f60672af17093`; observer `bef96862939ffa01e769d4b6b072706f713bb5d5867088982b7a28a5ba71d3da`.

Local preparation after card authorization: copy only required tools/dependencies, rebind task-owned evidence paths and emit exact launch commands. Source/template lookup, output-root isolation and pin generation must remain coherent after copying. Before any target access, changed executable wiring receives one bounded generated-only end-to-end control of its actual command entries plus independent narrow review; unchanged adequate TASK-213 checks are not rerun merely for a new number. Local development self-check budget: at most three focused entries, ten minutes per command and twenty minutes cumulative. Preserve failures; no SDK, network, new framework or product changes. Missing/rejected tooling prevents live admission. A stable `tooling-result.md`, pins and exact `launch-commands.json` are mandatory before live execution; this proposal does not claim that bundle already exists.

The whole operational grant, if approved, covers local preparation/review followed by this one live attempt. No intermediate per-stage authorization is needed within that grant; ask only for necessary user UI interaction. No live restart, close/reopen, reconfiguration or reinstallation is included. If Unity is closed, report the prerequisite rather than launch it.

## Read-only admission and phase1 proof

1. Parent captures a bounded fresh target snapshot with raw records, byte lengths/SHA256, protected inputs/scope/profile/registration, package/runtime, old generation/database, immutable diagnostic/recovery history, control/worker sets and current process identities. Reject reparse escape, unknown ownership, in-flight requests/claims/workers, identity drift or incompatible canonical evidence. Do not scan other projects or unrelated assets.
2. Bind running Unity and Service PID, OS start, executable path, parent relationship, launch identity and current producer session/epochs. No OS/heartbeat fact is taken from the historical fixture. Require current live continuity separately from captured-at factory freshness.
3. TASK-213 factory only admits its reviewed narrow branch: healthy `observing` producer, matching active owner/status/editor identity, old generation, empty current journal/head, no applied receipt and no current-epoch service gap or producer diagnostic. Derive full unavailable/baseline_required proof with actual current session/producer/queue IDs from sealed canonical records before any connection. The new snapshot may retain the existing `task212-snapshot-v1` schema and `reopened` stage label as a tool compatibility format; that label does not claim a restart occurred in TASK-214.
4. If producer is already gap/stale, journal is nonempty, current applied state exists, or another factory requirement fails, STOP before recovery/connection. Do not use null epochs/observation_gap template, erase diagnostics, reset the queue, reopen Unity or broaden the factory automatically. This card intentionally does not include an inherited-gap admission branch.
5. Seal actual `prepare --snapshot <new sealed snapshot> --snapshot-sha256 <digest> --output-root <new run root>` and `gate --phase 1 --output-root <same root>` entries. Arbitrary `--proof` cannot publish phase1. Do not derive expected proof from a tool response. If control output is occupied, STOP; do not overwrite or delete it.

## Fixed live sequence and budget

One stdio connection, exactly four planned `tools/call` requests, no retry/reconnect. Initialization/notifications and one `tools/list` handshake are retained separately and consume no resource-query quota. No extra status, Validate, registered-AI tool or UI Query is included.

1. Start reviewed observer and required recovery collector, admit their readiness, then start sole stdio connection. Call1 `resdb_status({})`: exact old Base with full canonical-derived unavailable/baseline_required freshness and current IDs. Any unexpected response stops.
2. Parent opens the recovery instruction only after phase1 and observer gates pass. User clicks `Project Control → Index → Re-establish Observation` once. Require command/owner-bound success, one new producer/queue epoch, baseline_required, same Unity/Service identity, no automatic worker/Full and unchanged old Base. Recovery uses existing 30s product semantics; parent waits at most60s for terminal evidence. Do not repeat recovery.
3. Parent independently validates canonical recovery chain and seals phase2 proof before Call2 `res_get_base({guid:"5a91c87dea0c4a638cfdf2cd5fc08b14",require_fresh:false})`: exact old Material stored payload with recovery epoch/baseline_required and no enrichment job.
4. After phase2 gates pass, user sets `Configured stop budget (s)=120` and submits one `Full Rebuild` (or `First Full Index` if that is the actual button). Observe at most180s. Require exactly one attributable worker request/new generation and same-epoch publication/application chain. No second Full, Retry Service, Pause/Resume, second recovery or cancellation operation is included.
5. Mandatory canonical post-Full gate: parent identifies actual job_id and seals `jobs/<job_id>/{fence,prepared,applied,lifecycle,result}.json`, referenced generation/manifest/receipt and exact digests. Independently verify fence→prepared→applied, source/epoch/watermark/generation binding, complete coverage and stored payloads. Snapshot's default file set alone does not prove this chain. A missing link stops before phase3; never infer chain success from a query.
6. Publish independently constructed phase3 proof, then Call3 `resdb_status({})`: new generation, same-epoch fresh/caught_up, applied=observed watermark and canonical applied generation/receipt digest.
7. Call4 `res_get_base({guid:"69d0a4f6256c41d7be0674095f08d181",require_fresh:true})`: exact complete Animation payload including nonempty event objectReferenceParameter, same-epoch fresh/caught_up, no enrichment job.
8. Final30s read-only observation. Close stdin/bridge and cooperatively stop/join owned observer/collector/driver. Run repaired final snapshot/prior comparison and exact protected-state, process, worker/control and canonical publication checks. No query after Call4. Leave user Unity open.

Each call has30s, cumulative tools time120s; human waits excluded. Existing driver phase limit1200s, observer total3600s and 0.25s sampling/five-second continuity rules stay unchanged. Do not restart a phase, refresh admission after connection or reconnect to evade expiry. OS/epoch/observation checks at gates use bounded files/process evidence, not extra tool calls. Samples do not prove absence of every transient.

## Protected state and permitted external effects

After explicit operational authorization, permitted target writes are only those naturally owned by the one user recovery (declared development observation progress reset/new epoch/history), one user Full (worker/publication/application/new selected generation), and ordinary existing Unity/Service heartbeat/owner activity. Parent tooling writes only its repository-local evidence. No direct parent edits to consumer queue/state.

Protect resources/meta, settings/project/config identity, scope/profile, package/runtime pointers and payloads, MCP registration and all old immutable Base/history. The sole intended active-generation change is attributable to the authorized Full. No tool should promise byte preservation of ordinary active heartbeats or that intended selection change; bind their identity/transition instead. No candidate build/publish/install, source change, cleanup, lock rewrite, hidden reset, permanent deletion, automatic recovery/Full or other project action.

## First anomaly STOP and ownership

First unexpected response/error, hash/identity drift, new continuity gap after admission, malformed read, unapproved control/worker, timeout, missing chain or closure failure stops the attempt. Preserve initiating error/raw evidence and withdraw pending UI instructions. Never retry, reconnect, substitute old proof, rewrite a failed gate, kill foreign/product processes or silently consume leftover quota in another run.

Parent owns bridge/driver/observer/collector children, handles, streams and local gates through closure on success, failure or cancellation. Join/close all owned resources; if closure fails, record exact PID/object, owner and bounded next action without claiming complete cleanup. An active product worker remains product-owned; report its attributable identity and pending state, do not terminate it to force closure.

Repository development maintainer owns retained task evidence until explicit retirement. Product/installer owners retain installed runtime, queue/history and generations; old Base/backups/candidates keep their prior declared evidence/rollback ownership. No cleanup of old artifacts is authorized and no retained object may become unmanaged. This task creates no ambient development MCP registration.

## Acceptance and classification

- Fresh canonical admission and strict phase1 proof pass before connection; installed candidate and protected bindings remain exact.
- Recovery preserves Unity/Service identity, yields new epoch and baseline_required, and starts no automatic Full.
- One manual Full yields exactly one attributable worker/generation and independently verified same-epoch fence/prepared/applied chain.
- Exactly four complete payload/freshness comparisons pass, final require_fresh succeeds, final observation/protection/closure pass.
- Functional verdict: pending. Evidence status: pending. Confirmed payload/recovery/publication/freshness/protection violations are functional failures. Missing prerequisite or tooling-only STOP is BLOCKED or INCONCLUSIVE/PARTIAL for untested product behavior. Retain historical TASK-211 warnings distinctly.
- PASS is limited to this target/candidate/epoch/sequence. It does not prove registered-AI invocation, automatic maintenance, scale, performance, long-term stability or release readiness.

## Next

Completed: concrete new operational proposal; repository documents only, no actual target or live process accessed.
Next actor: Parent.
Next action: perform authorized fresh read-only admission using the reviewed new tool bundle. No product reinstall or normal Unity restart is planned.

## Local tooling closeout — 2026-11-06

Functional PASS / Evidence PASS for generated local wiring only. Tooling result and independent review are retained at task evidence `tooling-result.md` and `tooling-verdict.md`. Five generated wiring cases and complete strict fake four-call entry passed. Source26 pins and stable-seal161 entries match. No target/process or live query accessed. No local child/stream remains live. Whole-attempt Unity/Service identity must remain bound from fresh admission through final closeout, independently of final snapshot's postfull prior comparison. Post-Full canonical job-chain verification is a mandatory parent gate, not a bundle-supplied proof.

## Operational STOP and closeout — 2026-11-06

Functional verdict: INCONCLUSIVE for live consumer recovery/Full/freshness. Evidence status: PARTIAL. Fresh canonical admission and155 package/246 runtime inventory checks passed. Parent incorrectly launched observer with relative output rather than sealed absolute command args; observer stopped before ready/connection with RuntimeError('path_not_absolute'), exit1. No product defect is established. No retry, bridge/driver connection, tools/call, recovery or Full. Recovery collector was stopped cooperatively, exit0 STOPPED_ON_REQUEST; no task-owned Python survivor. All56 protected files, admitted Unity/Service start/session/launch identities, epochs and old generation were unchanged at post-stop check, with no pending controls.

Complete report: task evidence `conclusion.md`, admission receipt and `live-attempt/stop-closeout.json`. Existing local tooling PASS remains valid. Exact reviewed argv is already absolute; any new authorized attempt should execute that sealed array directly, not transcribe a relative shell command. No reinstall or tool semantic repair follows from this parent error. Withdraw all UI action instructions for this attempt. Next actor User/Planner; align a new card/root/budget/grant if continuing.


## Coder Local Tooling Result — PASS


Scope: task-owned local executable wiring only. No actual target or current process was read or written. No Unity, IPC/MCP, SDK, network, Git, installation or real query was invoked. Live admission/recovery/Full remain unexecuted.

Copied the direct required TASK-213 prepare/snapshot/prior helper/common/read-shared entry, strict driver/parser/fake/templates, installed receipt; TASK-212 observer; and required TASK-194 read-shared/inventory/sampling/atomic/recovery/worker collector dependencies. Origins and reviewed-byte hashes: dependency-origins.json. Direct old/new executable diff: direct-wiring.diff, sealed before controls. Old source snapshots: source-before/. Unchanged strict driver SHA256 570c20439c798d672b7fb0b5aff03113a9548110d482ba0a45fe68d13713a59e; parser 466d5ec902c41df6242294bb5bda27d7a0e65c8fd21cabbc7f4f60672af17093. Observer logic unchanged; its helper import now resolves task214/collector-tools, so observer bytes/hash differ from TASK-212 exactly as recorded by the diff. No legacy task files modified; 24 origin files checked with zero source drift.

Changed wiring: actual prepare --output-root derives canonical proof identically, and additionally emits fresh observer-baseline.json, pre-recovery-admission.json, observation-gates and launch-commands.json under that run root. Collector inputs come from the same independently sealed fresh snapshot, including historical recovery files/directories. All source/template/pin imports remain task214-root-relative; output and snapshot containment remain task214-only. Snapshot final calls the repaired prior helper unchanged. Compatibility metadata is task212-snapshot-v1/reopened: it labels the fresh admission format and does not imply a TASK-214 restart.

## Exact parent use

Use command-templates.json: run snapshot_admission (read-only target/OS capture, parent only), independently validate current target/installed inventory/OS and heartbeat continuity, compute SHA256 of the newly created snapshots/reopened/baseline.json, substitute that digest in prepare_fresh, and use the new live-attempt output root. Both prepare and gate require that explicit run-owned output root; create-new output collisions STOP. Fresh prepare creates live-attempt/launch-commands.json containing exact observer/recovery_collector/worker_freeze/worker_compare/driver/phase1 argv. Do not use generated-fixture snapshots or generated-run commands as live admission. No live-attempt has been created by Coder.

Publish phase1 only through canonical factory. Phase2/3 command templates require independently sealed proof JSON. Parent owns readiness, OS continuity, operator recovery/Full instructions, observer authority recovery.json/full.json, collector/driver cancellation/join and all live budget/first-anomaly STOP. Observer does not supply OS liveness proof. Snapshot recovered/postfull/final templates preserve repaired prior-path handling.

Mandatory post-Full parent gate: independently identify actual job_id and capture/validate jobs/<job_id>/fence.json, prepared.json, applied.json plus attributable lifecycle/result, referenced generation/manifest/receipt and exact digests. The default snapshot file set does NOT automatically capture or prove that chain; do not publish phase3 from query JSON or snapshot alone. Independent chain validation is required before calls3/4.

## Generated wiring check

Exact command: python .codex-artifacts/task214-recovery-live-acceptance-20261106/tools/wiring-control.py generated-run-1
PASS: 5 changed-wiring cases, 1.812452s runner (2.422237s shell wall). Actual prepare/new-root phase1 full canonical equality; fresh observer/recovery/worker command paths; actual observer/collector import/CLI --help entries; one strict four-call fake stdio equality; actual snapshot prior-helper invocation with launch drift rejection. Driver child exit0, four complete calls, all owned subprocesses joined and captured streams closed. No local background resource remains.

Evidence: generated-run-1/result.json, generated-run-1/entry/run/result.json, generated-run-1/prior-result.json. Command templates: command-templates.json. Source/config/dependency pins: source-pins.json, dependency-origins.json; stable bundle seal: stable-seal.json. No old module suites, installer controls, live observer/collector, target snapshot or installed pins validation ran. Initial setup diff-generation hit an encoding alias typo before checks, corrected in scope; no focused run failed. One of at most three focused entries used, well within 20min cumulative / 10min command budget.

Backend model/reasoning introspection unavailable; inherited dispatch settings used without override. Coder owns generated files/resources through handoff; repository development maintainer owns retained evidence after handoff until explicit retirement. Parent will own future live children/resources. No existing evidence deletion or cleanup performed.

Completed: Task-owned tools wired, exact fresh-live command templates sealed, one generated end-to-end focused entry PASS; writer released.
Next actor: Verifier
Next action: Read-only narrow review of TASK-214 changed wiring and generated entry evidence; unchanged TASK-213 behavior reuses its review.
