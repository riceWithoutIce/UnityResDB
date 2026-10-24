# External Source Parser v1 Contract

Status: accepted design baseline. This contract approves a
bounded Parser POC, not production activation. The semantic, isolation,
failure, and acceptance boundaries below are frozen. Exact numeric resource
budgets and the final extension registry must be locked from measured POC
evidence before an implementation can be approved for integration.

This contract refines the source-reading portion of
`external-source-reference-index-v1.md`. That parent contract controls project
scope, graph semantics, process ownership, MCP read-only behavior, and
filesystem safety. This document cannot widen those boundaries.

## 1. Decision levels

- **Frozen** behavior is required for every v1 Parser implementation.
- **Evidence-gated** behavior is selected only after a bounded POC records
  correctness, elapsed time, memory, CPU, disk, cancellation, and outliers.
- **Pending numeric** values are proposed after a discovery run, reviewed, and
  locked before the acceptance run. They cannot be moved after results exist.
- A POC may compare implementations. A production runtime contains exactly one
  Parser engine and has no fallback from one engine to another.

The current selection decision is:

- YamlDotNet is the first managed baseline for a limited POC.
- A strict Unity streaming Parser is an evidence-triggered challenger, not a
  mandatory first implementation.
- SharpYaml is deferred because its current event and Scalar model does not
  remove the primary memory and cancellation risks.
- Native libyaml is excluded from the initial POC because its full Scalar event
  representation and native distribution cost have no demonstrated advantage
  over the managed baseline.

This is `approve for limited POC`, not `approve for integration planning`.

## 2. Parser ownership and layering

### 2.1 Frozen pipeline

```text
Stable Reader
  -> YAML token/event layer
  -> .meta Provider or Unity YAML Provider
  -> bounded FactBatch stream
  -> single Aggregator
  -> provisional SQLite staging
```

- The Stable Reader owns file handles, source stability evidence, streaming
  hashing, cancellation checks, and byte accounting.
- The token/event layer recognizes syntax only. It never classifies relations,
  resolves targets, creates graph edges, or writes SQLite.
- `.meta` and Unity YAML use separate semantic Providers over the same stable
  reader and syntax abstractions.
- The Aggregator alone resolves target state, deduplicates graph edges,
  computes completeness, and serializes SQLite writes.
- Parser concurrency is a bounded thread pool inside the one Index Worker.
  Files, batches, resources, MCP calls, and Codex sessions cannot create
  Parser or Worker processes.

### 2.2 Meta-first identity pass

- Accepted `.meta` files are processed before their source files.
- A valid root `guid` establishes the normal resource identity.
- Missing or invalid `.meta` prevents creation of a normal indexed node and
  prevents source YAML parsing.
- `.meta` parsing is restricted to root `guid` and the reviewed
  `externalObjects` structure. GUID-looking values in other importer fields do
  not create facts.
- Source and `.meta` are sealed as one stable pair before their facts may
  complete.

### 2.3 Resource-family profile boundary — 2026-10-23

The Unity YAML Provider may carry an internal resource-family profile alongside
its parse purpose. The first bounded classification evidence defines
`Default`, `MaterialHybrid`, `ValueDenseCandidate`, and `GraphReference`.
Selection is stateless per Unity document and requires the reviewed extension
plus class/root identity; extension alone never activates an optimized mode.
AnimationClip/class 74/`.anim` is the first value-dense candidate. Material's
`m_Colors/m_Floats/m_Ints` ValidateOnly policy remains a contextual subtree rule,
separate from the resource profile. All profiles currently retain the existing
validation, reference projection, Fact, diagnostic, cancellation and terminal
semantics. Generated focused equivalence is evidence for the boundary only; it
does not establish a speedup or authorize automatic production activation.

### 2.4 Opt-in AnimationClip keyframe policy — 2026-10-23

TASK-151's frozen classification stage above had no new behavior. TASK-152 adds
an explicitly selected `ValueDenseCandidate` policy for class 74 with the actual
`AnimationClip` document root. Production callers retain `Default`; no automatic
selection or routing change is enabled. Container context identifies only
`AnimationClip.<family>[*].curve.m_Curve`, for `m_RotationCurves`,
`m_EulerCurves`, `m_PositionCurves`, and `m_ScaleCurves`. Nested/dotted lookalikes
and unknown document identities retain ordinary extraction.

