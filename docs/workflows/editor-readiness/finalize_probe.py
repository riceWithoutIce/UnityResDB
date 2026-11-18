"""Seal a just-completed probe and evaluate it in one local process.

Inputs are caller-validated target/binding/state and original execute_code wire
response. This script never invokes Unity or retries a tool call.
"""
import hashlib
import json
import sys
import time
from pathlib import Path

from evaluate import evaluate


def unwrap_execute(raw):
    if isinstance(raw, str):
        raw = json.loads(raw)
    if not isinstance(raw, dict) or raw.get("isError") is True:
        raise ValueError("failed_tool_envelope")
    response = raw.get("structuredContent")
    if response is None:
        texts = [v["text"] for v in raw.get("content", []) if v.get("type") == "text"]
        if len(texts) != 1:
            raise ValueError("ambiguous_tool_envelope")
        response = json.loads(texts[0])
    if (not isinstance(response, dict) or response.get("success") is not True
            or response.get("error") is not None):
        raise ValueError("failed_execution_envelope")
    result = response["data"]["result"]
    if not isinstance(result, dict):
        raise ValueError("invalid_probe_result")
    return result


def main(root):
    inputs = json.loads((root / "inputs.json").read_text(encoding="utf-8-sig"))
    timing = json.loads((root / "completion.json").read_text(encoding="utf-8-sig"))
    raw = json.loads((root / "execute-raw.json").read_text(encoding="utf-8-sig"))
    invocation = inputs["invocation"]
    invocation.update(success=True, completedUnixMs=timing["completedUnixMs"],
                      elapsedMs=(timing["endTick"] - inputs["startTick"]) * 1000 / inputs["frequency"])
    packet = dict(schema="unity-editor-readonly-admission/v1", target=inputs["target"],
                  binding=inputs["binding"], state=inputs["state"],
                  probe=unwrap_execute(raw), invocation=invocation)
    (root / "packet.json").write_text(json.dumps(packet, indent=2), encoding="utf-8")
    now_ms = time.time_ns() // 1_000_000
    verdict = evaluate(packet, now_ms)
    verdict.update(evaluatedUnixMs=now_ms,
                   ageSinceCompletedMs=now_ms - timing["completedUnixMs"],
                   probeBodySha256=hashlib.sha256(inputs["code"].encode("utf-8")).hexdigest())
    (root / "verdict.json").write_text(json.dumps(verdict, indent=2), encoding="utf-8")
    print(json.dumps(verdict, indent=2))
    return 0 if verdict["readOnlyAdmission"] else 1


if __name__ == "__main__":
    try:
        raise SystemExit(main(Path(sys.argv[1])))
    except (OSError, UnicodeError, KeyError, TypeError, ValueError, IndexError) as error:
        print(json.dumps({"status": "STOP_CALLER_ENVELOPE", "error": str(error),
                          "mutationAdmission": False}), file=sys.stderr)
        raise SystemExit(2)
