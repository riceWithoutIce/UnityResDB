"""Deterministic production-HTTP integration fixture; cannot target an installed service."""
import concurrent.futures
import hashlib
import json
import os
from pathlib import Path
import queue
import secrets
import shutil
import socket
import subprocess
import sys
import threading
import time
import urllib.error
import urllib.request


def main():
    runner, sqlite, output = (Path(x).resolve() for x in sys.argv[1:4])
    root = Path(__file__).resolve().parent.parent
    if not output.is_relative_to(root / "Temp~") or output.exists():
        raise ValueError("Choose a new output directory under repository Temp~.")
    output.mkdir(parents=True)
    (output / "tmp").mkdir()
    shutil.copyfile(output.parent / "fixture.sqlite", output / "fixture.sqlite")
    protected_hash = hashlib.sha256((output / "fixture.sqlite").read_bytes()).hexdigest()
    inputs = ("Editor/ResDbMcpHttpServer.cs", "Editor/ResDbRequestScheduler.cs", "Editor/ResDbMcpTools.cs",
              "Editor/ResDbReadOnlyQuery.cs", "Editor/ResDbModels.cs", "Editor/ResDbAssetPolicy.cs",
              "Editor/Storage/ResDbStore.cs", "Editor/Storage/ResDbNativeSqliteConnection.cs",
              "Build~/McpToolsTests.cs", "Build~/McpConcurrencyFixture.cs", "Build~/TestMcpConcurrency.py")
    hashes = {name: hashlib.sha256((root / name).read_bytes()).hexdigest() for name in inputs}
    for name in inputs:
        if name.endswith(".cs"):
            copied = output.parent / Path(name).name
            if hashlib.sha256(copied.read_bytes()).hexdigest() != hashes[name]:
                raise ValueError("Rebuild the fixture: copied C# input differs from current source.")
    plan = {"scope": "isolated .NET production HTTP/SDK/scheduler with synthetic dispatch gates; no Unity or native AI",
            "sessions": 2, "tool_request_cap": 24, "planned_tool_requests": 22,
            "snapshot_cap": 600, "samples_per_checkpoint_cap": 100,
            "sample_interval_seconds": 0.02,
            "observation_guard": "Caps stop incomplete observation; they are not speed acceptance thresholds.",
            "source_sha256": hashes, "runner_sha256": hashlib.sha256(runner.read_bytes()).hexdigest(),
            "sqlite_sha256": hashlib.sha256(sqlite.read_bytes()).hexdigest()}
    (output / "plan.json").write_text(json.dumps(plan, indent=2), encoding="utf-8")
    with socket.socket() as reservation:
        reservation.bind(("127.0.0.1", 0))
        port = reservation.getsockname()[1]
    token = secrets.token_hex(32)
    env = dict(os.environ, RESDB_TOOL_TEST_TOKEN=token, TEMP=str(output / "tmp"), TMP=str(output / "tmp"))
    process = subprocess.Popen(["dotnet", str(runner), str(sqlite), str(output), str(port), "--concurrency"],
                               cwd=output, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                               encoding="utf-8", text=True, env=env)
    messages, lines, envelopes, snapshots, checks = queue.Queue(), [], [], [], []
    record_gate = threading.Lock()
    sessions, futures = [], []
    tool_requests = 0
    case = "setup"
    outcomes = {f"C0{n}": "NOT_EXECUTED" for n in range(1, 7)}
    report = {"result": "FAIL", "scope": plan["scope"]}
    pool = concurrent.futures.ThreadPoolExecutor(max_workers=6)

    def reader():
        for line in process.stdout:
            lines.append(line.rstrip())
            messages.put(line.lstrip("\ufeff").strip())

    reader_thread = threading.Thread(target=reader, daemon=True)
    reader_thread.start()

    def message(prefix):
        # Fixture I/O guard, not a product response-time assertion.
        until = time.monotonic() + 18
        while time.monotonic() < until:
            try:
                line = messages.get(timeout=0.1)
            except queue.Empty:
                if process.poll() is not None:
                    raise RuntimeError("Synthetic server exited before control reply.")
                continue
            if line.startswith(prefix):
                return line[len(prefix):]
        raise TimeoutError("INCOMPLETE: fixture control observation ended.")

    def control(command="snapshot"):
        if len(snapshots) >= plan["snapshot_cap"]:
            raise RuntimeError("INCOMPLETE: snapshot budget exhausted.")
        process.stdin.write(command + "\n")
        process.stdin.flush()
        value = json.loads(message("CONTROL "))
        snapshots.append({"command": command, "client_ns": time.monotonic_ns(), **value})
        return value

    def observe(predicate):
        for _ in range(plan["samples_per_checkpoint_cap"]):
            value = control()
            if predicate(value):
                return value
            time.sleep(plan["sample_interval_seconds"])
        raise RuntimeError("NOT_OBSERVED: checkpoint sampling budget ended.")

    def send(body=None, session=None, method="POST", expected=200):
        started = time.monotonic_ns()
        headers = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream",
                   "Authorization": "Bearer " + token}
        if session:
            headers.update({"Mcp-Session-Id": session, "MCP-Protocol-Version": "2025-11-25"})
        request = urllib.request.Request(f"http://127.0.0.1:{port}/mcp", method=method, headers=headers,
                                         data=json.dumps(body).encode() if body is not None else None)
        opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
        try:
            response = opener.open(request, timeout=18)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            raw = response.read(300 * 1024 + 1)
            assert len(raw) <= 300 * 1024, "Fixture response exceeded wire bound."
            status = response.code
            new_session = response.headers.get("Mcp-Session-Id")
        entry = {"request": body, "request_session": session, "method": method, "status": status,
                 "response_session": new_session, "raw": raw.decode("utf-8-sig"),
                 "start_ns": started, "end_ns": time.monotonic_ns()}
        with record_gate:
            envelopes.append(entry)
        assert status == expected, (status, expected)
        if status == 200 and isinstance(body, dict) and "id" in body:
            text = entry["raw"]
            values = [json.loads(text)] if text.lstrip().startswith("{") else [
                json.loads(line[5:].strip()) for line in text.splitlines() if line.startswith("data:")]
            matched = [v for v in values if v.get("id") == body["id"] and type(v.get("id")) is type(body["id"])]
            assert len(matched) == 1, "Response ID/type did not match the request."
            entry["rpc"] = matched[0]
        return entry

    def call(session, number, name="resdb_search", arguments=None):
        nonlocal tool_requests
        with record_gate:
            if tool_requests >= plan["tool_request_cap"]:
                raise RuntimeError("Tool request budget exhausted.")
            tool_requests += 1
        return {"jsonrpc": "2.0", "id": number, "method": "tools/call",
                "params": {"name": name, "arguments": arguments or {}}}

    def start(session, number, label):
        future = pool.submit(send, call(session, number, arguments={"text": label}), session)
        futures.append(future)
        return future

    def queued(value, session, number):
        return {"session": session, "id": json.dumps(number)} in value["queued"]

    def tools(value, session):
        return next((s["tools"] for s in value["sessions"] if s["id"] == session), 0)

    def success(value):
        rpc = value["rpc"]
        assert "error" not in rpc, rpc.get("error")
        result = rpc["result"]
        content = result["structuredContent"]
        assert content == json.loads(result["content"][0]["text"])
        assert content["ok"] and content["status"]["can_query"] and not result["isError"]
        assert content["status"]["project_id"] == "fixture-project"
        assert content["status"]["service_instance_id"] == "fixture-service"
        return content

    def cancelled(future):
        value = future.result(timeout=18)
        assert value["rpc"].get("error") == {"code": -32000, "message": "cancelled"}, value["rpc"]

    def cancel(session, number):
        send({"jsonrpc": "2.0", "method": "notifications/cancelled", "params": {"requestId": number}}, session, expected=202)

    def drained():
        return observe(lambda s: s["active"] is None and not s["queued"] and not s["http"] and not s["dispatch_active"])

    try:
        message("READY")
        for _ in range(2):
            value = send({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {
                "protocolVersion": "2025-11-25", "capabilities": {},
                "clientInfo": {"name": "synthetic-concurrency-client", "version": "0.0.0"}}})
            sessions.append(value["response_session"])
            send({"jsonrpc": "2.0", "method": "notifications/initialized"}, sessions[-1], expected=202)
        a, b = sessions
        assert a and b and a != b
        initial = [success(send(call(s, 2, "resdb_status"), s)) for s in sessions]
        view = initial[0]["status"]["view_id"]
        assert initial[1]["status"]["view_id"] == view

        # C01: hold A until the same numeric ID in B is proven queued.
        case = "C01"
        ga, gb = "abcdefabcdefabcdefabcdefabcdefab", "22222222222222222222222222222222"
        control("hold " + ga)
        fa = pool.submit(send, call(a, 10, "resdb_get_asset", {"guid": ga}), a)
        futures.append(fa)
        observe(lambda s: s["active"] == {"session": a, "id": "10"})
        fb = pool.submit(send, call(b, 10, "resdb_get_asset", {"guid": gb}), b)
        futures.append(fb)
        observe(lambda s: queued(s, b, 10) and tools(s, a) == tools(s, b) == 1)
        control("release " + ga)
        for future, guid in ((fa, ga), (fb, gb)):
            value = success(future.result(timeout=18))
            assert value["assets"][0]["guid"] == guid and value["status"]["view_id"] == view
        drained()
        checks.append("C01_cross_session_same_id_and_result_isolation")
        outcomes[case] = "PASS"

        # C02: both session queues exist before releasing the one real worker.
        case = "C02"
        control("hold c2-hold")
        hold = start(a, 20, "c2-hold")
        observe(lambda s: s["active"] == {"session": a, "id": "20"})
        pending = [start(a, 21, "c2-a1")]
        observe(lambda s: queued(s, a, 21))
        pending.append(start(a, 22, "c2-a2"))
        observe(lambda s: queued(s, a, 22))
        pending.append(start(b, 21, "c2-b1"))
        observe(lambda s: queued(s, b, 21))
        pending.append(start(b, 22, "c2-b2"))
        observe(lambda s: len(s["queued"]) == 4)
        control("release c2-hold")
        for future in [hold] + pending:
            success(future.result(timeout=18))
        state = drained()
        order = [e["label"] for e in state["events"] if e["kind"] == "enter" and e["label"].startswith("c2-")]
        assert order == ["c2-hold", "c2-b1", "c2-a1", "c2-b2", "c2-a2"], order
        checks.append("C02_observed_round_robin_and_per_session_fifo")
        outcomes[case] = "PASS"

        # C03: actual per-session tool slots, not merely total HTTP handlers.
        case = "C03"
        control("hold c3-hold")
        hold = start(a, 30, "c3-hold")
        observe(lambda s: s["active"] == {"session": a, "id": "30"})
        pending = [start(a, n, "c3-a" + str(n)) for n in (31, 32, 33)]
        observe(lambda s: tools(s, a) == 4 and len(s["queued"]) == 3)
        send(call(a, 34), a, expected=429)
        other = start(b, 30, "c3-b")
        observe(lambda s: tools(s, a) == 4 and tools(s, b) == 1 and queued(s, b, 30))
        cancel(a, 30)
        cancelled(hold)
        observe(lambda s: any(e["kind"] == "cancel_observed" and e["label"] == "c3-hold" for e in s["events"]))
        assert not other.done()
        control("release c3-hold")
        for future in pending + [other]:
            success(future.result(timeout=18))
        drained()
        checks.append("C03_session_http_429_other_session_admitted_and_cancel_control_reserved")
        outcomes[case] = "PASS"

        # C04: cancel a queued A request while B owns the same numeric ID.
        case = "C04"
        control("hold c4-hold")
        hold = start(a, 40, "c4-hold")
        observe(lambda s: s["active"] == {"session": a, "id": "40"})
        target, other = start(a, 41, "c4-never-enter"), start(b, 41, "c4-b")
        observe(lambda s: queued(s, a, 41) and queued(s, b, 41))
        cancel(a, 41)
        cancelled(target)
        observe(lambda s: not queued(s, a, 41) and queued(s, b, 41))
        control("release c4-hold")
        success(hold.result(timeout=18))
        success(other.result(timeout=18))
        state = drained()
        assert not any(e["kind"] == "enter" and e["label"] == "c4-never-enter" for e in state["events"])
        checks.append("C04_queued_cancel_never_dispatches_and_preserves_other_session")
        outcomes[case] = "PASS"

        # C05: cancellation response must not free the real slot before exit.
        case = "C05"
        control("hold c5-hold")
        hold = start(a, 50, "c5-hold")
        observe(lambda s: s["active"] == {"session": a, "id": "50"})
        other = start(b, 50, "c5-b")
        observe(lambda s: queued(s, b, 50))
        cancel(a, 50)
        cancelled(hold)
        state = observe(lambda s: any(e["kind"] == "cancel_observed" and e["label"] == "c5-hold" for e in s["events"]))
        assert state["active"] == {"session": a, "id": "50"} and queued(state, b, 50)
        assert state["dispatch_active"] == 1 and not other.done()
        control("release c5-hold")
        success(other.result(timeout=18))
        state = drained()
        exit_order = next(e["sequence"] for e in state["events"] if e["kind"] == "exit" and e["label"] == "c5-hold")
        next_order = next(e["sequence"] for e in state["events"] if e["kind"] == "enter" and e["label"] == "c5-b")
        assert exit_order < next_order and state["maximum_dispatch_active"] == 1
        checks.append("C05_cancel_response_retains_single_worker_until_actual_exit")
        outcomes[case] = "PASS"

        # C06: close A; B remains usable; close B and observe SDK run tasks end.
        case = "C06"
        success(send(call(a, 60, "resdb_status"), a))
        send(session=a, method="DELETE", expected=204)
        observe(lambda s: all(x["id"] != a for x in s["sessions"]))
        success(send(call(b, 60, "resdb_status"), b))
        send(session=b, method="DELETE", expected=204)
        state = observe(lambda s: not s["sdk_sessions"] and not s["scheduler_sessions"] and not s["http"]
                        and s["active"] is None and not s["queued"] and not s["dispatch_active"]
                        and len(s["sdk_runs"]) == 2 and all(x["completed"] for x in s["sdk_runs"]))
        assert hashlib.sha256((output / "fixture.sqlite").read_bytes()).hexdigest() == protected_hash
        assert tool_requests == plan["planned_tool_requests"]
        checks.append("C06_delete_isolation_sdk_run_completion_and_database_unchanged")
        outcomes[case] = "PASS"
        report.update(result="PASS", checks=checks, cases=outcomes)
    except Exception as error:
        error_text = str(error)
        outcome = "NOT_OBSERVED" if error_text.startswith("NOT_OBSERVED:") else (
            "INCOMPLETE" if error_text.startswith("INCOMPLETE:") else "FAIL")
        if case in outcomes:
            outcomes[case] = outcome
        report.update(result=outcome, error_type=type(error).__name__, error=error_text,
                      stopped_at=case, checks=checks, cases=outcomes)
    finally:
        forced = False
        if process.poll() is None:
            try:
                process.stdin.write("stop\n")
                process.stdin.flush()
                process.wait(timeout=18)
            except (subprocess.TimeoutExpired, BrokenPipeError):
                forced = True
                process.kill()
                process.wait(timeout=5)
        pool.shutdown(wait=True, cancel_futures=True)
        reader_thread.join(timeout=2)
        with socket.socket() as check:
            check.settimeout(1)
            closed = check.connect_ex(("127.0.0.1", port)) != 0
        report.update(tool_requests=tool_requests, envelopes=len(envelopes), snapshots=len(snapshots),
                      server_exit_code=process.returncode, forced_cleanup=forced, port_closed=closed,
                      sqlite_unchanged=hashlib.sha256((output / "fixture.sqlite").read_bytes()).hexdigest() == protected_hash)
        if forced or process.returncode != 0 or not closed or not report["sqlite_unchanged"]:
            report["result"] = "FAIL"
        for name, value in (("report", report), ("envelopes", envelopes), ("snapshots", snapshots)):
            (output / (name + ".json")).write_text(json.dumps(value, indent=2), encoding="utf-8")
        (output / "server-output.log").write_text("\n".join(lines), encoding="utf-8")
    print(json.dumps(report, indent=2))
    return 0 if report["result"] == "PASS" else 1


if __name__ == "__main__":
    raise SystemExit(main())
