# TASK-###: Task title

<!--
Save a new card as TASK-###-short-name.md, then remove this comment.
The task number must be historically unique. The slug uses 2-5 lowercase ASCII
words separated by single hyphens, targets 16-24 characters, and must not exceed
32 characters excluding TASK-###- and .md. Do not rename a dispatched task.
-->

## Status

TODO

- Parent task: `none`

## Execution Profiles

- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Selection reason: Describe why standard or deep reasoning is appropriate.

## Objective

Describe the problem and expected result.

## Scope

- List the modules, directories, or files that may change.

## Constraints

- List compatibility, safety, performance, and protected-state boundaries.
- Do not query AIServer Memory or Wiki unless the user explicitly requests it for this task.
- Coder and Verifier must not launch Unity, create a Unity project, or start a background Unity validation process.
- If the required Unity MCP connection is unavailable, notify the user; do not attempt to start, reconnect, or reconfigure it.

## Non-goals

- List work explicitly excluded from this task.

## Acceptance Criteria

- [ ] Add an observable completion condition.
- [ ] Add required boundary or failure behavior.
- [ ] Add the focused test or check that must pass.

## Verification

- Exact command, test suite, or menu entry: `<required check>`
- Expected duration: `<= 10 minutes`, or notify the user before execution.
- Adjacent regression suite: `<none or one named suite>`
- Do not request a full regression by default.

## Result

Coder and Verifier append concise changed-file, verification, and remaining-risk results here.

## Next

- Actor: Coder
- Action: Read this task and begin implementation.
