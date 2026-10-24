# TASK-138: Startup prefix diagnostic observation

## Status

INSTALL / LAUNCHER PREPARATION STABLE, REVIEW PENDING — 2026-10-21. One workspace package publication passed in 80.8628839 seconds. The user separately authorized the original launcher ownership finding's local repair; that repair and the missing install/admission chain are now prepared for independent read-only review. Installation, Unity launch, observer and real-run attempts remain zero. No current human shutdown confirmation is claimed.

## Execution Profiles

- Execution mode: subagent; no cross-conversation dispatch.
- Coder / Operator: resdb.coder.deep, sole writer during each operational stage.
- Verifier: resdb.verifier.deep, independent read-only review after stable preparation and terminal capture.
- Reasoning: native inheritance from main session at dispatch, no override. Actual model/reasoning are recorded only if exposed.
- Selection reason: process ownership, protected state, package provenance and bounded runtime evidence.
- Parent task: TASK-137.

## Objective

Measure the current production startup/preparation and subsequent prefix to distinguish inventory, proof/fence, provider and durable-status cost. Historical TASK-132/TASK-136 slowdown remains INCONCLUSIVE. One current-version run does not establish historical causality, equal-work speedup or complete Full Rebuild performance acceptance.

## Scope

- This card and owned administrative artifacts under `.codex-artifacts/task138-zt-20261021a/`.
- Guarded workspace package/runtime publication to `dist/0.3.0-preview.1-task138-zt-20261021a/` using reviewed TASK-137 source digest `0eff309bd019c7dad33a65e7b8679194d79105b8a292e3abe5b311df14df75ac`.
- Exact previously selected ZT Client consumer only; runtime binding is local operational evidence, never substitute another checkout.
- After stable preparation review and current human confirmation that target Unity is closed and will stay closed: one guarded install and ValidateOnly chain.
- Human reopens Unity, confirms compile-clean / server ready, then manually starts exactly once at 600 seconds after observer readiness.
- Explicit process-only TASK-137 opt-in and source SHA must reach the actual production Worker. Investigate existing formal launch support before delivery execution. If it requires a new product mechanism or an unapproved alternate launch path, report that concrete prerequisite before proceeding with dependent work.

## Constraints

