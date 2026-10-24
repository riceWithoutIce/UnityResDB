# Development checkpoint — 2026-10-24

## Purpose and scope

The user requested one Git checkpoint and GitHub Project task-state sync before
researching comparable open-source Unity resource indexes. This checkpoint saves
the accumulated Package source and docs on `codex/resdb-development`. It is not a
release, a new acceptance run, or a claim that all accumulated changes were
independently accepted together.

FixtureProject local configuration/bootstrap changes and `.codex/config.toml`
remain outside the checkpoint. Ignored `.codex-artifacts/`, `dist/`, private
resource samples, databases, traces and runtime outputs remain local. No force-add.
Selected baseline identities are copied into the tracked
`full-rebuild-baseline-selected-bindings-20261024.json`; copying hashes does not
publish the referenced artifacts or create a full reproducible build snapshot.

## Current disposition

- Current route and conclusions frozen in `full-rebuild-baseline-20261024.md`.
- Keep YamlDotNet, Material context semantics and existing bounded ownership.
- Animation candidate remains opt-in; ordinary production calls use Default.
- G0 front-end research remains paused; no accepted performance comparison.
- Representative complete published Full Rebuild <=600s remains unaccepted.
- Latest discussed TASK-150 operational evidence is a budget-cancelled partial
  run: 61760/133989 records, Worker ~598.472s, no publication. It is historical
  run evidence, not a run of this new Git checkpoint.
- TASK-154/155 support retained allocation opportunities, with CPU attribution
  limits; TASK-161/162 generated removed-work checks do not prove project speedup.
- Begin design/research of alternative foundations. No new implementation,
  Unity action, deployment or real Full Rebuild is authorized by this sync.

## GitHub task reconciliation

Active board: owner `riceWithoutIce`, Project 9, current `UnityResDB` repository.
Project 6 belongs to `UnityResDB-legacy` and is left unchanged.

The board's early TASK-026/027/028 draft labels were capability placeholders,
not final task-card identities. Preserve those labels with explicit mappings:

| Existing board capability | Current source of truth | State meaning |
| --- | --- | --- |
| TASK-022 measurement foundation | TASK-022 | Done: task scope only |
| TASK-023 Source Evidence | TASK-023 | Done: task scope only |
| TASK-024 identity-only lane | TASK-024 | Done: task scope only |
| TASK-025 ordinary YAML single stream | TASK-025 | Done: task scope only |
| Early TASK-026 Source Epoch convergence | TASK-027 kernel, TASK-029 production routes, TASK-031 closure; v2 contracts later supersede v1 convergence | Done for implemented capability; historical TASK-028 remains DOING/FAIL in its frozen record, not relabelled |
| Early TASK-027 capacity governor | TASK-030 | Done for implemented capability; actual TASK-027 is the kernel |
| Early TASK-028 projection gate | TASK-032 | Done for projection slice, not representative performance acceptance |
| TASK-065 meta coverage closure | TASK-065 and its declared boundaries | Done for source/generated closure |

Keep issues #1 and #10 open/In progress. Keep #3 conditional/Backlog with an
explicit paused disposition for G0. Do not close representative acceptance or
turn a successful bounded cancellation into publication/performance PASS.
Use one roll-up board item for the newly frozen optimization/research baseline
and one research-only item for comparable open-source indexes, avoiding a mass
recreation of historical task cards.

## Verification boundary

No new SDK build, focused test, Unity run or performance measurement is included.
Existing scoped results remain attributable to their old source/build snapshots.
Git whitespace inspection reports two existing EOF blank-line warnings in
ROADMAP and external-source-parser-v1; no source or frozen report is normalized
to alter that history. Commit scope, staged names and retained excluded changes
are checked separately. A local commit is not a remote push or release.

The first staging command stopped on an existing empty `.git/index.lock` dated
2026-10-21. Read-only inspection found no Git/SSH/GPG process; its empty bytes
were archived under the local assessment artifact root before removing that
specific stale lock. The failed staging command did not change the index.
