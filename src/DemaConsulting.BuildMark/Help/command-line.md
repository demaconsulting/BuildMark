---
title: Command-line options
summary: Every option of the tool, and the order in which a run handles them.
aliases:
  - options
  - flags
tags:
  - reference
order: 2
see-also:
  - build-notes
  - self-validation
  - troubleshooting
examples:
  - name: usage
    kind: command
    language: shell
    description: Print the short usage text. It ends with a pointer to this help.
    content: '{{tool}} --help'
    expect: "Run '{{tool}} help' for topics and examples."
  - name: silent-log
    kind: command
    language: shell
    description: Hide the console output and keep it in a log file.
    content: '{{tool}} --silent --log buildmark.log --version'
  - name: unknown-option
    kind: command
    language: shell
    description: An unknown argument is an error, printed even with --silent. Exits 1.
    content: '{{tool}} --silent --unknown'
    exit: 1
    expect: "Error: Unsupported argument '--unknown'"
---
Long options start with `--`, the short forms with a single `-`, and options may
be given in any order. A typical run:

```shell
{{tool}} --build-version v1.2.3 --report build-notes.md
```

## Options

- -v, --version: Print only the version.
- -?, -h, --help: Print the short usage text.
- --silent: Hide console output. Errors still set exit code 1.
- --log FILE: Also write the output to a file. A missing folder is created.
- --build-version VERSION: The version to report on (more in [[build-notes]]).
- --report FILE: Write the build notes as a Markdown file, creating its folder.
- --depth N: First heading level of a report, 1 to 6; default 1.
- --include-known-issues: Add the Known Issues section to the report.
- --lint: Check .buildmark.yaml and stop (more in [[configuration]]).
- --validate: Run the self-tests (more in [[self-validation]]).
- --results FILE: Write the self-test results as .trx or .xml.

--report-depth is an older name of --depth, and --result of --results; both
still work.

## Order of a run

--version, when all arguments are valid, prints only the version and skips
everything else. Without it, the tool prints a banner, then handles the first
of --help, --validate, --lint, or the build notes. So this command writes the
version to the log file only:

```shell
{{tool}} --silent --log buildmark.log --version
```

## Errors

An unknown argument, or an option without its value, prints `Error: ...` and
exits 1. These errors are found before --silent and --log take effect, so they
are always printed and never logged. This command prints
`Error: Unsupported argument '--unknown'`:

```shell
{{tool}} --silent --unknown
```

Errors found later, such as a report that cannot be written, follow --silent
and --log, and also exit 1.

## The help command

`help` is a command, not an option, and must be the first argument. --silent
and --log do not apply to it, and an unknown topic exits 2.
