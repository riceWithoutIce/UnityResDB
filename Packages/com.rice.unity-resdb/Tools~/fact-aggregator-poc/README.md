# Unity ResDB Fact Aggregator POC

This test-only `.NET 10 win-x64` POC implements independently reviewable
slices of Project #19. It accepts bounded normalized FactBatch
messages through one bounded in-process channel and writes them through one
Aggregator reader and one SQLite staging connection.

After the reader obtains one message, it groups only the currently available
contiguous messages into one SQLite transaction. The production policy is
bounded to 32 logical writer operations and 4 MiB of declared serialized
FactBatch/target-catalog work, with a separate 64-message hard ceiling. The
reader never waits for another producer to fill a transaction. It preserves
message order and checks cancellation before every message and before commit;
an exception or cancellation rolls back the whole current transaction.
Normal completion drains accepted batches before finalization. Dispose closes
input and waits for the same writer, while external cancellation rolls back the
active batch and releases queued publishers; no unvalidated staging database is
eligible for immutable publication.

The final integration slice references the reviewed Project #18 Unity YAML
Provider directly. One attempt-scoped bridge validates Provider batch bytes,
maps only unresolved normalized Facts, recomputes Aggregator schema bytes, and
waits on the same bounded channel from the external Worker thread. It creates
no second queue, writer, connection, Worker, or whole-file Fact collection.
The Provider standalone project keeps its original framework-dependent lock;
the Aggregator RID graph owns the separate reviewed Provider lock under
`locks/`, so either restore entry point cannot rewrite the other's dependency
shape.

Provisional facts are written to staging rows rather than retained as a whole
file in managed memory. `FileCompleted` promotes one attempt into committed
evidence and derives deduplicated asset-level edges. `FileFailed` and cancelled
terminals delete provisional rows and cannot become commit-eligible.

The complete current identity/catalog view ends with one count-checked terminal.
Missing or mismatched terminals fail closed, so an interrupted enumeration
cannot turn absent identities into deletions. A replacement build may open one
validated baseline database through one generation-scoped read-only connection;
it never opens one reader per file, attempt, batch, or session. Baseline
identities are streamed into a disk-backed SQLite temp table rather than an
unbounded managed collection.

Current identity hashes and last-known-good fact-source hashes are stored
separately. Existing GUID parse failures retain old evidence as stale, including
after a path move. New GUID failures retain only identity with unknown outgoing
coverage. Since the candidate receives the complete current identity set,
confirmed deletion, out-of-scope removal, and same-path GUID replacement omit
the old GUID and therefore remove that old source's outgoing facts. Facts never
transfer automatically between GUIDs.

Validated candidates can be published under an isolated POC root as immutable
`generations/<generation>/resdb.sqlite` directories. Each generation also owns
an exact manifest and ownership marker. The publisher revalidates the copied
database before and after its staging-directory rename, then atomically replaces
one bounded `active-generation.json` pointer. A reader already connected to the
old SQLite generation remains pinned while new readers select the replacement.
Crash recovery deletes only accurately marked staging directories and owned
pointer temporaries; immutable generation directories are never auto-deleted.

The integration contract runs the hand-reviewed Unity YAML Golden corpus twice
through Provider, Aggregator, SQLite, and publication. It reconstructs the four
required reverse queries, proves deterministic logical content, rejects old
SQLite schema and coverage identities, and activates only a fresh full rebuild
while an already-open reader remains pinned to the old generation. A cancelled
hard-pressure token stops a Provider blocked on backpressure without validating
or publishing its partial candidate.

This POC does not start Unity, call AssetDatabase, parse source files, reuse the
legacy AssetDatabase snapshot/coverage schema, wire publication into the Package
runtime, expose MCP, reclaim old generations, or change the Package version.
Its SQLite and publication files are disposable POC data, not queryable
production generations.

The contract suite verifies completed promotion, evidence retention, edge
deduplication, failed/cancelled provisional rollback, interleaved attempts,
batch-boundary independent logical content, target-state finalization,
last-known-good recovery, delete/move/GUID-replacement behavior, baseline
immutability, immutable generation publication, atomic active-pointer switching,
pinned old readers, four injected crash windows, tampered-generation rejection,
generation-ID collision rejection, real Provider lifecycle bridging, Golden
reverse-query reconstruction, schema/coverage full-rebuild gates,
candidate-catalog terminals,
bounded-channel backpressure, bounded transaction operation/byte limits,
empty-queue immediate commit, transaction failure/cancellation rollback,
open-attempt limits, malformed lifecycle fail-closed behavior, and SQLite
schema/integrity. Reports
include queue, FactBatch, SQLite disk, wall/CPU, managed allocation, GC, Working
Set, Private Bytes, and classified anomaly metrics. The logical SHA-256 covers
ordered relational content; it is not a claim that SQLite page layout is
byte-for-byte identical across files. SQLite temporary B-trees use a run-local
disk temp directory, the connection page cache is capped at 8 MiB, and mmap is
disabled for this bounded-memory POC.

Writer-operation metrics count logical SQLite operations that returned
successfully, even when a later message rolls back their enclosing batch.
Transaction and commit metrics count physical SQLite boundaries; rollback or a
failed commit increases transactions without increasing commits. Writer elapsed
time includes transaction begin, commit, and rollback work as well as the
logical mutations.

Provider facts carry `unresolved` target state. Bounded catalog batches add only
excluded and package-unavailable GUID evidence; accepted asset identities and
the known Unity built-in GUID set remain separate. After every message and file
attempt is terminal, the Aggregator resolves project, built-in, missing,
excluded, and package-unavailable states in one candidate-generation view.

## Run contract tests

From the repository root:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/scripts/Restore.ps1' -Initial
& 'Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/scripts/Run-Contract-Tests.ps1'
```

The runner performs a short capability preflight before restore and build. To
run only that preflight:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/scripts/Run-Contract-Tests.ps1' -PreflightOnly
```

The Fact Aggregator preflight checks the atomic replacement primitive used by
publication. Exit `0` means ready, exit `2` means the environment is blocked by
an explicit platform or permission capability, and exit `1` means an unexpected
probe or cleanup failure. A blocked preflight does not claim contract coverage.

Generated state is limited to:

```text
<unity-project>/Library/ResDB/poc/fact-aggregator-v1/
<unity-project>/Library/ResDB/reports/fact-aggregator-v1/runs/<run-id>/
```

Cleanup is explicit and ownership-checked:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/scripts/Clean.ps1' -Confirm
& 'Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/scripts/Clean.ps1' -IncludeReports -Confirm
```

Passing this slice approves only the isolated Provider/Aggregator/publication
contract. It does not approve production activation, old-generation
reclamation, or representative-project acceptance.

Project #20 receives test-only friend access to reuse the reviewed bounded
channel, single SQLite writer, baseline reader, and immutable publisher in one
real external Worker contract. The access does not create a public Package API.
