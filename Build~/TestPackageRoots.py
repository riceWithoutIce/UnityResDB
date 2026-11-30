"""Package-source regression fixtures. All files stay under the module Temp~ directory."""
import argparse
from contextlib import closing
import hashlib
import json
import os
from pathlib import Path
import sqlite3
import subprocess
import uuid


def verify(scanner, root):
    module = Path(__file__).resolve().parent.parent
    project = root / "project"
    packages = project / "Packages"
    cache = project / "Library/PackageCache"
    source_guid, target_guid = "1" * 32, "2" * 32

    def write(path, text):
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding="utf-8")

    def package(path, name, version="1.0.0"):
        write(path / "package.json", json.dumps(dict(name=name, version=version)))

    def asset(path, guid, refs=()):
        write(path, "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n" +
              "".join(f"  ref{i}: {{fileID: 2100000, guid: {ref}, type: 2}}\n" for i, ref in enumerate(refs)))
        write(Path(str(path) + ".meta"), f"fileFormatVersion: 2\nguid: {guid}\n")

    active = cache / "com.example.tar@active-hash"
    stale = cache / "com.example.tar@stale-hash"
    package(active, "com.example.tar")
    package(stale, "com.example.tar", "0.9.0")
    asset(active / "Active.mat", target_guid)
    asset(stale / "Stale.mat", target_guid)
    asset(project / "Assets/Source.mat", source_guid, [target_guid])
    # Even malformed excluded metadata must not be read or produce a package-source diagnostic.
    write(packages / "com.ricewithoutice.resdb/package.json", "{invalid excluded metadata")
    lock = {"com.example.tar": dict(source="local-tarball", version="file:archive-not-required-after-install.tgz", dependencies={}),
            "com.ricewithoutice.resdb": dict(source="local-tarball", version="file:missing-tool.tgz", dependencies={})}
    write(packages / "packages-lock.json", json.dumps(dict(dependencies=lock)))
    registered = [dict(name="com.example.tar", resolvedPath=str(active))]

    def scan(name, snapshot, baseline=None, expected="Completed"):
        session = project / "LocalData/Sessions" / name
        session.mkdir(parents=True)
        request = dict(projectRoot=str(project), scope="Assets", sessionDirectory=str(session), includePackages=True,
                       sqliteLibraryPath=str(module / "Editor/Plugins/Windows/x64/ricewithoutice_resdb_sqlite3_3540100.dll"),
                       mode="Incremental" if baseline else "Full", pathConfigurationVersion=1,
                       metaCacheDirectory=str(project / "LocalData/Cache"), excludedPaths=["Packages/com.ricewithoutice.resdb"])
        if snapshot is not None:
            request["registeredPackages"] = snapshot
        if baseline:
            request.update(baselinePath=baseline, changedPaths=["Assets/Source.mat"], movedPaths=[], deletedPaths=[])
        write(session / "request.json", json.dumps(request))
        proc = subprocess.run([str(scanner), "--request", str(session / "request.json")], cwd=session,
                              env=dict(os.environ, TEMP=str(session), TMP=str(session)), capture_output=True, text=True, timeout=60)
        write(session / "stdout.log", proc.stdout)
        write(session / "stderr.log", proc.stderr)
        result = json.loads((session / "result.json").read_text(encoding="utf-8-sig"))
        assert result["Status"] == expected, result
        if expected == "Completed":
            assert proc.returncode == 0, proc.stderr
        log = (session / "diagnostics.log").read_text(encoding="utf-8-sig")
        return result, log

    def rows(path):
        with closing(sqlite3.connect(Path(path).as_uri() + "?mode=ro", uri=True)) as db:
            assert db.execute("pragma integrity_check").fetchall() == [("ok",)]
            assert db.execute("pragma foreign_key_check").fetchall() == []
            return {t: db.execute(f"select * from {t} order by 1,2").fetchall()
                    for t in ["assets", "dependencies", "unresolved_dependencies", "scan_policy"]}

    full, log = scan("tarball-full", registered)
    assert "PACKAGE_SOURCE_UNAVAILABLE" not in log and "GUID_CONFLICT" not in log, log
    assert "Packages/com.ricewithoutice.resdb" not in log
    data = rows(full["SqlitePath"])
    target = next(row for row in data["assets"] if row[0] == target_guid)
    assert target[1] == "Packages/com.example.tar/Active.mat" and target[4:] == (0, 1), target
    assert len(data["dependencies"]) == 1 and not data["unresolved_dependencies"]
    baseline_hash = hashlib.sha256(Path(full["SqlitePath"]).read_bytes()).hexdigest()
    updated, _ = scan("tarball-incremental", registered, full["SqlitePath"])
    rebuilt, _ = scan("tarball-rebuilt", registered)
    assert rows(updated["SqlitePath"]) == rows(rebuilt["SqlitePath"])
    assert hashlib.sha256(Path(full["SqlitePath"]).read_bytes()).hexdigest() == baseline_hash

    for name, snapshot, error in [
        ("no-snapshot", None, "PACKAGE_SOURCE_UNAVAILABLE"),
        ("missing-root", [dict(name="com.example.tar", resolvedPath=str(cache / "missing"))], "PACKAGE_SOURCE_UNAVAILABLE"),
        ("relative-root", [dict(name="com.example.tar", resolvedPath="relative")], "PACKAGE_SOURCE_UNAVAILABLE"),
        ("duplicate-root", registered + registered, "PACKAGE_NAME_CONFLICT"),
    ]:
        result, diag = scan(name, snapshot)
        assert error in diag and "Packages/com.ricewithoutice.resdb" not in diag, diag
        assert not rows(result["SqlitePath"])["dependencies"]
    mismatched = cache / "com.example.other@hash"
    package(mismatched, "com.example.other")
    result, diag = scan("mismatched-name", [dict(name="com.example.tar", resolvedPath=str(mismatched))])
    assert "PACKAGE_SOURCE_UNAVAILABLE" in diag and "does not match" in diag
    assert not rows(result["SqlitePath"])["dependencies"]

    # Duplicate/missing locations for the excluded tool must also be filtered before diagnostics.
    _, diag = scan("excluded-snapshot", registered + [dict(name="com.ricewithoutice.resdb", resolvedPath="invalid")] * 2)
    assert "PACKAGE_SOURCE_UNAVAILABLE" not in diag and "PACKAGE_NAME_CONFLICT" not in diag

    # Requests with no snapshot keep the existing embedded/local/registry/git resolution behavior.
    legacy = {}
    refs = []
    for index, kind in enumerate(["embedded", "local", "registry", "git"], 3):
        name = "com.example." + kind
        guid = str(index) * 32
        refs.append(guid)
        if kind == "embedded":
            directory = packages / name
            legacy[name] = dict(source="embedded", version="1.0.0", dependencies={})
        elif kind == "local":
            directory = project / "LocalPackages" / name
            legacy[name] = dict(source="local", version="file:../LocalPackages/" + name, dependencies={})
        elif kind == "registry":
            directory = cache / (name + "@1.0.0")
            legacy[name] = dict(source="registry", version="1.0.0", dependencies={})
        else:
            directory = cache / (name + "@1234567890")
            legacy[name] = dict(source="git", version="https://example.invalid/package.git", hash="1234567890abcdef", dependencies={})
        package(directory, name)
        asset(directory / "Target.mat", guid)
    write(packages / "packages-lock.json", json.dumps(dict(dependencies=legacy)))
    asset(project / "Assets/Source.mat", source_guid, refs)
    result, diag = scan("legacy-sources", None)
    assert "PACKAGE_SOURCE_UNAVAILABLE" not in diag, diag
    assert len(rows(result["SqlitePath"])["dependencies"]) == 4
    return dict(passed=True, localTarballReadOnlyDependency=True, activePathOverridesStaleCache=True,
                excludedPackageSilent=True, fullIncrementalRowParity=True, baselineUnchanged=True,
                unavailableAndAmbiguousReported=True, wrongPackageRejected=True, legacySourcesPreserved=True,
                integrityAndForeignKeys=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--scanner", type=Path, required=True)
    args = parser.parse_args()
    module = Path(__file__).resolve().parent.parent
    evidence = module / "Temp~/Validation/PackageRoots" / uuid.uuid4().hex[:8]
    report = verify(args.scanner.resolve(), evidence)
    (evidence / "report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps(dict(report=str(evidence / "report.json"), **report), indent=2))
