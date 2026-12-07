"""Bounded scanner regressions using synthetic files below the module Temp~ directory."""
import argparse
from contextlib import closing
import json
import os
from pathlib import Path
import shutil
import sqlite3
import subprocess
import uuid


def run(scanner, root):
    module = Path(__file__).resolve().parent.parent
    project = root / "project"
    assets = project / "Assets" / "Samples"
    assets.mkdir(parents=True)
    source_guid = "11111111111111111111111111111111"
    target_guid = "22222222222222222222222222222222"
    missing_guid = "33333333333333333333333333333333"
    plugin_guid = "44444444444444444444444444444444"
    near_builtin = "0000000000000000d000000000000000"
    builtins = ["0000000000000000e000000000000000", "0000000000000000f000000000000000"]

    def asset(name, guid, refs=()):
        text = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n"
        text += "".join(f"  ref{i}: {{fileID: 103, guid: {value}, type: 0}}\n" for i, value in enumerate(refs))
        (assets / name).write_text(text, encoding="utf-8")
        (assets / (name + ".meta")).write_text(f"fileFormatVersion: 2\nguid: {guid}\n", encoding="utf-8")

    asset("Source.mat", source_guid, [*builtins, builtins[1].upper(), target_guid, missing_guid, near_builtin, "invalid-guid"])
    asset("Target.mat", target_guid)
    (assets / "Missing.mat").write_bytes((assets / "Target.mat").read_bytes())
    bundle = assets / "Synthetic.xcframework"
    for name in ["Info.plist", "ios-arm64/libsample.a", "ios-arm64-simulator/libsample.a"]:
        member = bundle / name
        member.parent.mkdir(parents=True, exist_ok=True)
        member.write_bytes(b"synthetic plugin content")
    (assets / "Synthetic.xcframework.meta").write_text(
        "fileFormatVersion: 2\nguid: 55555555555555555555555555555555\nPluginImporter:\n", encoding="utf-8")
    (assets / "Standalone.a").write_bytes(b"synthetic plugin content")
    (assets / "Standalone.a.meta").write_text(f"fileFormatVersion: 2\nguid: {plugin_guid}\n", encoding="utf-8")
    for i, ext in enumerate([".lua", ".cs", ".js", ".boo", ".dll", ".asmdef", ".asmref", ".rsp", ".hlsl", ".cginc"]):
        asset("Excluded" + ext.upper(), f"{i + 100:032x}", [missing_guid])

    def scan(name, baseline=None, changed=None, expect="Completed"):
        session = project / "LocalData" / name
        session.mkdir(parents=True)
        request = dict(projectRoot=str(project), scope="Assets", sessionDirectory=str(session),
                       includePackages=False, sqliteLibraryPath=str(module / "Editor/Plugins/Windows/x64/ricewithoutice_resdb_sqlite3_3540100.dll"),
                       mode="Incremental" if baseline else "Full", pathConfigurationVersion=1,
                       metaCacheDirectory=str(project / "LocalData/Cache"), excludedPaths=[])
        if baseline:
            request.update(baselinePath=baseline, changedPaths=changed, movedPaths=[], deletedPaths=[])
        request_file = session / "request.json"
        request_file.write_text(json.dumps(request), encoding="utf-8")
        env = dict(os.environ, TEMP=str(session), TMP=str(session))
        proc = subprocess.run([str(scanner), "--request", str(request_file)], cwd=session, env=env,
                              capture_output=True, text=True, timeout=60)
        (session / "stdout.log").write_text(proc.stdout, encoding="utf-8")
        (session / "stderr.log").write_text(proc.stderr, encoding="utf-8")
        result = {key[0].lower() + key[1:]: value for key, value in
                  json.loads((session / "result.json").read_text(encoding="utf-8-sig")).items()}
        assert result["status"] == expect, result
        if expect == "Completed":
            assert proc.returncode == 0, proc.stderr
        return result, (session / "diagnostics.log").read_text(encoding="utf-8-sig")

    def rows(result):
        with closing(sqlite3.connect(f"file:{Path(result['sqlitePath']).as_posix()}?mode=ro", uri=True)) as db:
            assert db.execute("PRAGMA integrity_check").fetchall() == [("ok",)]
            assert db.execute("PRAGMA foreign_key_check").fetchall() == []
            return {table: db.execute(f"SELECT * FROM {table} ORDER BY 1,2").fetchall()
                    for table in ["assets", "dependencies", "unresolved_dependencies", "scan_policy"]}

    full, log = scan("full")
    data = rows(full)
    assert {row[0] for row in data["assets"]} == {source_guid, target_guid, plugin_guid}
    assert len(data["dependencies"]) == 1
    assert {x[1] for x in data["unresolved_dependencies"]} == {missing_guid, near_builtin}
    assert data["scan_policy"] == [(1, 2)]
    assert "BUILTIN_GUID\t3" in log
    assert "INVALID_REFERENCE_GUID\t1" in log
    assert "MISSING_META" not in log
    assert all(not line.startswith("UNRESOLVED_REFERENCE\tAssets") or all(guid not in line.lower() for guid in builtins)
               for line in log.splitlines())

    # Editing the same source exercises the incremental parser, including built-in classification.
    asset("Source.mat", source_guid, [*builtins, target_guid, missing_guid, "invalid-guid"])
    incremental, incremental_log = scan("incremental", full["sqlitePath"], ["Assets/Samples/Source.mat"])
    rebuilt, _ = scan("rebuilt")
    assert rows(incremental) == rows(rebuilt), "Full/incremental row mismatch"
    assert "BUILTIN_GUID\t2" in incremental_log and "INVALID_REFERENCE_GUID\t1" in incremental_log

    # A file gains its own GUID and resolves the existing reference on import.
    restored_meta = assets / "Missing.mat.meta"
    restored_meta.write_text(f"fileFormatVersion: 2\nguid: {missing_guid}\n", encoding="utf-8")
    imported, _ = scan("imported", incremental["sqlitePath"], ["Assets/Samples/Missing.mat"])
    rebuilt_with_import, _ = scan("rebuilt-with-import")
    imported_data = rows(imported)
    assert imported_data == rows(rebuilt_with_import)
    assert {row[0] for row in imported_data["assets"]} == {source_guid, target_guid, missing_guid, plugin_guid}
    assert {row[1] for row in imported_data["dependencies"]} == {target_guid, missing_guid}

    restored_meta.unlink()
    scan("lost-meta", imported["sqlitePath"], ["Assets/Samples/Missing.mat"], "RequiresRebuild")
    rebuilt_after_loss, loss_log = scan("rebuilt-after-loss")
    assert rows(rebuilt_after_loss) == rows(rebuilt)
    assert "MISSING_META" not in loss_log
    assert f"UNRESOLVED_REFERENCE\tAssets/Samples/Source.mat\tGUID {missing_guid}" in loss_log

    # Old policy remains readable, but must not be silently mixed with new parsing semantics.
    old = project / "LocalData/old-policy.sqlite"
    shutil.copyfile(full["sqlitePath"], old)
    with closing(sqlite3.connect(old)) as db:
        db.execute("UPDATE scan_policy SET version=1")
        db.commit()
    rejected, _ = scan("old-policy", str(old), ["Assets/Samples/Source.mat"], "RequiresRebuild")
    assert "scanning rules" in rejected["error"]
    return dict(passed=True, exactBuiltinGuids=True, uppercaseBuiltin=True, nearMissRetained=True,
                invalidGuidRetained=True, excludedCodeTypes=10, fullIncrementalRowParity=True,
                filesWithoutMetaSkipped=True, standalonePluginIndexed=True, fileIndexedAfterImport=True,
                indexedFileLosingMetaRequiresRebuild=True,
                integrityAndForeignKeys=True, oldPolicyRequiresRebuild=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--scanner", required=True, type=Path)
    args = parser.parse_args()
    module = Path(__file__).resolve().parent.parent
    evidence = module / "Temp~" / "Validation" / "ReferenceRegressions" / uuid.uuid4().hex[:8]
    report = run(args.scanner.resolve(), evidence)
    (evidence / "report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps(dict(report=str(evidence / "report.json"), **report), indent=2))
