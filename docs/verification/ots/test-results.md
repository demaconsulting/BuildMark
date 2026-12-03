## DemaConsulting.TestResults

### Verification Approach

`DemaConsulting.TestResults` is an OTS runtime library used only by `Validation` to write the
self-validation results. It has no self-validation mode, so it is verified by the `Validation`
tests in `DemaConsulting.BuildMark.Tests`, which run the real self-validation with the real library
and check the files it writes. No mocking of the library is applied. The tests run on every
operating system and .NET version in the CI matrix.

### Evidence

The tests run as part of `dotnet test` in `build.ps1` and in the CI `build` job. Their TRX results
are consumed by ReqStream to satisfy the DemaConsulting.TestResults OTS requirements. The CI
`integration-test` job also writes the self-validation results of the built tool through the
library.

### Test Scenarios

- *TestResults writes TRX*: A `.trx` results path produces a TRX test run that names the
  self-validation. This scenario is tested by `Validation_Run_WithTrxResultsFile_WritesTrxFile`.
- *TestResults writes JUnit XML*: A `.xml` results path produces a JUnit `testsuites` document that
  names the self-validation. This scenario is tested by
  `Validation_Run_WithXmlResultsFile_WritesJUnitFile`.
