## YamlLint

### Verification Approach

YamlLint is an OTS build tool. Verification is achieved through the tool's built-in
self-validation (`--validate`) executed in the CI pipeline, which writes its results to a TRX
file. The self-tests check that a file with rule violations is reported, that a clean file passes,
that the rule levels of the configuration file are honored, and that the fix mode repairs fixable
problems. YamlLint is also exercised on every run of `lint.ps1`.

### Evidence

The CI pipeline step `Run YamlLint self-validation` in the `quality-checks` job executes:

```bash
dotnet yamllint --validate --results artifacts/yamllint-self-validation.trx
```

The resulting TRX file is consumed by ReqStream to satisfy the YamlLint OTS requirements.

### Test Scenarios

- *YamlLint checks rules*: The self-validation checks that a file with violations is reported with
  exit code 1, that a clean file passes, and that the configuration file is honored. This scenario
  is tested by `YamlLintTool_LintDetectsProblems`, `YamlLintTool_LintAcceptsCleanFile`, and
  `YamlLintTool_LintHonorsConfiguration`.
- *YamlLint fixes formatting*: The self-validation checks that `--fix` repairs a file so it then
  lints clean. This scenario is tested by `YamlLintTool_FixRepairsProblems`.
