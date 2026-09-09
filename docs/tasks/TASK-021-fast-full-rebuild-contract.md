# TASK-021: Freeze the Fast Full Rebuild contract

## Status

DONE

- Parent task: `none`
- Depends on: `TASK-020`

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this slice freezes cross-module source identity, persistence,
  convergence, capacity, migration, and release-performance boundaries.

## Objective

Create the versioned contract for the default user-facing Fast Full Rebuild path.
The contract must remove avoidable full-source reads without weakening source
immutability, complete graph semantics, failure atomicity, or immutable generation
publication. It must keep the diagnostic Forensic Capture path explicitly separate.

## Authoritative Decisions

- The user-facing Fast Full Rebuild target is `<=600s`. Approximately five minutes
  remains a later optimization target, not the first release gate.
- Forensic Capture is an explicitly selected diagnostic mode. It has a distinct
  command/profile/result identity and is not governed by the Fast Full Rebuild
  product target. Fast must never silently fall back to Forensic.
- Correctness checks remain hard gates. The redesign removes duplicate reads and
  redundant ownership; it does not suppress validation or publish partial Facts.
- New generations use the common fields `source_evidence_kind`,
  `source_evidence_digest`, and `source_length`.
- `.meta` is read once for parsing plus a complete content SHA-256. Final stability
  confirmation uses strong file identity rather than a second complete read.
- Allowlisted ordinary Unity YAML uses one source stream for strict UTF-8
  validation, Parser input, content SHA-256, and stability evidence.
- `.cs`, `.shader`, and `.lua` are initial identity-only `code_target` types.
  Their source bodies are not read and Lua content, dynamic references, and
  configuration references are not parsed.
- `.luac`, ordinary binary assets, and other non-parseable assets are `opaque` and
  do not receive a complete source read. A bounded prefix probe is permitted only
  as an explicit versioned degradation when complete strong identity is
  unavailable.
- YAML uses `content_sha256_v1`; identity-only and opaque routes use
  `strong_identity_v1`; the bounded probe degradation uses
  `strong_identity_prefix_v1`. `.meta` retains a real complete content SHA-256.
- Facts remain provisional until the final source/meta validation succeeds, after
  which one transaction may promote them for candidate publication.
- Watcher observation starts before the initial lightweight Inventory. Changes are
  coalesced by path during the build. The initial contract permits at most three
  bounded convergence rounds followed by a quiet window. Watcher overflow, source
  drift, or failure to converge fails closed.
- The final lightweight Inventory compares paths and compact strong identities; it
  does not reopen identity-only or opaque source bodies.
- One Worker-process Global Capacity Governor owns `metadata_io`,
  `content_stream`, `parser`, and `memory` admission. The first version keeps an
  ordinary source-heavy lane mutually exclusive with a large-YAML session.
- The single SQLite Writer, bounded FactBatch/backpressure, single Worker
  publication ownership, rollback, cleanup, cancellation, and old-generation
  continuity remain mandatory. Worker and Parser counts are not user settings.
- Large Unity YAML keeps the existing v4 isolated strategy in the first version.
  This task may define common routing, capacity, Evidence, and telemetry ownership,
  but must not redesign or activate that strategy.
- Old generations remain read-only compatible. Old and new Evidence schemas cannot
  participate in one incremental generation; the first new-schema Full Rebuild
  publishes through a complete atomic candidate switch.
- Benchmark planning covers identity-only concurrency `1/2/4/8`, ordinary YAML
  concurrency `1/2/4`, the existing four-Parser large-YAML regression, and a mixed
  synthetic workload. A sanitized suffix/size histogram may be derived from an
  existing Dataset JSONL without reopening source files.
- A projection of `<=600s` permits a separately authorized representative Full
  Rebuild. A projection above `600s` and at most `750s` returns to focused
  optimization; a projection above `750s` returns to architecture work without a
  real-project rerun. Correctness failure always blocks regardless of projection.

## Scope

- Add `docs/contracts/fast-full-rebuild-v1.md` as the normative contract.
- Update `docs/ROADMAP.md` only as needed to link the new contract and reconcile
  TASK-021 status without removing existing history or TODO items.
- Append a concise Coder result to this task card.

The contract must define:

