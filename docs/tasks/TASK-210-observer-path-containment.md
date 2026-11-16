# TASK-210: Observer path containment

## Status

AUTHORIZED / LOCAL IMPLEMENTATION — 2026-11-06. Parent task: TASK-208. User agreed to continue repair after the TASK-208 observer stop and TASK-209 recovery-reader repair. No consumer installation or live attempt is included.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at each dispatch; disclose unavailable actual backend metadata.
- Selection reason: narrow Windows path-normalization safety fix in the reviewed observer.

## Objective

The TASK-208 observer rejected the lexical path `G:\\RiceProgram\\Test\\ResdbTest\\ResdbTest_0\\Library\\ResDB\\control\\external-v1\\status\\project-service.json` as `read_outside_target` while the target root was the containing project. The exact resolved value was not retained. Repair local path containment diagnostics so equivalent Windows path forms are handled consistently without weakening reparse-point or evidence-output containment.

## Scope

- New `.codex-artifacts/task210-observer-path-containment-20261106/`, copying the sealed TASK-207 observer as the starting snapshot; do not edit TASK-206/208 evidence or source.
- Observer path helper and focused generated controls only; pins, task result, source snapshots and local runner evidence.
- No product source, package manifest, installed runtime, Unity project, IPC, MCP, certificate store, SDK feed or dependency changes.

## Constraints

- Preserve first-anomaly stop, no retry/cache substitution, one read per failing fixture, reparse-point rejection, target/output separation, raw error evidence and all heartbeat/identity/worker/generation gates.
- Compare canonical Windows paths using a single documented representation. Preserve raw lexical path and resolved path in diagnostics. Do not treat a missing path as contained merely because its parent is contained; existence/reparse checks remain explicit.
- Generated controls cover ordinary absolute paths, case/separator/extended equivalent forms supported by the host, a path outside target, junction/symlink/reparse input and evidence output inside target. Use adapter-only generated fixtures; no live-mode switch.
- Coder exclusive writer, then independent read-only Verifier. Local checks under 20 minutes cumulative and 10 minutes per command; no broad tests or live operations.

## Acceptance Criteria

- [ ] Valid target child paths accepted under the same Windows canonicalization; outside/reparse paths rejected fail-closed.
- [ ] Error evidence retains raw input, canonical target/path, operation and cause chain.
- [ ] Existing TASK-207 five regression controls and new path controls pass; owned fake processes/handles join cleanly.
- [ ] Source/dependency pins match; TASK-206/207/208 evidence unchanged.

## Gate Classification

- Functional hard gates: containment escape, reparse bypass, changed first-error behavior, regression or orphaned local process.
- Evidence warning: generated controls do not prove every Windows filesystem namespace or historical target transient.
- Functional verdict / Evidence status: pending.

## Result and next

Initial Coder handoff reported six path controls plus copied regressions passing. Independent review did not pass that handoff: (1) source/pins observer hashes were inconsistent during review; (2) `run()` could publish error reports into an existing target-contained output directory after Monitor rejected it. This violated target zero-write. The retained repair adds stderr-only rejection until output/protocol containment is validated and a new owned output is created. Final independent review PASS: observer SHA `bef96862939ffa01e769d4b6b072706f713bb5d5867088982b7a28a5ba71d3da`; eight path controls, five TASK-207 regression controls and six error controls passed; root/tools pins and final seal matched. Full-entry existing target output/protocol negatives preserved target hashes and first errors. Generated-repo-only evidence; Windows namespace and real-project transient coverage remain warnings. No consumer/live operation occurred. A local PASS only unblocks consideration of a fresh live attempt; it does not authorize one.
