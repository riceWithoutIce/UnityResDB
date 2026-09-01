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
- Coding runs only the approved checks declared by `validation_scope` and
  `allowed_test_commands`. The default is focused checks; full regression is
  never implied and requires explicit authorization, named commands, and a
  separate timebox. Coding does not create, copy, or initialize a Unity
  validation project.
- Each Coding slice declares `validation_scope` as `focused`, `affected`, or
  `full`. A command outside that scope requires a checkpoint and a new approved
  slice before execution.
- Conditional preflight is proportional to the changed surface. Build, publish,
  artifact, schema, concurrency, and control-plane changes trigger their named
  boundary checks; unchanged environment evidence may be reused by fingerprint.
- A timeout, crash, or environment block produces an explicit handoff state;
  do not reset, clean, delete, kill processes, or silently retry.
- Review is read-only and produces one consolidated summary. The reviewer does
  not dispatch follow-up work; the user decides whether to fix, accept, or
  defer findings.
- Before reading a log, report, or other large text file, inspect its size and
  estimate its length. Every recursive or large search declares explicit roots,
  globs, and output budgets; use bounded, targeted reads and do not load large
  files or whole log trees into the session context.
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