- Fast versus Forensic command, profile, result, and performance ownership;
- the resource classification and source-read matrix;
- Evidence fields, kinds, digest ownership, and degraded-state semantics;
- provisional Fact promotion and immutable publication boundaries;
- Source Epoch inventory, Watcher, convergence, quiet-window, and fail-closed rules;
- Global Capacity Governor ownership and large-YAML mutual exclusion;
- old-generation compatibility and new-schema transition behavior;
- required telemetry and the synthetic/projection gate before another real run;
- the future user-facing extension-policy direction without implementing UI or
  project-specific defaults.

## Constraints

- Use generic library language only. Do not include a consumer name, machine path,
  private resource identity, source content, run ID, or environment-specific limit.
- Preserve all existing local-only Fixture, MCP, package, settings, bootstrap, and
  generated evidence state. Do not stage or modify it.
- Do not query AIServer Memory or Wiki.
- Do not modify runtime, Package, test, fixture, tool, or configuration code.
- Do not launch Unity, create a Unity project, use Unity MCP, or start a background
  Unity validation process.
- Do not enumerate or open representative project source files or `.meta` files.
- Do not commit, push, create a branch, or change unrelated task cards.
- Keep verification focused and below 10 minutes.

## Non-goals

- Implementing Fast Full Rebuild, the Evidence schema, a source lane, Source Epoch,
  the capacity governor, or the projection harness.
- Tuning production concurrency, queue, memory, I/O, Parser, or deadline values.
- Replacing, expanding, or rerunning the large-YAML v4 strategy.
- Adding the future extension customization UI.
- Running builds, automated test suites, Unity validation, Full Rebuild, Forensic
  Capture, performance measurements, or a full regression.

## Acceptance Criteria

- [ ] `docs/contracts/fast-full-rebuild-v1.md` is self-contained, versioned, and
  uses normative language for every authoritative decision above.
- [ ] Every resource class maps to one source-read policy, one Evidence kind, and
  explicit digest/stability ownership; unknown and degraded cases fail explicitly.
- [ ] The contract preserves complete graph semantics, provisional Fact isolation,
  atomic publication, rollback, cancellation, cleanup, and old-generation access.
- [ ] Source Epoch ordering and the bounded convergence terminal outcomes are
  unambiguous, including Watcher overflow and non-convergence.
- [ ] Capacity ownership prevents unbounded or independently configured lanes and
  makes the first-version ordinary/large-YAML mutual exclusion explicit.
- [ ] Schema migration cannot mix old and new Evidence in one incremental
  generation and requires a complete atomic first publication.
- [ ] Benchmark and projection outcomes cannot authorize a real run without a
  separate User decision, and performance never overrides correctness.
- [ ] `docs/ROADMAP.md` links the contract and remains consistent with TASK-020 and
  the TASK-021 through TASK-028 sequence.
- [ ] All changed prose is generic and contains no private project or machine data.

## Verification

- Exact command:
  `git diff --check -- docs/contracts/fast-full-rebuild-v1.md docs/ROADMAP.md docs/tasks/TASK-021-fast-full-rebuild-contract.md`
- Exact contract presence check:
  `rg -n "Fast Full Rebuild|Forensic Capture|source_evidence_kind|strong_identity_v1|content_sha256_v1|Source Epoch|Global Capacity Governor|600s|750s" docs/contracts/fast-full-rebuild-v1.md docs/ROADMAP.md`
- Manual focused check: compare the new contract only against this task's
  Authoritative Decisions and the adjacent Fast Full Rebuild Roadmap section.
- Expected duration: `<=10 minutes`.
- Adjacent regression suite: `none`.
- Do not build or run tests; this is a documentation-only contract slice.

## Result

Coder and Verifier append concise changed-file, focused-verification, and
remaining-risk results here. Existing results are not overwritten.

### Coder Result - 2026-09-08

- Status: `COMPLETE` for the frozen documentation slice. Source identity is
  branch `codex/resdb-development`, `HEAD=9e471e784754b4adece0c9c0a0f9efbe49ef9820`;
  the working tree remains dirty from pre-existing unrelated/local state and
  the staging area remains empty.
- Changed files:
  - `docs/contracts/fast-full-rebuild-v1.md` (new normative v1 contract)
  - `docs/ROADMAP.md` (minimal contract link and implementation/authorization
    boundary in the Fast Full Rebuild section)
  - this task card (append-only Coder Result)
