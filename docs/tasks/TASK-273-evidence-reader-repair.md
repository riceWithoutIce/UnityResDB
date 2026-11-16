# TASK-273: Repair evidence reader compatibility

## Status / authority

DONE_LOCAL_AND_UNITY_SYNTHETIC. Parent: TASK-272 closed field attempt. User continuation and scope
contained direct repair authority cover this local defect; no new field attempt
or target action in this card. Preserve all prior STOPs and exact pinned templates.

## Execution Profiles

- Execution mode: subagent; Coder resdb.coder.deep; Verifier resdb.verifier.deep.
- gpt-6.1-sol,native inherited reasoning/no override. Sole writer then stable review.

## Objective

TASK272 MCP readEvidence failed in reflected UnityResDBJson.Parse before product
Recovery. Product parser explicitly accepts only integer numbers; observer JSON
uses fractional monotonic timestamps. Close this evidence-reader compatibility
defect using executed actual-reader tests, without changing the product protocol.
Preserve primary inner exception/path/digest diagnostics for evidence read errors.
Exact historical parse payload was not captured, so distinguish reproduction
from established historical cause. Separate service-owner sampling gap is retained
and still excludes freshness; this task must not relax observer/caller or timing.

## Scope

New task273 evidence-reader action template based on the sealed task272 template,
focused offline parser/projection checks and stable result. Parent owns a later
actual in-memory synthetic Unity probe if needed after review,without controls.
Preserve original template and pins; do not rebind fresh field roots yet or modify
current pinned candidate. No product source,dependency installation, consumer
reads/Unity/MCP by Coder/Verifier,live helpers/bridge,Git mutation,deletion or AIServer.
Use existing platform JSON support with explicit availability; no new third-party
dependency. All Python children -B. No changes to actual gap/freshness semantics.

## Acceptance

- Reproduce integer-only parser rejecting representative original-format readiness
  fractional clocks using actual unchanged product parser compiled locally.
- New evidence reader accepts actual valid readiness/lease shapes including
  fractional/exponent finite numbers; selected control values keep exact string/
  Boolean type checks. Invalid JSON,duplicates,trailing garbage,invalid UTF8/BOM,
  forged nonce and stale/STOP readiness refuse. Never strip or round numbers to
  make parsing succeed or bypass existing checks.
- Exercise exact selected reader implementation and existing action checks on
  synthetic inputs using local C# execution,not regex/source-only assertions.
  Explicitly disclose host/platform limits vs Unity; C#6 method-body template.
- Read errors preserve actual inner exception chain,path,raw digest/length where
  available; do not leak target/control contents. No retries inside read operation.
- Stable result then independent focused rerun. No broad suite or new field copy.
- Owned subprocesses/streams close; retained synthetic evidence owned by Parent
  until issue closure/approved retirement. Independent TASK272 closeout review
  will use stable retained evidence and not restart the attempt.


## Result and closeout

Standalone revision2 reader PASS; independent focused rerun61/61,stable seals.
Review .codex-artifacts/task273-review/RESULT-v2.md. Original product parser
rejection reproduced unchanged. Revision1 tool-safety rejection and Parent
probe-wrapper compile error preserved; exact revised reader finally passes7
actual Unity CodeDom synthetic checks with safety_checks=true. Complete result:
.codex-artifacts/task273-parent-probe/conclusion.md. No product parser/original
template/current candidate pins modified; no newfield,Recovery/Full or query.
Actual file lease/freshness not proven; separate owner-file gap remains unresolved.
Coder/Verifier released,local resources closed; Parent owns retained evidence.
Next work is retained gap diagnosis and future reviewed candidate integration,
not stopped attempt resumption or a request for routine approval.
