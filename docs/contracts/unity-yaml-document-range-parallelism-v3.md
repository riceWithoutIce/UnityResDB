# Unity YAML Isolated Document-Range Parallelism v3 Contract

Status: synthetic POC accepted; the one authorized locked maximum-Scene
adjudication rejected the frozen four-worker configuration and is evidence-only.
The generated-only four-worker closure baseline is accepted. This contract does
not approve production integration, automatic fallback, or a change to source
coverage policy.

Contract identity:

```text
unity-yaml-document-range-parallelism/v3
```

Locked POC configuration identity:

```text
unity-yaml-document-range-parallelism-v3-isolated-size128m-workers4-deadline120s
```

## 1. Decision

The v2 design removed the complete-boundary-index barrier, but its Parser
workers still synchronously published individual results into one shared
bounded channel. A single Aggregator then serialized, hashed, and spilled those
results. The locked representative v2 attempt rejected that configuration.

Version 3 evaluates a narrower hypothesis:

> Fixed-byte-size complete-document ranges can be preassigned to four
> independent workers. Each worker can run one independent Parser data path
> without a shared runtime queue or Aggregator, then expose a bounded terminal
> receipt for deterministic reduction after all parsing is complete.

The v3 POC reuses the reviewed v2 size-targeted range planner and complete-file
integrity rules. It changes worker ownership and aggregation only. A synthetic
pass proves architecture and semantic parity; it does not prove performance on
a representative large Scene. The formal representative result and the later
generated-only closure result are frozen separately below.

## 2. Locked limits

The v3 POC uses these exact generic values:

| Parameter | Locked value |
| --- | ---: |
| Eligible Provider kind | `unity_yaml_scene` |
| Parallel activation threshold | `256 MiB` |
| Target logical range size | `128 MiB` |
| Boundary-search radius | `16 MiB` on each side |
| Small-tail threshold | `64 MiB` |
| Maximum merged logical range | `192 MiB` |
| Maximum logical range count | `32` |
| Worker count | `4` |
| Semantic baseline worker count | `1` |
| Maximum source size | `2047 MiB` |
| Maximum document count | `4000000` |
| Shared complete-file deadline | `120` seconds |
| Maximum process Working Set | `1 GiB` |
| Maximum session spill bytes | `1 GiB` |
| Worker-local batch byte target | `256 KiB` |
| Worker-local batch item cap | `4096` |

The one-worker route exists only as the semantic and measurement baseline.
The locked representative v3 configuration uses four workers. Worker count,
range size, deadline, and resource limits are not runtime tuning options.

Changing a locked value creates a new configuration identity and requires a
new reviewed contract and separately authorized evidence run.

## 3. Source immutability

The source Scene and its `.meta` sidecar are immutable inputs.

- Every handle is opened read-only with explicit sharing compatible with
  identity revalidation.
- Planning and parsing use logical byte views; they do not rewrite, copy,
  truncate, split, reserialize, reimport, or rename the source.
- No temporary YAML document or source mirror is created.
- The coordinator locks source and meta length, SHA-256, timestamp, and strong
  file identity before admission.
- Each worker independently opens the same source path and proves that its
  strong handle identity matches the coordinator's locked source identity.
- Source and meta handle/path identity are revalidated before commitment.
- Any source or meta drift fails the complete file and commits zero Facts.

All generated corpus files, reports, and digest spills remain below the
selected output project's `Library/ResDB`.

## 4. Range planning and distribution

The v3 planner reuses the v2 fixed-byte-size algorithm. Logical range count is
derived from source bytes and complete Unity YAML document boundaries, not from
worker count and not from percentages of the source.

After planning, the coordinator creates exactly four immutable worklists for
the locked parallel route:

- every planned range appears exactly once;
- each worklist contains at least one range;
- ranges within a worklist are contiguous and ordered;
- worklist boundaries are chosen deterministically from assigned byte totals;
- worklists cover `[0, source_length)` with no byte gap or overlap; and
- no runtime queue, work stealing, or peer reassignment is permitted.

