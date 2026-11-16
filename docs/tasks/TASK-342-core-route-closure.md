# TASK-342: Core ResDB route closure

## Status

PASS_LOCAL_ONLY — core registration is isolated from the abandoned optional
custom-tool route.

## Objective and authority

Following TASK-341 and the user's decision not to register MCP for Unity custom
tools, close the local routing boundary around the formal ResDB interface. This
is a read-only source/configuration check and documentation closure; it creates
no Unity, MCP, Service, resource or package effect.

## Checks

- The Editor registration allowlist remains exactly:
  `resdb_status`, `res_get_base`, `res_search_base`,
  `res_base_dependencies`, `res_base_references`.
- The external sidecar bridge exposes the same five names.
- The core package does not reference or depend on
  `com.rice.unity-resdb.mcp-automation`.
- TASK-341's custom registration attempt remains stopped evidence.
- The installed optional package is a dormant owned candidate; its removal is a
  separate cleanup decision and is not mixed into field acceptance.

## Boundaries

No Unity/MCP call, Full, Recovery, Query, resource change, package removal,
manifest change, rollback or process action is performed. Core live queries and
formal Full/Recovery effects retain their existing task-specific authorization.

## Result

PASS_LOCAL_ONLY. The Editor allowlist contains exactly the five formal tools and
no `resdb_automation_v1`; the sidecar bridge exposes the same five names. A
bounded scan of 565 core source/configuration files found zero references to the
optional package or custom tool. No Unity/MCP call, target write, package removal
or live acceptance was performed.