Each candidate must be a sequence of keyframe mappings. Allowed fields are
`serializedVersion`, `time`, `value`, `inSlope`, `outSlope`, `tangentMode`,
`weightedMode`, `inWeight`, and `outWeight`; values are Scalars or component
mappings whose x/y/z/w values are Scalars. No numeric conversion/range rule is
added. Unknown candidate keys, other containers or nested object mappings fail
with bounded `animation_candidate_shape`; no replay or Default fallback occurs.
This can precede a later syntax error once the unsupported shape is known.
Generic YAML validation and duplicate rejection still run on traversed events;
accepted payloads traverse the complete YamlDotNet stream in one pass.

Validator-owned processing metadata preserves the candidate's balanced outer
boundary while suppressing descendant reference normalization and consumer
work. Full diagnostics/fingerprints still observe every accepted event. Parent
curve/descriptor metadata (including script references), object curves, events,
float curves, unknown fields outside candidates and subsequent documents retain
reference extraction. Failure or cancellation cannot commit provisional Facts.
Material semantics remain independent. Generated work counts do not establish
runtime speedup, reduced scanner/Scalar cost, Full Rebuild acceptance or delivery.

## 3. Encoding and YAML syntax

### 3.1 Frozen input syntax

- Input is strict UTF-8 with an optional UTF-8 BOM.
- LF and CRLF line endings are supported. Invalid encoding is a file error.
- YAML 1.1 directives and Unity's `%TAG !u! tag:unity3d.com,2011:` envelope are
  supported.
- Multiple Unity documents in one source file are supported.
- Unity document headers retain class ID, document anchor, and the optional
  `stripped` marker.
- Block and flow mappings and sequences are supported.
- Plain, single-quoted, double-quoted, literal, and folded Scalar boundaries
  are recognized correctly.
- Comments are syntax, not reference content.
- Mapping key order does not affect semantic recognition.
- Duplicate keys are a file error. No first-key or last-key winner is chosen.

### 3.2 Anchors and aliases

- The Unity document anchor in the document header is supported and retained
  as evidence.
- Data-node anchors, aliases, and merge keys are rejected in v1.
- Unsupported syntax fails the file explicitly. It is never approximated by a
  text search.

### 3.3 Scalar safety

- A GUID is never recognized merely because its characters appear inside a
  Scalar, string, comment, block Scalar, or arbitrary mapping.
- Only the semantic Provider may request materialization of a key or a short
  value required by the reference contract.
- ResDB-owned code does not read a whole file or whole line into memory.
- Full materialization of a large irrelevant Scalar by a candidate library is
  a measured selection risk. A locked memory-budget failure, insufficient
  operating headroom, unacceptable large-Scalar growth, or cancellation that
  waits for that Scalar triggers the strict Unity Parser challenger.
- Evidence is never silently truncated to satisfy a memory budget.

## 4. Provider semantics

### 4.1 `.meta` Provider

- Root `guid` is identity, not an outgoing edge.
- `externalObjects[*].second` is parsed as the target object reference.
- `externalObjects[*].first` type, assembly, and name are retained as evidence.
- Accepted references emit `meta_external_object` facts.
- Other importer-specific fields, including `defaultReferences`, remain
  excluded until a separate versioned semantic contract accepts them.
- Duplicate keys remain invalid in root and reviewed semantic mappings.
  Importer-specific mappings that are outside the semantic allowlist are
  structurally skipped and may contain repeated scalar keys emitted by older
  Unity serializer versions. Skipping them does not create facts or relax
  anchor, alias, merge-key, or complex-key rejection.

### 4.2 Unity YAML Provider

- Only extensions in the versioned Unity YAML registry are eligible to enter
  this Provider. A registry match is candidate capability, not proof that one
  source file is text YAML.
- The mandatory initial set includes `.prefab`, `.unity`, `.mat`, `.asset`,
  `.anim`, and `.controller`. ScriptableObject data normally enters through
  `.asset`.
- `.unity` remains in the mandatory v1 registry. A future project coverage
  filter may exclude scenes only through an explicit, versioned project policy
  that is visible in status and completeness reporting. A timeout cannot
  silently or retroactively enable that filter for the current candidate.
- An activated `manual-large-scene/v1` policy may defer a locked-threshold Scene
  before Parser admission. This is visible incomplete coverage with
  `coverage_state = manual_required`, not a coverage exclusion or timeout, and
  one failed attempt cannot enable it.
