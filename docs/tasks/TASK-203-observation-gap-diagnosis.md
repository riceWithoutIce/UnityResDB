# TASK-203: Consumer observation gap attribution

Status: COMPLETE — read-only attribution, 2026-11-05. Underlying filesystem event remains unproven; no freshness acceptance or product repair.

Authorization: user agreed to diagnose the current observation gap after TASK-202 Base smoke PASS. This is a new diagnosis, not a continuation of a stopped acceptance attempt.

Scope: read sealed TASK-202 evidence, relevant observation/publication source, and bounded current observation/owner records in ResdbTest_0. Save evidence only under the repository `.codex-artifacts/task203-observation-gap-diagnosis-20261105/`. No product edits, consumer writes, recovery, Full, query/MCP call, installation, restart or process intervention. Keep prior evidence immutable.

Method: use shared read handles permitting atomic replacement; bind producer/queue/observation-session identities independently of the external-control session, and bind Service gap v2 by its actual PID/start context. Capture current producer/head, matching first-latch diagnostic, owner/control session, runtime/publication pointers, runtime manifest and small supervisor log. List only declared immediate observation directories to establish whether job/epoch receipts exist. Preserve exact bytes and hashes. A snapshot does not cover all transient behavior.

Acceptance: identify the recorded first-latch branch and its ordering relative to Full publication; distinguish established cause from hypotheses about the underlying filesystem event; explain missing or existing freshness confirmation separately from Base correctness. Stop after diagnosis and propose a concrete next slice without taking recovery or repair actions.

Retention: this task owns its local scripts and sealed evidence. Retain until explicit retirement by the development/test maintainer; no helper or open handle is to remain.

Result: the current epoch first latched `producer_presence / producer_file_missing` at 21:51:24 +08:00, before Full publication at approximately 21:54:05. Gap v2 matches current producer/queue/observation-session and Service PID/start exactly. The producer later remains observing in the same epoch, while the Service gap stays latched. No job fence/prepared/applied or epoch applied pointer exists, consistent with source skipping observation confirmation when unavailable. The captured publication pointer is byte-identical to TASK-202. Base PASS remains; freshness is not accepted.

Source checks presence before taking the journal lock, while the producer atomically replaces the file under that lock. This is a suspected concurrency issue, not proof of actual deletion or a reproduced OS event. Next proposed slice: isolated reproduction, then an evidence-supported narrow correction and independent regression verification; retain five-second expiry, same-epoch gap latching and explicit recovery. No recovery or further Full was requested in this diagnosis.

Evidence: `.codex-artifacts/task203-observation-gap-diagnosis-20261105/conclusion.md`, nine raw records and `capture/receipt.json`, four pinned source snapshots. Original local capture-tool timestamp-coercion failure retained; fractional time binding was corrected offline against the saved bytes, with no replacement target record read. Consumer writes, queries/MCP, recovery, Full, install/restart and process intervention all zero. Handles closed; no helper remains.
