# TASK-160: Bounded YAML G0 compatibility repair

## Status

STOPPED / ORIGINAL-FINDING RECHECK COMPLETE — 2026-10-24.

Original local findings closed; full experiment Functional FAIL / Evidence
PARTIAL / Investment NO_GO_UNDER_THIS_GRANT / Performance NOT RUN. No new finding
or production BLOCKER. No further repair or run authorized under this grant.

- Parent task: TASK-159; direction: TASK-156.
- User approved one further round after alignment on local tag/mark repair and
  location-control completion, full compatibility before measurement, and no
  widening into an ongoing parser rewrite.
- TASK-159 remains FAIL / PARTIAL with original seals unchanged. This is a fresh
  grant, not a continuation under its exhausted first-difference allowance.

## Execution Profiles

- Execution mode: subagent. Reuse the approved task159_coder role as sole writer,
  then the approved task159_verifier role for read-only original-finding recheck.
- Coder profile resdb.coder.deep, Verifier resdb.verifier.deep. Inherit parent
  model/reasoning without override; disclose unavailable actual metadata.
- User approval covers this bounded repair, its listed checks and subsequent
  stable-snapshot review. No extra dispatch gate or cross-session messaging.

## Scope

Only two existing source files may change:

1. UnityYamlG0Producer.cs: implicit node tag representation and event-mark
   conventions identified by the TASK-159 finding, including directly adjacent
   cases of the same event-construction rules where supported by existing engine
   source or retained baseline. Preserve explicit root tag/anchor, scalar style
   and ownership; do not assign '?' universally or apply a global offset.
2. YamlG0ScreeningContractTests.cs: replace message-format-only syntax/unsupported
   position checks with actual input-relative line/column bounds, including EOF
   and CRLF treatment. Add only immediately adjacent negative controls needed to
   show fabricated/out-of-range positions cannot pass; do not weaken comparisons.

New administrative wrappers/reports/snapshots belong only under
.codex-artifacts/task160-yaml-g0-repair/. Before editing, record current source
hashes/status and development start time. Verify TASK-159 source/input seals;
preserve originals and all unrelated dirty state, especially TASK-157.

No edits to production parser/validator/policies/consumer/Facts/fingerprint/routes,
existing runner/Program/csproj, dependencies or locks. Existing Harness guards,
single stream, full owned Scalars and shared validator/projection/consumer stay.
If unexpected prerequisites require out-of-scope edits, stop and report.

## Inputs, behavior and measurement

Reuse TASK-159 inputs.json byte-for-byte (SHA256
aca3534f17c8e0b4d90e6d6f981070aeab575aac1e377df8110208e1e2f35c0a),
its independent expected truths, support-manifest.md and full comparison rules.
The current guarded runner intentionally reads that immutable input path; do not
rewrite the runner or old input. Copy it into the new evidence root if needed,
retaining provenance. Original 30 fixtures x two modes remain 60 primary checks.

No whole-file/whole-line split, object event lists, Scalar omission/borrowing,
pooling, second hidden parse, fallback/replay, grammar additions or comparator
exclusions. Unsupported is distinct from invalid; failure/cancel cannot commit.

The sole performance block, if admitted, retains all TASK-159 workload sizes,
options, full-diagnostic workload equality checks, one A/B warmup, exactly two
ABBA blocks with eight parses per cell, no adaptive calibration or forced GC.
Retain original 20% elapsed / 25% allocation numeric-dense thresholds, <=10%
other-workload slowdown, >=100ms baseline and <=15% baseline spread rules.
Report Functional, Evidence and Investment separately; no real-resource coverage
or Full Rebuild speed claim. A miss/noisy result ends this grant without tuning.

## Checks, budget and stops

- Development cap <=30 minutes from recorded Coder start, excluding guarded-runner
  wait time. Freeze repaired source and unchanged inputs before first controls.
- Only existing guarded Run-Contract-Tests.ps1; explicit owned ValidationRoot
  under this task's evidence root and fresh task160-* RunIds. No direct dotnet,
  direct selector, FixtureProject output reuse or TASK-157 invocation.
