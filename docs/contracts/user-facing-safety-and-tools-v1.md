# User-facing Safety and Tools v1 Contract

Status: frozen user-surface contract. Runtime and UI implementation are
deferred. This contract classifies existing safety and correctness decisions;
it does not relax or replace any lower-level protocol contract.

## 1. Purpose and authority

The user surface separates five responsibilities:

1. Estimate and Admission;
2. Operation Control;
3. Coverage and Explain;
4. Diagnostics; and
5. explicit Repair or Rebuild.

The Unity Window is the visible control owner. The project-local Project
Service is the authoritative admission, execution, cancellation, and durable
status owner. Query MCP and the Project Query Manager remain read-only. Local
diagnostic reports are evidence only and grant no control authority.

This contract composes, without weakening:

- [Project Identity and Resource Coverage](project-identity-and-coverage.md);
- [External Source Reference Index v1](external-source-reference-index-v1.md);
- [Unity Window Control v1](unity-window-control-v1.md);
- [Project Service Control Adapter v1](project-service-control-adapter-v1.md);
- [Index Worker Control v1](index-worker-control-v1.md);
- [Project Query Manager v1](project-query-manager-v1.md);
- [Representative Dataset Manifest v1](representative-dataset-manifest-v1.md);
  and
- [Representative Project Entry v1](representative-project-entry-v1.md).

When a lower-level contract has a stricter gate, limit, or error, that rule
controls. A user-facing summary must retain the lower-level stable reason code.

## 2. Classification model

Every check visible through these tools belongs to exactly one class for the
operation being considered:

| Class | Meaning | Effect |
| --- | --- | --- |
| `hard_gate` | Proceeding could use the wrong identity or authority, escape ownership, corrupt or ambiguously publish state, exceed a locked safety limit, or return an untrustworthy result. | Reject or stop only the affected operation. Preserve prior valid state and evidence. |
| `visible_incomplete` | The available data is valid but does not prove complete analysis for the requested scope. | Return the bounded result when trustworthy, with explicit states, required providers, incomplete providers, and reasons. Do not claim completeness. |
| `diagnostic_only` | The observation explains cost, health, or performance but does not decide correctness. | Display or report it. Absence or a target miss does not rewrite a valid operation result. |

Classification is operation-scoped. A condition may be a hard gate for a Full
Rebuild but only a visible incomplete state for a read query. New checks must be
added to the applicable table below before they can block an operation.

## 3. Hard safety and correctness gates

The following table is exhaustive at the user-tool level. Individual protocol
reason codes remain defined by their owning lower-level contracts.

| Check family | Affected operation | Required behavior |
| --- | --- | --- |
| Strict input shape, schema, canonical encoding, size, bounds, and duplicate-field validation | All commands, admission records, query requests, reports used as inputs, Repair, Rebuild | Reject malformed or ambiguous input without normalization, guessed defaults, or mutation. |
| Project, checkout, package, runtime, configuration, settings, profile, command, job, launch, generation, and authorization identity | Admission, control, capture, index, publication, Repair, Rebuild; selected-generation query validation | Reject drift or foreign identity. Never discover a nearby project, use a stale authority, or fall back to an unverified generation. |
| Explicit logical roots, excludes, Provider mapping, supported policy/schema, and immutable limits | Estimate/Admission, Dataset capture, index, Repair, Rebuild | Reject missing, broadened, reduced, reordered, unsupported, or internally inconsistent scope. |
| Current single-run user authorization and confirmation | Stage B capture, Full Rebuild, manual full/incremental index, profile activation, Repair | Do not begin without the operation-specific authority. An estimate, preflight, status read, task, or prior run never creates authority. |
| Service, Worker, Parser, source-handle, lease, request/claim slot, staging, and publication ownership | Admission, control, capture, index, Repair, Rebuild | Reject conflicting or unknown ownership. Never overwrite a pending request, claim, staging directory, or final output. |
| Lifecycle state, quiescence, pause/drain state, first-full gate, and cancellation state | Operation Control, admission, capture, index, Repair, Rebuild | Admit only a state allowed by the owning lifecycle contract. Cancellation remains independently deliverable and forbids new work. |
| Normalized containment, create-new output, same-volume atomic publication, and reparse-point boundary | Capture, index publication, report publication, cleanup, Repair, Rebuild | Fail closed before escape, replacement, wildcard cleanup, or traversal. Cleanup only positively owned staging. |
| Stable source handle, strong file identity, pre/post inventory equality, final identity revalidation, and source immutability | Stage B capture and any later operation that consumes that captured Dataset | Stop on drift, I/O failure, or weak identity. Never publish a partial Dataset. |
| Duplicate logical paths, duplicate active GUIDs, manifest/JSONL integrity, aggregate arithmetic, Provider bucket reconciliation, and candidate database integrity | Capture finalization, composition, index publication, Repair/Rebuild validation, selected-generation query validation | Reject ambiguous identity or inconsistent evidence. Preserve the prior valid active generation. |
| Input, source, candidate database, memory, disk, deadline, rollback, and execution-profile hard limits | Admission, Stage B hard stop, index, Repair, Rebuild | Reject or cancel at the locked boundary. Never clamp, silently tune, shrink scope, or lower a limit. |
| Active pointer, immutable generation marker, manifest/database hash, SQLite application/schema metadata, integrity, foreign keys, and candidate metadata | Opening or replacing a Project Query Manager generation | Return `query_unavailable`; never query staging, partial, invalid, or unverified cached data. |
| Query arguments, cursor identity, queue/work budget, and `require_fresh` precondition | The specific Query MCP call | Return the existing stable query error. `require_fresh` never triggers refresh, build, Repair, or service start. |
| Terminal result, receipt, acknowledgement, claim retirement, lifecycle convergence, publication commit, and rollback consistency | Operation completion, recovery, Repair, Rebuild | Fail closed on conflict or missing required evidence. Never synthesize success or overwrite conflicting evidence. |
| Hard-stop or explicit cancellation observed before atomic publication commits | Stage B capture and data-changing operations | Stop new reads/work, skip publication, converge to cancellation, and clean only owned staging. |

