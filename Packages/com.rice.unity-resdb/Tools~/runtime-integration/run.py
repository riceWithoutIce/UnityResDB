"""Owned local processes only. No Unity Editor, production service entry, network or consumer access."""
import argparse
import base64
import json
import pathlib
import queue
import subprocess
import threading
import time
import uuid


def save(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


class Host:
    def __init__(self, command, name, case, registry):
        self.name, self.case, self.events = name, case, []
        self.stderr = (case / (name + ".stderr.log")).open("w", encoding="utf-8")
        self.process = subprocess.Popen(command, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                                        stderr=self.stderr, text=True, encoding="utf-8", bufsize=1)
        registry.append(self)
        self.lines = queue.Queue()
        self.thread = threading.Thread(target=self.read, daemon=True)
        self.thread.start()
        self.ready = self.receive("startup")
        assert self.ready["ready"] and self.ready["pid"] == self.process.pid, self.ready

    def read(self):
        try:
            for line in self.process.stdout:
                self.lines.put(line.rstrip("\r\n").lstrip("\ufeff"))
        finally:
            self.lines.put(None)

    def receive(self, command):
        line = self.lines.get(timeout=10)
        assert line is not None and line.startswith("RESULT\t"), (self.name, command, line)
        result = json.loads(base64.b64decode(line.split("\t", 1)[1]))
        self.events.append({"command": command, "response": result})
        save(self.case / (self.name + ".responses.json"), self.events)
        return result

    def call(self, *args, error=None):
        command = "\t".join(str(a) for a in args)
        self.process.stdin.write(command + "\n")
        self.process.stdin.flush()
        response = self.receive(command)
        if error:
            assert response.get("error", "").endswith(error), response
            return response
        assert "error" not in response, response
        return response["value"]

    def stop(self, mode="exit", code=0):
        forced = False
        try:
            if self.process.poll() is None:
                if mode == "eof":
                    self.process.stdin.close()
                else:
                    self.process.stdin.write(mode + "\n")
                    self.process.stdin.flush()
                    if mode == "fail":
                        response = self.receive(mode)
                        assert response["message"] == "integration_injected_failure", response
                self.process.wait(timeout=5)
            assert self.process.returncode == code, (self.name, self.process.returncode)
        finally:
            if self.process.poll() is None:
                forced = True
                self.process.kill()
                self.process.wait(timeout=5)
            if not self.process.stdin.closed:
                self.process.stdin.close()
            self.thread.join(timeout=2)
            self.process.stdout.close()
            self.stderr.close()
            save(self.case / (self.name + ".exit.json"), {"pid": self.process.pid, "code": self.process.returncode,
                 "reader_closed": not self.thread.is_alive(), "streams_closed": True, "mode": mode, "forced": forced})
        assert not forced and not self.thread.is_alive(), "owned host required forced termination or left reader: " + self.name


def main():
    ap = argparse.ArgumentParser()
    for name in ("output", "mono", "dotnet", "editor", "service", "managed", "mono_host", "net_host"):
        ap.add_argument("--" + name.replace("_", "-"), required=True)
    a = ap.parse_args()
    output = pathlib.Path(a.output)
    results, active = [], []

    def pair(name):
        case = output / "cases" / name
        case.mkdir(parents=True)
        fixture = case / "fixture"
        for directory in ("Assets", "Packages", "ProjectSettings"):
            (fixture / directory).mkdir(parents=True)
        identity = [str(uuid.uuid4()), "a" * 64, "b" * 64]
        common = [str(fixture), *identity, a.managed]
        editor = Host([a.mono, a.mono_host, "editor", a.editor, *common], "mono-editor", case, active)
        service = Host([a.dotnet, a.net_host, "service", a.service, *common], "dotnet-service", case, active)
        assert editor.ready["mono"] is True and service.ready["mono"] is False
        p = editor.call("start")
        editor.call("heartbeat")
        assert service.call("snapshot")["Reason"] == "producer_unavailable"
        editor.call("heartbeat")
        snap = service.call("snapshot")
        assert snap["Reason"] == "baseline_required" and snap["Online"] is True, snap
        assert snap["ProducerEpoch"] == p["producer_epoch"]
        return editor, service, case

    def passed(name, evidence):
        results.append({"case": name, "status": "PASS", "evidence": evidence})
        save(output / "cases.json", results)
        print("PASS " + name, flush=True)

    def finish(editor, service):
        service.stop()
        owner = json.loads((service.case / "fixture/Library/ResDB/service/external-v1/service-owner.json").read_text(encoding="utf-8"))
        assert owner["leaseState"] == "stopped" and owner["processId"] == service.process.pid, owner
        assert editor.call("service-lease-free") is True
        editor.stop()

    guid, target = "c" * 32, "Assets/RuntimeIntegration.mat"
    try:
        e, s, case = pair("recovery-and-admitted-callback")
        editor_signatures, service_signatures = e.call("signatures"), s.call("signatures")
        save(output / "signatures.json", {"mono_editor": editor_signatures, "dotnet_service": service_signatures})
        old = e.call("producer")
        command = e.call("enqueue")
        rejection = e.call("enqueue", error="InvalidDataException")
        assert rejection["message"] == "recovery_pending"
        assert s.call("service-step") is True
        assert e.call("editor-step") is True
        assert e.call("editor-step") is False
        e.call("heartbeat")
        assert s.call("snapshot")["Reason"] == "producer_unavailable"
        e.call("heartbeat")
        assert s.call("service-step") is True
        result = e.call("result")
        assert result["command_id"] == command and result["outcome"] == "baseline_required"
        assert result["reason"] == "observation_reestablished_full_required"
        assert result["new_producer_epoch"] != old["producer_epoch"]
        assert result["new_queue_epoch"] != old["queue_epoch"]
        assert e.call("editor-step") is False
        assert s.call("service-step") is False
        win = e.call("arm", guid, target, 15000)
        assert win["schema"] == "resdb-formal-mutation-window-v2"
        assert s.call("snapshot")["Reason"] == "mutation_in_progress"
        adm = e.call("admission")
        assert adm["service_process_id"] == s.process.pid and adm["editor_process_id"] == e.process.pid
        assert adm["schema"] == "resdb-formal-mutation-admission-v2"
        assert e.call("validate", win["token"], adm["arm_sha256"]) is True
        # A real >5-second producer stall is admitted only within the explicit window.
        time.sleep(5.3)
        assert s.call("snapshot")["Reason"] == "mutation_in_progress"
        assert e.call("append", target, guid) == 1
        snap = s.call("snapshot")
        assert snap["Online"] is True and snap["Reason"] == "baseline_required", snap
        terminal = e.call("admission")
        assert terminal["state"] == "consumed" and terminal["reason"] == "target_callback_committed"
        assert e.call("window")["observation_sequence"] == 1
        e.call("validate", win["token"], adm["arm_sha256"], error="InvalidDataException")
        # Read actual result through strict product reader, with mismatched terminal identity.
        e.call("tamper-result", "new_producer_epoch", old["producer_epoch"])
        e.call("result", error="InvalidDataException")
        finish(e, s)
        passed("recovery-and-admitted-callback", "new epochs; real Service grant/admission; Mono commit; >5s admitted stall; consumed and replay/result refusal")

        for name, field, value in (("wrong-identity", "instance_id", "d" * 64),
                                   ("unknown-schema", "schema", "resdb-formal-mutation-window-v999"),
                                   ("legacy-schema", "schema", "resdb-formal-mutation-window-v1")):
            e, s, case = pair(name)
            e.call("arm", guid, target, 15000)
            e.call("tamper-window", field, value)
            snap = s.call("snapshot")
            assert snap["Reason"] == "observation_gap" and snap["Online"] is False, snap
            assert s.call("snapshot")["Reason"] == "observation_gap"
            finish(e, s)
            passed(name, "actual disk record refused by packaged Service, gap remains latched")

        e, s, case = pair("expired-window")
        e.call("arm", guid, target, 100)
        time.sleep(.2)
        snap = s.call("snapshot")
        assert snap["Reason"] == "observation_gap" and snap["Online"] is False, snap
        finish(e, s)
        passed("expired-window", "actual raw-QPC/UTC deadline expires before Service admission")

        e, s, case = pair("wrong-callback-guid")
        win = e.call("arm", guid, target, 15000)
        assert s.call("snapshot")["Reason"] == "mutation_in_progress"
        response = e.call("append", target, "e" * 32, error="InvalidDataException")
        assert response["message"] == "mutation_window_guid_mismatch"
        assert s.call("snapshot")["Reason"] == "observation_gap"
        assert e.call("producer")["head_sequence"] == 0
        finish(e, s)
        passed("wrong-callback-guid", "no observation commit for mismatched target identity")

        e, s, case = pair("sharing-replacement-and-lock")
        old = e.call("producer")
        s.call("hold-producer", "replace")
        current = e.call("heartbeat")
        retained = json.loads(s.call("release"))
        assert retained == old and current["heartbeat_sequence"] > old["heartbeat_sequence"]
        assert s.call("snapshot")["Online"] is True
        s.call("hold-producer", "deny")
        e.call("heartbeat", error="IOException")
        s.call("release")
        e.call("heartbeat")
        s.call("hold-lock")
        before = time.monotonic()
        e.call("queue-lock", error="IOException")
        assert .2 <= time.monotonic() - before < 3
        s.call("release")
        assert e.call("queue-lock") is True
        s.call("snapshot-cancel", error="OperationCanceledException")
        finish(e, s)
        passed("sharing-replacement-and-lock", "real other-process handles; atomic old-reader snapshot; deny-delete refusal; bounded lock contention; cancellation")

        for mode, code in (("exit", 0), ("fail", 11), ("cancel", 12), ("eof", 0)):
            e, s, case = pair("owner-" + mode)
            s.call("hold-lock")
            s.stop(mode, code)
            assert e.call("queue-lock") is True
            assert e.call("service-lease-free") is True
            owner = json.loads((case / "fixture/Library/ResDB/service/external-v1/service-owner.json").read_text(encoding="utf-8"))
            assert owner["leaseState"] == "stopped" and owner["processId"] == s.process.pid
            e.stop()
            passed("owner-" + mode, "Service-side owned lock released after " + mode + "; processes/streams/readers exited")
        save(output / "result.json", {"status": "PASS", "evidence_class": "real_standalone_unity_mono_and_packaged_dotnet_integration",
             "cases": results, "native_unity_callback_executed": False, "full_or_freshness_executed": False,
             "managed_output_owner": "runtime-integration; retained until explicit replacement or retirement"})
    except BaseException as error:
        save(output / "result.json", {"status": "FAIL", "error": repr(error), "completed": results})
        raise
    finally:
        failures = []
        for host in reversed(active):
            if not host.stderr.closed:
                try:
                    host.stop()
                except BaseException as error:
                    failures.append(repr(error))
        save(output / "cleanup.json", {"owned_pids": [h.process.pid for h in active],
             "all_exited": all(h.process.poll() is not None for h in active), "errors": failures})
        if failures:
            raise RuntimeError("owned host cleanup failures: " + repr(failures))


if __name__ == "__main__":
    main()
