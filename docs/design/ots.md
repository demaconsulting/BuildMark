# OTS Integration Design

BuildMark relies on off-the-shelf (OTS) software items that fall into two groups: the runtime
libraries compiled into the shipped tool, and the tools and frameworks that build, test, analyze,
and document it. This chapter describes the overall OTS integration strategy and introduces each
item's role.

## OTS Categories

OTS items fall into two categories:

- **Runtime OTS items** are linked into the tool and ship in its package: YamlDotNet,
  GraphQL.Client, DemaConsulting.HelpCards, and DemaConsulting.TestResults. They are the `part`
  usages of `BuildMarkSystem` from `docs/sysml2/model/ots.sysml`, and each is used by one unit:
  YamlDotNet by the `BuildMarkConfigReader` unit of the Configuration subsystem, GraphQL.Client by
  the `GitHubGraphQLClient` unit of the GitHub subsystem, DemaConsulting.HelpCards by the
  `HelpCommand` unit of the Cli subsystem, and DemaConsulting.TestResults by the `Validation` unit
  of the SelfTest subsystem. No library's types appear in any public signature, so an upgrade or
  replacement affects only that unit. Their design documents are in `ots/`.
- **OTS tools** build, test, analyze, and document BuildMark but never ship. They are the parts of
  the `Toolchain` in `docs/sysml2/model/tools.sysml`, and their design documents are in
  `ots/tools/`:

![OTS Tools](ToolchainView.svg)

The OTS tools fall into four functional groups:

- **Test framework** — the xUnit packages referenced by the test project and consumed by
  `dotnet test`.
- **Build pipeline tools** — VersionMark, SarifMark, SonarMark, SonarScanner, ReviewMark,
  ReqStream, and FileAssert are dotnet local tools invoked by the GitHub Actions workflow and, for
  linting, by `lint.ps1`. Each performs one compliance step such as recording tool versions,
  submitting or publishing quality analyses, or enforcing review and traceability coverage.
- **Lint tools** — YamlLint (YAML formatting), TextLint (spelling), LintMark (Markdown
  formatting), and SysML2Tools (model checking) are dotnet local tools run by `lint.ps1` in the
  quality-checks job; YamlLint and LintMark also apply their fixes through `fix.ps1`.
- **Document generation** — Pandoc converts Markdown to HTML, CanvasNet draws the diagrams as a
  Pandoc filter, SysML2Tools renders the architecture views, and WeasyPrint converts HTML to PDF;
  all are dotnet local tools.

The previously released BuildMark tool, pinned in `.config/dotnet-tools.json`, generates the
build notes of this repository. It is the repository's own package rather than a third-party
tool, so it is documented as its own OTS item in `ots/` and is not part of the `Toolchain`.

## OTS Item Summary

| OTS Item | Category | Role |
| :--- | :--- | :--- |
| DemaConsulting.HelpCards | Runtime | Serves the built-in `help` command from embedded help cards |
| DemaConsulting.TestResults | Runtime | Writes the self-validation results as TRX or JUnit XML |
| GraphQL.Client | Runtime | Queries the GitHub GraphQL API for repository data |
| YamlDotNet | Runtime | Parses the optional `.buildmark.yaml` configuration file |
| BuildMark | Previous release | Generates the build-notes report from repository metadata |
| CanvasNet | Tool | Draws the Mermaid diagrams of the documents as a Pandoc filter |
| FileAssert | Tool | Validates the generated HTML, PDF, and SVG documents |
| LintMark | Tool | Checks the formatting of the Markdown files |
| Pandoc | Tool | Converts Markdown document collections to HTML |
| ReqStream | Tool | Enforces requirements traceability against TRX test-result files |
| ReviewMark | Tool | Generates the review plan and review report from `.reviewmark.yaml` |
| SarifMark | Tool | Converts CodeQL SARIF results into a Markdown quality report |
| SonarMark | Tool | Generates a SonarCloud quality and security metrics report |
| SonarScanner | Tool | Submits the static analysis and coverage of the build to SonarCloud |
| SysML2Tools | Tool | Checks the SysML2 model and renders its views to SVG |
| TextLint | Tool | Spell-checks the documentation, requirements, and source comments |
| VersionMark | Tool | Captures and publishes tool-version information for each CI job |
| WeasyPrint | Tool | Converts HTML documents to PDF for release artifacts |
| xUnit | Tool | Discovers, executes, and reports unit tests; produces TRX output |
| YamlLint | Tool | Checks and fixes the formatting of the YAML files |

