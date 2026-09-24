# TASK-055: Integrated Dataset route-evidence capture

## Status

DOING

- Parent: `TASK-054`, `TASK-033 Stage B`
- Roadmap capability: integrated representative Dataset capture
- Active actor: `resdb.coder.deep`
- Active writer: `coder`
- Execution mode: formal session, serial Coder -> Verifier

## Objective

Extend the production representative Dataset capture so that one stable,
read-only source/meta pass establishes both the complete Dataset content locks
and the sanitized production route-admission evidence required by TASK-033
Stage B. This removes the need to reopen the same prefix-dependent sources
after capture while preserving exact route equivalence and fail-closed safety.

This task covers the implementation and generated focused verification only.
It does not authorize a new capture against the representative project.

## Frozen scope

- Preserve the existing `representative-prepare-manifest` command as the
  supported capture entry; do not add a second competing producer.
- Preserve the caller-provided logical roots and production excludes. The
  later operational capture will use the already reviewed `Assets` root and
  `**/AIWork/**` exclude, but this task does not read that project.
- During the same stable source session that establishes each complete source
  lock, evaluate the production YAML prefix admission for true candidates and
  emit a capture-level sanitized receipt.
- Reuse the existing production route owner and the existing
  `resdb-rebuild-projection-route-evidence-v1` record decision shape wherever
  it is sufficient. Any new capture binding must be canonical, versioned and
  explicitly bound to the Dataset receipt, records digest, settings/profile
  digest and effective mode.
- Identity-only and deterministic ordinary-YAML records must not open live
  source content solely for this evidence. Prefix-dependent candidates must
  use the same stable source session as the complete content lock.
- Do not overwrite or reinterpret the existing published Dataset. A later
  capture creates a new owned output directory.

## Required evidence boundary

The capture result must make it possible for TASK-033 Stage B to verify, from
sanitized artifacts only:

- every indexed record is covered exactly once in canonical Dataset order;
- each record decision is `identity_only`, `ordinary_yaml`, or
  `large_yaml_v4` with the correct `not_applicable`, `admitted`, or
  `not_admitted` prefix state;
- the record decision digest is derived from the exact locked Dataset record;
- complete source/meta locks, capture receipt, settings, active profile and
  effective mode all refer to the same capture;
- no raw path, GUID, prefix bytes, private identity, private digest or source
  content is written to tracked files, task text or console output.

## Focused implementation acceptance

Coder must add or update generated fixtures and the focused selector to prove:

1. identity-only and deterministic ordinary-YAML records do not resolve or
   open live source/meta for route evidence;
2. a provider-capable, above-threshold YAML record is admitted only through
   the production v4 route using one stable source session, with the complete
   source digest and final identity checks retained;
3. prefix rejection, `off`/`manual_only`, provider denial, threshold drift,
   source/meta digest drift, GUID mismatch, settings/profile drift and record
   order/coverage errors fail closed;
4. cancellation, timeout, ownership conflict, partial publication and cleanup
   failure do not publish a Dataset/evidence pair or mask the initiating reason;
5. the capture receipt, Dataset manifest/records and route evidence are
   canonical UTF-8 LF JSON with bounded sizes and mutually consistent hashes;
6. existing Dataset manifest fixtures, ordinary single-stream behavior,
   Source Epoch and projection input fixtures retain their original assertions.

## Verification boundary

- One pinned locked restore at most, followed by one serial Release/win-x64
  `--no-restore` build.
- Run only the focused integrated-capture selector if the build succeeds.
- Verifier reviews one stable Coder result read-only and checks the producer,
  binding, publication, cleanup and nearest regressions only.
- Do not run Unity, Unity MCP, Runtime deployment, Index, Full Rebuild,
  representative resources, private Dataset reads or full regression.
- Do not query AIServer Memory/Wiki.
- Stop on the first build, selector, ownership, evidence, cleanup, drift or
  timeout failure. Preserve an immutable `PARTIAL`/`FAIL` result and use a new
  attempt rather than silently retrying.

## Operational handoff after PASS

Only after this task reaches Verifier PASS may Planner create a separate,
explicitly authorized operational capture task. That later task will:

- perform Stage A quiescence/ownership admission;
- invoke `representative-prepare-manifest` exactly once for a new output;
- enforce the reviewed 10-minute target and 60-minute cooperative hard stop;
- preserve the old Dataset and stop on cancellation, drift, I/O or cleanup
  failure; and
- leave TASK-033 Stage B blocked until the new Dataset and evidence pair pass
  independent verification.

## Next

- Owner: `resdb.coder.deep`
- Action: implement the integrated capture evidence path and focused fixtures.
- Gate: no representative-project read or operational capture in this task.
- Dispatch status: `dispatched`
