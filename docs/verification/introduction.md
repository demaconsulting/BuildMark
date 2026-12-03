# Introduction

This document describes how each software item in BuildMark is verified.

## Purpose

The purpose of this document is to describe how each software requirement for BuildMark is verified.
For each unit, subsystem, and OTS component it identifies the test class, test methods, mock or stub
dependencies, and the requirement identifiers that each test satisfies. The document provides a
traceable record of verification coverage that supports formal code review, compliance audit, and
ongoing maintenance.

## Scope

This document covers the verification design for the complete BuildMark system, including all
in-house subsystems and units and all Off-The-Shelf (OTS) components.

Local items verified in this document:

- **BuildMark** system: all subsystems and units listed below.
  - **Program** unit — entry point and execution orchestrator.
  - **Cli** subsystem — `Context` unit (command-line argument parser and I/O owner) and
    `HelpCommand` unit (built-in `help` command).
  - **BuildNotes** subsystem — `BuildInformation`, `ItemInfo`, and `WebLink` units.
  - **SelfTest** subsystem — `Validation` unit.
  - **Utilities** subsystem — `PathHelpers` and `ProcessRunner` units.
  - **Version** subsystem — `VersionComparable`, `VersionSemantic`, `VersionTag`, `VersionInterval`,
    `VersionIntervalSet`, and `VersionCommitTag` units.
  - **Configuration** subsystem — `BuildMarkConfig`, `BuildMarkConfigReader`,
    `ConfigurationLoadResult`, `ConfigurationIssue`, `ConnectorConfig`, `GitHubConnectorConfig`,
    `AzureDevOpsConnectorConfig`, `ReportConfig`, `SectionConfig`, `RuleConfig`, and
    `RuleMatchConfig` units.
  - **RepoConnectors** subsystem — `IRepoConnector`, `RepoConnectorBase`, `RepoConnectorFactory`,
    `ItemRouter`, `ItemControlsInfo`, and `ItemControlsParser` units, plus the **GitHub**,
    **AzureDevOps**, and **Mock** sub-subsystems.

Runtime OTS items verified in this document:

- **DemaConsulting.HelpCards** — help card library.
- **DemaConsulting.TestResults** — test-result serialization library.
- **GraphQL.Client** — GraphQL client library.
- **YamlDotNet** — YAML parsing library.

The previously released **BuildMark** tool (self-referential) is also verified in this document.

OTS tools verified in this document:

- **CanvasNet** — diagram drawing tool used as a Pandoc filter.
- **FileAssert** — file content assertion tool.
- **LintMark** — Markdown formatting checker.
- **Pandoc** — document conversion tool.
- **ReqStream** — requirements traceability tool.
- **ReviewMark** — code review enforcement tool.
- **SarifMark** — SARIF report generation tool.
- **SonarMark** — SonarCloud report generation tool.
- **SonarScanner** — SonarCloud static analysis scanner.
- **SysML2Tools** — SysML2 model checker and diagram renderer.
- **TextLint** — spell checker.
- **VersionMark** — tool version capture tool.
- **WeasyPrint** — HTML-to-PDF renderer.
- **xUnit** — unit testing framework.
- **YamlLint** — YAML linter and auto-fixer.

The following topics are out of scope:

- External library internals not listed above.
- Build pipeline configuration beyond the steps referenced as evidence.
- Deployment and packaging.

## Companion Artifact Structure

Local items have parallel artifacts in:

- Requirements: `docs/reqstream/build-mark.yaml`,
  `docs/reqstream/build-mark[/{subsystem-name}...]/{item}.yaml`
- Design: `docs/design/build-mark.md`, `docs/design/build-mark[/{subsystem-name}...]/{item}.md`
- Verification: `docs/verification/build-mark.md`,
  `docs/verification/build-mark[/{subsystem-name}...]/{item}.md`
- Source: `src/DemaConsulting.BuildMark[/{SubsystemName}...]/{Item}.cs`
- Tests: `test/DemaConsulting.BuildMark.Tests[/{SubsystemName}...]/{Item}Tests.cs`

Runtime OTS items have integration/usage design documentation parallel to system folders, and OTS
tools in an `ots/tools/` subfolder:

- Requirements: `docs/reqstream/ots/{ots-name}.yaml`, `docs/reqstream/ots/tools/{tool-name}.yaml`
- Design: `docs/design/ots/{ots-name}.md`, `docs/design/ots/tools/{tool-name}.md`
- Verification: `docs/verification/ots/{ots-name}.md`, `docs/verification/ots/tools/{tool-name}.md`

Shared Packages have integration/usage design documentation parallel to system and OTS folders:

- Requirements: `docs/reqstream/shared/{package-name}.yaml`
- Design: `docs/design/shared/{package-name}.md`
- Verification: `docs/verification/shared/{package-name}.md`

Review-sets: defined in `.reviewmark.yaml`

## References

- [BuildMark releases](https://github.com/demaconsulting/BuildMark/releases) —
  compiled design, requirements, and compliance documents.
