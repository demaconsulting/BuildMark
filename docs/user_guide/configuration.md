# Configuration File

BuildMark can be configured with a `.buildmark.yaml` file placed in the repository root. This file
separates persistent repository settings from runtime arguments, simplifying CI invocations and
enabling version-controlled configuration.

Example `.buildmark.yaml`:

```yaml
# Repository Connector Settings
connector:
  # Type of repository
  type: github

  # GitHub settings
  github:
    url: https://github.mycompany.com   # optional; defaults to https://api.github.com
    repository: owner/repo

# Build Notes sections
sections:
  - id: changes
    title: Changes
  - id: bugs-fixed
    title: Bugs Fixed
  - id: dependency-updates
    title: Dependency Updates

# Item routing rules
rules:
  # Labels of 'dependencies', 'renovate', or 'dependabot' get routed to the 'dependency-updates' section
  - match:
      label: [dependencies, renovate, dependabot]
    route: dependency-updates

  # Bug work-items get routed to the 'bugs-fixed' section
  - match:
      work-item-type: [Bug]
    route: bugs-fixed

  # Labels of 'bug', 'defect', or 'regression' get routed to the 'bugs-fixed' section
  - match:
      label: [bug, defect, regression]
    route: bugs-fixed

  # Labels of 'internal' or 'chore' get suppressed
  - match:
      label: [internal, chore]
    route: suppressed

  # Task and Epic work-items get suppressed
  - match:
      work-item-type: [Task, Epic]
    route: suppressed

  # Everything else gets routed to the 'changes' section
  - route: changes
```

Example `.buildmark.yaml` for Azure DevOps:

```yaml
# Repository Connector Settings
connector:
  # Type of repository
  type: azure-devops

  # Azure DevOps settings
  azure-devops:
    url: https://dev.azure.com/myorg
    project: MyProject
    repository: MyRepo

# Build Notes sections
sections:
  - id: changes
    title: Changes
  - id: bugs-fixed
    title: Bugs Fixed
  - id: dependency-updates
    title: Dependency Updates

# Item routing rules
rules:
  # Labels of 'dependencies', 'renovate', or 'dependabot' get routed to the 'dependency-updates' section
  - match:
      label: [dependencies, renovate, dependabot]
    route: dependency-updates

  # Bug work-items get routed to the 'bugs-fixed' section
  - match:
      work-item-type: [Bug]
    route: bugs-fixed

  # Task and Epic work-items get suppressed
  - match:
      work-item-type: [Task, Epic]
    route: suppressed

  # Everything else gets routed to the 'changes' section
  - route: changes
```

## Connector Settings

The `connector` section declares how BuildMark connects to source-control and work-item systems.

The `type` key selects the connector:

| Value | Description |
| :--- | :--- |
| `github` | GitHub or GitHub Enterprise |
| `azure-devops` | Azure DevOps (cloud or on-premises) |

### GitHub connector settings

BuildMark resolves the GitHub access token in one of two modes depending on whether `token-variable` is set.

**When `token-variable` is set**, BuildMark reads **only** that environment variable and does not fall
back to well-known names or the GitHub CLI. An error is raised if the variable is not set or is empty.

**When `token-variable` is not set**, BuildMark resolves the token automatically in this order:

1. `GH_TOKEN` environment variable
2. `GITHUB_TOKEN` environment variable
3. `gh auth token` (GitHub CLI, if authenticated)

| Key | Required | Description |
| :-- | :------- | :---------- |
| `url` | No | Base URL of the GitHub instance. Defaults to `https://api.github.com`. |
| `repository` | Yes | Repository in `owner/repo` format. |
| `token-variable` | No | Name of the environment variable for the access token. When set, only this variable is used. |

Example using a custom token variable:

```yaml
connector:
  type: github
  github:
    repository: owner/repo
    token-variable: MY_CUSTOM_GH_TOKEN
```

### Azure DevOps connector settings

BuildMark resolves the Azure DevOps access token in one of two modes depending on whether
`token-variable` is set.

