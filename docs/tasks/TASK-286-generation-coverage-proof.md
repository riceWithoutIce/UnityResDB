# TASK-286: Bind expected query coverage to each saved generation

## Status / authority

PASS_LOCAL_NARROW_REVIEW — parent TASK285 explicit offline direct tooling repair authority.
TASK285 permanently STOP after1 query,0 Recovery/Full; no live quota transfers.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep; Verifier: resdb.verifier.deep
- Native main model/reasoning inheritance, no override
- Sole Coder writer then stable read-only scoped Verifier

## Objective

Fix the actual complete-payload mismatch without weakening equality. TASK285's
saved first response differs from driver.expected(p.template(status),phase1) only
in coverage.expected_hash: current validated DB40a473... vs old template16c9b4....
Freshness is exactly equal. Driver rewrites generation/build but inherits the
template's old coverage. Product FormalResourceBaseQuerySession.ReadCoverage reads
the selected generation's formal_base_coverage row. Expected payload must use
independently validated saved DB coverage for that phase, never observed response
fields or historical constants. Keep four queries and current Full requirements.

## Scope / protection

Derive fresh revision07 selected helper graph; artifacts under
`.codex-artifacts/task286-generation-coverage-proof`. Primary changes: coverage
derivation/validation, admission/proof/gate/driver expectations and direct
binding/observer dependencies. Read saved TASK285 snapshots/response and immutable
product source only. Never mutate revision06, original snapshots/STOP/response,
installed distribution/product or input files. Keep fresh future field roots
absent; rebind all actual selected pins/seals. No extra template-derived framework.

## Invariants / constraints

- Determine generation-dependent payload fields across status/Material/Animation
  narrowly from actual selected reader/template path. Derive coverage from sealed
  raw immutable SQLite under exact active/manifest/hash identity, with product's
  array encoding, typed members and singleton/semantic validations. Preserve old
  Base coverage through Recovery; new Full must derive from new DB/generation.
- Add proof/gate coverage binding coherently across actual prepare, independent
  binding, driver and phase2/3 proof consumers. Reject forged/missing/wrongtype or
  mismatched coverage, not just wrong expected_hash. Existing full payload equality,
  status/owner/epoch/lease/STOP/currentFull/receipt checks remain strict.
- Do not read expected coverage from actual query results, copy actual hash into
  fixture/template, skip fields, synthesize missing native content or reset real
  state. Bounded empty-journal subset remains unchanged. No product semantics
  expansion, generic nonempty support, unrelated refactor or broad regression.
- Local direct implementation/checks/corrections are covered. No target reads,
  Unity/MCP/live calls/connections/Recovery/Full, install/restart, FixtureProject,
  network/AIServer/Git/deletion. Important scope/protection changes escalate only
  the exact addition. Parent waits without inspecting changing Coder files.

## Acceptance / exact verification plan

- Reproduce TASK285 mismatch with actual normalization/template/expected function
  on its immutable response. Derive coverage independently from saved DB BEFORE
  comparing response. Corrected full data and freshness must both match exactly.
- Execute ACTUAL selected prepare/binding/phase1 gate and driver expectation on
  saved native snapshot bytes; Recovery proof2 and current Full proof3/phase3
  must project correct per-phase coverage. Use explicitly declared owned path/
  historical clock adapters only for offline replay; keep original native raw
  data/hashes/identity unchanged. Later transitions may remain labeled synthetic.
- Focused negative controls for malformed/extra/missing coverage rows, wrong
  primitive types/array encoding/hash/counts/scope, raw DB/hash/generation mismatch,
  forged gate/metadata, old coverage leaking into new Full or changed coverage
  during Recovery. Reuse existing typed receipt/currentFull protections.
- Run corrected actual driver parsing/expected comparison for status and both
  resource templates without real query. Native observed first response is one
  captured point; fake later RPC data must not be called real acceptance. No full
  installer/product suite. Any changed action root requires full C#6 compile and
  wrong-target check. Record exact commands/seals/original failures/resources.
- Stable independent narrow review and required focused rerun only. In-scope
  findings route via Parent for direct correction/recheck; stop once checks pass.

## Completion / ownership

Local PASS only. Separate native saved replay from synthetic later phases; no
live freshness/Full/performance/release claim. Close owned children/streams/file/
SQLite handles; Parent owns retained evidence until explicit retirement. TASK285
remains STOP; no future field action or new authority follows from local repair.

## Coder Result

Focused independent coverage + actual selected graph PASS55; complete changed C#6 action/wrong-target PASS. Native inherited main model/reasoning, no override; exact backend identifiers unavailable.
Native saved DB independently derives coverage before saved call1; corrected complete data/freshness exactly match. All143 raw records unchanged; synthetic later phases and historical root/clock adapters declared. No ignored payload fields or template edits; four-query/RPC body unchanged.
Bundle manifest SHA256 68ad1db850fd344bdd31b74273ef3c7c5b603857154287354b0701eab4e86162.
See `.codex-artifacts/task286-generation-coverage-proof/RESULT.md`, FIELD-MAP and revision07 manifest/delta/seals for exact commands/retained failures/reused proof/resource closure. No target/live/install effects; future roots absent; TASK285 remains permanently STOP. Pending stable independent scoped review.

## Independent Result

PASS_LOCAL_NARROW_REVIEW, no blocking scoped findings. Independent exact focused
rerun55 and complete changed C#6 action/wrong-target passed. DB derivation precedes
opening saved call1; complete data and freshness match, stage DB/coverage bindings
and adjacent negative controls pass. All20 roles/transitive pins and old/new seals
match. Original143 raw files/response/templates and whole async RPC/four-call/full
equality/STOP/closure body unchanged. Later transitions remain labeled synthetic.
Reports `../../.codex-artifacts/task286-generation-coverage-review/REVIEW.md` and
`review-result.json`. Native inherited role settings/no override; exact backend
metadata unavailable. Focused resources closed; no target effects. Local task
complete. TASK287 is a concrete proposed fresh field envelope, not authorization.
