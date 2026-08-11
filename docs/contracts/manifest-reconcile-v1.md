# Manifest Reconcile v1 Contract

Status: accepted Integration B Manifest baseline on 2026-07-27.

This contract freezes how one Project Service job converts a bounded Watcher
batch and complete external Provider observations into a compact candidate
Manifest and a streamed identity diff. It does not grant MCP any write or job
control authority and does not activate production indexing.

## Correctness authority

Watcher paths are only affected-scope hints. Absence becomes deletion only
after the selected targeted paths, subtree prefixes, or complete scope have a
Provider completeness receipt bound to both:

- the normalized settings/root scope hash; and
- the exact reconcile-plan hash.

`package_unavailable`, enumeration failure, Provider failure, or cancellation
produces an incomplete receipt. It is rejected before record enumeration or
candidate creation, so provisional absence cannot delete prior facts. The
previous complete Manifest and active query generation remain selected.

## Compact Manifest

Each resource has one path-sorted logical record containing:

- normalized logical path and owning logical root;
- optional lower-case Unity GUID;
- versioned resource class and state;
- a compact source fingerprint; and
- a separate compact `.meta` fingerprint.

An indexed record requires source, `.meta`, and GUID evidence. `missing_meta`
contains source-only evidence and no GUID. `orphan_meta` contains meta-only
evidence and may retain its parsed GUID for diagnostics, but it is not an active
GUID identity. `invalid_meta` contains the available source/meta fingerprints,
no GUID, and one stable parse failure code. It is a listed diagnostic record,
not an indexed resource. Folder and folder-meta records are not accepted as
resources.

Production full and incremental Manifest observation continues past
deterministic `.meta` content failures by emitting `invalid_meta`. Structural,
stability, confinement, and cancellation failures remain fail-closed. The
scanner's default strict API remains available to callers that require an
immediate content-error failure.

Fingerprints contain bounded length, last-write time, and an optional bounded
stable file-identity token. They are change-selection evidence, not a substitute
for the stable reader or Provider. Binary payloads are not repeatedly content
hashed merely to emulate importer behavior.

For an extension registered as a Unity YAML candidate, Manifest observation may
capture at most a 4 KiB read-only prefix between matching source fingerprints.
YAML-forbidden control-byte evidence can only narrow `yaml_candidate` to
`opaque`; it cannot expand the extension registry. A changed source during this
probe fails observation. The Worker derives the class again from a prefix
captured during its complete stable hash read, and a Manifest/Worker class
disagreement fails before identity or Provider publication. Invalid UTF-8 or
YAML without positive binary evidence remains a Provider failure.

One immutable candidate directory contains:

```text
manifest.json
records-by-path.jsonl
identity-by-guid.jsonl
```

The descriptor binds schema, normalized scope, record/index counts, payload
byte counts, SHA-256 values, and external-sort high-water metrics. The identity
file is a compact `(guid, logical_path)` index for active records. Duplicate
case-insensitive paths or duplicate active GUIDs fail before `manifest.json` is
written.

The Manifest is not a JSON array and is never loaded as a complete object
graph. Every JSONL record has a hard UTF-8 byte limit and canonical LF framing;
missing final LF, blank/CRLF framing, malformed JSON, count drift, sort drift,
and payload hash drift fail closed.

## Bounded external sort

Path, GUID, unmatched-identity, and final-operation ordering use the same
external sorter:

- a fixed maximum number of records per in-memory chunk;
- a fixed 2-32 merge fan-in;
- bounded JSONL record buffers per open reader;
- deletion of known intermediate run files after each successful merge; and
- no resource-count-sized path or GUID dictionary.

The synthetic 2026-07-27 discovery uses 512 records per chunk and eight merge
readers. For 100,000 indexed resources, the path Manifest plus compact GUID
index measured 46,300,000 bytes, or 463 bytes per resource. A single subtree
reconcile then streamed 1,000 deletions. This is a controlled POC observation,
not a production budget or a claim about arbitrary path distributions.

The report classifies the controlled run as anomalous when it exceeds 30
seconds or 512 MiB process peak Working Set. An anomaly blocks the next-slice
decision and requires review; thresholds are not raised automatically. The
structural chunk, reader, and 768-byte synthetic-record guards are hard test
failures.