**When `token-variable` is set**, BuildMark reads **only** that environment variable and does not fall
back to well-known names or the Azure CLI. An error is raised if the variable is not set or is empty.

**When `token-variable` is not set**, BuildMark resolves the token automatically in this order:

1. `AZURE_DEVOPS_PAT` environment variable (Personal Access Token)
2. `AZURE_DEVOPS_TOKEN` environment variable (PAT or Entra ID token)
3. `AZURE_DEVOPS_EXT_PAT` environment variable (Azure DevOps CLI extension variable)
4. `SYSTEM_ACCESSTOKEN` environment variable (Azure Pipelines service connection)
5. `az account get-access-token` (Azure CLI, if logged in)

| Key | Required | Description |
| :-- | :------- | :---------- |
| `url` | Yes | Azure DevOps organization URL, e.g. `https://dev.azure.com/myorg`. |
| `project` | Yes | Azure DevOps project name. |
| `repository` | Yes | Repository name within the project. |
| `area-path` | No | Area path used to scope known-issues queries. See [Area Path scoping](#area-path-scoping) below. |
| `token-variable` | No | Name of the environment variable for the access token. When set, only this variable is used. |

Example using a custom token variable:

```yaml
connector:
  type: azure-devops
  azure-devops:
    url: https://dev.azure.com/myorg
    project: MyProject
    repository: MyRepo
    token-variable: MY_CUSTOM_ADO_TOKEN
```

#### Area Path scoping

Azure DevOps (ADO) organizes **work items** (bugs, user stories, tasks) into a separate hierarchy
called *Area Paths*, independently of how git repositories are named. A project may contain many
repositories and many area paths, and they do not automatically correspond to each other. The same
area path can cover bugs for several repositories, or one repository's bugs might be spread across
multiple area paths — depending entirely on how the team chose to configure ADO.

When BuildMark queries the ADO work-item store for known issues, it must decide which bugs to
include. Without scoping, the query returns **every open bug in the entire ADO project**, including
bugs that belong to other products, services, or repositories hosted in the same project.

To avoid that noise, BuildMark automatically scopes the known-issues WIQL query to the **project**
area path by default. Azure DevOps creates a root area path for every project automatically, so this
default works correctly without any configuration for the vast majority of teams.

**Scoping summary:**

| `area-path` value | Behavior |
| :---------------- | :-------- |
| Not set (default) | Scoped to `{project}` (the project root area) |
| Explicit value (e.g. `MyProject\MyRepo`) | Scoped to that area path and all descendants |
| Empty string (`""`) | No scoping — queries all bugs in the ADO project |

**When to override `area-path`:**

- Your team's area hierarchy has sub-areas per repository or product (e.g. `MyProject\MyRepo`).
  Set `area-path: MyProject\MyRepo` to restrict known issues to that sub-area.
- A single area path spans multiple repositories and you want all of them included.
- You manage multiple ADO projects sharing a single BuildMark configuration and need per-project
  filtering that differs from the default.

**Example — custom area path:**

```yaml
connector:
  type: azure-devops
  azure-devops:
    url: https://dev.azure.com/myorg
    project: MyProject
    repository: MyRepo
    area-path: MyProject\TeamA\Backend   # bugs in this area and all sub-areas
```

**Example — disable area-path filtering (project-wide):**

```yaml
connector:
  type: azure-devops
  azure-devops:
    url: https://dev.azure.com/myorg
    project: MyProject
    repository: MyRepo
    area-path: ""   # no filter; returns all bugs in the ADO project
```

**Invalid area paths:**

If the configured `area-path` does not exist in Azure DevOps, the API returns an error and
BuildMark will fail with a message like:

```text
Error: No area nodes were found under 'MyProject\BadPath'. Verify the area path exists.
```

This message is extracted directly from the Azure DevOps API response. Check that the area path
is spelled correctly and that it has been created in the ADO project settings before running
BuildMark again.

## Report Sections

The `sections` sequence defines which sections appear in the generated build notes and in what
order. Each entry has two keys:

| Key | Description |
| :-- | :---------- |
| `id` | Unique identifier used to reference this section in routing rules. |
| `title` | Human-readable heading that appears in the generated report. |

Sections are rendered in the order they are listed. Any section that receives no items is omitted
from the output.

## Item Routing Rules

The `rules` sequence controls how individual work items are categorized into report sections.
Rules are evaluated in order and the **first matching rule wins**.

Each rule may contain:

| Key | Description |
| :-- | :---------- |
| `match` | Optional. Criteria to test against each item (see below). |
| `route` | Required. The section `id` to place matched items in, or `suppressed` to exclude them. |

### Match criteria

| Criterion | Description |
| :--- | :--- |
| `label` | A label name or list of label names. Matches if the item carries any of the listed labels. |
| `work-item-type` | A work-item type name or list of names (e.g., `Bug`, `Task`, `Epic`). |

Multiple criteria within a single `match` block are combined with AND logic - the item must satisfy
all specified criteria to match that rule.

A rule with no `match` key is a **catch-all** and matches every item that has not already been
routed by an earlier rule. Place the catch-all last to act as a default.

### The `suppressed` route

Setting `route: suppressed` excludes matched items from the report entirely. Use this to hide
internal tasks, dependency-update noise, or any other items that should not appear in the published
build notes.

## Report Options

The optional `report` section sets default report generation options. CLI arguments
override any values set here.

| Key | Description |
| :-- | :---------- |
| `file` | Default output file path for the generated report. |
| `depth` | Markdown heading depth (default: 1). A plain decimal integer of 1 or more. |
| `include-known-issues` | Set to `true` to include known issues by default. Plain `true` or `false` only. |

Example:

```yaml
report:
  file: docs/build_notes.md
  depth: 2
  include-known-issues: true
```

## YAML Syntax

BuildMark reads `.buildmark.yaml` as strict YAML 1.2 (the Core schema) and accepts no relaxed input:

- The file holds one document. A second document (a second `---`) is an error.
- A key that a mapping repeats is an error.
- A tag must be one of the Core schema (`!!str`, `!!int`, `!!float`, `!!bool`, `!!null`, `!!seq` and
  `!!map`) and must match what it tags (`!!int abc` is an error). A tag never converts a value, so
  `!!int` does not turn text into a number.
- `depth` and `include-known-issues` are read only as a plain decimal integer and a plain Core
  boolean (or the same plain value with the matching `!!int` or `!!bool` tag). A quoted value
  (`"true"`, even with a tag), a padded value, another spelling (`yes`, `on`, `tRuE`) or a different
  number format (`0x3`, `1_0`) is an error reported at the line of the value.
- The YAML 1.1 merge key (`<<`) is not supported and is reported as an unsupported key.

### Behavior changes

These inputs, which earlier versions accepted, are now rejected with an error at their line. The rule
behind each is the YAML 1.2 Core schema:

- A second document in the file (it was checked and then ignored). A configuration is one document.
- `include-known-issues: "true"`, `tRuE`, or `" true"`. A boolean is one of the six Core spellings,
  written plain.
- `depth: "3"` or `depth: " 3"`. An integer is plain decimal digits, with an optional sign.
- A tag that is not in the Core schema, such as `!foo` or `!!timestamp`. Only the Core tags resolve.
- A Core tag that does not match its value, such as `!!int abc` or `!!bool yes`. A tag must agree with
  the form of its value.

## Built-in Defaults

When no `.buildmark.yaml` file is present, BuildMark applies built-in default sections
and routing rules:

**Default sections:**

| Section ID | Title |
| :--- | :--- |
| `changes` | Changes |
| `bugs-fixed` | Bugs Fixed |
| `dependency-updates` | Dependency Updates |

**Default routing rules (evaluated in order):**

1. Labels `dependencies`, `renovate`, or `dependabot` → `dependency-updates`
2. Work-item type `Bug` → `bugs-fixed`
3. Labels `bug`, `defect`, or `regression` → `bugs-fixed`
4. Labels `internal` or `chore` → `suppressed`
5. Work-item types `Task` or `Epic` → `suppressed`
6. Catch-all → `changes`