A failed hard gate produces `blocked` before work starts or after preserved
failure evidence is available. A successfully admitted operation that is
stopped by cancellation produces `cancelled`. Neither state authorizes an
automatic retry.

## 4. Visible incomplete states

These states remain visible and never masquerade as complete coverage:

| State family | Affected result | User-visible treatment |
| --- | --- | --- |
| Dataset records `missing_meta`, `orphan_meta`, and `invalid_meta` | Dataset capture and later coverage summaries | Retain distinct counts and stable reasons. A structurally valid capture may publish, but indexable coverage is incomplete. |
| Reference states `null_reference`, `external_builtin`, `missing_target`, `excluded_target`, and `invalid_guid` | Dependencies, References, Get, and Explain | Return the exact state. Do not silently drop it, invent a target, or convert invalid identity into missing identity. |
| Opaque, unsupported, `meta_only`, parse-failed, or Provider-failed source coverage | Query and Coverage/Explain | Report source/provider state and its effect on the requested query. Do not globally block unrelated queries. |
| A Provider incomplete outside the requested query's affecting set | Query and Coverage/Explain | Keep it visible as generation context or diagnostics, but exclude it from the query's required-provider gate. |
| Stale data when the caller did not request `require_fresh` | Query and status | Return the valid bounded result with freshness shown. Never refresh implicitly. |
| A valid operation that exceeded the performance target but stayed inside hard safety limits | Operation result and Diagnostics | Preserve the technical result and add `performance_target_missed`. Do not discard valid data. |

`invalid_guid` and a Provider/source failure set query completeness to false
only when that input can affect the requested result. A known
`missing_target`, `excluded_target`, `external_builtin`, or `null_reference` is
a terminal reference classification, not by itself a global analysis failure.

## 5. Diagnostic and performance conditions

The following are `diagnostic_only` unless a separately named locked hard limit
in Section 3 is crossed:

| Condition | Affected presentation | Required behavior |
| --- | --- | --- |
| Phase duration, operation duration, throughput, CPU time, Working Set, GC, disk I/O, database bytes, queue wait, process uptime, and retry counts | Operation status and Diagnostics | Report observed values without changing the technical outcome. |
| Target-time comparison, slowest phase, and Provider distribution | Estimate/Admission history and Diagnostics | Report the target comparison and attribution; only a separately locked hard limit can stop work. |
| Unsupported or failed input lists and bounded logs | Coverage/Explain and Diagnostics | Keep bounded evidence visible. Query completeness is decided only by the affecting set in Section 6. |
| Missing, malformed, or identity-mismatched timing receipts | Operation status and Diagnostics | Mark timing unavailable or invalid without changing publication, rollback, or recovery. |
| Inability to open an optional diagnostic report | Diagnostics | Return `diagnostics_unavailable`; do not convert the associated operation to failure. |

Nested Parser, Provider, Stable Reader, Aggregator, SQLite, Worker, and Service
timers may overlap. They explain a top-level phase but are never summed into the
top-level wall time. A diagnostic failure cannot change publication, rollback,
query completeness, acknowledgement, cancellation, or recovery.

## 6. Query-scoped completeness and Explain

Completeness is computed independently for each query member:

1. Bind the immutable generation, operation, normalized request, requested
   source or target identities, direction, depth, filters, and configured
   coverage scope.
2. Derive the Provider and source set capable of adding, removing, or changing
   an answer for that member.