- Contract coverage: Fast versus Forensic command/profile/result identities;
  class/read/Evidence matrix; source and `.meta` digest ownership; provisional
  Fact promotion; Source Epoch ordering, Watcher overflow, bounded convergence,
  quiet-window and fail-closed outcomes; Global Capacity Governor and
  ordinary/large-YAML exclusion; old-generation compatibility and atomic
  new-schema transition; bounded telemetry; synthetic/projection gates at
  `600s` and `750s`; and future extension-policy requirements.
- Focused verification:
  - `git diff --check -- docs/contracts/fast-full-rebuild-v1.md docs/ROADMAP.md docs/tasks/TASK-021-fast-full-rebuild-contract.md` -> exit `0`.
  - required term presence `rg` over the new contract and adjacent Roadmap -> exit `0`; all requested terms were present.
  - contract disclosure scan over the new document -> `0` private project/machine/run matches.
  - Roadmap link target `docs/contracts/fast-full-rebuild-v1.md` exists and resolves from `docs/ROADMAP.md`.
  - Manual focused comparison against all TASK-021 Authoritative Decisions and Acceptance Criteria -> complete; no implementation or authorization language was added beyond the frozen boundary.
- `NOT RUN`: builds, restore, automated tests, Unity/MCP, project creation,
  Full Rebuild, Forensic Capture, representative source access, performance
  measurement, external-project validation, commit, staging, and push.
- Protected state: `.codex`, Fixture package/settings/bootstrap changes,
  `FixtureProject/Library/ResDB/**`, unrelated dirty files, and other task
  cards were not reverted, cleaned, staged, or modified.
- Scope deviation: none. No runtime, Package, test, fixture, tool, or
  configuration file was changed.
- Remaining risk: this is a normative design freeze only. Implementation,
  schema fixtures, benchmark/projection evidence, and real-run authorization
  remain explicitly deferred to TASK-022 through TASK-028 and a separate User
  decision.
- Next actor: `resdb.verifier.deep`.
- Next action: perform read-only focused review of the new contract against
  TASK-021 and the linked Roadmap section; report any finding to the User or
  Planner without expanding into implementation or runtime validation.

### Planner Repair Decision - 2026-09-08

- User decision: repair the frozen TASK-021 contract now. Keep this task
  `DOING`; do not create a new task or expand into implementation.
- Frozen repair P1-1: the initial and final lightweight Inventory may observe
  paths, classification keys, and compact strong identities, but MUST read zero
  source or `.meta` content bytes. If an event or identity change requires new
  classification or Evidence, the affected path MUST return to its owned route
  in a bounded convergence round before the next lightweight Inventory. Neither
  Inventory may reopen a content stream as an Evidence shortcut.
- Frozen repair P1-2: define every Evidence digest so independent
  implementations produce the same bytes. `content_sha256_v1` is lowercase
  64-hex SHA-256 over the exact complete content byte stream. Define
  `strong_identity_v1` with an explicit domain-separated canonical preimage,
  ordered fields, integer/boolean encoding, UTF-8 encoding, and lowercase
  64-hex SHA-256 output. Its Windows fields MUST align with the strong signature
  already frozen by `external-source-parser-v1`: volume serial, 128-bit file ID,
  creation/last-write/change times, file length, and delete-pending state.
  Large Unity YAML MUST use `content_sha256_v1`; its v4 contract governs the
  isolated read/parse route rather than defining an unnamed Evidence kind.
- Frozen repair P1-3: `strong_identity_prefix_v1` is diagnostic failure
  Evidence only. Its probe is the first at most `65536` source bytes and records
  the actual prefix length and available identity inputs in its own normative
  canonical preimage. It MUST NOT appear in a valid generation record or permit
  candidate publication. Unavailable complete strong identity therefore fails
  the Fast route closed while preserving this bounded diagnostic receipt.
- Adjacent correction: replace the nonexistent Roadmap slug
  `TASK-020-representative-stage4a-performance-baseline` with the actual
  `TASK-020-representative-stage4a-observability-attempt`. Do not alter TASK-020
  history or its performance disposition.
- Repair scope is limited to `docs/contracts/fast-full-rebuild-v1.md`, the one
  adjacent `docs/ROADMAP.md` reference, and an append-only repair result in this
  task card.