- Preserve dirty/untracked source, settings, unrelated manifest/lock dependencies, queue/history, active generation and the known TASK-134 old staging. Unexpected ownership/staging fails admission. Metadata only; no private resource/SQL bodies or multi-GB body hashing.
- No product source edits, repeat TASK-137 source suites, Unity/BatchMode/MCP launch or reconfiguration, automated Start/Retry, external process termination, cleanup, commit, push or persistent User/Machine environment changes.
- Human shutdown confirmation is a current-state prerequisite and cannot reuse yesterday's confirmation. Prepare concrete reviewable delivery before requesting it.
- SDK guard `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before every SDK entry; use existing isolated guarded publisher and persistent-environment checks. Keep all first failures and receipts.
- Adapt administrative date handling with string-preserving JSON parsing; do not reproduce TASK-136 timestamp-conversion comparison failure.
- Preserve TASK-137 SOURCE FUNCTIONAL PASS / EVIDENCE WARNING; no retroactive claim of complete historical protected-state proof.
- One publication/delivery preparation chain within 600 seconds of execution, first failure stops; installation is split and gated, not implicitly executed by preparation. No retry or reuse of historical mutable receipts.
- One real 600-second business budget, existing cooperative cancellation and 5-second Worker grace, 30-second observer terminal grace. No extension/retry/forced kill. Keep profile, scope, concurrency and queues unchanged; no count-based early stop.
- Do not query AIServer Memory/Wiki. Coder is sole writer, then stable independent Verifier. Findings return once to User/Planner; no direct Verifier repair dispatch.

## Acceptance Criteria

- [ ] Stable scripts/provenance/source/package identities and production diagnostic enablement path reviewed before installation.
- [ ] One installation and ValidateOnly succeeds after current human shutdown confirmation; protected current state checked.
- [ ] Human readiness precedes observer arm and the single manual Start at 600 seconds.
- [ ] Terminal/result and bounded diagnostic receipt, source/binary/result identity, elapsed/progress/CPU and stage aggregates retained; unavailable or unentered stages reported explicitly.
- [ ] Lifecycle cleanup, old staging preservation, publication and full performance are evaluated separately; independent terminal read-only review complete.

## Gate Classification

- Functional hard gates: exact identities, process ownership, opt-in reaches production Worker, protected-state integrity, authoritative terminal/result linkage.
- External prerequisites: target Unity closed for install; human compile/server readiness and manual Start.
- Evidence warnings: TASK-137 historical deviations; single-version/incomplete-prefix attribution; nested/parallel timing is not additive.
- Full Rebuild performance goal remains <=600 seconds; diagnostic success alone does not satisfy it.

## Verification

Preparation: parse adapted administrative scripts, verify frozen source/package/binary manifests and process-only opt-in route. No full regression or source test rerun. Freeze stable receipts and report exact next gate. Independent Verifier stays read-only and does not rerun publication, install or runtime.

Real run: single human-started production entry at 600 seconds with prior observer arm. Stop at first execution/identity failure or budget expiration; preserve all evidence and do not retry. Review terminal cleanup/result/receipt with existing metadata-only tools.

## Result

Operator stable prerequisite result — 2026-10-21:

- Source digest currently matches reviewed TASK-137: `0eff309bd019c7dad33a65e7b8679194d79105b8a292e3abe5b311df14df75ac`.
- Formal Unity Supervisor -> Service -> Worker chain inherits parent process environment; its current launch options do not inject diagnostic opt-in/source values. The MCP launcher is a different `mcp-bridge` path, so changing that launcher alone would not solve this prerequisite.
- `StartupPrefixDiagnostics` reads both values from the real Worker environment. Setting them only in the observer/publisher would not enable it. Static inheritance is not proof of a future Worker's actual environment.
- Stable evidence: `.codex-artifacts/task138-zt-20261021a/launch-path-analysis.md`, `launch-path-result.json`, `source-inputs.json`, and the parse-checked read-only `Capture-ReadOnly.ps1`. Direct provenance and current exact consumer metadata are recorded.
- Current target administrative identities match the frozen project/instance, active runtime points to TASK-136, known old staging marker/manifest hashes match the historical identities, and its large bodies were not read. The point-in-time process snapshot is not human shutdown confirmation or install admission.
- Persistent User/Machine environment comparison passed for this read-only capture. No SDK invoked; no product/consumer changes; publication/install/real-run attempts are all zero. Neither execution allowance has been consumed.
- Minimum choices requiring User/Planner alignment: one user-operated process-only launcher for this exact Unity diagnostic instance (no product change, existing Service/Worker chain retained), or a separately scoped default-off source mechanism at the Unity-to-Service boundary (new source digest/testing). Neither is implemented or selected.
- TASK-137 SOURCE FUNCTIONAL PASS / EVIDENCE WARNING is preserved. Observer/package adaptation and publication are deferred behind this explicit prerequisite, rather than running without a guaranteed diagnostic receipt.

Planner appends any independent read-only review of this stable prerequisite evidence without rewriting historical receipts.

### Independent prerequisite verdict — 2026-10-21

Read-only prerequisite review PASS; publication/install/run remain blocked by diagnostic enablement alignment, not a new product blocker. Operator stable SHA-256 `cb86d132885721d70d96e34bec9630e87c8fd6fc8abeb3b2b2e8d9dfc4bdea37` and all 5 stable entries / 10 direct source entries match. All 389 source inputs match TASK-137 startup-d/regression-a and the accepted digest; TASK-137's 11 changed-file hashes also match.

Formal Unity Supervisor -> Service -> Worker inherits parent environment with no current diagnostic injection option. The MCP bridge launcher is a different path. Ordinary reopening cannot guarantee opt-in; observer/publisher environment cannot modify Unity descendants. Both proposed minimum choices are supported by the source; recommend the one-use user-operated exact-target process launcher, retaining TASK-137 source and the production Service/Worker path. Its environment lasts until that Unity instance exits. Neither option has been implemented or selected.

Review used stable evidence/direct sources only, with no SDK, publication, install, runtime or additional consumer reads. Attempt counts remain zero. Runtime Worker environment proof, current human shutdown confirmation and install admission remain pending. Persistent environment comparison covers only the Operator capture interval and was not independently replayed. TASK-137 historical Evidence WARNING remains. Actual model/reasoning values were not exposed; native inheritance without override used. Review stops at this prerequisite; findings returned once to Planner/User. Single 600-second real-run allowance remains unconsumed.

## Next

- Actor: Planner / Operator, then independent Verifier.
- Action: Independently review the final frozen preparation and the original launcher ownership finding's local repair. Then obtain current human confirmation that target Unity is closed and will stay closed, invoke the prepared one-install chain, and have the user open the installed exact target via the launcher. Human compile-clean / server-ready, observer arm and one manual 600-second Full Rebuild follow in that order. The prior Publish is complete and must not be repeated; no retry or automatic Unity launch.

### Process-only launcher preparation — 2026-10-21

The user selected the process-only launcher and reconfirmed the target as the ZT Unity project `F:\work\ZT\Client`. The accepted TASK-137 source digest remains `0eff309bd019c7dad33a65e7b8679194d79105b8a292e3abe5b311df14df75ac`. The launcher preserves the existing Unity -> Supervisor -> Service -> Worker chain and sets the two diagnostic variables only in the newly created Unity process environment. It accepts only the exact project and an explicitly supplied Editor matching `ProjectVersion.txt`; it refuses a known existing target/selected-Editor process, and accepts no additional Unity arguments. A CreateNew attempt receipt consumes the one-use launch allowance immediately before Process.Start; no external process is stopped and no persistent environment is written.

- Final launcher SHA-256: `11c9ffd11610c0b28fa5263a36fc26f4274182c3171ff28241a5a7aa1b2e8984`.
- Final guide SHA-256: `d4d6b0068cd5feab31ce30eb412b97f1c2707f25b9c19ba9fe0cca1798c7fb3f`.
- Final script parse passed. Non-target project and non-Unity executable refusal checks passed against an earlier intermediate script with those same checks; they were not re-executed after the final receipt/argument edits. Final CreateNew behavior, real Editor version check, process ownership refusal and actual launch/environment inheritance remain unexecuted.
- `.codex-artifacts/task138-zt-20261021a/launcher-final-stable.json` binds this frozen preparation. Historical `launcher-stable.json` is superseded: its script/guide hashes and next-gate order are stale and must not be used as the final binding. Earlier launch-path prerequisite evidence is retained as historical evidence of the route analysis.
- No SDK, package publication, install, Unity launch, observer start or Full Rebuild has been attempted by this preparation. No current human shutdown confirmation is claimed. Package/observer preparation and review must precede shutdown confirmation, install and the user-operated launch. TASK-137 SOURCE FUNCTIONAL PASS / EVIDENCE WARNING is unchanged.

### Package / observer preparation — 2026-10-21

This later stage did not alter the frozen launcher/guide/final manifest or address its remaining process-ownership finding. It prepared a workspace-only guarded publication path and the backend observer. `package-observer-preparation.md` and the final package/observer stable manifest under the TASK-138 artifacts bind the result and limitations.

- One unchanged formal publisher invocation passed in 80.8628839 seconds within the 600-second preparation budget; no retry, timeout or process termination. Its target-idle precondition was separated by making the owned `Stage.ps1` Publish-only, with no consumer target passed; formal publisher host, locked-restore, isolated-output and distribution gates remained intact.
- Accepted TASK-137 digest is unchanged. All 389 source inputs were identical before/after; 143 package source files and 244 runtime files matched. Release manifest SHA-256 `241d75676336ac5fa3b71447847981eeac6506733f89d931f1551f0e9e590608`; runtime manifest SHA-256 `182c4e84b4e0d4cdcb01970ff7cb7081f44de4b9cdcaebabe0d2e84c6efb0a2a`; primary diagnostic binary SHA-256 `eefe47b1771ee7229d1d6677c50586462d4b2ce997bd6f806ec8883a35b501e6`.
- `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` preceded SDK entries; persistent User/Machine environment hashes matched across publication. Existing dirty files checked by the wrapper were unchanged. No TASK-137 test suite rerun and no product/consumer writes occurred.
- Eight backend observer scripts were adapted with direct TASK-136 provenance, 600000 ms run budget, 5000 ms Worker grace, 30000 ms observer terminal grace, 30-second sampling / 24 samples, and string-preserving JSON dates. A dedicated <=256 KiB startup-prefix receipt capture checks source/build, loaded/installed primary binary, result/handoff and configuration/scope/profile/fence/launch linkage; terminal final-state acceptance requires that bound receipt. All current TASK-138 scripts parsed; runtime paths were not executed.
- Known old staging remained present and matched frozen marker/manifest hashes and the four large-file metadata observations. Its 8,104,512,377 retained bytes were not body-read or body-hashed. This is point-in-time preparation evidence.
- Publication allowance is consumed. Installation, Unity launch, observer start/arm and real Full Rebuild remain zero; the 600-second real-run allowance is unconsumed. Install/admission chain preparation/review remains separate and must precede current human shutdown confirmation and one install/ValidateOnly. User launch/ready, observer arm and manual Start follow in that order.
- Historical launch-path and launcher manifests remain snapshots of their respective stages; their captured task-card hashes refer to those earlier document snapshots. TASK-137 SOURCE FUNCTIONAL PASS / EVIDENCE WARNING and single-version performance limitations remain unchanged.

### Local launcher repair and install-chain preparation — 2026-10-21

The user explicitly authorized the original ownership finding's local repair and review. Existing Unity command-line absence, unparseable/non-absolute project paths or parsing exceptions now fail closed even when the executable is readable and points to another Editor. Target/selected-Editor matching, fixed arguments, child-only diagnostic environment, CreateNew single launch attempt and no external termination remain. Seven pure AST-extracted function checks passed, including the exact other-Editor/unreadable-command branch and adjacent valid-other-project handling; these checks did not enumerate or launch real processes.

The actual installed Editor metadata was refreshed at `F:\unity\unity-2022.3.47f1\Editor\Unity.exe`: ProductVersion `2022.3.47f1_88c277b85d21`, compatible with the project's frozen version. The user launch guide now uses that exact path. No Editor launch occurred.

`Install-Once.ps1 -HumanConfirmedTargetClosed` is the sole prepared install execution entry, after frozen preparation review and a **current** human closure statement. Without that switch, a safe refusal check passed before any attempt file, environment assignment or consumer write. The entry consumes one CreateNew install allowance and runs the full serial baseline/protection/install/binding/new-installed ValidateOnly/protection chain within one 600-second absolute deadline. It reuses the published TASK-138 release; no Publish or SDK entry is in that chain. Its own deadline can terminate only the created installation-helper tree, never existing Unity/Service/external processes. First failure stops with no retry or rollback.

The install/admission chain derives from TASK-136 with direct provenance, selected baseline TASK-136 -> new TASK-138 identities, known-old-staging protection and `ConvertFrom-Json -DateKind String` comparisons. Its stage/admission/ValidateOnly paths have not been executed. The consumer's refreshed pointer/package reference still select TASK-136 and the TASK-138 installed runtime is absent.

The new CreateNew `install-launcher-final-stable-v2.json` binds current operational files and supersedes only the current-file/readiness portions of earlier launcher/package preparation manifests; all historical records remain unchanged, and the single prior publication result remains authoritative. The first install/launcher manifest is retained as an intermediate snapshot; v2 corrects the guide's historical-launcher wording and the execution entry's manifest binding. `INSTALL-AND-RUN-HANDOFF.md` gives exact commands, parameters, budgets and waiting states. After independent review: current closure confirmation -> one install/validation -> user launcher -> human compile-clean/server-ready -> observer arm -> one manual 600-second Full Rebuild. No new business run, install, observer, Unity, Service or MCP operation was attempted in this preparation. TASK-137 historical Evidence WARNING remains.

### Independent final preparation verdict — 2026-10-21

FUNCTIONAL PASS / EVIDENCE WARNING. No remaining preparation blocker; review is complete. The original launcher process-ownership finding is closed: seven pure function checks independently passed, including unreadable command line and unparseable/relative/exception project paths, without real process enumeration or launch. Final stable manifest SHA-256 is `95de838076985722cc09052cf32e4cb248bc0b2747956f9588dff24cf859ba2f`; all 77 bindings match and operational scripts parse successfully.

The single Publish PASS at 80.8628839 seconds is supported by unchanged 389-input source manifests and independent length/hash checks for all 143 package and 244 runtime files. Release/runtime/primary-binary bindings match. Equal persistent-environment digests cover only the captured interval.

Prepared install entry requires current human closure confirmation before baseline/protection/one installation/binding/new-installed ValidateOnly/protection comparison. One CreateNew allowance, 600-second absolute deadline, first-failure stop, owned-helper-only timeout termination, exact old-staging protection and string-preserving timestamp comparisons are retained. Observer preserves one human Start, 600000ms business budget, 5000ms Worker grace and 30000ms terminal grace; diagnostic receipt admission binds actual result/handoff/launch/source/installed binary/published build. Missing or mismatched diagnostics cannot pass final-state admission.

Install/admission/ValidateOnly, Unity/Service/Worker launch, readiness, observer and Full Rebuild remain NOT RUN. No real Worker environment proof exists yet. TASK-137 historical Evidence WARNING remains. Native model/reasoning inheritance used with no override; actual values not exposed. Verifier performed read-only review and pure checks only, no SDK/publication/install/runtime or file changes. Review ends here.

Next actor: User. Next action: confirm the exact ZT target Unity is currently closed and will remain closed through installation. Then Operator may execute the one prepared installation chain; do not open Unity before the installation result.

### Independent installation verdict — 2026-10-21

Installation FUNCTIONAL PASS; no new blocker. Independent read-only review is complete. Authoritative installation result: 24.1375259 seconds, seven stage exit codes zero, one installation and one new installed ValidateOnly exit zero; no timeout or process termination. Installation stable SHA-256 `2a8c7c7fc62a193e1a4f5e03b9b2c574a2c79d3b498d0d7dabed52693addfd88` matches. All 31 evidence entries, 7 current consumer bindings and frozen operational scripts match; TASK-138 pointer/runtime manifest/primary binary and all 244 installed runtime files independently verified.

All seven protected-state groups compare equal with string-preserving dates; old runtimes show no inventory mismatch. Manifest and lock each replace only one ResDB literal with remaining bytes preserved. Known old staging identity/metadata preserved without resource/SQL/large-body reads. Equal persistent-environment summaries cover this installation capture interval only; TASK-137 historical Evidence WARNING remains.

Installation allowance is consumed. No Unity launcher, readiness, observer or rebuild receipt exists yet. Next actor: User. Next action: manually invoke the frozen exact-target launcher with the installed Editor, then confirm compile-clean/server-ready. Operator may perform readiness and arm the observer only afterward; the single 600-second Full Rebuild remains human-started. Actual Worker environment, lifecycle, publication and performance remain untested. Native inheritance/no override; actual model/reasoning not exposed. No runtime or installation replay by Verifier.

### Quoted projectPath argument-name repair — 2026-10-21

The user authorized the local repair and subsequent reviewed launch after the exact launcher refused before creating its attempt receipt. The reported PID 59112 is another project's AssetImportWorker using the other Editor `F:\unity\unity-2022.3.62f3\Editor\Unity.exe`; its ordinary quoted `"-projectPath" "G:/work/miniGame_int"` command could not be parsed by the former unquoted-key-only regex. The pre-attempt refusal did not start Unity or consume the launch allowance.

Only the argument-name regex was changed to accept both `"-projectPath"` and `-projectPath`; project-value parsing and existing ownership/refusal logic are unchanged. The real command fixture is now parsed as the other project. Quoted target/selected-Editor cases still match the existing refusal path, and missing/unparseable/relative/exceptional paths still fail closed. Twelve pure AST-extracted function checks passed; no live process enumeration or actual launch occurred. Fixed Unity arguments, child-only environment, CreateNew one-use receipt and no external-process termination are unchanged.

Current launcher SHA-256 is `0ba55e3597d04eaa282f610573bd94480689e7ceb15b031e3f7342a30f630949`. The prior launcher bytes are retained in `launcher-quoted-argument.pre-repair.ps1`; new CreateNew provenance/check/final-stable evidence records this exact one-line change. Earlier manifests remain unchanged historical records: only their launcher's current-file hash is superseded by `launcher-quoted-argument-final-stable.json`; installation evidence, package/runtime/source identities and unrelated frozen operational files remain valid. `Install-Once.ps1` binds the old launcher hash as part of its consumed installation preparation and must not be rerun; the actual user launcher has no old-hash self-check, while Readiness binds its eventual PID/start/environment receipt and does not require an old launcher hash. Therefore no other frozen script or guide was changed.

This repair stage invoked no SDK, Publish, Install, Unity/Service/MCP, Readiness, observer or Full Rebuild. The two launch receipts remain absent. Next: independent local-finding review of this new stable snapshot, then the parent may execute the same explicitly authorized exact launcher command; human compile-clean/server-ready remains required before readiness/observer/manual 600-second Start. TASK-137 historical Evidence WARNING remains.

### Quoted-argument repair review and authorized Unity launch — 2026-10-21

User authorized the local quoted-projectPath parser repair, independent review, and parent execution of the exact launcher. Independent read-only review PASS: one regex line changed, stable SHA `b6a05d78989d49e2737193429a271ec0dbac7d76983633c85d550cfd9901e31a`, launcher SHA `0ba55e3597d04eaa282f610573bd94480689e7ceb15b031e3f7342a30f630949`, six bindings match, twelve pure-function checks independently PASS. Original quoted-argument false refusal is closed; ownership refusal, fixed arguments, child-only environment, CreateNew and no kill remain. Installation is not repeated.

Parent executed the exact user-authorized launcher once after repair: exit 0, Unity PID 74728, process start UTC ticks 639281527719447967, exact project F:\work\ZT\Client and Editor F:\unity\unity-2022.3.47f1\Editor\Unity.exe. Owned launcher-attempt.json and launcher-invocation.json retain evidence. The earlier refusal occurred before consuming the launch allowance. Diagnostic values were supplied only on child ProcessStartInfo; actual Worker inheritance remains to be evidenced by the later receipt. No Full Rebuild or observer was started.

Next actor: User. Next action: confirm compile-clean / server ready. Operator readiness and observer arm follow that statement; only afterward may the user click one Full Rebuild at 600 seconds. Historical Evidence WARNING remains.

### Single human-started diagnostic terminal — 2026-10-21

The parent relayed human compile-clean/server-ready, then one Readiness and one observer start succeeded. Readiness bound the exact installed TASK-138 runtime, Unity PID 74728/start ticks 639281527719447967 and Service PID 48608/start ticks 639281529171414226; read-only status transport passed. Observer PID 23460/start ticks 639281531224849190 armed at 04:18:43.0163612Z. The user manually configured 600 seconds and clicked one Full Rebuild. Command `be7b9e46-7977-45df-83c7-06f5a4d38c38`, job `job-be7b9e46797745df83c706f5a4d38c38`, Worker PID 51572/start ticks 639281532151201090 and launch `624780a4-d42d-4792-97a0-e22aa132b45e` remained consistently bound; one successful launch, maximum concurrency one, no automatic Start/Retry/Cancel or external process termination.

Authoritative result is `cancelled / stop_budget_expired`, Worker elapsed 598718 ms, 44104 of 133989 records (about 32.92%), unpublished. Lifecycle claim 04:20:14Z to completed 04:30:14Z; Service measured total 599.4988183 seconds. Observer closure was sampled at 615.7 seconds, not the result duration: Worker absent, claim retired and matching ack/result/lifecycle captured. Candidate validation and publication were never entered; complete rebuild and the <=600-second performance target did not pass. This is one bounded partial diagnostic, not a historical speedup or causal regression proof.

The terminal startup-prefix receipt is `BOUND_TERMINAL_RECEIPT`, all sixteen checks true, zero dropped observations. It binds job/launch/result/handoff, accepted source digest, loaded primary binary versus published build and installed binary, configuration/profile/scope/fence/counts/budget. Inventory capture took 48.889702 seconds. Manifest publish inclusive took 320.981140 seconds; its preparation total was 320.979120 seconds, including collection/classification/meta 313.982807, sorting/persistence 6.268739, and readback 0.727573 seconds. First route dispatch occurred at 371.718422 seconds; first ordinary provider completed at 371.817113 seconds. Status write total was 30.169577 seconds over 2172 writes; accumulated route-completion lock wait was 2.166257 seconds. These spans overlap and cannot be added; process CPU is cumulative, unavailable or unentered work is not zero, and this receipt alone cannot establish a cross-version slowdown cause.

The user-reported red `index_worker_result_missing_after_launch` display carried status time 04:20:15Z. A later same-run authority capture showed Service running, Worker live/heartbeating and lifecycle nonterminal; the eventual authoritative terminal reason is budget expiry. `ui-failure-signal-authority-check.json` preserves the parent-relayed UI clue and administrative records. Whether the red display was transient, persistent, or stale remains unattributed; current empty error and a later valid result do not prove that UI issue fixed.

Frozen capture execution: `Capture-Terminal.ps1` exit 0 with all fifteen terminal checks true; `Capture-Final-State.ps1` exit 0/PASS with all 389 source inputs unchanged, package/lock/runtime pointer unchanged, settings and launcher preserved, no claims/requests, Worker absent, and prior active-generation absence preserved. Current staging was cleaned; only the known historical 8,104,512,377-byte staging remained, metadata/marker/manifest checks passed without body reads.

`Capture-Integrity.ps1` was the first failed stage: exit 1/PARTIAL, original error `Postrun release/runtime/protected/environment integrity failed.` Its raw receipt reports zero mismatches across 143 package, 244 release-runtime and 244 installed-runtime files; release/runtime manifests and persistent environment unchanged. Of 125 protected repository paths, only this task card differed from the pre-install baseline. The card already contains authorized phase appends after that historical baseline; this terminal append is also prospective documentation, not a baseline rewrite. The original PARTIAL receipt remains authoritative and was not relabeled PASS, retried or repaired. No subsequent operational capture or consumer mutation was performed after that first failure; only existing evidence analysis and this final stable handoff were produced.

Operator terminal status: diagnostic binding PASS; lifecycle/owned cleanup PASS; publication NOT PERFORMED; full-rebuild/performance NOT PASS; aggregate integrity PARTIAL with the exact task-card-baseline gap above. Historical TASK-137 Evidence WARNING remains. Stable terminal evidence and the first-failure result are frozen under `.codex-artifacts/task138-zt-20261021a/terminal-operator-result.json` and `terminal-operator-final-stable.json`. Next actor: independent read-only terminal Verifier after this writer stops, then Planner/User alignment. No retry, recovery, cleanup, new build, SDK, installation or Unity restart is authorized by this handoff.

### Independent terminal verdict — 2026-10-21

Diagnostics and cooperative cancellation/cleanup PASS; overall operation remains PARTIAL_FIRST_FAILURE_STOP. Stable/result SHA and all 136 bindings match; authority result/lifecycle/handoff/job timing/diagnostic receipt raw hashes match. All 16 diagnostic bindings independently verified, dropped=0, source/build/loaded primary binary/result match.

Single Worker launch, maximum concurrency one; cancelled / stop_budget_expired. Worker elapsed 598.718 seconds, Service job 599.4988183 seconds, processed 44104/133989 (32.9161%). Worker exited, claims/requests empty, current staging cleaned, known old staging metadata preserved. No completed traversal, candidate validation or publication; original active-generation state preserved. Full Rebuild and <=600-second performance NOT PASS. Cleanup PASS does not cover forced-kill recovery or traversal-tail acceptance.

Protection remains PARTIAL: original postrun-integrity exit 1/PARTIAL retained. Only false is the authorized TASK-138 task-card delta against the older baseline. Package, release/installed runtime, manifests, other protected files and environment comparison pass. Do not retroactively relabel the raw integrity result PASS; environment comparison is interval-specific and TASK-137 historical WARNING remains.

Verified diagnostic spans: inventory 48.889702s; manifest publish inclusive 320.981140s, containing collection/classification/meta 313.982807s; first route dispatch milestone at 371.718422s. Nested spans and elapsed milestones cannot be added. Status-write total 30.169577s cannot be subtracted directly as saveable wall time. One current-version run does not establish historical causal regression or speedup.

Important UI/Service finding: the authority-check evidence contains not only the user's 04:20:15 red error but a direct 04:22:23 capture of the same command's Service failed/result_missing_after_launch while the same Worker was alive with building_candidate heartbeat. Adjacent observer samples were running and final state cancelled. This is observed Service/Worker state inconsistency with cause undetermined, not established stale UI or actual Worker failure. No recovery/retry is authorized.

Verifier used read-only evidence checks only; no runtime/SDK/install/observer replay or file changes. Native inheritance/no override, actual model/reasoning unavailable. Original terminal review is complete and stops. Next actor: User/Planner. Next action: align read-only analysis of the Service state/update timeline and startup collection/classification/meta spans using existing evidence; no new run is needed for that analysis.

### Read-only startup analysis and deferred Service anomaly — 2026-10-21

User authorized analysis and deferring the red Service error if it does not block the current diagnostic task. Existing bound result/receipt, independent budget cancellation and cleanup remain valid. Record the Service/Worker state inconsistency as FOLLOW-UP, with cause, Service overhead and manual Cancel behavior unproven; do not relabel it pure UI or claim no performance impact. No source repair or new run is authorized here.

Detailed report: `.codex-artifacts/task138-zt-20261021a/startup-analysis-and-followups.md`. Completed comparable manifest preparation increased from 238.270555s (TASK-136) to 320.979120s; collection/classification/meta alone increased 83.069155s to 313.982807s, while sorting/persistence and readback did not grow. Manifest baseline decreased 58.2852832s to 50.5022568s; combined sequential baseline/preparation components grew only 24.4232818s, not 82.7s. Exact TASK-138 first route dispatch is 371.718422s (61.95% of the 600s allowance).

Production receipt lacks internal acquisition/path/identity/meta-decode timing; the corresponding fine probes are validation-harness-only. Current measured bottleneck region is collection, but specific root cause remains INCONCLUSIVE. Worker memory warning at 88.087s and available-memory minimum 311177216 bytes are environmental evidence, not proof of causal paging/GC/storage contention. Worker status-write and lock totals are overlapping aggregates and do not measure Service anomaly overhead.

Read-only source analysis finds ExternalControlAdapter.EnsurePostLaunchResultAvailable as a matching candidate path: its failures write the captured message without stopping the live Worker, and a later ProcessOnce can clear lastError. Heartbeat timeliness is a candidate, not confirmed. Follow-up must identify the failed predicate and assess Service cost/UI/manual Cancel; this run only proves the independent budget cancellation. Scope remains existing evidence and direct source only: no SDK, runtime/consumer operations, repair, cleanup, tests or new Full Rebuild. Next: align collection acquisition/stability/meta-processing analysis and any minimal additional observation design before implementation.

### Collection boundary analysis — 2026-10-21

Read-only source/evidence analysis continued under User instruction. No ordinary-meta duplicate full read or duplicate YAML parse was found inside one Manifest collection. Strong identity/path checks open extra handles but do not reread bodies; content hash and normalized identity hash have distinct inputs. Metadata acquisition, decode/parse, final lease validation and projection/hash remain inseparable in the real 313.982807-second receipt. All temporal identity/presence boundaries remain justified by the current contract; no removal/parallelization/parser change is authorized by this analysis.

Detailed artifact: `.codex-artifacts/task138-zt-20261021a/collection-boundaries-and-measurement-design.md`. It records source order and necessary invariants, diagnostic overhead limitations, the warm-generated/harness-only nature of historical fine profiles, and a proposed bounded production grouping design. Full manifest preparation is a barrier before first provider dispatch; any pipelining is a separate architectural choice, not an automatic patch.

Next actor: User / Planner. Next action: align a minimal default-off source diagnostic slice separating file acquisition/outer checks, meta decode/parse, final identity and projection/hash, with clear top-level versus nested semantics and disclosed residual/measurement overhead. Source implementation, delivery and a new real run are not started. No SDK/tests/runtime/consumer operations or product changes occurred in this analysis. Red Service state error remains FOLLOW-UP without claiming zero overhead or manual Cancel acceptance.
