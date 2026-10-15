# Project Identity and Resource Coverage Contract

Status: evolved contract; settings schema 1 is legacy-readable and settings schema 2 is the production boundary for package 0.2.0.

This contract freezes the tracked project settings, checkout identity, coverage rules, and deterministic settings fingerprint used by later Unity producer, sidecar, and MCP slices. It does not implement indexing.

## Decision

The selected configuration is a strict JSON file at `ProjectSettings/UnityResDBSettings.json`, validated by `unity-resdb-settings.schema.json`. This tracked file defines identity and coverage only. It does not activate the producer; activation is a separate generated record under the checkout's `Library/ResDB/control`.

| Candidate | Version controlled | Avoids Unity asset import | Project isolated | Decision |
| --- | --- | --- | --- | --- |
| JSON in ProjectSettings | Yes | Yes | Yes | Selected |
| ScriptableObject under Assets | Yes | No; creates an imported asset and `.meta` | Yes | Rejected |
| EditorPrefs or UserSettings | No | Yes | No; machine/user scoped | Rejected |

No new runtime, package, schema validator, network service, or global storage is introduced by this slice.

| Hard gate | Result | Evidence |
| --- | --- | --- |
| Unity 2022.3 support | Pass | Unity and .NET can read UTF-8 JSON without a package dependency. |
| Distribution/build path | Pass | The contract and settings are ordinary tracked files. |
| Generated-data boundary | Pass | Runtime state remains under the Unity project's `Library/ResDB`. |
| Ignore/isolation behavior | Pass | The settings are tracked; checkout-local outputs remain ignored. |
| Filesystem/security effects | Pass | Settings contain no secret or absolute machine path. |
| Repeatable validation/removal | Pass | Parse, schema-check, and semantic-check the one JSON file; removal disables ResDB. |
| Integration boundary | Pass | Unity produces facts; sidecar and MCP only consume project-scoped outputs. |

## Project roots

Three roots must not be confused:

- `repository_root`: source repository root. It is not part of ResDB identity.
- `unity_project_root`: directory containing `Assets`, `Packages`, and `ProjectSettings`.
- `coverage root`: a Unity virtual asset path such as `Assets`, `Assets/Art`, or an explicitly selected `Packages/com.example.resources`.

The sidecar and MCP must receive the explicit `unity_project_root`. They must not search the machine for a recent or nearest database.

## Tracked settings

The legacy version 1 shape is:

```json
{
  "settings_schema_version": 1,
  "project_id": "34f0f6af-c35a-4cc9-ab6d-58b8f7a3fc7c",
  "coverage": {
    "policy": "unity_non_code_v1",
    "roots": ["Assets"],
    "excludes": [],
    "included_main_types": [],
    "excluded_main_types": [],
    "included_text_extensions": [],
    "additional_excluded_extensions": []
  }
}
```

Version 1 remains readable so existing snapshots and SQLite revisions can be
queried, but package 0.2.0 refuses to start a producer from it. The production
settings shape is version 2:

```json
{
  "settings_schema_version": 2,
  "project_id": "34f0f6af-c35a-4cc9-ab6d-58b8f7a3fc7c",
  "coverage": {
    "policy": "unity_non_code_refs_v1",
    "roots": ["Assets"],
    "excludes": [],
    "included_main_types": [],
    "excluded_main_types": [],
    "included_text_extensions": [],
    "additional_excluded_extensions": [],
    "reference_target_main_types": [
      "UnityEditor.CoreModule:UnityEditor.MonoScript",
      "UnityEngine.CoreModule:UnityEngine.Shader"
    ]
  }
}
```

Installing the package or committing either settings shape is inert. Explicit
`Activate & Start` creates a matching checkout-local activation bound to the
project ID, instance ID, settings hash, package version, and Unity version.

Unknown fields and duplicate JSON object keys are invalid. Arrays are explicit so a settings diff always reveals a coverage change.

`settings_schema_version` versions only this tracked settings shape. Snapshot, delta, manifest, and index contracts must use a distinct field such as `protocol_schema_version`; later protocols must not overload this value.

### project_id

- A lowercase RFC 4122 UUID version 4 generated once when a consumer project adopts ResDB.
- Committed with the Unity project and stable across machines and checkouts.
- A copied project that is intended to become an independent project must generate a new value.
- It is not a credential and must never be reused as an authorization token.

### instance_id

`instance_id` is derived at runtime and is never written to tracked settings.

