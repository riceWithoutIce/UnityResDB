# TASK-275: Coordinate owner snapshot access

## Status / authority

IN_PROGRESS. Parent: verified TASK274 owner-gap diagnosis and TASK273 standalone
evidence reader. User instructed continuation of the proposed synchronization
repair. This covers local product/tool implementation,necessary dependencies,
debugging and focused independent review. No install,consumer/Unity/MCP access,
new live attempt or product control under this card. Prior STOPs stay immutable.

## Execution Profiles

- Execution mode: subagent; Coder resdb.coder.deep; Verifier resdb.verifier.deep.
- Model gpt-6.1-sol,native inherited reasoning/no override. Sole writer then stable
  independent read-only review; parent does not duplicate the writer's review.

## Objective

TASK274 reproduced new-open CreateFileW WinError2/32 racing actual owner publication
with no writer errors. Coordinate owner snapshot publication and correctness
critical reads so expected heartbeat replacement cannot race those opens.
Keep owner schema/identity/heartbeat/freshness semantics and actual missing or
incompatible-file errors. No within-read retries,forgiveness or freshness bypass.
Historical TASK272 exact trigger remains unproven; do not rewrite its conclusion.

## Scope and implementation direction

Primary production writer ProjectServiceLease.cs and runtime owner readers;
Editor supervisor and recovery owner readers; the selected Python observer/native
owner read path and any actual snapshot/admission reader used in that same chain.
Include necessary direct callers/tests/project links/meta autonomously. Preserve
unrelated dirty source changes. Archive current selected candidate before any
modification; keep old seals/source revisions and evidence interpretable.

Prefer one bounded cross-process kernel synchronization primitive shared by
writer,Editor and Python readers,derived from the same canonical owner path.
Use an existing suitable primitive if present; otherwise a Windows named mutex
avoids introducing an unmanaged persistent lock file. Handles have scope owners
and kernel retirement after last close. Do not add a parallel framework or legacy
fallback that claims coordination with an old nonparticipating runtime.

Both existence/final-path validation and actual open/copy must be inside the
coordination boundary. Writer replacement/first publication,reader snapshots,
and dispose publication must obey it. Keep exclusive Service lease ownership
separate; do not weaken or repurpose that lock. Preserve already-open immutable
snapshot behavior and File.Replace publication. Bounded lock acquisition is
synchronization waiting,not retrying target reads. Use a250ms acquisition budget;
contention expiry/abandonment fail closed with retained primary/cleanup diagnostics.
Do not reset any1s/5s sampling clocks after waiting.

Keep product owner JSON schema unchanged; document matching writer/reader build
requirement. Existing installed runtime is protected and remains untouched. New
candidate readiness must never infer an old runtime participates merely because
a named mutex can be created. Defer field distribution/integration until local
repair verified; TASK273 parser candidate need not be copied/rebound in this slice.

## Protection / environment

No real target,Unity/MCP,service/bridge,dependency installation,Git mutation,
irreversible deletion,AIServer or historical cleanup. Local process controls use
owned synthetic paths only. Python D:/python/python.exe -B,all children bytecode
disabled. SDK operations use repository toolchain environment wrapper before even
version probes: DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false and persistent User/Machine
environment comparison. Reuse cached restore/build assets; no unsolicited download.
Artifacts under `.codex-artifacts/task275-owner-coordination`; distributable
releases under dist only if produced as necessary local reviewable artifact.

## Acceptance / focused checks

- Golden canonical path/name vectors agree across C# and Python: separators,case,
  extended Windows path spelling,distinct roots; reject reparse/foreign scope.
- Actual production write path and actual selected read implementation participate;
  deterministic held boundary proves readers cannot open in replacement interval,
  while real bounded Windows writer/new-open concurrency yields complete valid
  snapshots with zero cooperating read gaps. Report counts,waits,errors,time and
  synthetic differences; do not convert bounded results to global guarantees.
- Cover first publication,cold absent,already-open snapshots,stopped publication,
  missing file,sharing denial,malformed content,identity drift,lock timeout,
  abandoned owner and release/cancellation/exception ownership exits as affected.
  Existing rejection semantics remain; no hidden read retries or stale cache reuse.
- Run necessary focused actual C# and Python controls,Editor pure-source compile
  checks where feasible and affected production build graph; no Unity launch or
  full regression. Tests bind actual selected sources,not validation stubs that
  bypass locks/identity or hand-written mirrors. Expected assertion failures
  produce nonzero; retain failures and precise evidence limits.
- Stable result/source seals,exact changed files and commands,resource closure,
  remaining installation/Unity/live limits. Independent focused reviewer reruns
  decisive controls and original issue regression only; in-scope findings route
  automatically for narrow repair/recheck without user approval.

## Ownership and result

Every new mutex/native handle/child/stream has explicit lexical owner and bounded
closure. Handle abandonment must release acquired ownership before error return,
preserving initiating failure plus cleanup errors. Synthetic fixtures and build
outputs retained by Parent until issue closure/approved retirement; no orphan
files/processes. Package source/meta/project entries remain managed by repository.
Report local repair separately from installation,real Recovery/Full,freshness,
performance and release. No new operational attempt is implied by local PASS.


## Result / independent review

PASS for the authorized local repair slice. Shared Windows named mutex coordination
now covers ProjectServiceLease publication, runtime/Editor owner reads, recovery/
binding, Python/native observation and snapshot capture. Canonical C#/Python names
match; validation and open/copy are inside a 250ms bounded gate. File.Replace, owner
schema, heartbeat, identity, missing and freshness semantics remain unchanged.

Production and validation Release win-x64 no-restore builds passed with zero warnings
and errors, downloads0 and persistent environment unchanged. Existing owner replacement
4/4, new coordination9/9, Python policy14/14, Editor lease/source controls and
snapshot probe passed. Final Python concurrency controls recorded 559 and1375 reads
with no errors; earlier final bounded run recorded482 reads/241 writes/0 errors.
Native owner WinError2/32 remains a diagnostic gap and freshness-ineligible; mutex
timeout, abandonment and cleanup failures remain fatal.

Coder stable outputs are under `.codex-artifacts/task275-owner-coordination`; prior
source/pins archive `.codex-artifacts/task275-owner-coordination/before` with
before-seal.json. Independent review PASS: `.codex-artifacts/task275-review/REVIEW.md`
and `verification.json`. No target/Unity/MCP/install/live Recovery/Full/performance/
release effect; installed runtime and old pins untouched. All owned children,streams
and handles closed; no orphan process or persistent environment change. Both roles
released.

Next: integrate this reviewed repair with the standalone TASK273 reader in a fresh
candidate only when preparing a future field envelope. Do not resume TASK272 or infer
freshness/release acceptance from this local PASS.