The distributor completes before worker start. A worker cannot inspect or
modify another worker's worklist.

## 5. Independent worker ownership

The coordinator starts four dedicated `LongRunning` tasks. Each worker owns,
for its complete lifetime:

- one independent source handle;
- one immutable contiguous worklist;
- one range reader and buffer at a time;
- one independent Parser and Provider instance per active range;
- worker-local Fact and diagnostic batches;
- worker-local canonical digest spills and spill budget;
- retained bounded evidence used only by the synthetic oracle; and
- one independent resource ledger.

The parsing data path contains no shared Channel, range queue, Aggregator,
Parser, source stream, mutable buffer, spill handle, batch, lock, semaphore, or
peer-completion wait. A worker never waits for, signals, drains, or consumes
another worker's Parser output.

The following control-plane relationships are allowed:

- one shared deadline and linked cancellation signal;
- read-only coordinator request data;
- bounded telemetry observations;
- cancellation after any worker or integrity failure; and
- one final `Task.WhenAll` join owned by the coordinator.

Control-plane cancellation cannot make partial worker output visible.

## 6. Independent integrity lane

The integrity lane runs concurrently with all workers and is not connected to
Parser output or batch backpressure. It owns the complete sequential read that:

- validates strict UTF-8 and the Unity YAML envelope;
- computes the authoritative standard SHA-256;
- counts every document and physical line; and
- produces the global document and line base for every planned range.

Workers parse in local range coordinates and do not wait for coordinate
publication. The coordinator does not reduce or commit until the integrity
lane reaches a terminal state and all workers join.

An integrity failure cancels all workers. A worker delay, local batch flush, or
spill cannot prevent the integrity lane from reaching EOF through its own read
path.

## 7. Worker-local batching and spill

Facts and diagnostics are serialized only inside their owning worker. Local
batches flush on the first of:

- the locked serialized-byte target;
- the locked item cap; or
- range terminal completion.

Each item contributes one fixed-size SHA-256 digest to the worker-local spill.
Source text, YAML fragments, Parser events, and serialized Facts are not
spilled. The total spill budget is deterministically partitioned before worker
start; a worker cannot borrow another worker's budget.

Every spill handle and file is registered in the worker ledger. Handles close
and files are removed on success, failure, cancellation, timeout, or reduction
failure. Failure to finalize or remove an owned spill fails the attempt and
cannot commit Facts.

## 8. Join, reduction, and complete information

Reduction begins only after all worker tasks and the integrity task terminate.
It processes range artifacts in canonical range order, independent of worker
completion order.

For every range, the reducer validates:

- the exact planned byte interval and complete byte consumption;
- one successful local terminal receipt;
- the integrity-derived global document and physical-line base;
- the local document interval and global rebased half-open interval;
- local Fact and diagnostic counts;
- local digest-spill count and SHA-256; and
- bounded retained Evidence coordinates.

The reducer rebases local document ordinals and physical lines into the
original complete source coordinate system. Adjacent byte and document
intervals must have no gap, overlap, or duplicate. Summed local document count
must equal the independent integrity count.

Whole-file Fact and diagnostic evidence digests are produced from canonical
range envelopes and verified local digests. Worker completion order and
worklist ownership cannot change them.

Commit is all-or-zero. Facts become committed only after range coverage,
integrity, local spill replay, coordinate rebase, source/meta identity, and
resource gates pass.

## 9. Failure and resource management

The first non-cancellation root failure cancels the complete session. Sibling
cancellation cannot replace the initiating failure in the terminal result.
Caller cancellation and deadline expiry retain their distinct terminal codes.

Before final drain, the coordinator joins every started task and releases:

- coordinator and worker source handles;
- the meta handle and identity leases;
- range readers, buffers, Parsers, and Providers;
- local batch buffers, spill handles, and spill files;
- integrity and worker task leases;
- cancellation and session ownership; and
- staging and coordinator ownership.

Every acquired resource count must equal its released count. A failed attempt
retains terminal receipts for completed local work but exposes zero committed
Facts, no retained Facts or diagnostics, and no whole-file evidence digest.

## 10. Synthetic acceptance

The explicit scaled contract must prove all of the following:

- the locked configuration values remain exact;
- one and four workers produce the same range plan, Fact digest, diagnostic
  digest, document count, and global coordinates;
- four non-empty contiguous worklists cover every range exactly once;
- four distinct dedicated worker threads and four Parser instances overlap
  execution;
- peer-wait and shared-queue-wait receipts remain zero;
- high diagnostic density is grouped into bounded worker-local byte batches;
- integrity reaches EOF independently while one worker is delayed;
- worker-local spill exhaustion drains all tasks and removes every spill;
- reduced byte and document intervals cover the complete source exactly once;
- injected worker failure preserves its root identity and commits zero;
- caller cancellation joins all children and commits zero;
- meta drift after local completion fails before commit;
- successful attempts leave source and meta byte-for-byte unchanged;
- repeated attempts balance every resource ledger; and
- no worker-local spill remains after final drain.

Run the synthetic contract explicitly:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV3
```

Reports and generated corpus evidence remain under:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v3/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v3/runs/<run-id>/
```

## 11. Locked representative adjudication

The v3 synthetic contract must first pass in full. A separate generated entry
contract then validates the complete admission, selection, report, failure,
marker, resource, and cleanup path without reading a representative project or
claiming the formal marker:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV3RealSample
```

That entry contract must prove:

- deterministic selection of the largest eligible locked `unity_yaml_scene`;
- fail-closed manifest, independent-verification, addendum, project, source,
  meta, and acknowledgement admission;
- exactly four non-empty worker receipts on four distinct dedicated threads;
- maximum concurrent worker and Parser counts of exactly four with positive
  four-lane overlap;
- zero peer-wait and shared-queue-wait receipts;
- no shared queue, Aggregator, Parser, source handle, or runtime range queue;
- complete byte, document, worklist, coordinate, Fact, and diagnostic evidence;
- all-or-zero commitment, balanced resources, terminal disposal, and no spill;
  and
- source and meta bytes unchanged on success and failure.

After the entry contract passed, one explicitly authorized representative
adjudication ran with the unchanged locked configuration. Its historical
command remains available only for evidence compatibility:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-DocumentRangeV3RealSample.ps1' `
  -SourceProjectRoot '<read-only-source-unity-project>' `
  -ManifestPath '<output-unity-project>/Library/ResDB/.../real-sample-manifest.json' `
  -VerificationPath '<output-unity-project>/Library/ResDB/.../real-sample-verification.json' `
  -ComparisonAddendumPath '<output-unity-project>/Library/ResDB/.../comparison-addendum.json' `
  -OutputProjectRoot '<output-unity-project>' `
  -ConfirmLockedMaximumScene
```

The runner selects only the largest eligible Scene from the complete locked
manifest and atomically creates this permanent marker before source/meta
admission:

```text
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v3/real-sample/locked-attempt.json
```

The v3 marker is independent of every v1 or v2 marker. The attempt cannot be
retried, tuned, extended, redirected to another source, or converted into a
fallback after the marker exists. The source Scene and `.meta` remain read-only;
the run creates no source copy or YAML fragment. Reports, logs, staging, and
spill remain below output `Library/ResDB` and contain no source content.

A pass would have permitted only separate integration planning. The locked
attempt instead reached the shared deadline with zero committed Facts and
selected `FAIL`, rejecting this exact v3 configuration. It recorded genuine
four-worker and four-Parser overlap with zero peer or shared queue wait, but not
all ranges completed before the end-to-end deadline. The attempt cannot be
rerun, tuned, extended, redirected, or bypassed. Run-specific timestamps,
paths, identities, hashes, and performance evidence remain only in generated
acceptance artifacts.