- Additional Unity native YAML extensions require reviewed fixtures and an
  explicit registry entry. Content sniffing does not silently widen coverage.
- Before Provider admission, a read-only probe may inspect at most the first
  4 KiB of a registry candidate. A YAML-forbidden control byte narrows that
  candidate to `opaque`; the probe cannot promote an unregistered extension or
  produce source facts. Manifest observation binds the probe with fingerprints,
  and the Worker repeats the same decision from the prefix captured during its
  complete stable hash read.
- Without positive bounded binary evidence, strict UTF-8 decoding and YAML
  parsing remain authoritative. Encoding and syntax failures still fail closed;
  they are not reclassified as opaque after a Provider attempt.
- `.cs` and `.shader` source contents do not enter this Provider. Their
  accepted `.meta` identities remain searchable incoming-reference targets.
- Binary resources remain opaque nodes. Only accepted `.meta` semantics can
  produce their outgoing facts. Classification probing never modifies the
  original source and retains no source stream after the observation completes.

### 4.3 Object-reference recognition

- Inline and block object-reference mappings are supported.
- A cross-resource fact requires a structurally recognized mapping containing
  a valid nonzero GUID. `fileID` and serialized `type` are retained when
  present.
- A mapping is recognized through its mapping structure and field context,
  not by a regex or substring search.
- Local `fileID` references without GUID are counted as
  `local_reference_ignored` and create no cross-resource fact.
- Special field contexts classify `material_shader`, `component_script`, and
  `prefab_source`. Other accepted object references use
  `serialized_reference`.
- Null, built-in, missing, excluded, malformed, and normal project targets
  preserve the distinct states defined by the parent contract.

## 5. Streaming output and staging

### 5.1 Frozen file protocol

```text
FileStarted
  -> FactBatch*
  -> FileCompleted | FileFailed
```

- `FactBatch` is bounded by count and serialized bytes.
- One reference never becomes one IPC request. A Parser emits batches through
  an in-process bounded channel to the Aggregator.
- Backpressure pauses Parser production. It does not create another queue,
  Worker, writer, or database connection.
- Facts are provisional until the stable source/meta pair reaches
  `FileCompleted` and the Aggregator validates the file result.
- Evidence occurrences are retained provisionally. Asset-level edges are
  derived and deduplicated later by the Aggregator.
- A failed or cancelled file removes its provisional attempt. Partial facts
  cannot enter an active generation.
- Provisional facts use SQLite staging or equivalent bounded disk-backed
  storage. A complete file's facts are not buffered as an unbounded RAM list.
- One Aggregator and one SQLite writer serialize all database mutations.

### 5.2 Cancellation and cleanup

- Cancellation is observed at bounded reader, token, event, batch, channel,
  and staging checkpoints.
- Soft resource pressure pauses admission, lowers concurrency, or drains
  bounded queues.
- Hard pressure cancels the bounded job, rolls back its staging transaction,
  records the reason, and preserves the prior active generation.
- Cleanup verifies project, job, staging-root, containment, and reparse-point
  identity before deleting only Parser-owned generated data.
- A five-minute representative large-project goal is an acceptance metric,
  not a kill timeout. Every job still has independent liveness and hard-stop
  protections.

## 6. Resource model

### 6.1 Separate limit classes

The implementation keeps three independent classes of limits:

1. Semantic limits reject an input whose supported structure exceeds the v1
   contract, such as nesting, key, document, or reference-count limits.
2. Scheduler budgets bound concurrency, queue capacity, batch size, memory,
   CPU pressure, retry work, and staging growth.
3. Performance objectives judge whether the route is useful on representative
   projects. They do not change the accepted syntax or silently drop facts.

Tracked dimensions include file bytes, line bytes, materialized Scalar bytes,
nesting, document count, reference count, wall time, CPU time, memory,
concurrency, queue high-water, retry count, and disk growth.

The configured system-memory reserve is free memory protected for Unity and
the operating system. It is not a statement that the Worker may consume that
amount. Final numeric defaults require repository-fixture and representative-
project evidence.

### 6.2 Anomaly levels

Every run classifies observations as:

- `normal`: expected range;
- `outlier`: unusual but below a stop boundary;
- `warning`: likely abnormal input, environment, or scope behavior;
- `critical`: a correctness, safety, hard-resource, or generation failure.

Classification considers absolute limits, accepted historical baselines,
peer distributions by resource type, and trend changes. The report separates:

- a legitimate large asset;
- malformed or hostile input;
- an environment or storage problem; and
- an incorrect root, exclusion, or provider scope.

Warnings are aggregated by reason and resource class to avoid alert storms.
Failed, cancelled, scope-invalid, or otherwise abnormal jobs cannot update a
normal baseline. Automatic throttling or pause is allowed; automatic limit
raising, exclusion, or coverage reduction is forbidden.

## 7. Stable-read contract

### 7.1 Frozen read attempt

- Files are opened with `FileShare.ReadWrite | FileShare.Delete`.
- The reader captures a before/after handle signature, a before/after current
  path signature, and a streaming SHA-256 while the same handle is read.
- Source and `.meta` signatures are validated and sealed as one pair.
- A path replaced, moved, deleted, or changed during the attempt produces
  `changed_during_read`; it does not publish that attempt.
- On filesystems without a sufficiently strong stable file identity, the
  fallback is two complete matching streaming hashes separated by the quiet
  window. A weak timestamp alone is not authoritative.

### 7.2 Retry and reconciliation

- File watcher events are dirty hints only. Final reconciliation is
  authoritative.
- Changed-during-read retries use one coalesced quiet-window schedule with a
  bounded retry count and no busy loop.
- Git/SVN storms, watcher overflow, or event-rate pressure promote the project
  to `bulk_dirty` and converge through reconciliation.
- Repeatedly changing files become `hot_file`; broad continued instability
  becomes `unstable_workspace`.
- A stable syntax or semantic error is not retried forever. A later observed
  source change may create a new attempt.

### 7.3 Stable Reader POC boundary

The Stable Reader uses a 64 KiB streaming buffer and keeps source,
opaque, and code-target contents out of managed aggregate buffers. A `.meta`
capture has an explicit 4 MiB ceiling and is parsed only after its hashing
handle reaches EOF and passes stability checks.

On Windows, the strong signature includes 128-bit `FileIdInfo`, volume serial,
`FileBasicInfo` creation/last-write/change times, `FileStandardInfo` length and
delete-pending state. A strong pair is conservatively re-hashed before facts
leave provisional state. If those information classes are unavailable, the
file is not assumed strong: the reader falls back to quiet-window-separated
complete hashes. Weak mode validates two complete `(meta, source)` pair
snapshots plus a final meta sandwich check.

The synthetic discovery must cover stable identity, opaque and code targets,
`externalObjects`, missing or invalid meta, strict UTF-8, forbidden YAML
shapes, same-length write, replace, move, delete, pair change, forced weak
identity, cancellation, duplicate GUID, `hot_file`, and
`unstable_workspace`. Counts, timings, and memory observations remain in the
generated report and do not become production defaults automatically.

The Stable Reader baseline does not itself authorize multiple views over one
file. The rejected `unity-yaml-document-range-parallelism/v1` POC remains the
historical full-index exception. The disabled-by-default
`unity-yaml-document-range-parallelism/v2` POC is the current limited exception:
it permits size-targeted virtual ranges at complete document boundaries while
retaining one locked source handle, one complete hash, shared limits,
complete-file rollback, and exact global Evidence coordinates.

## 8. Failure, old facts, and publication

### 8.1 Independent state axes

Validity, completeness, and freshness are separate:

- validity states whether facts are structurally and semantically usable;
- completeness states whether all required inputs/providers for a scope were
  processed; and
- freshness states whether usable facts match the latest accepted source
  epoch.

One boolean cannot replace these axes.

### 8.2 File-local outcomes

- If an existing file fails reparsing, its last-known-good facts remain
  queryable and are marked stale with the current failure reason.
- A new file with valid `.meta` identity but failed source YAML receives an
  identity node with unknown outgoing coverage and no partial outgoing facts.
- Confirmed deletion, GUID replacement, or removal from accepted scope removes
  the old source's outgoing facts in the next committed revision.
- A file-local read, syntax, semantic, or supported-limit failure does not
  block unrelated stable file changes from committing.
- Under an explicitly active `manual-large-scene/v1` policy, a qualifying
  `.unity` input deferred before Parser admission records
  `coverage_state = manual_required`, `attempted = false`, and zero committed
  Facts. Existing Facts remain stale; a new identity has unknown outgoing
  coverage. The candidate is `valid_degraded`. This outcome is not
  `file_timeout` and is never selected automatically after a failure.