3. Require completeness only from that affecting set. Retain unrelated
   Provider failures in generation context, but do not use them to block or
   mark this member incomplete.
4. Return `analysis_complete = true` only when identity enumeration and every
   affecting Provider/source are complete and every affecting parse or
   reference state has a trustworthy terminal classification.
5. Otherwise return the trustworthy partial result with
   `analysis_complete = false`, the normalized query scope, required Providers,
   incomplete Providers, affected sources when disclosure permits, and stable
   reasons. If no trustworthy bounded result can be formed, use the existing
   stable query error instead.

Operation-specific rules are:

- Search depends on complete identity enumeration for its normalized filters.
- Get depends on selected-generation identity integrity for the requested GUIDs.
- Forward Dependencies depends on the requested source and Providers that can
  emit its outgoing edges; an unrelated source failure is irrelevant.
- Reverse References depends on every in-scope Provider/source capable of
  emitting an incoming edge to the requested target.
- A reference target may be opaque while reverse References to it are complete;
  its own forward Dependencies may remain `meta_only` or incomplete.

Coverage/Explain is read-only. It explains why a member is complete or
incomplete; it never repairs, rebuilds, refreshes, starts a service, changes
scope, or waits for a future generation.

## 7. Minimum user tool map

User-facing category labels below do not replace underlying protocol error
codes; the detail retains the owning stable reason.

| Tool | Owner | Power and inputs | Confirmation | Cancellation | Stable failure result |
| --- | --- | --- | --- | --- | --- |
| Estimate/Admission | Unity Window presents; Project Service evaluates | Read-only evaluation of current identity, scope, status, capacity, rollback, authorization, and existing aggregate evidence. It must not enumerate source content merely to estimate. | None for estimate. The estimate does not confirm the later operation. | Caller cancellation stops evaluation and creates no control request. | `blocked` with all independent hard-gate reasons; `deferred` when required user authority has not been granted. |
| Operation Control | Unity Window submits; Project Service owns execution | Bounded project-local requests for profile activation, full/incremental index, pause, resume, and cancel. No shell or MCP authority. | Full/incremental work and profile activation require a current estimate/admission view plus explicit confirmation. Pause, resume, and cancel require one direct user action but no second confirmation. | Cancel uses the independent cancellation slot, requests cooperative stop, preserves prior valid state, and cleans only owned staging. | `blocked` or existing command rejection reason before admission; `cancelled` after admitted cooperative stop. |
| Coverage/Explain | Query MCP presents; Project Query Manager evaluates | Read-only status and query-member completeness from one validated immutable generation. | None. | Caller cancellation interrupts only the current read call. | Existing stable query error when no trustworthy result exists; otherwise a successful envelope with `analysis_complete = false` and reasons. |
| Diagnostics | Unity Window and bounded local report readers present; producing component owns each report | Read-only status, metrics, phase receipts, bounded logs, failed/unsupported lists, and private local reports. | None. | Stops only the diagnostic read; never cancels product work implicitly. | `diagnostics_unavailable`; the associated technical result is unchanged. |
| Repair/Rebuild | Unity Window presents and confirms; Project Service executes | Repair only an explicitly named project-local control/runtime artifact under its owning contract. Rebuild creates a new candidate and never edits source inputs or the active generation in place. Query MCP has no route to either action. | Always show target, reason, affected owned paths, prior-state preservation, estimate, and cancel behavior; require fresh explicit confirmation. Destructive removal or replacement requires a second confirmation naming the target class. | Cooperative cancellation before publication preserves the prior active state and removes only owned staging. No automatic retry or fallback Repair is allowed. | `blocked` before admission or when execution fails; `cancelled` after stop. When a failure retains the prior valid state, `failed_preserved` is a stable non-outcome detail/reason under `blocked`, never a top-level outcome. |

Repair and Rebuild are never suggested as a hidden side effect of status,
query, Explain, or Diagnostics. A visible recommendation remains inert until
the user opens the explicit tool and confirms its exact operation.

## 8. Confirmation and ownership boundary

Confirmation binds one operation kind, project/configuration identity, scope,
estimate version, target output class, and time limit. It is single-use and is
invalid after relevant identity, scope, ownership, or estimate drift. A task,
button label, old receipt, prior approval, or successful preflight is not a
substitute.

The Unity Window may write only its reviewed bounded control requests. The
Project Service alone claims requests, owns Worker execution, publishes status,
and converges terminal evidence. Query MCP writes nothing. Diagnostic reports
remain below project-local owned report roots, are private by default, and are
never interpreted as commands.

## 9. Stage B capture timing

Stage B uses one monotonic clock with a positive recorded frequency. Wall-clock
UTC may label a report but is not used for duration arithmetic. The timer starts
immediately before `pre_inventory` after fresh admission and explicit user
authorization. User decision time, UI time before invocation, and tool transit
before the timer starts are excluded. Once started, all owned execution and
cleanup time belongs to exactly one top-level phase.

