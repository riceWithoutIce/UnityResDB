# Unity YAML Document-Range v3 Four-Parser Completion Baseline

Status: `HARNESS IMPLEMENTED / GENERATED CONTRACT PASS / REPRESENTATIVE RUN PENDING`

Contract identity:

```text
unity-yaml-document-range-v3-four-parser-completion-baseline/v1
```

Measurement configuration identity:

```text
unity-yaml-document-range-v3-completion-baseline-size128m-workers4-deadline600s-v1
```

## 1. Purpose

The frozen v3 representative attempt reached its 120-second acceptance
deadline after completing most, but not all, of the locked source. That result
proved genuine four-Parser overlap but did not establish complete-file time.

This contract creates one separately identified, read-only measurement. Its
only purpose is to record how long the unchanged v3 four-Parser architecture
takes to complete the same independently locked source, including planning,
parsing, integrity, join, reduction, identity revalidation, and final drain.

This measurement does not reopen, retry, extend, or reinterpret the historical
v3 acceptance marker. A result cannot approve production or change current
Scene, Prefab, fallback, or coverage policy.

## 2. Frozen architecture and limits

The measurement preserves every v3 value except the complete-session deadline:

| Parameter | Measurement value |
| --- | ---: |
| Concurrent workers | `4` |
| Maximum concurrent Parsers | `4` |
| Target range bytes | `134217728` |
| Boundary search radius | `16777216` |
| Small-tail threshold | `67108864` |
| Maximum merged range | `201326592` |
| Activation threshold | `268435456` |
| Maximum source bytes | `2146435072` |
| Maximum logical ranges | `32` |
| Maximum spill bytes | `1073741824` |
| Maximum Working Set | `1073741824` |
| Local batch target | `262144` bytes |
| Local batch item cap | `4096` |
| Measurement safety deadline | `600` seconds |
| External cleanup guard | `660` seconds |

Ranges remain complete Unity YAML documents. They are assigned once as four
immutable contiguous worklists. Each worker owns one dedicated thread, source
handle, Parser data path, Provider, local batch state, spill ledger, and result
receipt. Workers do not wait for peers or publish through a shared runtime
queue or Aggregator.

## 3. Deadline boundary

The historical configuration remains fixed at 120 seconds and continues to
reject any larger deadline. The completion mode is the only reviewed caller
allowed to use a deadline above that value, and its profile fixes the deadline
at 600 seconds. The command has no deadline argument.

The outer 660-second guard is not a performance target. It exists only to stop
a stalled process and leave time for bounded cancellation, join, rollback, and
cleanup after the 600-second session deadline.

`TODO(document-range-v3)` remains open: a future production-capable design may
move deadline selection into a reviewed profile configuration with a hard
upper bound. That work requires a new contract and must not mutate either the
historical 120-second identity or this measurement identity.

## 4. Evidence and one-attempt ownership

The runner requires the same independently produced manifest, verification,
and comparison addendum classes as the historical representative entry. It
selects only the largest eligible `unity_yaml_scene` and requires exact source,
meta, and meta GUID locks before opening the parse attempt.

The completion marker is separate from every historical marker:

```text
<output-unity-project>/Library/ResDB/reports/unity-yaml-provider-v1/
  document-range-v3/completion-baseline/completion-attempt.json
```

Marker schema:

```text
unity-yaml-document-range-v3-completion-baseline-attempt-v1
```

The marker is claimed atomically before source/meta admission and prevents an
unchanged retry. Reports and all temporary artifacts remain below the output
project's `Library/ResDB`. They contain no source content.

## 5. Required receipt

The terminal JSON and Markdown reports must retain:

- configuration, run, binary/source-state, evidence, source, and meta identity;
- planning completion and probe bytes;
- first worker start, integrity EOF, last worker completion, join, reduction,
  and final-drain times;
- all four worker receipts and every complete range receipt;
- concurrent worker/Parser maxima, four-lane overlap, dedicated thread count,
  and peer/shared-queue wait;
- Parser and integrity bytes, complete document and coordinate coverage;
- provisional and committed Fact counts plus Fact/diagnostic digests;
- spill bytes, process CPU, managed heap, Working Set, and resource ledgers;
- source/meta revalidation, all-or-zero commit, terminal disposal, cleanup, and
  any failure root cause.

One headline elapsed value is insufficient. Parser completion time and total
end-to-end time must remain separately visible.

## 6. Pass and failure rules

A successful measurement requires:

- every planned range and all source bytes complete;
- exactly four worker receipts on four dedicated threads;
- maximum concurrent workers and Parsers equal to four with positive overlap;
- zero peer wait and zero shared runtime data-path queue wait;
- complete Fact, diagnostic, coordinate, document, line, and digest parity;
- source and meta identity unchanged;
- provisional Facts equal committed Facts inside the isolated attempt;
- every resource ledger balanced, terminal state disposed, and no spill or
  staging artifact remaining; and
- completion before the fixed 600-second safety deadline.

Success records:

```text
record_v3_four_parser_completion_baseline
```

Failure records:

```text
stop_v3_four_parser_completion_baseline
```

A failure remains valid measurement evidence when it preserves source/meta,
publishes no partial result, identifies the initiating cause, joins all owned
work, and reports cleanup completely. It does not authorize tuning or retry.

## 7. Generated contract gate

Before any representative source is opened, the generated contract must prove:

- the historical 120-second profile and marker remain unchanged;
- the completion profile, acknowledgement, configuration identity, report
  segment, marker schema, and marker file are separate;
- 601 seconds is rejected and the frozen v2 planner DTO does not inherit the
  extended v3 session deadline;
- a scaled generated completion attempt finishes with four isolated Parser
  lanes, exact coverage, immutable generated source/meta, balanced resources,
  and no formal marker consumption; and
- attempt-marker creation is atomic and contract scoped.

The generated gate passed `9/9` with decision:

```text
ready_for_v3_completion_baseline_review
```

It executed no representative Scene and did not start Unity.

## 8. Representative execution gate

The representative command is intentionally separate:

```powershell
& 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/scripts/Run-DocumentRangeV3CompletionBaseline.ps1' `
  -SourceProjectRoot '<read-only-source-unity-project>' `
  -ManifestPath '<output-unity-project>/Library/ResDB/.../real-sample-manifest.json' `
  -VerificationPath '<output-unity-project>/Library/ResDB/.../real-sample-verification.json' `
  -ComparisonAddendumPath '<output-unity-project>/Library/ResDB/.../comparison-addendum.json' `
  -OutputProjectRoot '<output-unity-project>' `
  -ConfirmCompletionBaseline
```

Running this command requires advance notice and separate explicit
authorization immediately before the representative source read. Unity is not
required and must not be started for this measurement.

## 9. Non-goals

This contract does not authorize:

- an unbounded deadline or a runtime deadline argument;
- any change to worker, Parser, range, batching, spill, memory, or source limits;
- a fifth Parser, automatic worker calculation, work stealing, or shared queues;
- source modification, copying, physical splitting, or temporary YAML files;
- a retry of any consumed v3 marker;
- comparison claims before complete-file success and parity;
- production activation, fallback, manual-policy changes, or Provider expansion;
  or
- consumer-specific names, paths, content, thresholds, or overrides.