Neither the formal outcome nor later generated-only work enables production
integration, automatic fallback, or manual policy.

## 12. Generated-only four-worker closure

The closure benchmark isolates the frozen four-worker data path without reading
a representative project, reopening the formal marker, or changing the locked
v3 identity:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-Contract-Tests.ps1' `
  -ProjectRoot '<output-unity-project>' `
  -Suite DocumentRangeV3Closure
```

It creates one generated source below output `Library/ResDB` and runs three
identical attempts. Each attempt must prove:

- exactly fifteen complete-document ranges assigned as four immutable
  contiguous worklists with the fixed `4/4/4/3` shape;
- four dedicated worker threads and four independent Parser instances with
  positive four-lane overlap and zero peer or shared queue wait;
- complete byte, document, coordinate, Fact, diagnostic, and integrity
  coverage;
- positive Parser and deterministic-reduction timing plus explicit planning,
  join, final-drain, process-CPU, Working Set, and spill receipts;
- the same range plan, worklists, semantic counts, Fact digest, and diagnostic
  digest across all three attempts;
- source and meta immutability, balanced resources, terminal disposal, and zero
  remaining spill files; and
- no representative or maximum Scene, formal marker, Unity, AssetDatabase,
  production fallback, or fifth worker or Parser operation.

Generated closure evidence remains under:

```text
<output-unity-project>/Library/ResDB/poc/unity-yaml-provider-v1/document-range-v3/four-worker-closure/runs/<run-id>/
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/document-range-v3/four-worker-closure/runs/<run-id>/
```

The four-worker closure baseline selected `PASS`. It closes the v3 architecture
evaluation but does not reverse the formal rejection or authorize production
integration. It is a prerequisite for proposing a five-lane experiment. Such
an experiment must pair five workers with five independent Parsers and use a
new reviewed contract version, configuration identity, limits, and separately
authorized generated-only evidence plan; the frozen v3 identity cannot be
modified into that experiment.

The accepted design successor is
[Unity YAML Automatic Document-Range Parallelism v4](unity-yaml-document-range-parallelism-v4.md).
It derives one worker and one Parser from every final size-targeted range under
an absolute 32-lane safety cap. The successor does not change this contract's
locked configuration, evidence, formal rejection, or generated-only closure.

## 13. Non-goals

This contract does not approve:

- source modification, copying, physical splitting, or temporary YAML files;
- percentage-based partitioning or cuts inside a YAML document;
- a shared runtime Parser queue, shared Aggregator, or per-item cross-worker
  transport;
- work stealing, peer waits, runtime worklist mutation, or partial reduction;
- more than four workers, a fifth Parser, or another Parser engine under the
  frozen v3 identity;
- partial Fact publication or success without complete integrity;
- automatic retry, timeout extension, manual fallback, or degraded coverage;
- Prefab or another Provider kind;
- an additional, retried, tuned, or unlocked representative attempt;
- production integration or activation; or
- consumer-specific names, paths, thresholds, evidence, or overrides.

## 14. Separate completion measurement

The historical 120-second marker and result remain immutable. A separately
versioned [four-Parser completion baseline](unity-yaml-document-range-v3-completion-baseline.md)
may measure complete-file time without reopening that adjudication. It retains
the v3 worker, Parser, range, spill, memory, identity, reduction, and cleanup
architecture; only its independently identified measurement safety deadline is
different. Its generated contract passed 9/9, and the separately authorized
one-shot representative measurement completed in `141490 ms` with complete
source coverage, four dedicated Parser lanes, `96492 ms` of four-Parser
overlap, zero peer/shared-queue wait, all-or-zero Fact parity, balanced
resources, and terminal disposal. This measurement does not reverse the
historical v3 rejection, authorize a rerun, or approve production.