## Per-Item Design

Detailed design for each OTS item is provided in the *Integration Design* section of that item
later in this document: first the runtime OTS items, then the previous BuildMark release, then the
OTS tools.

## Selection Criteria

OTS items are selected against the following criteria:

- **License compatibility**: the license must permit use in the build pipeline and, for the
  runtime libraries, redistribution in the BuildMark package without reciprocal obligations on
  this project's MIT-licensed source.
- **Active maintenance**: recent releases and an active public issue tracker.
- **Community adoption**: broad .NET community use, reducing abandonment risk.
- **Security track record**: vulnerabilities are disclosed and patched promptly.
- **Functional fit**: the item covers the required capability through a documented API or
  command-line interface without significant adapter code.

## Version Management Policy

Dotnet tools are pinned in `.config/dotnet-tools.json` and restored with `dotnet tool restore` at
the start of each CI job and by `lint.ps1`. NuGet package versions are pinned in the project
files. Version changes arrive through pull requests (including Dependabot) and must pass the full
build, test, lint, and documentation pipeline before merging. Version numbers are not recorded in
the design documentation; they are recorded by VersionMark in the build notes and in the
published SBOM.

## General Integration Approach

- **NuGet libraries** (YamlDotNet, GraphQL.Client, DemaConsulting.HelpCards,
  DemaConsulting.TestResults) — restored with the main project and called through their public APIs
  from one unit each: `BuildMarkConfigReader` converts every YamlDotNet result and exception into
  BuildMark configuration types, `GitHubGraphQLClient` converts every GraphQL.Client response and
  exception into lists of BuildMark values, `HelpCommand` answers the `help` command and returns its
  exit code, and `Validation` serializes its self-test results.
- **NuGet test framework** (xUnit) — referenced only by the test project; it never flows to the
  published package.
- **Dotnet tools** (all other items) — invoked as `dotnet <tool>` with documented command-line
  arguments. No wrapper code is written. A non-zero exit code fails the CI step, so any tool
  failure stops the pipeline before artifacts are published.

## Qualification Strategy

- **Integration tests**: YamlDotNet is qualified by the Configuration tests that load real YAML
  files through `BuildMarkConfigReader` (see *YamlDotNet Verification*), and GraphQL.Client by
  the `GitHubGraphQLClient` tests that query a mocked GitHub endpoint and by OTS tests that drive
  `GraphQLHttpClient` directly against it (see *GraphQL.Client Verification*).
  DemaConsulting.HelpCards is qualified by the `HelpCommand` unit tests and by the integration
  test that runs every help example against the built tool (see *DemaConsulting.HelpCards
  Verification*).
- **Self-validation**: BuildMark, VersionMark, SarifMark, SonarMark, ReviewMark, ReqStream,
  FileAssert, YamlLint, TextLint, LintMark, SysML2Tools, and CanvasNet run `--validate` in CI and
  write TRX results consumed by ReqStream. DemaConsulting.TestResults is qualified by the
  `Validation` tests that write real TRX and JUnit files (see *DemaConsulting.TestResults
  Verification*).
- **Analysis submission**: SonarScanner has no self-validation; FileAssert checks after its `end`
  step that it recorded the analysis task it submitted to SonarCloud.
- **Downstream assertion**: Pandoc and WeasyPrint outputs are checked by FileAssert for every
  document collection, and FileAssert asserts that SysML2Tools rendered every declared design view.
- **Implicit qualification**: xUnit is qualified by the passing of the full test suite on every
  supported platform.
