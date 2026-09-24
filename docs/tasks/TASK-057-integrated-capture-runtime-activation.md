# TASK-057: Integrated capture Runtime activation

## Status

DONE

- Parent: `TASK-055`, `TASK-056`
- Active actor: `User/Planner`
- Active writer: `none`

## Objective

Publish and activate one new project-local production Runtime containing the
accepted TASK-055 integrated Dataset route-evidence implementation. This is a
prerequisite for a new TASK-056 admission attempt, not permission to capture a
Dataset or run Index/Full Rebuild.

## Frozen operation

- Use the supported repository `Publish.ps1 -ProjectRoot` entry against the
  User-selected representative project. The physical project path is an
  out-of-band local parameter and must not appear in tracked task text.
- Build from the current TASK-055 source snapshot; require the normal locked
  restore, Release/win-x64 publish, distribution verification, immutable
  release installation, and atomic active-pointer activation.
- Keep the prior active Runtime and all other releases intact. Do not restart,
  stop, or reconfigure Unity, MCP bridges, Project Service, or unrelated
  processes. Do not run Runtime cleanup.
- Stop on the first restore, publish, verification, installation, identity,
  ownership or pointer failure. Do not retry, switch to an alternate installer,
  or run a Dataset capture.

## Acceptance

- The new active pointer names the new contained immutable release and exactly
  matches its manifest SHA-256.
- The manifest's declared files have matching lengths and SHA-256 values; the
  installed launcher `-ValidateOnly` resolves the new active release without
  starting a bridge.
- The installed production Project Service assembly exposes the integrated
  TASK-055 type/schema; the old release remains present and unmodified.
- Report the exact command exit and original error, if any, and distinguish
  source-level acceptance from installed Runtime acceptance.

## Exclusions

- No representative source or `.meta` read, Dataset capture, TASK-033 Stage B,
  Index, Full Rebuild, Unity/MCP lifecycle operation, full regression, Git
  stage/commit/push, or AIServer Memory/Wiki query.
- Do not modify source, Package manifest/lock, Project Settings, `.codex`
  config, or protected local evidence.

## Next

- Owner: `Planner`
- Action: perform the one supported side-by-side publish/activation and bounded
  read-only identity verification.
- Gate: a separate fresh TASK-056 admission and capture authorization is
  required after this task.
- Dispatch status: `authorized`.

## Operational Result - 2026-09-24

- Verdict: `PASS`. The supported `Publish.ps1 -ProjectRoot` operation completed
  with exit `0`; restore, Release/win-x64 publish, distribution verification,
  installation and atomic active-pointer activation all succeeded.
- New immutable release was created below the target project's local Runtime
  root. The active pointer selected it and its manifest SHA-256 matched exactly;
  the manifest contained `245` declared file entries. The old `sidecar-c4`
  release remained present and was not cleaned or modified.
- Launcher `Start-UnityResDBMcp.ps1 -ValidateOnly` resolved the new release
  and exited `0` without starting a bridge. The installed
  `UnityResDB.ProjectService.Poc.dll` contains the accepted
  `IntegratedDatasetRouteEvidence` implementation.
- No target-project Unity, Sidecar, MCP bridge or Project Service process was
  started or stopped. No Dataset capture, source/meta read, Index, projection,
  Full Rebuild, Runtime cleanup, Git stage/commit/push or AIServer query ran.
- Next handoff: owner=`User/Planner`; action=`create a fresh bounded TASK-056
  Stage A admission/capture attempt against the newly activated Runtime`; gate=
  `do not retry against the old Runtime and do not start Index/Full Rebuild`;
  dispatch_status=`ready_for_task056_recheck`.
