---
title: Build notes
summary: How a run picks the versions, and what the Markdown build notes contain.
aliases:
  - report
  - notes
  - release-notes
  - markdown
tags:
  - reference
order: 3
see-also:
  - configuration
  - connectors
  - item-controls
examples:
  - name: bad-version
    kind: command
    language: shell
    description: A version without three numbers is an error. Exits 1.
    content: '{{tool}} --build-version 1.2'
    exit: 1
    expect: 'Invalid build version format: 1.2'
  - name: bad-depth
    kind: command
    language: shell
    description: A depth outside 1 to 6 is an error. Exits 1.
    content: '{{tool}} --depth 7'
    exit: 1
    expect: 'must be between 1 and 6'
---
A run without --help, --validate, or --lint writes build notes for the Git
clone in the current folder: the changes since the previous version. A typical
run in a pipeline:

```shell
{{tool}} --build-version v1.2.3 --report build-notes.md --depth 2 --include-known-issues
```

The run first reads .buildmark.yaml and stops when the file has errors (more in
[[configuration]]). Then it asks GitHub or Azure DevOps for the history (more
in [[connectors]]).

## Version

--build-version takes a version tag such as 1.2.3, v1.2.3, release/1.2.3-rc.1,
or 1.2.3+build.5: an optional prefix of letters, `_`, `/`, or `-`, then three
numbers, an optional pre-release, and optional `+` metadata. Anything else is
an error that exits 1; `{{tool}} --build-version 1.2` prints
`Error: Invalid build version format: 1.2`.

Without --build-version, GitHub uses the newest release on the current branch
when the current commit is its commit, and Azure DevOps uses the newest version
tag on the current commit. Otherwise the run fails and asks for a version.

## Previous version

The notes cover the changes since the previous version:

- A release is compared with the newest earlier release, skipping
  pre-releases.
- A pre-release is compared with the newest earlier version on a different
  commit.
- With no earlier version, the history starts at the first commit.

GitHub uses its releases on the current branch, and Azure DevOps its version
tags.

## Console output

The run prints `Build Version`, `Commit Hash`, `Previous Version` and
`Previous Commit Hash` (when there is a previous version), and the counts
`Changes`, `Bugs Fixed`, and `Known Issues`.

## Report file

The report is written only with --report FILE or `report.file` in
.buildmark.yaml; the option wins. An existing file is overwritten, and the run
prints `Build report generated successfully.` A missing folder of the file is
created.

The report has:

- A `Build Report` heading at level --depth (default 1). A value outside 1 to 6
  is an error that exits 1 (example: [[#bad-depth]]).
- A `Version Information` table of the version, commit hash, previous version,
  and previous commit hash, with `N/A` for a first release.
- One subsection per configured section, in order, one level deeper. An empty
  section shows `- N/A`.
- A `Known Issues` subsection with --include-known-issues or
  `report.include-known-issues: true` (more in [[item-controls]]).
- A `Full Changelog` subsection with a link to the comparison, when one is
  available.

Each item is one line: a link labeled with the item number, a dash, and the
title.
