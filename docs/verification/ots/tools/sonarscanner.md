## SonarScanner

### Verification Approach

SonarScanner is an OTS build tool with no self-validation, so it is verified by the evidence of
its CI run. After the `dotnet dotnet-sonarscanner end` step, the CI `build` job runs FileAssert,
which asserts that the scanner wrote its `report-task.txt` file with the identifier of the
analysis task it submitted to SonarCloud. SonarMark then reports the quality gate of that analysis
in the Code Quality document.

### Evidence

The CI pipeline step `Assert SonarScanner analysis with FileAssert` in the `build` job executes,
on Windows, Ubuntu, and macOS:

```bash
dotnet fileassert --results artifacts/fileassert-sonarscanner-<os>.trx sonarscanner
```

The resulting TRX files are consumed by ReqStream to satisfy the SonarScanner OTS requirement.

### Test Scenarios

- *SonarScanner submits the analysis*: The scanner uploads the analysis of the build and records
  the submitted task (`ceTaskId=`) in `.sonarqube/**/report-task.txt`. This scenario is tested by
  `SonarScanner_AnalysisSubmitted`.
