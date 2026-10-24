# TASK-156: Compact parser event boundary

## Status

DESIGN COMPLETE / POC NOT AUTHORIZED — 2026-10-23. Parent task: TASK-155.
The user agreed to continue with a compact event/Scalar boundary design after
the retained trace attribution. This card records the design contract only; it
does not modify parser code, add a dependency or run a POC.

## Baseline and objective

YamlDotNet 18.1.0 remains the managed baseline. Its scanner already rents
StringBuilder instances but creates a Scalar token from `value.ToString()`;
Parser then creates an Events.Scalar over that value. The current Provider
receives these YamlDotNet events before contextual validation and reference
projection. TASK-152 suppression therefore removes downstream reference work
but cannot remove scanner/token/event allocations.

The objective is to define an internal boundary that could later allow a compact
producer to avoid unnecessary token/event objects and long-lived Scalar values,
while preserving Unity syntax, duplicate semantics, coordinates, cancellation,
diagnostic output and publication behavior. No CPU or Full Rebuild gain is
assumed.

## Design contract

### Event ownership

The boundary exposes stream/document, mapping/sequence, scalar, alias/tag and
container-end events with source line/column, document index, depth, key/value
role, style, tag/anchor metadata and bounded length information. The producer
owns each event until the synchronous consumer returns. Borrowed scalar storage
cannot escape the callback, be retained in a Fact/path, or be reused while a
consumer still references it. No whole-input buffer or unbounded subtree is
allowed.

The current YamlDotNet adapter and a future compact producer must emit the same
semantic boundary. The adapter is a compatibility control, not a performance
claim. Existing `UnityYamlSyntaxEvent`, `UnityYamlValidatedEvent` and reference
event outputs remain stable until a separate implementation task approves a
conversion.

### Scalar retention policy

- Mapping keys retain decoded content long enough for exact duplicate detection,
  root/type recognition, contextual Material/Animation policy and reference-field
  recognition. Key equality remains ordinal and generic duplicate rejection stays
  enabled except for already reviewed Unity collection semantics.
- Reference candidates retain the values required for GUID/fileID/type validation,
  coordinates, diagnostics and Fact normalization.
- ValidateOnly value payloads still consume and validate complete syntax, style,
  encoding, structure and cancellation. They may expose only a bounded view or
  digest after the consumer has confirmed no value retention is needed.
- Full diagnostics, summaries and fingerprints request the existing ordered scalar
  text, style, length and coordinates. Reduced retention cannot silently omit it.
- Numeric-looking text, filename or extension heuristics never select retention;
  only exact resource/class/root/path semantic context does.

### Timing and feedback

Retention selection must be available before the scanner materializes a complete
scalar or event. A policy decision made after `Parser.MoveNext()` is too late.
The producer may request bounded lookahead for a mapping key or container path,
but cannot replay, seek, parse twice or buffer an arbitrary subtree. Unknown or
ambiguous context selects the safe full-retention path or fails closed according
to the selected POC profile.

### Semantic and failure invariants

The boundary preserves Unity envelopes (`%TAG !u!`, class IDs, anchors and
`stripped`), all accepted scalar styles, flow/block collections, multi-document
streams, source coordinates, cancellation, depth/size/count limits and terminal
states. Aliases, merge keys, malformed encoding, unsupported tags, duplicate
keys and invalid reference fields retain current failure behavior. A failed or
cancelled pass remains noncommittable; no fallback second parse is permitted.

Material repeated `m_TexEnvs.data` and value-only `m_Colors/m_Floats/m_Ints`
semantics remain contextual. Animation candidate shape rejection and generic
duplicate safety remain contextual. The boundary does not add a wire schema,
change Facts, alter routing, or move publication responsibilities into parsing.

## Candidate implementation routes

1. Keep YamlDotNet and optimize only validation/consumer allocations. Lowest risk,
   but cannot remove token/event creation already measured in the scanner chain.
2. Patch or fork YamlDotNet. Potentially closer to the allocation source, but adds
   source ownership, update and syntax-maintenance cost; deferred.
3. Add a ResDB-owned compact streaming producer behind this boundary. This is the
   only route that can test pre-materialization retention, but requires a strict
   lexer/state machine and differential correctness proof. It is a future POC
   candidate, not production activation.

## POC gate (future task)

The next task may compare the current adapter with a generated-input compact
producer on equal work. It must use positive references, all scalar styles,
duplicate/alias/tag failures, cancellation in a long irrelevant scalar, full
diagnostic demand and output equivalence. It must record parser events, Scalar
counts, coordinates, Fact/reference digests, elapsed time, process allocation,
GC, peak/drained memory and failure terminals. It must stop on the first semantic
divergence and never read ZT assets or run Unity.

No POC implementation or new parser engine is authorized by this design task.
The POC requires a separate explicit approval after its exact generated fixture,
budget, source/output roots, rollback and stop conditions are reviewed.

## Verification and protected state

This design was checked against the current Provider loop, validation state,
parser contract, locked YamlDotNet package and TASK-155 attribution report.
No source build/test/trace/Unity operation occurred. Existing dirty state and
TASK-154/155 evidence remain untouched. All future POC artifacts must stay under
repository-owned `.codex-artifacts` roots.

## Next

Actor: User/Planner. Review this boundary and, if desired, approve a separate
generated-input compact-producer POC. Until that approval, implementation and
new measurements remain stopped.
