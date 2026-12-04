---
title: Errors and exit codes
summary: What the exit codes mean, and how to fix the common error messages.
aliases:
  - errors
  - exit-codes
tags:
  - troubleshooting
order: 8
see-also:
  - command-line
  - configuration
  - connectors
examples:
  - name: silent-error
    kind: command
    language: shell
    description: An argument error is printed even with --silent. Exits 1.
    content: '{{tool}} --silent --unknown'
    exit: 1
    expect: "Error: Unsupported argument '--unknown'"
  - name: bad-config
    kind: command
    language: shell
    description: Check a .buildmark.yaml whose section says name instead of title. Exits 1.
    content: '{{tool}} --lint'
    exit: 1
    expect: "Error: Unsupported section key 'name'."
  - name: bad-log
    kind: command
    language: shell
    description: A log file path that names a folder. Exits 1.
    content: '{{tool}} --log . --version'
    exit: 1
    expect: 'Failed to open log file'
  - name: unknown-topic
    kind: command
    language: shell
    description: A help topic that does not exist. Exits 2.
    content: '{{tool}} help no-such-topic'
    exit: 2
    expect: "Unknown help card 'no-such-topic'"
---
Find the message you see below and apply its fix. The exit codes are:

- 0: Success.
- 1: An error, a problem in .buildmark.yaml, or a failed self-test.
- 2: A wrong `help` argument or an unknown help topic.

## Common messages

- `Unsupported argument`: Check the spelling of the option (more in
  [[command-line]]). `help` must be the first argument.
- `requires a filename argument` and similar: The option before it needs a
  value.
- `must be between 1 and 6` or `requires a positive integer`: Fix the value of
  --depth.
- `Failed to open log file`: The path of --log names a folder, its folder
  cannot be created, or the file is locked (example: [[#bad-log]]).
- `FILE:LINE: Error: ...`: A problem in .buildmark.yaml, such as an unknown key
  (example: [[#bad-config]]; more in [[configuration]]).
- `Invalid build version format`: --build-version needs three numbers, such as
  v1.2.3.
- `Command 'git ...' failed`: The current folder is not a Git clone, or it has
  no origin remote.
- `Command 'git' was not found`: Install Git and add it to the PATH.
- `Unable to get GitHub token`, `Unable to get Azure DevOps token`, or
  `token variable '...' is not set`: Set the token (more in [[connectors]]).
- `No releases found`, `No version tags found`, or
  `current commit does not match`: Add --build-version.
- `Failed to write report`: The folder of --report cannot be created, or the
  file is locked.
- `Unsupported results file format`: --results needs a .trx or .xml file.
- `Unknown help card`: The topic does not exist. The message lists the topics
  (example: [[#unknown-topic]]).
- `Unexpected error: ...`: A failure that {{tool}} does not handle. It is always
  printed, never logged, and ends the process with an exit code from the .NET
  runtime instead of 1.

## Silent and logged errors

Errors are printed to standard error as `Error: ...` and set the exit code.
Most errors found during a run, such as a missing token, a version that cannot
be determined, or a problem in .buildmark.yaml, are hidden by --silent and kept
in the --log file. Errors in the arguments, and a log file that cannot be
opened, are found before the run starts: they are always printed and never
reach the log file. So this command prints its error despite --silent:

```shell
{{tool}} --silent --unknown
```