- A locked `.unity` input that reaches its effective per-file timeout is
  recorded as a file-local `file_timeout` with zero partial facts. The effective
  timeout is the standard 30-second budget unless an activated
  `large-unity-yaml-budget/v1` profile selects a larger finite Scene budget.
  Real-sample adjudication may continue with unrelated files while memory,
  stage, identity, and rollback guards remain unchanged; the candidate is
  `valid_degraded`, not `valid_complete`.
- This scene outcome records a project-scale coverage limitation. It does not
  classify the source asset as defective or require the project team to split,
  reserialize, preprocess, or otherwise modify that asset.
- Queries return last-known-good stale facts by default with explicit markers.
  `require_fresh` fails quickly when the selected result cannot meet it,
  including `manual_required`, and never triggers a manual attempt.

### 8.3 Candidate-generation outcomes

A complete candidate has one of three states:

- `valid_complete`: every mandatory provider and identity invariant passed;
- `valid_degraded`: usable facts exist with explicit file/provider
  incompleteness or stale state; or
- `invalid`: the candidate cannot become active.

Duplicate active GUIDs, identity or coverage-schema inconsistency, staging
corruption, SQLite transaction/integrity failure, and publication-invariant
failure invalidate the complete candidate. The prior active generation
remains selected.

## 9. Parser implementation selection

### 9.1 Reviewed candidate snapshot

The read-only source review covered:

