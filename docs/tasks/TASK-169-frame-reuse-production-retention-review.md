# TASK-169: ValidationFrameReuse production retention review

Date: 2026-10-26
Status: READ-ONLY REVIEW COMPLETE — CANDIDATE RETENTION RECOMMENDED, RELEASE NOT YET AUTHORIZED

## Scope

This review covers the TASK-168 frame reuse candidate in
`Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/UnityYamlValidationState.cs`.
It does not install, publish, or run Unity/ZT, and it does not authorize a Full
Rebuild.

## Evidence used

- TASK-168 attempt g functional/capacity PASS.
- TASK-168 allocation recheck j equal-work A/B PASS.
- Current source diff and provider construction path.
- Frozen build/source identity and historical evidence preservation.

## Review result

The candidate is suitable for a production candidate branch, subject to a
separate retention decision:

- `idleMappingFrames` is owned by one `UnityYamlValidationState` instance;
  there is no global pool, cross-resource reuse, or cross-thread ownership.
- A frame is returned only after MappingEnd validates pending value state and
  pops the mapping/container/context stacks.
- `Reset` and `ResetForIdle` clear mutable key, depth, root, pending-key and
  material-context state.
- Actual HashSet capacity is inspected with `EnsureCapacity(0)`; only capacity
  at most 521 is retained. Larger storage is cleared and discarded.
- Harness-only observer fields are guarded by `RESDB_PROVIDER_VALIDATION_HARNESS`.
  The production build does not retain the diagnostic observer/counters.
- TASK-168 g passed 15 conformance, 2 capacity boundaries and 9 adjacent
  regressions. TASK-168 j passed 96 paired measured calls per arm with exact
  canonical output equality and allocation reductions in all four generated
  shapes.

## Boundaries and remaining gates

The evidence is generated synchronous Provider evidence. It does not establish
CPU, peak memory, actual-project behavior, or Full Rebuild speed. No Unity/ZT
acceptance, release packaging, rollback rehearsal, or production integration
has run. The candidate must remain local until a separate retention/install
authorization is made.

Recommended next gate: create a release-candidate snapshot and run the normal
source/build/consumer acceptance checks, then request explicit authorization
for ZT installation and one cold Full Rebuild. Keep the 600-second value as the
final optimization target; use the separately agreed observation budget for
that run. Do not fold those gates into TASK-168's generated-data conclusion.

## Finding classification

No BLOCKER/P1 was found in this read-only review. The remaining items are
acceptance boundaries and release gates, not evidence of a current defect.

## Source/build acceptance check — 2026-10-26

The production Provider project built successfully in Release with
`ResDBValidationHarness=false`: 0 warnings and 0 errors. The production
Project Service graph also built successfully with `ResDBProductionRuntime=true`
and `ResDBValidationHarness=false`: 0 warnings and 0 errors. These are source
and build gates only; Unity import/compile, consumer acceptance, installation,
rollback rehearsal, and Full Rebuild remain unrun.

The candidate is ready for a separately authorized release-candidate snapshot.
No production retention or delivery has been performed by this check.
