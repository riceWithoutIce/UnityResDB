# Watcher Aggregation v1 Contract

Status: accepted Integration B Watcher baseline on 2026-07-27.

This contract freezes how the Project Service converts Windows filesystem
notifications into bounded dirty hints. A Watcher is never an index correctness
source: it does not parse resources, determine final existence, mutate the
database, or report freshness. Manifest Reconcile remains authoritative.

## Registration boundary

- Create one recursive `FileSystemWatcher` for each non-overlapping configured
  physical root, never one Watcher per file or directory.
- Collapse a configured root nested beneath an already covered root. The total
  registration count has a fixed upper bound and fails closed when exceeded.
- Each physical root must exist inside the selected Unity project and must not
  cross a reparse-point boundary during registration.
- Each logical root is a normalized project-relative `Assets` or
  `Packages/<package>` path. Absolute paths and parent traversal are rejected.
- `IncludeSubdirectories` is always enabled. `InternalBufferSize` is fixed per
  registration and constrained to 4-64 KiB; it never scales with project file
  or directory count.

Deep or wide directory layouts therefore affect operating-system notification
traffic, but do not multiply Watcher instances or managed buffers.

## Callback boundary

A callback may only:

1. record a monotonic observation timestamp and a saturating event count;
2. map the callback path to a normalized logical path;
3. pair a source path and its `.meta` path under one resource key;
4. merge create, change, delete, rename-from, and rename-to operation flags; or
5. promote the active window to `bulk_dirty`.

Callbacks do not read source or `.meta` contents, query Unity, open SQLite,
start an Index Worker, publish a generation, or modify any project source,
Package, VCS, or configuration file.

Rename retains at most the old and new resource keys. Repeated notifications
for the same key merge flags instead of creating queue entries. Source and
`.meta` notifications for the same resource merge into one record while
preserving which side was observed.

## Bounded dirty window

Each active window has fixed limits for retained resource paths and total event
rate. It stores only:

- first and latest observation time;
- a saturating event count;
- up to the configured number of distinct resource records; and
- a bounded set of enum-valued bulk reasons.

The following signals promote the window to sticky `bulk_dirty`:

- detailed-path capacity reached;
- event-rate threshold exceeded;
- Watcher internal-buffer overflow;
- another Watcher error;
- a directory-level change hint; or
- an invalid or out-of-root callback path.

Promotion immediately discards all detailed paths. Later notifications update
only bounded counters, reasons, and the latest stability time; the window never
returns to targeted mode. This prevents event storms from retaining memory in
proportion to changed files.

## Quiet-window sealing

A window seals only after no notification has arrived for the configured quiet
period. A targeted window emits its bounded resource records. A `bulk_dirty`
window emits no detailed paths and requests full Reconcile. Sealing atomically
resets the active window so later notifications form the one bounded tail batch
defined by `project-service-lifecycle-v1.md`.

Quiet-window expiry is a batching decision, not proof that the filesystem is
stable or the index is fresh. The service remains dirty until the selected
Reconcile and generation publication complete successfully.

## Correctness and recovery

- Watcher loss, overflow, offline Editor intervals, VCS updates, and package
  replacement converge through Manifest Reconcile.
- A targeted batch may be widened by Reconcile to subtree or full scope when
  final filesystem state is ambiguous.
- Directory changes are treated as full-Reconcile hints because folder nodes
  are not indexed and one notification may represent an unbounded subtree.
- Invalid paths fail closed to full Reconcile; they are never followed outside
  the configured roots.
- MCP reads cannot start, wake, wait for, or control Watcher/Reconcile work.

## Required validation

- 512 nested or sibling directories do not increase the Watcher count beyond
  the two configured non-overlapping roots;
- a real Windows Watcher notification becomes one bounded targeted hint;
- source and `.meta` notifications pair without source-file I/O;
- create, delete, and rename notifications collapse deterministically;
- capacity, event rate, overflow, directory, error, and invalid-path signals
  promote to detail-free sticky `bulk_dirty`;
- 100,000 concurrent callbacks retain no more than 128 resource paths; and
- quiet-window sealing resets the active batch.

The validation workspace and all reports remain under the selected project's
`Library/ResDB`. Unity and AssetDatabase are not started.

## Out of scope

- Manifest enumeration, streamed diff, and targeted/subtree/full selection;
- final deletion, move, GUID replacement, package replacement, and scope-change
  semantics;
- production numeric defaults for quiet time, path capacity, event rate, or
  periodic safety Reconcile;
- actual Index Worker launch and Fact Aggregator integration;
- project-local IPC and Unity Window controls; and
- production automatic maintenance activation.
