# TASK-202: Consumer keyword parser retry

## Status

COMPLETE / BASE SMOKE PASS — 2026-11-05. Parent: TASK-201 and TASK-199. One new Full published successfully; all three user-supplied UI responses and final protection checks passed. TASK-199's original failed attempt remains immutable. Freshness is unavailable (`observation_gap`) and is not accepted by this result.

## Scope

- Target: `G:\RiceProgram\Test\ResdbTest\ResdbTest_0` only.
- Candidate runtime: `task200-material-keywords-20261105`, active pointer and manifest already verified.
- Existing `Assets/ResdbSmoke` nine-file sample remains unchanged; no new files, scope transition, profile change or MCP registration.
- User submits exactly one `Full Rebuild` / `First Full Index`, with configured stop budget 120 seconds.
- If and only if publication succeeds, user performs exactly three UI Read Base queries: status, Material GUID `5a91c87dea0c4a638cfdf2cd5fc08b14`, Animation GUID `69d0a4f6256c41d7be0674095f08d181`, all with Require fresh unchecked.
- Stop on first unexpected error; no retry, reconnect, recovery, second Full, freshness or performance claim.

## Admission

- User confirmed Unity 2022.3.62f3 has no compile errors, ResDB Ready and Formal Base active.
- Read-only admission: project/instance/config identity unchanged; roots=`Assets`, excludes empty; pending controls=0; no active generation; sample files present; active runtime manifest matches candidate. Service process owner is active. `service_state=stopped` is accepted only with the user-confirmed editor Ready state and no error; it must not be silently treated as published or fresh.

## Acceptance

- Full publishes one new generation with Material Complete (2 exact facts, 3 diagnostics, 3 deferred fields) and Animation Complete (1 event-object fact, 4 diagnostics, no deferred fields), matching the TASK-199 sealed oracle and common identity.
- Queries are run only after publication and captured in full. Any failure leaves current evidence authoritative and closes this attempt.
- Final protection/process check and all evidence remain under `.codex-artifacts/task202-consumer-keyword-retry-20261105/`.

## Full result — 2026-11-05

- Exactly one user Full submitted: job `job-3712306b5af746e6a1ecec6d28fe15cf`, command `3712306b-5af7-46e6-a1ec-ec6d28fe15cf`, generation `3961a07f-e1df-4485-acd3-1ac97de947af`.
- Worker result is `published=true`, `candidate_status=valid_complete`, failure fields null; status/ack are terminal published, `first_full_complete=true`, active pointer present, service idle. Worker reported 561 ms and two provider attempts.
- Coverage and formal audit checks pass: expected/complete 2, Material/Animation, facts 3, diagnostics 7, deferred 3. Material is Complete with two references and three deferred fields; Animation is Complete with its event-object reference. The local admission record is `publication-admission.json`.
- At publication capture: queries=0, retries=0, reconnects=0. Final query and protection results follow.

## Query and final protection result — 2026-11-05

- Three complete user-supplied JSON envelopes were sealed and compared structurally, including every data field, identity, source position, reference, diagnostic, deferred field, coverage and freshness wrapper. Comparison `response-verification.json` is PASS. Status and Animation are verbatim transcriptions from user messages; Material preserves the original pasted attachment bytes. No additional query was issued to obtain evidence.
- Material request `b5ff3129-de00-4bb1-b8f2-f3aa358285b6`: Complete, facts=2, diagnostics=3, deferred=3. Animation request `652782a7-a7e6-400f-814a-751c1343a947`: Complete, facts=1 (nonempty event object parameter), diagnostics=4, deferred=0. Status request `1e55f10c-1092-4cd5-92b4-9b30953ea4d3`: available/published, expected=complete=2. All bind generation `3961a07f-e1df-4485-acd3-1ac97de947af` and build epoch `175b66d8-e607-454e-9e8d-d7952dbd0ccf`; source/reference expectations use the unchanged TASK-199 oracle SHA-256 `8f518dc0cbb82df5586f6be1b1c13fa81b2da48c3064c8566de5a25f46669c28`.
- Freshness in all envelopes is `unavailable / observation_gap`, watermark `not_observed`. Require fresh unchecked permits reading the stored Base; it does not cause an observation gap or establish freshness. The earlier conversational causal wording was incorrect. No recovery or freshness work was attempted.
- `closeout/result.json` PASS: all 12 asset files, 3 original config files, settings/profile, all 244 runtime payload hashes and exact runtime set (plus manifest and ownership marker), both jobs' 12 worker control/history files, published pointer and database hash verified. No pending requests/claims or MCP registration. Current Unity/Service session, PID/start/launch and executable/parent identities match the publication capture. Original completed-worker PID absent; Unity and Service remain open under normal user/project ownership.
- Database SHA-256 `fc74fb4f37872a3ea35f68b4864bb20e8b5656fc395ae0a6858b6a1472cc4e94` matches the unchanged active pointer. Final check took 1.188286 seconds. This is a file/process snapshot, not evidence of every transient event. Worker elapsed 561 ms is not an overall performance verdict.
- Local bookkeeping corrections: initial publication-admission script read coverage fields at the wrong JSON level and used build_epoch in its generation label; corrected from sealed records before queries. The first Material attachment was initially saved with an Animation filename; it was correctly renamed, and the separate complete Animation user message is now retained. These were evidence-tool errors, not extra Full/query/reconnect operations. Scripts and current full results are retained; the original overwritten erroneous admission JSON was not preserved as a separate file, so only its error description and conversation record remain.
- Operational count: one new user Full, three supplied UI responses, zero operator/MCP query calls, retries/reconnects/recovery=0. No further target action followed final checks. Handles closed; no task helper survives. No deletion, shutdown, rollback or configuration change was performed at closeout.
- Retention: consumer samples and published Base remain consumer-test/Service-owned until explicit retirement; old TASK-191 runtime remains an inactive managed release, not anonymous temporary state. TASK-199 failed history and TASK-202 immutable receipts remain development evidence until explicit retirement by the test/development maintainer. No cleanup was silently performed.

## Next

This bounded Base smoke acceptance is complete. No more Index, Query, recovery or shutdown is required. Future freshness, MCP, UI progress presentation, representative scale or release acceptance require their own scoped work; this PASS does not imply those outcomes.
