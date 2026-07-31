# Protocol examples

These fixtures are deterministic protocol version 1 examples. JSONL payloads, manifests, and state files use UTF-8 without BOM and LF endings.

## Populated snapshot

`snapshot/` is generation `aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa`, sequence 0:

```text
Material 222222... -> Texture 111111...
Prefab   333333... -> Material 222222...
Scene    444444... -> Prefab   333333...
```

| File | Records | Bytes | SHA-256 |
| --- | ---: | ---: | --- |
| `assets.jsonl` | 4 | 1573 | `bee5250511affbfe5c4f616cd3f73f9ecdd51ad334cfe28f9e02d2a72a7dca48` |
| `edges.jsonl` | 3 | 516 | `f06ec1482f54bf7820b9458ffbc659721b39c1d41f650bc01209e2a5a46abf5b` |
| `manifest.json` | 1 | 1182 | `e70ac528a267c197016333319649869e5217facf0b44bc508f135af0185cbe0b` |

## Empty snapshot

`snapshot-empty/` proves that a complete graph may contain zero resources. Both JSONL files are zero bytes and have SHA-256 `e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855`. Its manifest hash is `128d2a156f1099d0f4cae91a80b48052e3b2fbf91748706211962f7a73295ac6`.

## Delta

`delta/` advances the populated snapshot from sequence 0 to 1. It moves Prefab `333333...`, replaces its dependencies with an empty list, deletes Material `222222...`, and replaces Texture GUID `111111...` with `555555...` at the same path. Incoming references are not transferred.

The final graph contains Assets `333333...`, `444444...`, and `555555...`; its only edge is Scene `444444... -> 333333...`.

| File | Records | Bytes | SHA-256 |
| --- | ---: | ---: | --- |
| `operations.jsonl` | 4 | 1324 | `069ae6985d08b543174a1d85e64a2f43acaea88506c360b1c3330f97053e7e5d` |
| `manifest.json` | 1 | 1162 | `eb70436605aaaa3712951888da2da84a97f5893c4e4b093c23faefd7664ef05f` |

## Isolated GUID replacement

`snapshot-guid-replacement/` and `delta-guid-replacement/` form a separate generation used to prove two set semantics. Material `222222...` remains after Texture `111111...` is replaced by `555555...`, so replacement must remove `222222... -> 111111...` without creating `222222... -> 555555...`. Prefab `333333...` is put with an empty complete dependency list while Material remains, so its old `333333... -> 222222...` edge must also disappear. The final graph's only edge is `444444... -> 333333...`.

The base snapshot manifest hash is `d20ff83b3e52dbb6d6ab4d5ddd6af030ee932fe1743791d901c30d3e4285ff21`. The three-operation payload is 1161 bytes with SHA-256 `f695ac65c9ebf1c34780f3167c57883bdbae7251976543e194fc95d75fb5908c`; its delta manifest is 1162 bytes with SHA-256 `506d4dc54419ae94c8d7637e2bb3f40bc8f9132333c64cad43c8998482b668d2`.

## State and freshness

`state/` contains producer, consumer, and combined fresh IndexState examples at sequence 1. `freshness-scenarios.json` exercises every status and the priority rules, including dirty-without-sequence-change, generation/settings mismatch, offline and unknown producer availability, unstable state observation, lag, fork evidence, and fresh state.
