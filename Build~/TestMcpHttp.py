"""Bounded local Streamable HTTP adapter test; owns only the synthetic server process."""
import concurrent.futures
import json
import os
from pathlib import Path
import secrets
import queue
import socket
import subprocess
import sys
import threading
import time
import urllib.error
import urllib.request


def main():
    runner, sqlite, output = map(Path, sys.argv[1:4])
    output.mkdir(parents=True, exist_ok=True)
    token = secrets.token_hex(32)
    with socket.socket() as reservation:
        reservation.bind(("127.0.0.1", 0))
        port = reservation.getsockname()[1]
    env = dict(os.environ, RESDB_TOOL_TEST_TOKEN=token, TEMP=str(output / "tmp"), TMP=str(output / "tmp"))
    (output / "tmp").mkdir(exist_ok=True)
    process = subprocess.Popen(["dotnet", str(runner), str(sqlite), str(output), str(port)],
                               stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                               text=True, encoding="utf-8-sig", env=env)
    lines = []
    messages = queue.Queue()
    result = {"result": "FAIL"}
    envelopes = []

    def read_output():
        for line in process.stdout:
            lines.append(line.rstrip())
            messages.put(line.strip())

    threading.Thread(target=read_output, daemon=True).start()
    try:
        deadline = time.monotonic() + 20
        while time.monotonic() < deadline:
            try: line = messages.get(timeout=0.5)
            except queue.Empty:
                if process.poll() is not None: raise RuntimeError(f"server exited {process.returncode}")
                continue
            if line == "READY": break
        else: raise TimeoutError("server readiness timeout")
        opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))

        def send(body, session=None, token_value=token, origin=None, method="POST", expect=None):
            headers = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"}
            if token_value is not None: headers["Authorization"] = "Bearer " + token_value
            if session: headers.update({"Mcp-Session-Id": session, "MCP-Protocol-Version": "2025-11-25"})
            if origin is not None: headers["Origin"] = origin
            request = urllib.request.Request(f"http://127.0.0.1:{port}/mcp", data=json.dumps(body).encode() if body is not None else None,
                                              headers=headers, method=method)
            try:
                with opener.open(request, timeout=8) as response:
                    raw = response.read().decode("utf-8-sig")
                    status = response.status
                    response_session = response.headers.get("Mcp-Session-Id")
            except urllib.error.HTTPError as error:
                raw = error.read().decode("utf-8", errors="replace")
                status = error.code
                response_session = None
            entry = {"request": body, "status": status, "session": response_session, "raw": raw}
            envelopes.append(entry)
            if expect is not None and status != expect: raise AssertionError(entry)
            messages = [json.loads(line[5:].strip()) for line in raw.splitlines() if line.startswith("data:") and line[5:].strip()]
            if raw.lstrip().startswith("{"): messages = [json.loads(raw)]
            if body is not None and isinstance(body, dict) and "id" in body and status == 200:
                matches = [message for message in messages if message.get("id") == body["id"]]
                if len(matches) != 1: raise AssertionError(entry)
                entry["result"] = matches[0].get("result")
                entry["error"] = matches[0].get("error")
                result_value = entry["result"]
                if result_value and "structuredContent" in result_value:
                    assert result_value["structuredContent"] == json.loads(result_value["content"][0]["text"])
                    assert result_value["isError"] == (not result_value["structuredContent"]["ok"])
            return entry

        initialize = {"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {
            "protocolVersion": "2025-11-25", "capabilities": {}, "clientInfo": {"name": "synthetic-http-client", "version": "0.0.0"}}}
        sessions = []
        for _ in range(2):
            entry = send(initialize, expect=200)
            assert entry["result"]["protocolVersion"] == "2025-11-25" and entry["session"]
            sessions.append(entry["session"])
            send({"jsonrpc": "2.0", "method": "notifications/initialized"}, entry["session"], expect=202)
            tools = send({"jsonrpc": "2.0", "id": 2, "method": "tools/list", "params": {}}, entry["session"])
            names = {tool["name"] for tool in tools["result"]["tools"]}
            assert names == {"resdb_status", "resdb_search", "resdb_get_asset", "resdb_get_relations"}, names
            for tool in tools["result"]["tools"]:
                assert tool["annotations"]["readOnlyHint"] and not tool["annotations"]["destructiveHint"]
                assert not tool["inputSchema"]["additionalProperties"] and tool["outputSchema"]
        assert len(set(sessions)) == 2

        def call(session, request_id, name, arguments):
            entry = send({"jsonrpc": "2.0", "id": request_id, "method": "tools/call", "params": {"name": name, "arguments": arguments}}, session)
            assert entry["result"]["structuredContent"]["status"]["can_query"]
            return entry

        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
            entries = list(pool.map(lambda pair: call(pair[0], 3, "resdb_search", {"limit": 1}), zip(sessions, [0, 1])))
        assert len(entries) == 2 and all(entry["result"]["structuredContent"]["total"] == 3 for entry in entries)
        asset = send({"jsonrpc": "2.0", "id": 4, "method": "tools/call", "params": {"name": "resdb_get_asset", "arguments": {"guid": "ABCDEFABCDEFABCDEFABCDEFABCDEFAB"}}}, sessions[0])
        assert asset["result"]["structuredContent"]["assets"][0]["guid"] == "abcdefabcdefabcdefabcdefabcdefab"
        state = call(sessions[0], 8, "resdb_status", {})
        assert state["result"]["structuredContent"]["status"]["index_state"] == "ready"
        relations = call(sessions[1], 8, "resdb_get_relations", {"guid": "abcdefabcdefabcdefabcdefabcdefab", "direction": "dependencies"})
        assert relations["result"]["structuredContent"]["total"] == 2
        assert relations["result"]["structuredContent"]["unresolved_reference_count"] == 1
        unknown = send({"jsonrpc": "2.0", "id": 9, "method": "tools/call", "params": {"name": "unregistered", "arguments": {}}}, sessions[0], expect=200)
        assert unknown["error"]["code"] == -32602
        wrong_type = send({"jsonrpc": "2.0", "id": 10, "method": "tools/call", "params": {"name": "resdb_search", "arguments": {"limit": "1"}}}, sessions[0], expect=200)
        assert wrong_type["error"]["code"] == -32602
        bad_list = send({"jsonrpc": "2.0", "id": 11, "method": "tools/list", "params": {"cursor": "unissued"}}, sessions[1], expect=200)
        assert bad_list["error"]["code"] == -32602
        invalid = send({"jsonrpc": "2.0", "id": 5, "method": "tools/call", "params": {"name": "resdb_search", "arguments": {"limit": 101}}}, sessions[0])
        assert invalid["result"]["isError"] and invalid["result"]["structuredContent"]["error_code"] == "invalid_arguments"
        send(initialize, token_value=None, expect=401)
        send(initialize, origin="https://untrusted.invalid", expect=403)
        duplicate = b'{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":"resdb_status","name":"resdb_search"}}'
        request = urllib.request.Request(f"http://127.0.0.1:{port}/mcp", data=duplicate, headers={"Content-Type": "application/json", "Authorization": "Bearer " + token}, method="POST")
        try:
            with opener.open(request, timeout=8) as response: duplicate_status = response.status
        except urllib.error.HTTPError as error: duplicate_status = error.code
        assert duplicate_status == 400, duplicate_status
        send(None, sessions[0], method="GET", expect=405)
        send({"jsonrpc": "2.0", "id": 7, "method": "ping"}, "unknown-session", expect=404)
        saturation_session = send(initialize, expect=200)["session"]
        send({"jsonrpc": "2.0", "method": "notifications/initialized"}, saturation_session, expect=202)
        with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
            held = [pool.submit(send, {"jsonrpc": "2.0", "id": request_id, "method": "tools/call", "params": {
                "name": "resdb_search", "arguments": {"text": "__scheduler_hold__"}}}, saturation_session) for request_id in range(100, 104)]
            deadline = time.monotonic() + 3
            while not (output / "saturated.txt").exists():
                if time.monotonic() > deadline: raise TimeoutError("saturation was not observed")
                time.sleep(0.01)
            cancel_started = time.monotonic()
            send({"jsonrpc": "2.0", "method": "notifications/cancelled", "params": {"requestId": 100}}, saturation_session, expect=202)
            assert time.monotonic() - cancel_started < 1.5
            for future in held: future.result(timeout=18)
        time.sleep(2.3)  # Fixture short idle lease, independent of production's five-minute default.
        send({"jsonrpc": "2.0", "id": 12, "method": "ping"}, sessions[0], expect=404)
        renewed = send(initialize, expect=200)
        assert renewed["session"] not in sessions
        send({"jsonrpc": "2.0", "method": "notifications/initialized"}, renewed["session"], expect=202)
        result = {"result": "PASS", "protocol": "2025-11-25", "sessions": 2, "tools": 4, "concurrent_calls": 2,
                  "checks": ["initialize", "initialized", "tools/list", "all four tools", "text/structured equivalence", "annotations/schema",
                             "unknown tool", "strict argument types", "unissued tools cursor", "semantic error", "duplicate raw JSON", "401", "403", "405", "404", "cancel control accepted at four-query saturation", "idle SDK session disposal and reinitialize"], "envelopes": len(envelopes)}
    except Exception as error:
        result.update(result="FAIL", error=str(error))
    finally:
        forced = False
        if process.poll() is None:
            try:
                process.stdin.write("stop\n"); process.stdin.flush()
                process.wait(timeout=15)
            except (subprocess.TimeoutExpired, BrokenPipeError):
                forced = True
                process.kill(); process.wait(timeout=5)
        with socket.socket() as check:
            check.settimeout(1)
            port_closed = check.connect_ex(("127.0.0.1", port)) != 0
        result.update(server_exit_code=process.returncode, forced_cleanup=forced, port_closed=port_closed)
        if forced or process.returncode != 0 or not port_closed: result["result"] = "FAIL"
        (output / "server-output.log").write_text("\n".join(lines), encoding="utf-8")
        (output / "http-report.json").write_text(json.dumps(result, indent=2), encoding="utf-8")
        (output / "http-envelopes.json").write_text(json.dumps(envelopes, indent=2), encoding="utf-8")
    print(json.dumps(result, indent=2))
    return 0 if result["result"] == "PASS" else 1


if __name__ == "__main__": raise SystemExit(main())
