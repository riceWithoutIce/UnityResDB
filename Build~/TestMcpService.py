"""Production-source MCP service test in one disposable hidden Unity project under Temp~."""
import argparse
import concurrent.futures
import ctypes
from ctypes import wintypes
import hashlib
import http.client
import json
import os
from pathlib import Path
import shutil
import socket
import sqlite3
import subprocess
import time
import urllib.error
import urllib.request
import uuid
import tarfile
import tomllib


def decrypt(path):
    class Blob(ctypes.Structure):
        _fields_ = [("size", wintypes.DWORD), ("data", ctypes.POINTER(ctypes.c_ubyte))]

    encrypted = path.read_bytes()
    entropy = b"ricewithoutice.resdb.mcp.v1"
    source_data = (ctypes.c_ubyte * len(encrypted)).from_buffer_copy(encrypted)
    entropy_data = (ctypes.c_ubyte * len(entropy)).from_buffer_copy(entropy)
    source = Blob(len(encrypted), source_data)
    extra = Blob(len(entropy), entropy_data)
    result = Blob()
    api = ctypes.WinDLL("crypt32", use_last_error=True).CryptUnprotectData
    api.argtypes = [ctypes.POINTER(Blob), ctypes.c_void_p, ctypes.POINTER(Blob), ctypes.c_void_p, ctypes.c_void_p, wintypes.DWORD, ctypes.POINTER(Blob)]
    api.restype = wintypes.BOOL
    free = ctypes.WinDLL("kernel32").LocalFree
    free.argtypes = [ctypes.c_void_p]
    free.restype = ctypes.c_void_p
    if not api(ctypes.byref(source), None, ctypes.byref(extra), None, None, 1, ctypes.byref(result)):
        raise ctypes.WinError(ctypes.get_last_error())
    try:
        return ctypes.string_at(result.data, result.size).decode("utf-8")
    finally:
        ctypes.memset(result.data, 0, result.size)
        free(result.data)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unity", type=Path, required=True)
    parser.add_argument("--sdk-directory", type=Path, help="Legacy isolated SDK directory; integrated sources use shipped DLLs")
    parser.add_argument("--scanner-directory", type=Path)
    parser.add_argument("--package", type=Path, help="Install this complete candidate tgz into a new isolated project and build its first index")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    root = Path(__file__).resolve().parent.parent
    output = args.output or root / "Temp~/McpServiceUnity" / (time.strftime("%Y%m%d-%H%M%S") + "-" + uuid.uuid4().hex[:8])
    output = output.resolve()
    assert output.is_relative_to((root / "Temp~").resolve()) and not output.exists(), "Choose a new directory under repository Temp~"
    if args.sdk_directory: assert args.sdk_directory.resolve().is_relative_to((root / "Temp~").resolve())
    if args.scanner_directory: assert args.scanner_directory.resolve().is_relative_to((root / "Temp~").resolve())
    project = output / "project"
    editor = project / ("Assets/Editor" if args.package else "Assets/ResDb/Editor")
    editor.mkdir(parents=True)
    shutil.copyfile(root / "Build~/McpServiceUnityTests.cs", editor / "McpServiceUnityTests.cs")
    (editor / "ResDbPackageSample.cs").write_text("namespace RiceWithoutIce.ResDb { public sealed class ResDbPackageSample : UnityEngine.ScriptableObject { public UnityEngine.Object target; } }\n", encoding="utf-8")
    dependencies = []
    sdk = args.sdk_directory or root / "Editor/Plugins/Mcp"
    if not args.package:
        assert args.scanner_directory is not None, "Source tests require a complete scanner directory"
        shutil.copytree(root / "Editor", editor, dirs_exist_ok=True)
        shutil.copyfile(root / "Editor.meta", editor.parent / "Editor.meta")
        shutil.copyfile(root / "package.json", editor.parent / "package.json")
        shutil.copytree(args.scanner_directory, editor.parent / "Temp~/ScannerRuntime")
    for source in sdk.glob("*.dll"):
        dependencies.append({"file": source.name, "sha256": hashlib.sha256(source.read_bytes()).hexdigest()})
    assert any(item["file"] == "ModelContextProtocol.Core.dll" for item in dependencies)
    if not args.package and not (editor / "Plugins/Mcp").exists():
        assert args.sdk_directory, "Supply SDK dependencies for legacy source fixtures"
        plugin = project / "Assets/Plugins/McpFixture"; plugin.mkdir(parents=True)
        for source in sdk.glob("*.dll"): shutil.copyfile(source, plugin / source.name)
        asm = json.loads((editor / "RiceWithoutIce.ResDb.Editor.asmdef").read_text(encoding="utf-8"))
        asm["precompiledReferences"] = sorted(item["file"] for item in dependencies)
        (editor / "RiceWithoutIce.ResDb.Editor.asmdef").write_text(json.dumps(asm, indent=2), encoding="utf-8")
    (project / "Packages").mkdir()
    manifest = {"dependencies": {}}
    if args.package:
        archive = args.package.resolve()
        assert archive.is_relative_to((root / "Temp~").resolve()) and archive.is_file()
        with tarfile.open(archive, "r:gz") as packed:
            info = json.load(packed.extractfile("package/package.json"))
        manifest["dependencies"][info["name"]] = "file:" + archive.as_posix()
    (project / "Packages/manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    (project / "ProjectSettings").mkdir()
    (project / "ProjectSettings/ProjectVersion.txt").write_text("m_EditorVersion: 2022.3.62f3\n", encoding="utf-8")
    config = project / ".codex/config.toml"
    config.parent.mkdir()
    unrelated_config = '# Synthetic project configuration\n[mcp_servers.synthetic_other]\nurl = "http://127.0.0.1:1/mcp"\nenabled = false\n'
    config.write_text(unrelated_config, encoding="utf-8")
    user_config = Path.home() / ".codex/config.toml"
    user_config_before = hashlib.sha256(user_config.read_bytes()).hexdigest() if user_config.exists() else None
    index = project / "Library/ricewithoutice/ResDB/Index"
    index.mkdir(parents=True)
    db = sqlite3.connect(index / "resdb.sqlite")
    a, b = "abcdefabcdefabcdefabcdefabcdefab", "22222222222222222222222222222222"
    db.executescript("""
        CREATE TABLE assets(guid TEXT PRIMARY KEY,path TEXT UNIQUE,name TEXT,type TEXT,in_scope INTEGER);
        CREATE TABLE dependencies(source_guid TEXT,target_guid TEXT,PRIMARY KEY(source_guid,target_guid));
        CREATE TABLE unresolved_dependencies(source_guid TEXT,target_guid TEXT,PRIMARY KEY(source_guid,target_guid));
        CREATE TABLE index_info(id INTEGER PRIMARY KEY,schema_version INTEGER,scope TEXT,updated_utc TEXT);
        INSERT INTO index_info VALUES(1,2,'Assets','2026-11-30T00:00:00.0000000Z');
        CREATE TABLE scan_policy(id INTEGER PRIMARY KEY,version INTEGER); INSERT INTO scan_policy VALUES(1,2);
    """)
    db.executemany("INSERT INTO assets VALUES(?,?,?,?,1)", [(a, "Assets/Source.mat", "Source", "mat"), (b, "Assets/Target.prefab", "Target", "prefab")])
    db.execute("INSERT INTO dependencies VALUES(?,?)", (a, b))
    db.commit()
    db.close()
    if args.package: (index / "resdb.sqlite").unlink()  # Fresh isolated engineering data; no published index exists at startup.
    before_hash = None if args.package else hashlib.sha256((index / "resdb.sqlite").read_bytes()).hexdigest()
    with socket.socket() as reservation:
        reservation.bind(("127.0.0.1", 0))
        port = reservation.getsockname()[1]
    env = dict(os.environ, RESDB_SERVICE_TEST_EVIDENCE=str(output), RESDB_SERVICE_TEST_PORT=str(port), TEMP=str(output), TMP=str(output))
    gi_cache = output / "GiCache"
    gi_cache.mkdir()
    if args.package: env["RESDB_SERVICE_FRESH"] = "1"
    process = subprocess.Popen([str(args.unity), "-batchmode", "-nographics", "-projectPath", str(project), "-logFile", str(output / "unity-editor.log"),
                                "-giCustomCacheLocation", str(gi_cache), "-executeMethod", "RiceWithoutIce.ResDb.McpServiceUnityTests.Entry"], env=env,
                               creationflags=subprocess.CREATE_NO_WINDOW, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    envelopes, checks = [], []
    report = {"result": "FAIL", "scope": ("complete candidate tarball installed in fresh disposable Unity project; first index from synthetic Unity assets; not manual UI or actual AI client" if args.package else "production service sources in disposable Unity project; synthetic index; not installed package or actual AI client"),
              "pid": process.pid, "dependency_hashes": dependencies, "gi_cache_directory": str(gi_cache)}
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
    data = project / "Library/ricewithoutice/ResDB/Mcp"
    token = None

    def helper_token():
        command = tomllib.loads(config.read_text(encoding="utf-8"))["mcp_servers"]["resdb"]["http_headers_helper"]
        # Match Codex's Windows cmd shell with a sanitized environment, from a different working directory.
        core_vars = {"PATH", "PATHEXT", "SHELL", "COMSPEC", "SYSTEMROOT", "WINDIR", "SYSTEMDRIVE", "USERNAME", "USERDOMAIN", "USERPROFILE",
                     "HOMEDRIVE", "HOMEPATH", "PROGRAMFILES", "PROGRAMFILES(X86)", "PROGRAMW6432", "PROGRAMDATA", "LOCALAPPDATA", "APPDATA",
                     "TEMP", "TMP", "TMPDIR", "POWERSHELL", "PWSH"}
        helper_env = {key: value for key, value in env.items() if key.upper() in core_vars}
        shell = os.environ.get("COMSPEC", str(Path(os.environ["SystemRoot"]) / "System32/cmd.exe"))
        # Codex's raw_arg wraps the command once; Python list2cmdline would add incompatible backslashes.
        result = subprocess.run('"' + shell + '" /Q /D /C "' + command + '"', cwd=output, env=helper_env,
                                stdin=subprocess.DEVNULL, capture_output=True, timeout=10, creationflags=subprocess.CREATE_NO_WINDOW)
        assert result.returncode == 0 and not result.stderr, "Project credential helper failed"
        value = json.loads(result.stdout)["Authorization"]
        assert value.startswith("Bearer ")
        return value[7:]

    def wait(path, timeout=100, owner=None, evidence=output):
        owner = process if owner is None else owner
        deadline = time.monotonic() + timeout
        while time.monotonic() < deadline:
            if (evidence / "failure.txt").exists():
                raise RuntimeError((evidence / "failure.txt").read_text(encoding="utf-8"))
            if path.exists():
                try:
                    if path.stat().st_size == 0: time.sleep(0.05); continue
                    if path.suffix == ".json": json.loads(path.read_text(encoding="utf-8"))
                    return path
                except (OSError, json.JSONDecodeError):
                    # Unity's fixture evidence writes are small but not atomic. Wait for a complete record.
                    time.sleep(0.05)
                    continue
            if owner.poll() is not None: raise RuntimeError(f"Owned Editor exited {owner.returncode}")
            time.sleep(0.1)
        raise TimeoutError(path.name)

    def control(action, evidence=output):
        temporary = evidence / "control.tmp"
        temporary.write_text(action, encoding="utf-8")
        temporary.replace(evidence / "control.txt")

    def send(body, session=None, credential=None, expected=200, method="POST", origin=None, target_port=None):
        headers = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream", "Authorization": "Bearer " + (credential or token)}
        if session: headers.update({"Mcp-Session-Id": session, "MCP-Protocol-Version": "2025-11-25"})
        if origin: headers["Origin"] = origin
        request = urllib.request.Request(f"http://127.0.0.1:{target_port or port}/mcp", data=json.dumps(body).encode() if body is not None else None, headers=headers, method=method)
        try:
            with opener.open(request, timeout=18) as response:
                status, raw, new_session = response.status, response.read().decode("utf-8"), response.headers.get("Mcp-Session-Id")
        except urllib.error.HTTPError as error:
            status, raw, new_session = error.code, error.read().decode("utf-8", errors="replace"), None
        entry = {"request": body, "status": status, "raw": raw, "new_session": new_session}
        envelopes.append(entry)
        assert status == expected, entry
        messages = [json.loads(line[5:].strip()) for line in raw.splitlines() if line.startswith("data:") and line[5:].strip()]
        if raw.lstrip().startswith("{"): messages = [json.loads(raw)]
        if body and "id" in body and status == 200:
            matching = [m for m in messages if m.get("id") == body["id"]]
            assert len(matching) == 1, entry
            entry["message"] = matching[0]
            if "result" in matching[0] and "structuredContent" in matching[0]["result"]:
                result = matching[0]["result"]
                assert result["structuredContent"] == json.loads(result["content"][0]["text"])
        return entry

    initialize = {"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-11-25", "capabilities": {}, "clientInfo": {"name": "service-test", "version": "0.0.0"}}}

    def connect(**route):
        entry = send(initialize, **route)
        assert entry["message"]["result"]["protocolVersion"] == "2025-11-25"
        session = entry["new_session"]
        send({"jsonrpc": "2.0", "method": "notifications/initialized"}, session, expected=202, **route)
        catalog = send({"jsonrpc": "2.0", "id": 2, "method": "tools/list", "params": {}}, session, **route)
        assert len(catalog["message"]["result"]["tools"]) == 4
        return session

    def query(session, guid):
        entry = send({"jsonrpc": "2.0", "id": 3, "method": "tools/call", "params": {"name": "resdb_get_asset", "arguments": {"guid": guid}}}, session)
        result = entry["message"]["result"]["structuredContent"]
        assert result["ok"] and result["assets"][0]["guid"] == guid, result
        assert result["status"]["service_instance_id"] == json.loads((data / "endpoint.json").read_text())["service_instance_id"]

    def check_second_project():
        evidence = output / "second-editor"
        evidence.mkdir()
        second_project = evidence / "project"
        for name in ("Assets", "Packages", "ProjectSettings"):
            shutil.copytree(project / name, second_project / name)
        second_config = second_project / ".codex/config.toml"
        second_config.parent.mkdir()
        second_config.write_text(unrelated_config, encoding="utf-8")
        second_data = second_project / data.relative_to(project)
        second_env = dict(env, RESDB_SERVICE_TEST_EVIDENCE=str(evidence), RESDB_SERVICE_MULTI_PROJECT="1")
        second_env.pop("RESDB_SERVICE_FRESH", None)

        def launch(log):
            return subprocess.Popen([str(args.unity), "-batchmode", "-nographics", "-projectPath", str(second_project),
                                     "-logFile", str(evidence / log), "-giCustomCacheLocation", str(gi_cache),
                                     "-executeMethod", "RiceWithoutIce.ResDb.McpServiceUnityTests.Entry"], env=second_env,
                                    creationflags=subprocess.CREATE_NO_WINDOW, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

        other = launch("unity.log")

        def run(action, receipt):
            receipt = evidence / receipt
            receipt.unlink(missing_ok=True)
            control(action, evidence)
            return wait(receipt, 30, other, evidence).read_text(encoding="utf-8")

        def verify_addresses():
            discovery = json.loads((second_data / "endpoint.json").read_text())
            selected = int((second_data / "port.txt").read_text())
            url = tomllib.loads(second_config.read_text(encoding="utf-8-sig"))["mcp_servers"]["resdb"]["url"]
            assert selected != port and url == discovery["endpoint"] == f"http://127.0.0.1:{selected}/mcp"
            return selected, discovery["project_id"]

        def status(session, **route):
            reply = send({"jsonrpc": "2.0", "id": 23, "method": "tools/call",
                          "params": {"name": "resdb_status", "arguments": {}}}, session, **route)
            return reply["message"]["result"]["structuredContent"]["status"]["project_id"]

        try:
            wait(evidence / "editor-ready.txt", owner=other, evidence=evidence)
            first_session = connect()
            first_id = status(first_session)
            proposed = int(run("configure-auto", "configured-auto.txt"))
            assert proposed != port and not (second_data / "endpoint.json").exists()
            assert not (second_data / "autostart.txt").exists()
            # Recreate the same candidate in both projects to make the config/start race deterministic.
            run(f"set-test-port:{port}", "test-port.txt")
            credential_file = second_data / "credential.bin"
            encrypted = credential_file.read_bytes()
            original = second_config.read_bytes()
            discovery_path = second_data / "endpoint.json"
            discovery_path.mkdir()
            failure = run("start-configured", "port-action.txt")
            assert "project port change" in failure, failure
            discovery_path.rmdir()
            assert second_config.read_bytes() == original and int((second_data / "port.txt").read_text()) == port
            assert not (second_data / "port-change.txt").exists() and (second_data / "port.pending").exists()
            assert not (second_data / "autostart.txt").exists() and credential_file.read_bytes() == encrypted
            checks.append("first_port_change_failure_restores_config_and_pending_state")

            started = run("start-configured", "port-action.txt")
            assert started.startswith("http://127.0.0.1:"), started
            second_port, second_id = verify_addresses()
            assert first_id != second_id
            second_token = decrypt(credential_file)
            second_route = {"target_port": second_port, "credential": second_token}
            assert status(connect(**second_route), **second_route) == second_id
            assert (second_data / "autostart.txt").read_text() == "1" and not (second_data / "port.pending").exists()
            checks.append("two_editors_first_start_avoids_candidate_collision_and_routes_by_project")

            run("stop", "stopped.txt")
            run(f"set-test-port:{port}", "test-port.txt")
            original = second_config.read_bytes()
            conflict = run("start-configured", "port-action.txt")
            assert conflict.startswith("conflict:"), conflict
            assert not discovery_path.exists() and second_config.read_bytes() == original
            changed = run("change-port", "port-action.txt")
            assert changed.startswith("http://127.0.0.1:"), changed
            fixed_port, fixed_id = verify_addresses()
            assert fixed_id == second_id and credential_file.read_bytes() == encrypted
            assert (second_data / "autostart.txt").read_text() == "1"
            assert tomllib.loads(second_config.read_text())["mcp_servers"]["synthetic_other"] == {"url": "http://127.0.0.1:1/mcp", "enabled": False}
            control("quit", evidence)
            assert other.wait(timeout=30) == 0 and not discovery_path.exists()
            with socket.socket() as check:
                assert check.connect_ex(("127.0.0.1", fixed_port)) != 0
            assert status(first_session) == first_id
            # Simulate an interrupted two-file update with the new URL already committed.
            (second_data / "port-change.txt").write_text(f"{port} {fixed_port}")
            (second_data / "port.txt").write_text(str(port))
            second_env["RESDB_SERVICE_REOPEN"] = "1"
            other = launch("unity-reopened.log")
            reopened = wait(evidence / "reopened.txt", owner=other, evidence=evidence)
            assert int(reopened.read_text()) == fixed_port and verify_addresses() == (fixed_port, second_id)
            assert not (second_data / "port-change.txt").exists()
            fixed_route = {"target_port": fixed_port, "credential": second_token}
            assert status(connect(**fixed_route), **fixed_route) == second_id
            control("quit", evidence)
            assert other.wait(timeout=30) == 0 and status(first_session) == first_id
            checks.append("fixed_collision_repair_keeps_identity_and_reopens_on_new_port")
            checks.append("closing_second_editor_frees_its_port_and_first_editor_remains_online")
        finally:
            if other.poll() is None:
                control("quit", evidence)
                try: other.wait(timeout=15)
                except subprocess.TimeoutExpired:
                    other.terminate()
                    other.wait(timeout=10)

    try:
        ready = json.loads(wait(output / "ready-1.json").read_text())
        assert ready["pointer_size"] == 8 and ready["unity_version"] == "2022.3.62f3"
        discovery = json.loads(wait(data / "endpoint.json").read_text())
        token = decrypt(data / "credential.bin")
        assert len(token) == 64 and token.encode() not in (data / "credential.bin").read_bytes()
        wait(output / "config-checked.txt"); wait(output / "tabs-checked.txt")
        config_before = config.read_bytes()
        assert config.read_text().startswith(unrelated_config) and helper_token() == token
        assert token.encode() not in config_before and token.encode() not in (data / "codex-headers.ps1").read_bytes()
        checks += ["project_initialization_idempotence_preservation_and_conflict_rejection", "short_lived_dpapi_header_helper_from_other_cwd", "tab_switch_preserves_search_selection_and_window_close_keeps_service"]
        checks.append("startup_and_dpapi_current_user_credential")
        sessions = [connect(), connect()]
        if args.package:
            missing = send({"jsonrpc": "2.0", "id": 13, "method": "tools/call", "params": {"name": "resdb_status", "arguments": {}}}, sessions[0])
            assert missing["message"]["result"]["structuredContent"]["status"]["index_state"] == "index_missing"
            control("build"); wait(output / "built.txt", 100)
            samples = json.loads((output / "samples.json").read_text()); a, b = samples["source"], samples["target"]
            active = (index / "active-index.txt").read_text().strip(); index_file = index / active
            before_hash = hashlib.sha256(index_file.read_bytes()).hexdigest()
            checks.append("clean_tarball_install_missing_index_then_first_scanner_build")
            report["package"] = info["name"] + "@" + info["version"]
            report["archive_sha256"] = hashlib.sha256(archive.read_bytes()).hexdigest()
        else: index_file = index / "resdb.sqlite"
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
            list(pool.map(lambda pair: query(*pair), zip(sessions, [a, b])))
        checks.append("real_editor_thread_capture_and_concurrent_worker_queries")
        relation = send({"jsonrpc": "2.0", "id": 14, "method": "tools/call", "params": {"name": "resdb_get_relations", "arguments": {"guid": a, "direction": "dependencies"}}}, sessions[0])
        assert any(item["guid"] == b for item in relation["message"]["result"]["structuredContent"]["assets"])
        checks.append("first_index_direct_reference_query")
        send(initialize, credential="invalid", expected=401)
        send(initialize, origin="https://untrusted.invalid", expected=403)
        send(None, sessions[0], expected=405, method="GET")
        # Announce an oversized body without transmitting it: Windows HttpListener may reset an unread oversized upload.
        large = http.client.HTTPConnection("127.0.0.1", port, timeout=5)
        try:
            large.putrequest("POST", "/mcp")
            large.putheader("Authorization", "Bearer " + token)
            large.putheader("Content-Type", "application/json")
            large.putheader("Content-Length", "33000")
            large.endheaders()
            assert large.getresponse().status == 413
        finally:
            large.close()
        checks.append("access_control_and_body_limit")
        send(None, sessions[0], expected=204, method="DELETE")
        send({"jsonrpc": "2.0", "id": 4, "method": "ping"}, sessions[0], expected=404)
        query(sessions[1], a)
        checks.append("delete_closes_only_its_session")
        old_token = token
        control("reload")
        reloaded = json.loads(wait(output / "ready-2.json").read_text())
        token = decrypt(data / "credential.bin")
        assert reloaded["instance"] != ready["instance"] and token == old_token and config.read_bytes() == config_before
        after = json.loads((data / "endpoint.json").read_text())
        assert after["project_id"] == discovery["project_id"] and after["endpoint"] == discovery["endpoint"]
        send({"jsonrpc": "2.0", "id": 4, "method": "ping"}, sessions[1], expected=404)
        query(connect(), b)
        checks.append("domain_reload_restores_endpoint_keeps_credential_config_and_changes_instance")
        control("stop"); wait(output / "stopped.txt", 20)
        assert not (data / "endpoint.json").exists() and decrypt(data / "credential.bin") == old_token
        with socket.socket() as check:
            check.settimeout(1)
            assert check.connect_ex(("127.0.0.1", port)) != 0
        checks.append("explicit_stop_drains_and_cleans_discovery")
        control("reload"); wait(output / "stopped-reload.txt", 100)
        assert not (data / "endpoint.json").exists() and config.read_bytes() == config_before
        checks.append("explicit_stop_remains_stopped_after_assembly_reload")
        with socket.socket() as occupied:
            occupied.bind(("127.0.0.1", port)); occupied.listen(1)
            control("conflict:" + str(occupied.getsockname()[1])); wait(output / "conflict.txt", 20)
        checks.append("port_conflict_fails_without_selecting_other_project")
        encrypted_credential = (data / "credential.bin").read_bytes()
        (data / "credential.bin").write_bytes(b"invalid encrypted credential")
        (output / "conflict.txt").unlink()
        control("conflict:" + str(port)); wait(output / "conflict.txt", 20)
        assert (data / "credential.bin").read_bytes() == b"invalid encrypted credential"
        (data / "credential.bin").write_bytes(encrypted_credential)
        checks.append("corrupt_credential_fails_without_implicit_rotation")
        # Failed start cleanup may still be asynchronous; no retry loop, wait for a subsequent Editor update.
        time.sleep(0.5)
        control("restart"); wait(output / "restarted.txt", 20)
        token = decrypt(data / "credential.bin")
        assert token == old_token and helper_token() == token and config.read_bytes() == config_before
        query(connect(), a)
        checks.append("explicit_restart_keeps_configuration_and_credential")
        # Explicit reset revokes the old credential and only removes this product's managed block.
        (output / "stopped.txt").unlink()
        control("stop"); wait(output / "stopped.txt", 20)
        (data / "port.txt").write_text("invalid")
        control("reset"); wait(output / "reset.txt", 20)
        assert not (data / "credential.bin").exists() and not (data / "codex-headers.ps1").exists()
        assert not (data / "autostart.txt").exists()
        assert int((data / "port.txt").read_text()) == port
        assert config.read_text().strip() == unrelated_config.strip()
        control("initialize"); wait(output / "initialized.txt", 20)
        assert not (data / "endpoint.json").exists()
        assert not (data / "autostart.txt").exists()
        token = helper_token()
        assert token != old_token
        (output / "restarted.txt").unlink()
        control("restart"); wait(output / "restarted.txt", 20)
        previous_instance = (output / "restarted.txt").read_text()
        assert (data / "autostart.txt").read_text() == "1"
        send(initialize, credential=old_token, expected=401)
        query(connect(), a)
        checks.append("explicit_reset_revokes_old_credential_preserves_other_config_and_index")
        check_second_project()
        control("quit"); process.wait(timeout=30)
        assert process.returncode == 0
        assert not (data / "endpoint.json").exists() and helper_token() == token
        assert hashlib.sha256(index_file.read_bytes()).hexdigest() == before_hash
        checks.append("normal_editor_exit_cleans_discovery_preserves_index")
        # A new Editor process must restore the project-level automatic startup marker.
        env["RESDB_SERVICE_REOPEN"] = "1"
        env.pop("RESDB_SERVICE_FRESH", None)
        process = subprocess.Popen([str(args.unity), "-batchmode", "-nographics", "-projectPath", str(project), "-logFile", str(output / "unity-reopened.log"),
                                    "-giCustomCacheLocation", str(gi_cache), "-executeMethod", "RiceWithoutIce.ResDb.McpServiceUnityTests.Entry"], env=env,
                                   creationflags=subprocess.CREATE_NO_WINDOW, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        wait(output / "reopened.txt", 100)
        assert int((output / "reopened.txt").read_text()) == port
        assert json.loads((data / "endpoint.json").read_text())["service_instance_id"] != previous_instance
        query(connect(), b)
        assert helper_token() == token
        checks.append("new_editor_honors_project_automatic_start_and_persists_port_credential")

        control("disable-autostart"); wait(output / "autostart-disabled.txt", 20)
        (output / "stopped.txt").unlink()
        control("stop"); wait(output / "stopped.txt", 20)
        (output / "restarted.txt").unlink()
        control("restart"); wait(output / "restarted.txt", 20)
        assert (data / "autostart.txt").read_text() == "0"
        control("quit"); process.wait(timeout=30)
        assert process.returncode == 0 and hashlib.sha256(index_file.read_bytes()).hexdigest() == before_hash

        env["RESDB_SERVICE_REOPEN"] = "0"
        (output / "reopened.txt").unlink()
        process = subprocess.Popen([str(args.unity), "-batchmode", "-nographics", "-projectPath", str(project), "-logFile", str(output / "unity-autostart-disabled.log"),
                                    "-giCustomCacheLocation", str(gi_cache), "-executeMethod", "RiceWithoutIce.ResDb.McpServiceUnityTests.Entry"], env=env,
                                   creationflags=subprocess.CREATE_NO_WINDOW, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        wait(output / "reopened.txt", 100)
        assert not (data / "endpoint.json").exists()
        control("quit"); process.wait(timeout=30)
        assert process.returncode == 0
        checks.append("manual_start_respects_disabled_automatic_start_on_next_editor_process")
        user_config_after = hashlib.sha256(user_config.read_bytes()).hexdigest() if user_config.exists() else None
        assert user_config_before == user_config_after
        checks.append("user_codex_configuration_hash_unchanged")
        report["result"] = "PASS"
    except Exception as error:
        report["error"] = str(error)
    finally:
        forced = False
        if process.poll() is None:
            control("quit")
            try: process.wait(timeout=15)
            except subprocess.TimeoutExpired:
                forced = True; process.terminate(); process.wait(timeout=10)
        with socket.socket() as check:
            check.settimeout(1)
            report["port_closed"] = check.connect_ex(("127.0.0.1", port)) != 0
        report.update(checks=checks, http_envelopes=len(envelopes), editor_exit_code=process.returncode, forced_cleanup=forced)
        if forced or process.returncode != 0 or not report["port_closed"]: report["result"] = "FAIL"
        # Never retain decrypted tokens, including through raw HTTP requests or report fields.
        (output / "envelopes.json").write_text(json.dumps(envelopes, indent=2), encoding="utf-8")
        (output / "report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
        (output / "source-hashes.json").write_text(json.dumps({str(p.relative_to(root)): hashlib.sha256(p.read_bytes()).hexdigest() for p in (root / "Editor").rglob("*.cs")}, indent=2), encoding="utf-8")
    print(json.dumps({key: value for key, value in report.items() if key != "dependency_hashes"}, indent=2))
    print(output)
    return 0 if report["result"] == "PASS" else 1


if __name__ == "__main__":
    raise SystemExit(main())