## Reconcile selection

- A stable bounded resource-path set selects `targeted`.
- Explicit new/deleted directory evidence selects `subtree`.
- A resolved package token change selects one package-root subtree and emits
  one `package_replaced` marker.
- Watcher `bulk_dirty`, offline intervals, manual full work, settings/root
  changes, or selector-capacity pressure select `full`.
- Selectors outside both previous and current accepted roots fail closed.

Package token changes do not create one job per package resource. Scope root or
settings changes use full selection and distinguish `removed_from_scope` from a
filesystem deletion.

## Candidate overlay

- `targeted` replaces or removes only exact selected resource paths and streams
  every unselected baseline record unchanged.
- `subtree` replaces or removes selected normalized path prefixes while also
  supporting bounded exact paths in the same job.
- `full` builds entirely from the complete current observation.

Every observed record must be inside the plan selection and current scope.
Overlay output is externally sorted and fully validated before its descriptor
is published.

## Identity diff

Diffing is identity-first where path and identity signals interact:

- the same GUID at a new path is `moved`;
- two existing GUIDs exchanging paths are two moves, not two replacements;
- a case-only Windows path change is a move;
- a new GUID at the same path is `guid_replaced` only after neither identity
  pairs as a move elsewhere;
- missing source plus missing `.meta` is `removed`;
- an indexed record becoming source-only is `missing_meta`;
- an indexed record becoming meta-only is `orphan_meta`;
- an indexed record whose `.meta` becomes structurally invalid is
  `invalid_meta` with no retained active identity;
- a diagnostic at the old path may coexist with the same GUID moving to a new
  complete pair; and
- an identity excluded by the new accepted roots is `removed_from_scope`.

The operation file is one deterministic stream for one worker job. A large
directory deletion may contain many operation records, but it does not create a
worker, transaction, or in-memory object per resource.

Downstream Fact Aggregator semantics remain authoritative for graph mutation:
removing a source identity removes its outgoing facts, while surviving incoming
references to the deleted GUID remain queryable as a missing target. This POC
does not mutate SQLite.

## Failure and write boundary

- Duplicate active GUID, corrupt descriptor/payload, incomplete receipt,
  selector escape, or observation escape cannot publish a candidate descriptor.
- A failed candidate never mutates the baseline Manifest or an active pointer.
- All Manifest, sort-run, operation, POC, and report writes must pass the
  selected checkout's `Library/ResDB` ownership check before creation.
- `Assets`, `.meta`, Packages, Package manifests/locks/sources, ProjectSettings,
  `.git`, `.svn`, hooks, and user configuration are never written.

## Required validation

- targeted, subtree, package replacement, full, offline, scope, and pressure
  selection;
- exact-path overlay preserving all unrelated records;
- streamed directory deletion plus `missing_meta`, `orphan_meta`, and
  `invalid_meta` states;
- registered-extension binary narrowing, unknown-extension non-promotion,
  unchanged source evidence, and Manifest/Worker class agreement;
- ordinary move, case-only move, path exchange, diagnostic-plus-move, and GUID
  replacement remaining distinct;
- package replacement and removal-from-scope markers;
- incomplete Provider observation rejected before enumeration;
- duplicate GUID rejected before descriptor publication;
- payload corruption rejected by descriptor binding;
- an attempted Manifest write under `Assets` rejected before directory
  creation; and
- 100,000 records plus 1,000 streamed subtree deletions staying within fixed
  chunk and merge-reader bounds.

Unity, AssetDatabase, MCP, Parser Workers, and the Fact Aggregator are not
started by this validation.

## Out of scope

- physical root resolution and real filesystem enumeration;
- stable pair reads, `.meta` parsing, YAML parsing, and FactBatch production;
- actual Index Worker process launch, cancellation, heartbeat, and retry;
- Fact Aggregator transaction/publication and active-generation switching;
- project-local IPC and Unity Window controls;
- production numeric defaults, periodic safety Reconcile, and retention; and
- repository-fixture or representative-project production activation.
