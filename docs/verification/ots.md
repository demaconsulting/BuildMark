# OTS Verification

This section documents the verification evidence for each Off-The-Shelf (OTS)
component used by BuildMark. OTS components are not developed in-house; their
requirements are verified through self-validation mechanisms, CI pipeline
execution, or other documented evidence rather than by unit or integration tests
written for this project.

Each OTS item chapter below identifies the component's required functionality,
the verification evidence used to satisfy each OTS requirement, and a coverage
mapping of OTS requirements to evidence.

Runtime OTS items (YamlDotNet, GraphQL.Client, DemaConsulting.HelpCards, and
DemaConsulting.TestResults) ship with the tool and are verified by tests in
`DemaConsulting.BuildMark.Tests` that use the real libraries. OTS tools never ship and are verified
by the evidence they produce in CI: their self-validation results (`--validate --results`), the
test run itself for xUnit, a FileAssert check of the submitted analysis for SonarScanner, which
has no self-validation, and, for SbomMark, a `verify` and `check` of the built package plus a
FileAssert check of its embedded SBOMs. Their verification documents are in `ots/tools/`.