The fixed phase order is:

| Phase | Inclusive start | Exclusive end |
| --- | --- | --- |
| `pre_inventory` | Timer start, before the first inventory operation | Canonical pre-inventory is sealed and ready for capture |
| `stable_capture` | Pre-inventory seal | Every retained record has completed its stable content-lock attempt and the staged JSONL is sealed |
| `post_inventory` | Stable capture seal | Canonical post-inventory is sealed and equality has been evaluated |
| `identity_revalidation` | Post-inventory evaluation | Every captured path has passed or failed final strong-identity revalidation |
| `manifest_finalize` | Identity revalidation ends | Descriptor, aggregate arithmetic, hashes, and staged two-file Dataset are durably finalized |
| `atomic_publish` | Immediately before final containment/nonreplacement validation and publish commit | Same-volume atomic directory publication completes or the publish attempt returns failure |
| `owned_cleanup` | A non-published terminal path begins cleanup | All positively owned staging resources are removed or cleanup failure is durably classified |

Intervals are half-open `[start, end)`. Adjacent phases share the same boundary
tick, so there is no gap or overlap. An unentered phase has duration zero. The
phase detecting failure or cancellation owns time through classification; when
cleanup applies, `owned_cleanup` begins at that same boundary. On successful
atomic publication with no residual owned staging, `owned_cleanup` is not
entered and has duration zero.

`capture_wall_ticks` equals the checked sum of all seven phase durations. A
phase may expose nested diagnostic timers, but nested values are not added to
this sum. The final report records entered/completed flags, duration ticks,
total ticks, frequency, target comparison, cancellation request tick when any,
and terminal outcome.

## 10. Stage B target and hard stop

The performance target is capture completion in `<= 10 minutes`. Crossing ten
minutes does not cancel an otherwise safe attempt. A valid result completed
after the target is `performance_target_missed`; its Dataset remains valid. The
next bounded task is a phase-attribution review using the non-overlapping timing
record, followed by a separately approved measurement or tuning proposal. It
is not an automatic retry, scope reduction, Parser/Worker change, or Rebuild.

The graceful-cancellation wall is `60 minutes` from Stage B timer start. At the
deadline the owner requests cancellation exactly once, opens no new source or
`.meta` stream, performs no manifest finalization, and does not begin atomic
publication. If atomic publication committed before the deadline was observed,
the valid final Dataset is retained rather than deleted. Otherwise the attempt
ends `cancelled` only after owned staging cleanup succeeds.

Graceful cancellation does not authorize force-killing an external process.
If termination or owned cleanup cannot be confirmed, the result is `blocked`
with the stable underlying reason and preserved evidence. Cleanup time remains
part of `capture_wall_ticks`, so final wall time may exceed the cancellation
request tick without extending data-reading authority.

## 11. Outcome model

Exactly one top-level outcome is reported:

| Outcome | Meaning | Publication and next action |
| --- | --- | --- |
| `technical_pass` | All applicable hard gates passed, the operation completed within its hard limits, and its technical result is valid. | Retain the valid result. Continue only under the next separately authorized task. |
| `performance_target_missed` | Technical validity is identical to `technical_pass`, but the explicit target time was exceeded. | Retain the valid result. Open only the bounded phase-attribution task defined above. |
| `cancelled` | User cancellation or the hard-stop request was accepted and terminal cleanup completed without invalid publication. | No retry authority. A new attempt requires new admission, output identity, and confirmation. |
| `blocked` | A required hard gate failed, required evidence was unavailable, or safe terminal convergence/cleanup could not be proven. | Preserve prior valid state and evidence. Resolve the named blocker before a new admission. |
| `deferred` | No operation began because user authority was pending, declined, or withdrawn before admission, or the planned capability remains unimplemented. | No product state change. Resume only after an explicit new decision. |

Outcome precedence is: invalid or unproven correctness is `blocked`; otherwise
a completed cancellation is `cancelled`; otherwise a valid result over target
is `performance_target_missed`; otherwise it is `technical_pass`. `deferred`
applies only before admission. Performance never upgrades or downgrades a
correctness verdict.

`failed_preserved` may appear only as stable detail/reason beneath a `blocked`
result to confirm prior-state preservation. It cannot populate or replace the
top-level outcome field.

## 12. Disclosure and non-goals

Tracked documentation and user summaries use generic library wording. Private
reports may contain project-local detail but are not committed or copied into
tracked results. User-facing errors omit absolute paths, endpoints, process
identities, source content, and stack traces while retaining bounded stable
reason codes.

This contract does not implement tools, add a control command, change a schema,
authorize Stage B, run an index, repair state, or select performance capacity.