- Focused Coder verification remains the two existing documentation commands.
  Verifier recheck is limited to these three P1 findings, the corrected Roadmap
  reference, link resolution, diff whitespace, and disclosure; no broader
  contract audit, build, test, Unity/MCP, or representative-resource work.
- Next actor: `Coder` (`resdb.coder.deep`).
- Next action: apply this frozen repair, append a new repair result without
  rewriting the earlier Coder Result, and hand the stable files directly to
  `resdb.verifier.deep` for the bounded repair recheck.

### Coder Repair Result - 2026-09-08

- Status: `COMPLETE` for the frozen finding-only documentation repair. Source
  identity remains branch `codex/resdb-development`,
  `HEAD=9e471e784754b4adece0c9c0a0f9efbe49ef9820`; no staging, commit, or push
  occurred.
- Changed files:
  - `docs/contracts/fast-full-rebuild-v1.md`
  - `docs/ROADMAP.md`
  - this task card, for this append-only Repair Result
- Repairs:
  - initial and final lightweight Inventory now read exactly zero source and
    `.meta` content bytes; dirty paths return to their owned route in the next
    bounded convergence round before another zero-content Inventory;
  - `content_sha256_v1` now hashes exact complete bytes without transformation,
    and `strong_identity_v1` has a domain-separated UTF-8/LF canonical preimage
    with ordered Windows strong-signature fields and canonical decimal,
    boolean, file-ID, and lowercase SHA-256 encodings;
  - large Unity YAML uses `content_sha256_v1`, while the existing v4 contract
    remains responsible for the isolated read/parse route;
  - `strong_identity_prefix_v1` is capped at the actual first 65,536 bytes and
    has its own canonical diagnostic preimage. It is failure evidence only and
    cannot appear in a valid generation, validate Facts, or permit publication;
  - the Roadmap TASK-020 reference now uses
    `TASK-020-representative-stage4a-observability-attempt` without changing its
    history or performance disposition.
- Focused verification:
  - the task's exact `git diff --check` command -> exit `0`;
  - the task's exact required-term `rg` command -> exit `0`;
  - finding-specific presence checks for zero-content Inventory, owned-route
    convergence, canonical Evidence preimages, large-YAML Evidence, 65,536-byte
    diagnostic cap, publication prohibition, and the corrected Roadmap slug ->
    exit `0`;
  - Roadmap contract link resolves; targeted contract disclosure findings `0`;
    new-contract trailing-whitespace findings `0`.
- Original errors: none.
- `NOT RUN`: build, restore, automated tests, Unity/MCP, project creation,
  representative source access, Full Rebuild, Forensic Capture, performance
  measurement, runtime validation, commit, staging, and push.
- Protected state: all pre-existing local Fixture, MCP, package, settings,
  bootstrap, generated evidence, unrelated tasks, and other dirty files remain
  unmodified and unstaged.
- Scope deviation: none. The earlier Coder Result was not rewritten; no runtime,
  Package, test, fixture, tool, or configuration file changed.
- Remaining risk: implementation, executable schema fixtures, migration proof,
  benchmarks, projection evidence, and any real run remain deferred to the
  later task sequence and separate User authorization.
- Next actor: `resdb.verifier.deep`.
- Next action: recheck only the three frozen P1 findings, corrected TASK-020
  slug, contract link, whitespace, and disclosure. Do not expand into another
  full contract audit or runtime validation.

### Planner Closure - 2026-09-08

- Final verdict: `PASS`; TASK-021 is `DONE`.
- The frozen contract slice and its finding-only repair are complete. The three
  P1 findings and the adjacent Roadmap reference finding are closed.
- Accepted verification boundary: documentation diff/term checks, link
  resolution, whitespace, disclosure, and the three repaired semantics. Build,
  tests, Unity/MCP, runtime validation, representative resources, and Full
  Rebuild remain `NOT RUN` because they are outside this contract-only task.
- Remaining implementation, schema, migration, benchmark, projection, and
  real-run work remains owned by TASK-022 through TASK-028 and separate User
  authorization.
- Next actor: `Planner` and `User`.
- Next action: align TASK-022 rebuild measurement foundation before creating or
  dispatching its development card.

## Next

- Actor: `Planner` and `User`
- Action: align TASK-022 rebuild measurement foundation; do not dispatch it
  until its focused scope and acceptance evidence are agreed.
