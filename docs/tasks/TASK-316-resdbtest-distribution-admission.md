# TASK-316: Install the reviewed lifecycle candidate and admit ResdbTest_0

## Status

Historic installation/MCP attempts: STOP, retained. Subsequent separately authorized
package-only binding: completed. New read-only admission after the user's MCP restart:
PASS with independent narrow review. No stopped attempt is resumed or relabeled PASS.

## Target and scope

- Project: `G:\RiceProgram\Test\ResdbTest\ResdbTest_0`
- Unity: `2022.3.62f3`
- Candidate: `dist/0.3.0-preview.1-task315-scope-lifecycle`
- Existing reviewed scope: `Assets`, empty excludes, supported `Material` and `Animation`.
- External test assets remain owned by the user; no asset edit is part of this task.

## Authorization envelope

The user authorized one backup/install and read-only admission for this target. This
attempt may close and reopen only this Unity project as needed for installation. It may
inspect identity, package/runtime binding, scope/profile, service readiness, registration,
pending controls and the available tool surface. It must not submit Recovery, Full,
resource changes, query acceptance, profile changes, or MCP reconnects beyond the existing
validated registration path.

## Safety and stop rules

- Make one exact backup before installation; preserve old Base, generations, readers,
  evidence and unrelated projects/state. Do not delete or rewrite historical records.
- Install the candidate and matching runtime with the supported installer; do not hand-edit
  package, runtime or control files. Record installer, candidate and runtime identities.
- Stop at the first anomaly: no retry, reconnect, second installation or field escalation.
- If Unity is open, require normal user closure before installation. After installation,
  at most one normal reopen is allowed for readiness/registration verification.
- Read-only admission PASS does not establish Full, freshness, native callback, scale or
  production ZT evidence. A later Full or query attempt requires a separate explicit scope.

## Evidence

Store backup, installation, identity, readiness and admission results under
`.codex-artifacts/task316-resdbtest-distribution-admission/`. Keep complete command/tool
responses and the first failure if stopped. Distinguish packaged verification reused from
TASK-315 from target-native/Unity evidence produced here. A stable local/field result must
be independently reviewed before closure.

## Attempt result

The first wrapper run stopped before target access because of a local PowerShell
`TrimEnd` argument error; its evidence is retained under `installation/STOP.json`.
The corrected second run stopped before target writes because of a malformed `if`
expression; its evidence is retained under `installation-r02/STOP.json`.
The third run completed the exact backup and supported runtime installer, activating
`releases/task315-scope-lifecycle/win-x64`, then stopped while reading an unset
`$LASTEXITCODE` before changing `Packages/manifest.json`. Evidence is under
`installation-r03/`; `STOP.json` records `target_writes_may_have_started=true`.
Read-only inspection confirms the active runtime points to TASK-315 while the package
manifest still points to the previous TASK-303 candidate. Unity for ResdbTest_0 is not
running; other Unity projects remain untouched. No Recovery, Full, resource change,
query or MCP reconnection occurred. Do not retry this stopped attempt.

After the package-only continuation, the UI-reported Validate state was followed by one
read-only MCP resource initialization. The Unity MCP server returned HTTP 404 during
handshake. This is recorded in `admission-stop.json`; no retry or reconnect was made.
The package/runtime binding is present, but MCP-based field admission is STOP and does
not establish Unity-native or ResDB query evidence.

## New read-only slice after explicit user MCP restart

The user requested another connection check after restarting MCP, then instructed
continuation of the authorized read-only admission. MCP confirmed the exact target;
Editor reported idle/ready and Console get returned no current errors. Manifest/lock
resolve TASK-315; inventories verify 166 package and 244 installed runtime files.
Twenty-one stable protected files, including the old active pointer and five immutable
generations, match the r03 backup. Formal Base remains active; no requests/claims are
pending. The running TASK-315 Service --formal-base owner PID/start ticks and target
Unity parent match. Five tools remain registered; product Validate success is user
reported, with zero actual ResDB tool invocations in this slice.

Independent read-only review PASS, no blocking finding. Evidence and review are in
`.codex-artifacts/task316-resdbtest-distribution-admission/`: readonly-admission-freeze.json,
readonly-admission-conclusion.md and readonly-admission-review.md.
The new slice did not install, reconnect automatically, restart Unity, submit Recovery/
Full, query Base, change resources or repair registration. Freshness remains unavailable;
formal-host stop/replacement/restart, new Full and ZT acceptance remain untested.
Earlier retry deviations and STOP records remain disclosed and unchanged.
