# ResDB development archive snapshot — 2026-11-27

This directory records the untracked `FixtureProject/j-worker` state observed while archiving `codex/resdb-development`.

The snapshot keeps the test material source and a text-sanitized copy of the JSON/lock runtime evidence. Absolute machine paths, process identifiers, runtime timestamps, editor/service identities, UUID-like identifiers, and content hashes were replaced with stable placeholders. The snapshot is for historical inspection and is not a runnable Unity `Library` state.

Binary `.codedb-mcp` cache files and Python bytecode are intentionally excluded because their embedded content cannot be safely reviewed or redacted as text. Their source paths, sizes, and SHA-256 values are recorded in `inventory.tsv`.