1. Resolve `unity_project_root` with `Path.GetFullPath`.
2. Remove trailing directory separators except for a filesystem root.
3. Replace `\` with `/` and normalize Unicode to NFC.
4. On Windows, apply `ToLowerInvariant`; on other platforms preserve case.
5. Build the following semantic object, normalize all strings to NFC, and canonicalize it with the JSON Canonicalization Scheme (JCS, RFC 8785):

```json
{"algorithm":"unity_resdb_instance_v1","project_id":"<project_id>","unity_project_root":"<normalized_root>"}
```

6. SHA-256 the canonical UTF-8 bytes and encode all 32 bytes as 64 lowercase hexadecimal characters.

JCS is part of the byte-level contract, not an optional formatter. In particular, non-ASCII characters are encoded as UTF-8 according to JCS and cannot be replaced by an implementation-chosen `\uXXXX` representation.

Version 1 deliberately does not resolve junctions or symbolic links. Opening one checkout through two aliases produces two isolated instances, which is safer than accidental database sharing.

## Coverage paths

### Current v2 exclusion extension - 2026-10-09

For the current Full Rebuild v2 route, resource paths and roots remain concrete
Unity project-relative paths under the restrictions below. Exclusion rules have
a separate grammar: bounded concrete path prefixes and the explicit recursive
directory form `**/<directory-name>/**`, as defined in the current exclusion
policy in `external-source-reference-index-v1.md` section9.3. The recursive form
matches whole directory segments at any depth beneath configured roots, with
the established normalized path comparer; it does not match substrings or
ordinary filenames. `**/AIWork/**` is explicit configuration, not an implicit
global ban. A concrete exclusion remains strictly below a configured root;
the recursive rule is evaluated only within configured roots.

Settings, formal binding/hash, Inventory/body admission and Unity callback queue
must use the same effective rule values. This extension supersedes the
historical no-wildcard/concrete-exclude-only statements below for current v2
exclusion rules only; roots/resource-path validation is unchanged. Source
acceptance and real Editor execution evidence are tracked by TASK-076. The
extension does not activate an installed Runtime or authorize a real operation.

### Historical concrete-path rules

- Paths use Unity project-relative forward slashes and must start with `Assets` or a concrete `Packages/<package-id>`.
- Absolute paths, backslashes, drive letters, URI schemes, empty segments, `.` and `..` segments, control characters, and wildcards are invalid.
- A root includes the exact path and all descendants on a path-segment boundary.
- An exclude removes the exact path and all descendants on a path-segment boundary.
- Every exclude must be strictly below at least one root.
- Duplicate or redundant nested roots are invalid rather than silently normalized.
- Version 1 accepts an explicit `Packages/<package-id>` root but never bare `Packages`. Packages are not scanned unless configured.
- Directory names have no implicit meaning inside `Assets`; a resource path such as `Assets/Art/Library` or `Assets/CodeSamples/Build` remains eligible unless an explicit rule excludes it.

The producer must verify that every root exists, is a folder according to `AssetDatabase.IsValidFolder`, and has the same casing returned by `AssetDatabase`. An exclude may identify a file, a folder, or a path that is temporarily absent on the current branch. A Package root uses Unity's virtual `Packages/<package-id>` path; filesystem paths into `Library/PackageCache` are invalid.

## Main type identifiers

A main type identifier is:

```text
<assembly-simple-name>:<System.Type.FullName>
```

For example: `UnityEngine.CoreModule:UnityEngine.Texture2D`.

- `included_main_types=[]` means all types permitted by the policy.
- A non-empty include list is an allowlist.
- `excluded_main_types` is applied after the allowlist and wins.
- Type comparisons are exact and ordinal.
- Policy hard exclusions always win over both lists. Version 1 performs exact type-ID matching and does not infer inheritance or interfaces.

## unity_non_code_v1 (legacy read compatibility)

The producer evaluates each AssetDatabase main asset in this order:

1. Reject assets outside `roots` or inside `excludes`.
2. Reject folders and missing main assets.
3. Reject hard-excluded code, script, Shader, ShaderGraph, VFX Graph, and compiled plugin extensions.
4. Reject the following hard-excluded runtime types and importers: `UnityEditor.MonoScript`, `UnityEditor.MonoImporter`, `UnityEditor.PluginImporter`, `UnityEngine.Shader`, `UnityEngine.ComputeShader`, and `UnityEngine.ShaderVariantCollection`.
5. Reject `additional_excluded_extensions`.
6. Reject `TextAsset` and `DefaultAsset` unless their lowercase extension is explicitly present in `included_text_extensions`.
7. Apply `included_main_types`, then `excluded_main_types`.
8. Include the remaining non-code Unity resource.

Dependency targets pass through the same policy. A hard-excluded target creates neither an Asset node nor a DependencyEdge in ResDB.

Hard-excluded extensions are the `hard_excluded_extension` enum in the JSON Schema. They cannot be restored through `included_text_extensions`. An `included_main_types` entry that resolves to a hard-excluded runtime type is invalid rather than ineffective. Changing the enum, runtime types, or importer list requires a new policy identifier such as `unity_non_code_v2`; an implementation must not silently change version 1 semantics.

`included_text_extensions` only opts opaque files into identity and dependency indexing. It does not authorize parsing their contents or inferring dynamic string references.

Extensions are lowercase and include the leading dot. `additional_excluded_extensions` may only add exclusions; entries already hard-excluded are invalid as redundant configuration.

## unity_non_code_refs_v1 (production schema 2)

Schema 2 preserves the non-code resource policy and adds an explicit second
node role. It evaluates paths and types as follows:

1. `roots` and `excludes` apply to both resource and reference-target nodes.
2. Ordinary resource candidates use the same hard extension/type/importer,
   opaque-text, include-list, and exclude-list rules as `unity_non_code_v1`.
3. `reference_target_main_types` accepts only
   `UnityEditor.CoreModule:UnityEditor.MonoScript` and
   `UnityEngine.CoreModule:UnityEngine.Shader`.
4. A MonoScript target must be a `.cs` main asset imported by `MonoImporter`; a
   Shader target must be a `.shader` main asset imported by `ShaderImporter`.
   A configured type does not re-include another extension or importer.
5. Reference targets are identity-only. Their name is derived from the path,
   labels are empty, and the producer never calls
   `AssetDatabase.GetDependencies` with a reference target as the source.
6. Ordinary resource sources may emit direct edges to in-scope resources and
   configured reference targets. This enables `Shader <- Material` and
   `MonoScript <- Prefab` reverse-reference queries without indexing code
   bodies or Shader source dependencies.

All other code, script, Shader-family, compiled plugin, ShaderGraph, VFX Graph,
and include extensions remain hard excluded. ComputeShader is not a reference
target in version 2. `included_main_types` controls resource nodes; the
reference-target list is separate. `excluded_main_types` wins and therefore
must not overlap `reference_target_main_types`.

## settings_hash

`settings_hash` represents effective coverage, not project ownership. `project_id` is therefore excluded and validated separately.

1. Validate the settings before hashing.
2. Normalize paths as Unity-relative forward-slash paths without changing case.
3. Normalize strings to NFC.
4. Sort every array with ordinal comparison. Reject duplicates and redundant paths first.
5. Build the semantic object for the selected settings version and canonicalize it with JCS (RFC 8785). JCS determines member order and string escaping. The legacy version 1 object is:

```json
{"additional_excluded_extensions":[],"algorithm":"unity_resdb_settings_v1","excluded_main_types":[],"excludes":[],"included_main_types":[],"included_text_extensions":[],"policy":"unity_non_code_v1","roots":["Assets"],"settings_schema_version":1}
```

6. SHA-256 the canonical UTF-8 bytes and encode all 32 bytes as 64 lowercase hexadecimal characters.

Version 1 canonical test vector:

```text
settings_hash: 4cc307e00ae188b5729539e42a8a9d72b450aef8ba8c6fc664b5e77bd35ca1ae
```

CJK serialization vector:

```json
{"additional_excluded_extensions":[],"algorithm":"unity_resdb_settings_v1","excluded_main_types":[],"excludes":[],"included_main_types":[],"included_text_extensions":[],"policy":"unity_non_code_v1","roots":["Assets/美术"],"settings_schema_version":1}
```

```text
settings_hash: 5bb7fe9e41f16c5eb82669901a83cbaae32d8f365edd4de3880995ac4a76f361
```

Changing `project_id` does not change `settings_hash`. Changing any coverage member does. Build budgets, UI preferences, and machine paths must not enter this hash.

The production version 2 object uses a distinct algorithm and includes the
reference-target list:

```json
{"additional_excluded_extensions":[],"algorithm":"unity_resdb_settings_v2","excluded_main_types":[],"excludes":[],"included_main_types":[],"included_text_extensions":[],"policy":"unity_non_code_refs_v1","reference_target_main_types":["UnityEditor.CoreModule:UnityEditor.MonoScript","UnityEngine.CoreModule:UnityEngine.Shader"],"roots":["Assets"],"settings_schema_version":2}
```

## Isolation validation

Before producing or consuming any index data, later implementations must validate all of the following:

- The supplied directory contains `Assets`, `Packages`, and `ProjectSettings`.
- The settings file is physically under that directory's `ProjectSettings`.
- The settings are syntactically, schema, and semantically valid.
- A producer additionally requires settings schema 2 and a matching project-local activation; consumers may read schema/protocol 1 or 2.
- The runtime `project_id`, derived `instance_id`, `settings_hash`, and protocol/schema versions match the manifest and index state.
- Every writable output resolves beneath `<unity_project_root>/Library/ResDB` after `Path.GetFullPath`.
- No database, journal, lock, checkpoint, log, or runtime binary is resolved through a user-global location.

A mismatch must refuse mutation and must never fall back to scanning YAML, `.meta`, another checkout, or a nearby ResDB.

## Out of scope

- AssetDatabase enumeration or dependency extraction.
- Snapshot, delta, generation, and freshness schemas.
- SQLite, sidecar, MCP registration, or runtime binaries.
- Lua/config parsing, dynamic references, sub-assets, and `localFileId`.