- task160-controls-01: focused-yaml-g0-controls, actual isolated Harness and
  Production builds. Optional controls-02 only for initial pre-semantic compile/
  wiring repair within the two-preparation-call limit; never after a functional
  mismatch. Preserve all original failure outputs.
- Only if every compatibility control passes, task160-screening-01 runs the
  existing focused-yaml-g0-screening once. Its own correctness controls and each
  workload equality gate must pass before respective timing cells.
- Sole adjacent focused-yaml-parser-modes as task160-adjacent-01 after completed
  functional screening, including a measured NO_GO/INCONCLUSIVE outcome.
- Each invocation <=600 seconds, cumulative external runner elapsed <=1800
  including failures. Admit a next invocation only with its bound remaining.
- First unexpected semantic/control/identity/protection/timeout/runner failure
  stops all implementation and runs. No repair/retry after frozen comparison
  failure, even if the newly exposed difference appears small. Keep remaining
  controls/cells/adjacent NOT RUN. No further experiment is implied by this grant.
- No Unity/MCP/Service/installation/Full Rebuild, real resource/sample/trace/ZT
  read, downloads, AIServer queries, commit/reset/push or manual cleanup.
- Keep exact commands/raw exits/source-input-build IDs, bounded first-difference
  evidence and runner-owned process/environment closure. No broad PID matcher or
  kill helper; do not repair or retroactively pass TASK-158 administrative stop.

## Stable result and recheck

Coder stops all writes and returns stable source/evidence manifests, original
first error, actual attempt count/budgets and NOT RUN domains. Do not call an
absent performance result a measured rejection. Parent admits the already
authorized read-only Verifier automatically.

Verifier checks only original tag/mark/location findings, immediate regressions
covered by the declared evidence and truthful stopping/measurement classifications.
No broad new audit, builds, reruns, collection or Coder repair requests. Findings
return once to User for disposition; no automatic repair loop. Parent records
later review without modifying original seals.

## Result and recheck — 2026-10-24

- Only the two allowed sources changed. Recorded development start and source
  freeze were within the 30-minute cap. Original TASK-159 inputs/seals and all
  unrelated protected state remain unchanged.
- One guarded task160-controls-01 invocation; actual isolated Harness/Production
  builds zero warnings/errors. Position-checker controls 20/20 PASS. Original
  compatibility controls 0/60; first styles/provider-full/Raw differed, child and
  outer exits 1. External elapsed 116.1374024 seconds includes builds.
- Retained first eight raw events now match completely, closing previously
  observed implicit tag/flow-start mark differences. Full 52-event Raw/coordinate/
  syntax/fingerprint digests still differ beyond that retained prefix. The precise
  later event is unknown; no replay, extra collection, guess repair or retry.
- Two independent complete Facts and validation/reference/message/terminal
  observations match for this fixture only. Remaining 59 controls, screening,
  adjacent and all performance measurements NOT RUN.
- Read-only original-finding recheck closed local tag/mark and checker P2 findings;
  actual candidate syntax/unsupported position behavior remains untested. No new
  finding or production BLOCKER. Reviewer verified two source/28 evidence hashes,
  170 protection entries, old TASK-159 seals and authoritative runner closure.
- Evidence under .codex-artifacts/task160-yaml-g0-repair/Result.md and seal.json;
  later independent-review.md records recheck without rewriting original seals.
- User decides any next direction. This grant ends here; no new test, integration,
  Unity, consumer delivery or Full Rebuild follows from this result.

## Research assessment — 2026-10-24

The parent assessment pauses the self-owned G0 front end. TASK-159 and TASK-160
did not produce a performance result. TASK-160 closed the retained prefix
differences and passed 20/20 location-checker controls, but the complete first
fixture still differed in Raw, coordinates, syntax digest and fingerprint; the
later event difference was not localized. Remaining controls and all performance
cells were NOT RUN. This is insufficient evidence for another parser repair round
and does not disprove the direction theoretically.

Production remains on YamlDotNet. TASK-159/160 drafts are retained but not
integrated. Future optimization should first target measured downstream work at
the existing parser boundary. Material value-only/repeated collection semantics
remain contextual and are not replaced by global duplicate-key rejection.

Durable assessment: `.codex-artifacts/task160-yaml-g0-repair/research-assessment.md`.
