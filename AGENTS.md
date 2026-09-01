# Repository Development Rules

This repository follows the development lifecycle process in
`docs/workflows/development-lifecycle-workflow-v1.md`.

## Mandatory entry rules

- Freeze the task objective, scope, non-goals, acceptance gates, test boundary,
  protected local state, and timebox before implementation starts.
- A checkout has at most one active Coding writer. Each dispatch is one bounded
  slice; scope expansion requires a checkpoint and a new approved slice.
- Coding work must finish at a stable commit before review begins. A reviewer
  must not inspect a moving checkout, modify code, or interrupt an active
  Coding session.
- Coding runs only the approved focused checks. It does not run full regression
  automatically or create, copy, or initialize a Unity validation project.
- A timeout, crash, or environment block produces an explicit handoff state;
  do not reset, clean, delete, kill processes, or silently retry.
- Review is read-only and produces one consolidated summary. The reviewer does
  not dispatch follow-up work; the user decides whether to fix, accept, or
  defer findings.
- Before reading a log, report, or other large text file, inspect its size and
  estimate its length. Use bounded, targeted reads and output limits; do not
  load large files or whole log trees into the session context.
- Unity, real consumer projects, large sources, and long-running acceptance
  tests require an explicit test boundary and authorization. Do not infer that
  a static or synthetic result is runtime acceptance.
- Keep `PASS`, `FAIL`, `BLOCKED`, `DEFERRED`, and `NOT RUN` distinct. An
  environment limitation is not an implementation pass or failure.
- Preserve user-owned changes and project-local evidence. Stage only the
  approved slice, avoid empty commits, and do not push or perform irreversible
  remote actions without explicit authorization.
- Tracked documentation, code comments, and commit messages use generic
  library wording and must not disclose a specific consumer project name,
  path, or content.

The detailed workflow is normative for task division, evidence handling,
review depth, test expansion, findings, remediation, and GitProject updates.
User instructions for the current task take precedence when they explicitly
change a boundary.
