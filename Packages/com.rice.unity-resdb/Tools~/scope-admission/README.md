# Read-only scope admission

`admit.py` uses Python standard library on Windows. It reads Unity installation,
Rice ResDB binding/profile/publication metadata and sanitized project-level Rice
MCP registration. Mutable reads use `CreateFileW` with read access and sharing
READ|WRITE|DELETE (7). No consumer file is opened for writing, and no Unity,
Service, MCP, query, network or subprocess API is used.

From the repository root, using an existing Python 3.11+:

```powershell
python Packages/com.rice.unity-resdb/Tools~/scope-admission/admit.py `
  --project '<existing-consumer>' --release 'dist/<candidate>' `
  --output '.codex-artifacts/<owned-admission>' --inventory-only
python Packages/com.rice.unity-resdb/Tools~/scope-admission/admit.py `
  --project '<same-consumer>' --release 'dist/<same-candidate>' `
  --output '.codex-artifacts/<same-owned-admission>' --scope 'Assets/<natural-directory>'
```

Inventory is one bounded `os.scandir` walk of Assets: at most two million entries
and 600 seconds. It records regular-file metadata, supported source/meta sizes,
natural-directory aggregates, other extension counts, reparse skips, errors and
directory changes. It never hashes all sources. Reparse ancestry is rejected;
enumeration does not follow links. Output is confined to repository artifacts
outside the consumer. These checks are not an atomic filesystem snapshot or a
security boundary against a malicious concurrent path replacement.

Selection reads and hashes only all `.mat`/`.anim` and corresponding meta in the
chosen natural directory. Closure reopens them, checks their hashes/stats, walks
only that selected directory to detect collection changes and rereads protected
metadata. GUID uniqueness is checked within the selected supported collection,
not globally. Shallow UTF-8 YAML header/class/root checks **do not establish full
Provider parsing, depth/node/event limits, imported resource types, facts, or
freshness**. Metadata and concurrent collection checks are only time-bound
observations; future installation/Full needs new live admission.

Static selected capacity PASS is separate from overall WARNING: an installed
older release still needs upgrade, semantic parsing and live validation. The
tool currently targets that preparation workflow, so it deliberately sets
`installation_upgrade_required=true`; it is not a generic automatic release
equivalence checker. It does not validate every installed/candidate binary.

`checks.py` creates and removes only its own tiny generated artifact fixture.
Checks cover valid scope/reopened hashes, duplicate GUID, missing meta, oversized
source, traversal bound, escaping scope, duplicate JSON and reparse refusal.
`DirEntry.stat` on Windows may report zero inode/device while `os.stat` reports
real values: comparison uses size/mtime/attributes, and selected content hashes
provide the stronger closure check. No inode equality claim is made.