- [YamlDotNet v18.1.0](https://github.com/aaubry/YamlDotNet/releases/tag/v18.1.0),
  a managed MIT package targeting .NET 10, .NET 8, .NET Standard 2.0/2.1,
  and .NET Framework 4.7;
- [SharpYaml 3.13.0](https://github.com/xoofx/SharpYaml/releases/tag/3.13.0),
  a managed MIT package targeting .NET 10, .NET 8, and .NET Standard 2.0;
  and
- [libyaml 0.2.5](https://github.com/yaml/libyaml/releases/tag/0.2.5),
  the latest formal native release at the review date.

YamlDotNet and SharpYaml expose complete Scalar values as strings and have no
cancellation parameter on `IParser.MoveNext()`. Their event APIs avoid a whole
YAML object graph but do not by themselves prove bounded memory for one large
Scalar. libyaml events likewise own a complete Scalar value and length. A
future version change requires a new source review before these findings are
reused.

The initial POC target is the existing external self-contained .NET 10
win-x64 Worker. The Parser is not loaded into Unity's managed AppDomain.
Runtime operation has no network or credential access. Dependency restore,
package cache, build output, runtime distribution, logs, fixtures, and reports
must be redirected below the selected project's `Library/ResDB`; no user-level
NuGet cache or machine-global service becomes part of the workflow.

Root and exclusion policy is applied before a path reaches the Parser. A
Parser dependency cannot scan additional paths, discover Packages, or override
an exclusion.

| Hard gate | YamlDotNet baseline | Strict Unity challenger |
| --- | --- | --- |
| Target environment | pass | pass by construction |
| Supported distribution/build | pass | pass by source ownership |
| Project-local generated data | pass by wrapper design | pass by design |
| Explicit scope and exclusions | pass upstream | pass upstream |
| Runtime network/credential side effects | pass | pass |
| Repeatable setup and removal | pass in isolated POC | pending if triggered |
| Clear integration boundary | pass behind ResDB interface | pass behind same interface |
| Advantage over baseline | correctness passed; resource budgets pending | resource control; maintenance result pending |

### 9.2 Managed baseline

The first POC may wrap YamlDotNet's low-level event API behind a ResDB-owned
interface. No YamlDotNet type crosses into Providers, Aggregator, protocol, or
storage schemas.

The baseline must directly test:

- Unity multi-document `%TAG !u!` input;
- the optional `stripped` document-header suffix;
- contextual duplicate-key validation (see the material semantics below);
- large plain, quoted, and block Scalars;
- cancellation while scanning a large irrelevant Scalar; and
- peak managed allocation, LOH growth, GC, and drained memory.

The discovery corpus must cover correctness fixtures, generated large-Scalar
cases, event-boundary cancellation, repeatable setup, exact dependency locks,
project-local output, ownership-checked cleanup, failure hard-stop, and a
project path containing spaces. Run-specific results and resource observations
remain generated evidence; numeric budgets stay unlocked until reviewed.

#### Material collection semantics — 2026-10-20

Mapping-key uniqueness is a semantic rule, not an unconditional restriction on
Unity's serialized collection syntax. For Unity class ID 21 with root `Material`,
direct `m_SavedProperties.m_Colors`, `m_Floats` and `m_Ints` are value-only
subtrees. The reference consumer skips their contents without creating nested
reference frames or materializing evidence paths. The parser still reads and
validates the complete YAML structure/envelope and observes cancellation;
encoding, aliases, merge keys and unsupported node forms retain their checks.
Raw diagnostic event streams still include these contents.

Legacy mapping-form `Material.m_SavedProperties.m_TexEnvs` permits repeated
`data` entries. Every entry is traversed in order without dictionary overwrite or
reference deduplication. Evidence uses `m_TexEnvs.data[0]`, `data[1]`, etc.,
including an explicit zero index for the first entry. Original line/column
positions remain unchanged; modern sequence-form texture paths are unchanged.

These rules require the complete declared context: matching field names in
custom objects, nested lookalikes or other class IDs do not activate a skip.
Repeated `guid`, `fileID` or `type` within one reference remain invalid; the
reference consumer checks them independently as well. Other duplicate fields
retain rejection until a supported structural meaning is defined. This does
not relax `.meta`, JSON, manifest or protocol uniqueness rules.

A small streaming envelope adapter may recognize the exact Unity document
header. It may not rewrite the source file, read the complete file, replace
arbitrary content, or grow into a second general Parser.

#### Parser responsibilities and purposes — 2026-10-22

Unity YAML uses one YamlDotNet engine and one Unity validation core. Stable
Reader owns stable bytes, hashing and decoding; the validation state owns Unity
envelopes, document/root/container state and supported-node restrictions. Shared
contextual semantic policy owns collection meaning, duplicate-key acceptance and
value-only classification. The reference Consumer owns reference recognition,
evidence paths and Fact normalization. Execution routes own scheduling, identity
finalization, bounded publication and failures; those are not Parser modes.

`ReferenceExtraction` and `StructureValidation` are explicit internal invocation
purposes. The latter does not invoke a reference sink or produce Facts; it checks
the same syntax/Unity structure and contextual duplicate rules, not reference
value normalization (for example, a malformed GUID is still a Provider error).
Diagnostic event output, summary, fingerprint and retained document summaries
are independent options, preserving the existing Parse/ParseReferences defaults.
Diagnostics cannot change accepted syntax or reference outputs.

The shared semantic policy selects `ExtractReferences` or `ValidateOnly` for a
subtree. In the existing verified Material value-only contexts, reference output
retains the outer balanced start/end pair but omits internal reference-event
normalization and callbacks when no diagnostic output needs those values. Syntax,
Unity structure, contextual constraints and cancellation continue for every node.
Full diagnostic output still includes every internal event with original order,
positions and fingerprint. The Consumer continues accepting complete diagnostic
streams as well as the reduced reference stream.

This responsibility split preserves the current value-only duplicate policy;
it does not introduce a data-only restriction inside those subtrees or relax
other contexts. Ordinary resources and V4 document-range lanes share the same
Parser/Provider core and required V4 summary/coordinate behavior. MetaYamlAdapter
remains a separate semantic parser over YamlDotNet, without Unity envelopes.
No new engine, second parse, raw-line skip, user setting or wire schema is added.
Suppression saves ResDB output work; YamlDotNet still scans/parses these bytes
and may materialize Scalars. No representative performance claim follows.

### 9.3 Strict Unity challenger trigger

The strict Parser is considered when the managed baseline:

- fails any correctness or Unity-syntax fixture;
- exceeds a locked memory, CPU, time, disk, or cancellation budget;
- lacks sufficient headroom for Unity and AI work to run concurrently;
- shows unacceptable growth with file, Scalar, reference, or project size;
- requires increasingly broad preprocessing or library patches; or
- creates operational outliers that cannot be bounded without reducing
  coverage.

The challenger is a real bounded lexer/state machine, not a GUID regex or a
line parser. It must recognize all accepted syntax boundaries while allowing
irrelevant Scalar content to be consumed in chunks without retaining the
complete value.

If the managed baseline passes every hard gate and all locked multidimensional
budgets with reviewed headroom, the challenger is not required. This avoids
paying custom-Parser correctness and maintenance cost without demonstrated
value.

## 10. Test and truth model

### 10.1 Four evidence layers

1. Scanner/Parser fixtures validate tokens, events, bounds, and cancellation.
2. Provider fixtures validate normalized facts and file terminal states.
3. Aggregator tests validate provisional staging, deduplication, old-fact
   behavior, completeness, rollback, and active-generation isolation.
4. Project POCs validate elapsed time, CPU, memory, disk, concurrency impact,
   and anomaly trends on representative data.

Passing one layer does not imply that a later layer passed.

### 10.2 Golden fixtures

Each reviewed fixture contains a source, its `.meta` where applicable,
case metadata, and hand-reviewed expected normalized output. Expected output
records source and target GUID, optional fileID/type, relation, document
identity, evidence position, terminal status, coverage state, and expected
diagnostics.

FactBatch boundaries are not truth. Tests normalize provisional batches before
comparison. Fixture truth is never generated by the Parser under test.

The corpus covers:

- encoding, line endings, directives, tags, multiple documents, `stripped`,
  block/flow collections, every accepted Scalar style, and comments;
- Shader, MonoScript, Material, Texture, Prefab, Scene, ScriptableObject,
  opaque binary, and `.meta externalObjects` scenarios;
- null, built-in, missing, excluded, invalid, and local-only reference states;
- GUID-like text inside strings, comments, block Scalars, and unrelated
  mappings; and
- malformed encoding, truncation, indentation, quoting, semantic duplicate keys,
  forbidden anchors/aliases/merge keys, depth, size, and count limits.

### 10.3 Real read-only samples

- Repository fixtures supply reproducible routine acceptance samples.
- Each representative consumer project supplies a bounded, stratified,
  read-only sample by type, file size,
  Scalar size, and reference density before any whole-project run.
- A real-sample manifest records project-relative logical path, source and
  `.meta` size/hash, resource class, and selection reason. A hash drift
  invalidates the run rather than silently updating truth.
- Consumer asset contents are not copied into this repository or embedded
  in reports.
- A historical report supplied by a consumer is comparison evidence, not a
  correctness oracle. A discrepancy is resolved against the original
  structured YAML and `.meta` evidence.

### 10.4 Malformed input and fuzzing

- Grammar-aware mutations cover indentation, quotes, flow delimiters,
  directives, tags, anchors, duplicate keys, truncation, deep nesting, and
  large irrelevant Scalars.
- Seeds, input limits, time budgets, and memory budgets are recorded so every
  failure is repeatable.
- Fuzzing mutates generated copies below `Library/ResDB`, never project source
  files.
- Every input must either produce the exact valid facts or a bounded explicit
  `FileFailed`. Crashes, hangs, OOM, unbounded allocation, or partial-fact
  publication fail the candidate.
- A failing input is minimized and saved as a disposable reproducer. It enters
  the permanent Golden corpus only after review and sanitization.

## 11. Performance and acceptance method

### 11.1 Separate measurements

- Parser-only runs measure stable reading, syntax, Provider work, and Fact
  output without SQLite construction cost.
- End-to-end runs add scheduling, backpressure, staging, Aggregator work,
  SQLite publication, and old-generation query continuity.
- Isolated Worker runs establish a clean baseline. Separate coexistence runs
  measure Unity Editor and read-only MCP operation while indexing proceeds.

Every locked run records candidate/version, ResDB commit, settings hash,
dataset manifest hash, worker/concurrency settings, OS, CPU, RAM, available
memory, storage, Unity project version, and whether filesystem cache was cold,
warm, or unknown.

Cold and warm results are never mixed. The test does not claim an OS cache was
flushed when that cannot be proven. A discovery run precedes threshold review;
the locked configuration then runs at least three times and reports median,
tail, maximum, and outliers.

### 11.2 Required metrics

- files, input bytes, type distribution, maximum file/line/Scalar/document and
  reference counts;
- files/s, MiB/s, facts/s, wall time, CPU time, and sustained CPU use;
- per-file and phase p50, p95, p99, and maximum elapsed time;
- peak and drained Working Set, Private Bytes, managed heap, allocation, LOH,
  and GC counts;
- bytes read, total bytes written, temporary-space peak, staging size, final
  SQLite size, WAL growth, and write amplification;
- Parser concurrency, queue high-water, backpressure wait, retry count,
  changed-during-read count, and cancellation latency; and
- correctness diffs, failure taxonomy, warning aggregation, and top outliers.

File count alone is not a performance dataset. Total bytes, resource mix,
reference density, and largest observed structures remain part of every claim.

### 11.3 Reports and isolation

Machine-readable JSON and human-readable Markdown are written below:

```text
Library/ResDB/reports/parser-selection-v1/runs/<run-id>/
```

Disposable Parser POC inputs, fuzz copies, staging, and reproducers remain
below:

```text
Library/ResDB/poc/parser-selection-v1/
```

Reports contain the environment, manifests, metrics, correctness differences,
warning classifications, outliers, and decision. They do not embed consumer
asset contents. Cleanup removes only the validated POC/report roots selected
by an explicit reviewed operation.

## 12. Acceptance and rejection

### 12.1 Hard gates

- Golden fixtures have zero false positives and zero false negatives.
- GUID-like content outside accepted reference structure creates no fact.
- Identical stable input produces deterministic normalized facts.
- Source files, `.meta`, Packages, VCS metadata, and external paths remain
  unchanged.
- File failure, cancellation, and hard pressure cannot expose partial facts.
- Generation-fatal conditions fail closed and preserve the prior active
  generation.
- Setup, execution, report creation, cancellation, cleanup, and removal remain
  project-local and repeatable.

No performance score can compensate for a hard-gate failure.

### 12.2 Numeric budget procedure

1. Run a bounded discovery corpus without claiming resource acceptance.
2. Propose absolute limits, growth/trend limits, and required operating
   headroom from the evidence.
3. Review and lock those budgets before the formal acceptance corpus runs.
4. Reject, challenge, or redesign on a locked-budget failure. Do not raise a
   limit, remove a fixture, or narrow coverage automatically.

The representative 100,000-plus-resource build goal remains approximately
five minutes, reported with bytes and resource mix. It is one acceptance
dimension, not an automatic timeout and not a substitute for memory, CPU,
disk, cancellation, correctness, or Editor-coexistence results.

Metrics are independent constraints rather than one weighted score. A faster
candidate with unacceptable peak memory, disk amplification, or interference
does not pass by averaging the dimensions.

### 12.3 Decision outcomes

A completed selection produces exactly one of:

- `approve_managed_integration_planning`;
- `trigger_strict_unity_parser_challenger`; or
- `reject_and_revisit_architecture`.

The fact that a test executable ran or parsed a small file is not an accepted
outcome. Production implementation begins only after a reviewed selection
decision and a separately approved implementation slice.

## 13. Pending evidence, not pending semantics

The following remain intentionally unset until the bounded discovery POC:

- exact file, line, materialized Scalar, nesting, document, and reference
  limits;
- Parser concurrency, FactBatch, queue, memory, CPU-pressure, retry, quiet
  window, cancellation, staging, and disk limits;
- required operating headroom and anomaly thresholds;
- the reviewed native Unity YAML extension entries beyond the mandatory set;
  and
- the final managed-versus-strict Parser selection.

Measured values may tune these budgets without changing syntax or graph
semantics. Any change to supported syntax, extension coverage, Provider fields,
reference recognition, relation classification, Evidence retention, failure
meaning, or completeness requires a new Parser/coverage version and a full
rebuild.

### TASK-153 diagnostic evidence boundary — 2026-10-23

Three captured AnimationClip samples preserved full streaming fingerprint,
document summaries, ordered Fact/reference-diagnostic and terminal digests under
explicit ValueDenseCandidate. This is local descriptive evidence only. Projection
work reduction does not imply parser scanner savings or whole-project speedup.
Strict acquisition timing deviation and adjacent ordering deviation remain explicit
limitations in TASK-153 stable report; no production activation is authorized.

### TASK-158 syntax input boundary — 2026-10-23

YamlDotNet remains the engine. Its synchronous adapter copies original marks,
normalized node metadata, distinct scalar/collection styles and owned immutable
Scalar strings into a readonly ResDB raw input. The validator continues to own
document/depth/key roles and all existing Unity container/semantic checks.
Aliases and unsupported events remain explicit rejection paths; envelope
SourceLine is independent of engine marks. Diagnostic, reference, Fact, routing
and production fingerprint contracts are unchanged.

The generated compatibility slice freezes old-engine observations before the
refactor and compares complete raw fields, a separate coordinate digest, existing
fingerprints, ordered Facts/evidence, diagnostics and failure/terminal identity
from one traversal per named observation. This acceptance does not authorize a
compact producer, Scalar elision, borrowed buffers, a different grammar, a real
resource run, installation or a performance claim.


