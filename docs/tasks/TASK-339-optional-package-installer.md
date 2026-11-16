# TASK-339: Independent optional-package installer

## Status

PASS_LOCAL_ONLY — installer, four scoped review repairs and independent local candidate complete.

- Parent task / authorized stage: TASK-338 package boundary plan; user selected an independent optional-package installer while preserving the existing core release and installer.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Reasoning: inherit main session at dispatch
- Selection reason: one bounded filesystem installer with task-owned sandbox controls and stable independent review; exact backend metadata is disclosed if unavailable.

## Objective

Create a local, separately owned installer contract for the sealed optional
`com.rice.unity-resdb.mcp-automation` package. It must validate the 22-file source
seal, back up the exact consumer package manifest/lock and package state before any
write, and make a bounded optional-package pointer change without changing the core
release contract.

This task prepares and validates the installer locally. It does not install into a
consumer project or perform Unity/MCP operations.

## Scope

- New installer source and task-local controls under `.codex-artifacts/task339-optional-package-installer/`.
- If a distributable helper is needed, place it inside the optional package's `Tools~`
  directory and bind it to the package seal; do not modify the core publisher/installer.
- After focused review, materialize a separate workspace-local candidate under
  `dist/0.1.0-preview.1-task339-optional-installer/`: copy the unchanged sealed optional
  package and reviewed standalone installer alongside their seals/instructions. Keep the
  installer outside the 22-member package so the accepted package inventory is preserved.
  Use a distinct optional-release manifest, never alter a core release or pretend compatibility
  with the core installer. This is local artifact delivery, not consumer installation or remote publication.
- Validate exact consumer root, package source, manifest/lock ownership, existing package
  pointer conflicts, backup path containment and reparse safety.
- Define explicit backup, write, result, unknown and idempotent-owned-rerun records.

## Authorization envelope

- User decision authorizes this local installer contract and offline implementation only.
- Protect core package/release/installer, optional package source/meta, consumer projects,
  assets/meta/config/Base/gap/epochs, all prior evidence and stopped attempts.
- No consumer installation, manifest/lock write, Unity launch/reload, MCP/HTTP/pipe call,
  EditorPrefs change, process probe, Full, Recovery, Query or resource modification.
- Offline controls use task-owned sandboxes and may substitute only filesystem edges.

## Constraints

- Backup must be durable and complete before the first consumer write. Unknown or partial
  writes are attributable and non-replayable; do not auto-rollback/delete or claim success.
- Validate exact package name/version/seal and source containment. Reject traversal,
  reparse ancestors, foreign ownership, malformed/duplicate manifest fields, conflicting
  package pointers, and manifest/lock drift.
- Preserve existing core package pointer and lock semantics. Optional installation must be
  additive and explicit; no automatic enablement, registration, EditorPrefs or MCP changes.
- Same owned operation and same payload may disclose its prior result; conflicting payload,
  missing terminal result or ambiguous restart refuses without replay. Keep outputs bounded.

## Non-goals

Actual consumer installation, Unity import/compile, MCP discovery/enablement, transport
normalization, resource mutation, Full/Recovery/Query and remote release publication.

## Acceptance Criteria

- [x] Exact optional-package seal and source ownership validation.
- [x] Backup-first additive manifest plan with unchanged lock bytes, safe containment and foreign-state refusal.
- [x] Unknown/idempotent/conflict behavior and no automatic cleanup/replay.
- [x] Offline controls exercise actual installer logic in a task-owned sandbox; core and prior
  optional-package sources/evidence remain unchanged.
- [x] Independent focused review and closure with live-install boundary clearly disclosed.

## Gate Classification

- Functional hard gates: writes before backup, wrong package/source, manifest or lock drift,
  path escape/reparse, duplicate/conflicting operation, unowned or replayed unknown result.
- Evidence status: local-only; no consumer or Unity proof.

## Verification

- Exact task-local control command and source/package seal are required before handoff.
- One adjacent regression for prior package seal/adapter source protection is sufficient;
  do not run full repository or Unity suites.

## Result

The standalone PowerShell installer is implemented and independently reviewed. It validates
the exact 22-member optional package and caller-supplied admission, preserves core/unrelated
manifest values and all lock bytes, and durably backs up before consumer ownership/package/
manifest writes. Closure declarations are caller evidence; the installer does not attest
process exit. Missing prerequisites, stale target/source, conflicting pointers and unknown
owned outcomes refuse without replay, automatic rollback or cleanup.

Original review found three P1 issues (unowned catch output, nondurable backup completion,
missing decisive admission reread after staging) and one P2 (control-output containment).
All four are corrected and closed by focused review-02. Final controls-08 passes 27/27 using
the actual entry point in owned sandboxes; breakpoint injections verify backup-flush failure
ordering and concurrent manifest preservation without production fault hooks. Original
handoff/controls/review and original source archive remain preserved.

The local candidate `dist/0.1.0-preview.1-task339-optional-installer/` contains exactly 26
files: unchanged 22-member optional package, reviewed installer, original package seal,
README and distinct optional-release manifest. Complete lengths/hashes/inventory match.
No core release/runtime bytes were copied or modified. All 178 protected core/adapter
source hashes remain unchanged. Native roles inherited parent model/reasoning; exact
backend execution metadata was unavailable.

See [closure](../../.codex-artifacts/task339-optional-package-installer-closure.md),
[review-02](../../.codex-artifacts/task339-optional-package-installer-review-02.md), and
[candidate instructions](../../dist/0.1.0-preview.1-task339-optional-installer/README.md).
No consumer installation/import, live discovery/enabling/transport or freshness is established.

## Next

Use the concrete candidate in a separately authorized consumer installation and import gate.
Unity stays closed until installation has completed; reopen only for import/compile/Validate.
