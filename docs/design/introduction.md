# Introduction

This document provides the detailed design for BuildMark — a .NET command-line tool that
generates markdown build notes from Git repository metadata, including GitHub and Azure DevOps
repositories. It covers local software items (systems, subsystems, and units) and the OTS
software items they consume.

## Purpose

The purpose of this document is to define the design for each software item in BuildMark —
full architectural and detailed design for local items (systems, subsystems, and units), and
integration and usage design for OTS software items. A reviewer should be able to understand
how each item satisfies its requirements without reading source code. The document does not
restate requirements; it explains how they are realized.

## Scope

This document covers the following software items:

Local items:

- **BuildMark**: system, subsystem, and unit design for all local components.

Runtime OTS items, linked into the tool and shipped with it (integration and usage design; see
*OTS Integration Design*):

- **YamlDotNet** — YAML parsing library used by the Configuration subsystem.
- **GraphQL.Client** — GraphQL client library used by the GitHub subsystem.
- **DemaConsulting.HelpCards** — help card library used by the Cli subsystem.
- **DemaConsulting.TestResults** — test-result serialization library used by the SelfTest subsystem.

The previously released **BuildMark** tool, which generates this repository's build notes.

OTS tools, which build, test, and document BuildMark but never ship (the `Toolchain` in
`docs/sysml2/model/tools.sysml`):

- **CanvasNet** — diagram drawing tool used as a Pandoc filter.
- **FileAssert** — generated document assertion tool.
- **LintMark** — Markdown formatting checker.
- **Pandoc** — Markdown-to-HTML document conversion tool.
- **ReqStream** — requirements traceability tool.
- **ReviewMark** — file review enforcement tool.
- **SarifMark** — SARIF report generation tool.
- **SonarMark** — SonarCloud report generation tool.
- **SysML2Tools** — SysML2 model checker and diagram renderer.
- **TextLint** — spell checker.
- **VersionMark** — tool version capture tool.
- **WeasyPrint** — HTML-to-PDF renderer.
- **xUnit** — unit testing framework.
- **SonarScanner** — SonarCloud static analysis scanner.
- **YamlLint** — YAML linter and auto-fixer.

The following topics are out of scope:

- External library internals
- Build pipeline configuration
- Deployment and packaging
- Test projects

## Software Structure

The software structure is modeled in SysML2 under `docs/sysml2/` and rendered to the
diagram below by SysML2Tools as part of the build pipeline. AI agents should query the
SysML2 model directly (see the `sysml2tools-query` skill) rather than parsing this
diagram or the prose below.

![Software Structure](SoftwareStructureView.svg)

The diagram below complements the structure view by showing how data flows at run time:
the configuration file, the local Git clone, and GitHub or Azure DevOps data pass through
the Cli, Configuration, Version, RepoConnectors, and BuildNotes subsystems to produce the
markdown build notes report.

![BuildMark architecture: inputs (configuration file, Git clone, and GitHub or Azure DevOps data)
flow through the Cli, Configuration, Version, RepoConnectors, and BuildNotes subsystems
into a markdown build notes report](architecture.svg)

## Folder Layout

- **src/** - source files and projects
  - **DemaConsulting.BuildMark/** - BuildMark system source
    - **Cli/** - Cli subsystem, including the built-in `help` command
    - **Help/** - built-in help cards (Markdown with front matter), embedded in the assembly
    - **BuildNotes/** - BuildNotes subsystem
    - **SelfTest/** - SelfTest subsystem
    - **Utilities/** - Utilities subsystem
    - **Version/** - Version subsystem
    - **Configuration/** - Configuration subsystem
    - **RepoConnectors/** - RepoConnectors subsystem
      - **GitHub/** - GitHub subsystem
      - **AzureDevOps/** - AzureDevOps subsystem
      - **Mock/** - Mock subsystem

## Companion Artifact Structure

Each local software item has corresponding artifacts in parallel directory trees:

- Requirements: `docs/reqstream/build-mark.yaml`, `docs/reqstream/build-mark/.../{item}.yaml`
- Design: `docs/design/build-mark.md`, `docs/design/build-mark/.../{item}.md`
- Verification: `docs/verification/build-mark.md`, `docs/verification/build-mark/.../{item}.md`
- Source: `src/DemaConsulting.BuildMark/.../{Item}.cs`
- Tests: `test/DemaConsulting.BuildMark.Tests/.../{Item}Tests.cs`

Runtime OTS items have integration and usage design documentation parallel to system folders, and
OTS tools in an `ots/tools/` subfolder:

- Requirements: `docs/reqstream/ots/{ots-name}.yaml`, `docs/reqstream/ots/tools/{tool-name}.yaml`
- Design: `docs/design/ots/{ots-name}.md`, `docs/design/ots/tools/{tool-name}.md`
- Verification: `docs/verification/ots/{ots-name}.md`, `docs/verification/ots/tools/{tool-name}.md`

Review-sets: defined in `.reviewmark.yaml`

## References

- [BuildMark releases](https://github.com/demaconsulting/BuildMark/releases) — compiled user
  guide and documentation
