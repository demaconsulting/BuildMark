---
title: Configuration file
summary: Sections, routing rules, and report defaults in the optional .buildmark.yaml.
aliases:
  - config
  - buildmark-yaml
  - sections
  - rules
  - routing
  - lint
tags:
  - reference
order: 4
see-also:
  - connectors
  - build-notes
  - troubleshooting
examples:
  - name: lint
    kind: command
    language: shell
    description: Check .buildmark.yaml in the current folder. Prints only the banner and exits 0 when it is valid.
    content: '{{tool}} --lint'
---
{{tool}} reads an optional .buildmark.yaml from the current folder, normally
the root of the repository. The file holds the connector settings, the report
sections, the rules that route each item to a section, and report defaults.
Check it with:

```shell
{{tool}} --lint
```

A valid file prints only the banner and exits 0. Each problem prints as
`FILE:LINE: Error: MESSAGE`, and any problem exits 1. A run that writes build
notes makes the same check first and stops on any problem.

Without the file, the report has the sections `changes`, `bugs-fixed`, and
`dependency-updates`, and built-in rules route dependency updates and bugs to
them, leave out internal items and tasks, and put everything else in
`changes`. A file that exists replaces these defaults completely, so a file
without `rules` turns routing off and the report falls back to fixed Changes
and Bugs Fixed sections.

## Example

A complete file for a GitHub repository:

```yaml
---
connector:
  type: github
  github:
    repository: owner/repo

sections:
  - id: changes
    title: Changes
  - id: bugs-fixed
    title: Bugs Fixed
  - id: dependency-updates
    title: Dependency Updates

rules:
  - match:
      label: dependencies
    route: dependency-updates
  - match:
      label: bug
    route: bugs-fixed
  - match:
      label: internal
    route: suppressed
  - route: changes
```

## Keys

The top-level keys are below. Any other key is an error.

- `connector`: The connector and its settings (more in [[connectors]]).
- `sections`: A list of entries with an `id` and a `title`, both required. The
  report shows the sections in list order.
- `rules`: A list of rules, each with an optional `match` and a `route`. The
  route is a section `id`, or `suppressed` to leave the item out.
- `report`: Defaults that the command line overrides: `file` (the report file),
  `depth` (a positive integer), and `include-known-issues` (`true` or
  `false`).

## Rules

- The first rule that matches wins, and a rule without `match` matches every
  item.
- An item that no rule matches goes to the first section.
- `match` takes `label` and `work-item-type`, each one value or a list. When
  both are given, both must match.
- Both compare, ignoring case, with the item type that {{tool}} derives, not
  with the raw labels.

The item type is derived like this:

- GitHub labels: `bug` and `defect` give `bug`; `feature` and `enhancement`
  give `feature`; `dependencies`, `renovate`, and `dependabot` give
  `dependencies`; `internal` and `chore` give `internal`; `documentation`,
  `performance`, and `security` keep their names; any other label gives
  `other`.
- Azure DevOps types: `Bug` and `Issue` give `bug`; `User Story`, `Feature`,
  and `Epic` give `feature`; other types keep their names.
- A `type:` item control replaces the derived type (more in [[item-controls]]).
