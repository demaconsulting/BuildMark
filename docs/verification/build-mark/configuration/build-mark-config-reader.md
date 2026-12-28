### BuildMarkConfigReader

#### Verification Approach

`BuildMarkConfigReader` is verified with unit tests in `ConfigurationTests.cs`. Tests write
`.buildmark.yaml` files to temporary directories using `TemporaryDirectory` and call
`BuildMarkConfigReader.ReadAsync`, asserting on the returned `ConfigurationLoadResult`. The real
file system is used; no mocking is required. Tests cover valid GitHub and Azure DevOps
configurations, alias key support, token-variable validation, area-path parsing, and all malformed
input error paths. The YAML library behavior that the reader depends on (anchors and aliases,
repeated keys, a second document, tags, the nesting and alias limits) is verified by the tests listed in
the SharpYaml OTS verification document, which are also in `ConfigurationTests.cs`.

#### Test Environment

Tests write temporary `.buildmark.yaml` files to directories created by `TemporaryDirectory`.
Write access to the current working directory is required. No network access or external services
are needed.

#### Acceptance Criteria

- All unit tests in `ConfigurationTests.cs` targeting `BuildMarkConfigReader` pass with zero
  failures.

#### Test Scenarios

**BuildMarkConfigReader_ReadAsync_MissingFile_ReturnsEmptyResult**: `BuildMarkConfigReader.ReadAsync`
is called on a temporary directory containing no `.buildmark.yaml`. The result must have a null
`Config`, `HasErrors` false, and an empty `Issues` collection, confirming graceful handling of an
absent configuration file. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_MissingFile_ReturnsEmptyResult`.

**BuildMarkConfigReader_ReadAsync_ValidFile_ReturnsParsedConfiguration**: A `.buildmark.yaml` with
a GitHub connector block, one section, and one rule is written and read via
`BuildMarkConfigReader.ReadAsync`. The result must be non-null, free of errors, and correctly
reflect all connector fields, section id, and rule route. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_ValidFile_ReturnsParsedConfiguration`.

**BuildMarkConfigReader_ReadAsync_InvalidRepositoryValue_ReturnsErrorIssue**: A `.buildmark.yaml`
with `github.repository: invalid` (not in `owner/repo` format) is written and read via
`BuildMarkConfigReader.ReadAsync`. The result must have a null `Config`, `HasErrors` true, and an
issue description containing `"owner/repo"`. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_InvalidRepositoryValue_ReturnsErrorIssue`.

**BuildMarkConfigReader_ReadAsync_MalformedFile_ReturnsErrorIssue**: A `.buildmark.yaml`
containing a tab character (invalid YAML) is written and read via `BuildMarkConfigReader.ReadAsync`.
The result must have a null `Config`, `HasErrors` true, and an issue description containing
`"tab"` (case-insensitive). This scenario is tested by
`BuildMarkConfigReader_ReadAsync_MalformedFile_ReturnsErrorIssue`.

**BuildMarkConfigReader_ReadAsync_SyntaxError_ReportsErrorLine**: A `.buildmark.yaml` whose third
line contains a mapping value inside a plain scalar (`title: Changes: Notes`) is written and read
via `BuildMarkConfigReader.ReadAsync`. The result must have a null `Config` and a single error
issue on line 3, confirming that YAML syntax errors are reported at their source line. This
scenario is tested by `BuildMarkConfigReader_ReadAsync_SyntaxError_ReportsErrorLine`.

**BuildMarkConfigReader_ReadAsync_ValidAzureDevOpsConnector_ReturnsParsedConfiguration**: A
`.buildmark.yaml` with an Azure DevOps connector block using canonical keys (organization,
repository) is written and read via `BuildMarkConfigReader.ReadAsync`. All Azure DevOps fields
including `OrganizationUrl`, `Organization`, `Project`, and `Repository` must be parsed correctly.
This scenario is tested by
`BuildMarkConfigReader_ReadAsync_ValidAzureDevOpsConnector_ReturnsParsedConfiguration`.

**BuildMarkConfigReader_ReadAsync_AzureDevOpsConnectorAliases_ReturnsParsedConfiguration**: A
`.buildmark.yaml` with Azure DevOps connector using alias keys (`org`, `repo`) is written and read
via `BuildMarkConfigReader.ReadAsync`. All Azure DevOps fields must be populated correctly from the
alias keys, confirming alias support is equivalent to the canonical keys. This scenario is tested
by `BuildMarkConfigReader_ReadAsync_AzureDevOpsConnectorAliases_ReturnsParsedConfiguration`.

**BuildMarkConfigReader_ReadAsync_AzureDevOpsConnectorAreaPath_ReturnsParsedConfiguration**: A
`.buildmark.yaml` with an Azure DevOps connector block containing an `area-path` value is written
and read via `BuildMarkConfigReader.ReadAsync`. The `AreaPath` property must equal the configured
path string. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_AzureDevOpsConnectorAreaPath_ReturnsParsedConfiguration`.

**BuildMarkConfigReader_ReadAsync_AzureDevOpsConnectorEmptyAreaPath_ReturnsParsedConfiguration**: A
`.buildmark.yaml` with `azure-devops.area-path: ""` is written and read via
`BuildMarkConfigReader.ReadAsync`. The `AreaPath` property must equal `string.Empty` (not `null`),
confirming that an explicit empty value is preserved to disable area-path filtering. This scenario
is tested by
`BuildMarkConfigReader_ReadAsync_AzureDevOpsConnectorEmptyAreaPath_ReturnsParsedConfiguration`.

**BuildMarkConfigReader_ReadAsync_AzureDevOpsUnsupportedKey_ReturnsErrorIssue**: A `.buildmark.yaml`
with an unknown key inside the Azure DevOps connector block is written and read via
`BuildMarkConfigReader.ReadAsync`. The result must have a null `Config`, `HasErrors` true, and an
issue description containing `"Unsupported Azure DevOps connector key"`. This scenario is tested
by `BuildMarkConfigReader_ReadAsync_AzureDevOpsUnsupportedKey_ReturnsErrorIssue`.

**BuildMarkConfigReader_ReadAsync_AzureDevOpsNonMapping_ReturnsErrorIssue**: A `.buildmark.yaml`
where `azure-devops:` is a scalar value instead of a mapping is written and read via
`BuildMarkConfigReader.ReadAsync`. The result must have a null `Config`, `HasErrors` true, and an
issue description containing `"YAML mapping"`. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_AzureDevOpsNonMapping_ReturnsErrorIssue`.

**BuildMarkConfigReader_ReadAsync_GitHubEmptyTokenVariable_ReturnsErrorIssue**: A `.buildmark.yaml`
with `github.token-variable: ""` is written and read via `BuildMarkConfigReader.ReadAsync`. The
result must have a null `Config`, `HasErrors` true, and an issue description containing
`"token-variable"`. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_GitHubEmptyTokenVariable_ReturnsErrorIssue`.

**BuildMarkConfigReader_ReadAsync_AzureDevOpsEmptyTokenVariable_ReturnsErrorIssue**: A
`.buildmark.yaml` with `azure-devops.token-variable: ""` is written and read via
`BuildMarkConfigReader.ReadAsync`. The result must have a null `Config`, `HasErrors` true, and an
issue description containing `"token-variable"`. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_AzureDevOpsEmptyTokenVariable_ReturnsErrorIssue`.

**BuildMarkConfigReader_ReadAsync_AzureDevOpsNonScalarAreaPath_ReturnsErrorIssue**: A
`.buildmark.yaml` with `azure-devops.area-path` set to a YAML sequence instead of a scalar string
is written and read via `BuildMarkConfigReader.ReadAsync`. The result must have a null `Config`,
`HasErrors` true, and an issue description containing
`"Azure DevOps area-path must be a scalar string value"`. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_AzureDevOpsNonScalarAreaPath_ReturnsErrorIssue`.

**BuildMarkConfigReader_ReadAsync_NonScalarConnectorType_ReturnsErrorIssueAtValueLine**: A
`.buildmark.yaml` whose `connector.type` value is a mapping starting on line 3 is written and read
via `BuildMarkConfigReader.ReadAsync`. The result must have a null `Config` and a single error
issue on line 3 whose description contains `"Connector type must be a scalar value"`, confirming
that a non-scalar value in a scalar field is reported at its source line. This scenario is tested
by `BuildMarkConfigReader_ReadAsync_NonScalarConnectorType_ReturnsErrorIssueAtValueLine`.

**BuildMarkConfigReader_ReadAsync_NonScalarAzureDevOpsProject_ReturnsErrorIssue**: A
`.buildmark.yaml` whose `azure-devops.project` value is a sequence is written and read via
`BuildMarkConfigReader.ReadAsync`. The result must have a null `Config` and a single error issue on
the sequence's line whose description contains `"Azure DevOps project must be a scalar value"`,
confirming that optional scalar fields reject non-scalar values. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_NonScalarAzureDevOpsProject_ReturnsErrorIssue`.

**BuildMarkConfigReader_ReadAsync_NonScalarSectionTitle_ReturnsSingleErrorIssue**: A
`.buildmark.yaml` with a section whose `title` value is a mapping is written and read via
`BuildMarkConfigReader.ReadAsync`. The result must have a null `Config` and exactly one error issue,
whose description contains `"Section title must be a scalar value"`, confirming that the section is
not also reported as missing its title. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_NonScalarSectionTitle_ReturnsSingleErrorIssue`.

**BuildMarkConfigReader_ReadAsync_NonScalarMatchLabelItem_ReturnsErrorIssue**: A `.buildmark.yaml`
with a rule whose `match.label` list contains a mapping entry is written and read via
`BuildMarkConfigReader.ReadAsync`. The result must have a null `Config` and a single error issue on
the entry's line whose description contains `"Match label must be a scalar value"`, confirming that
list entries are validated rather than dropped. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_NonScalarMatchLabelItem_ReturnsErrorIssue`.

**BuildMarkConfigReader_ReadAsync_IncludeKnownIssues_CoreBoolean_IsRead**: A `.buildmark.yaml` whose
`report.include-known-issues` is each of `true`, `True`, `TRUE`, `false`, `False`, `FALSE`, or `true` or
`FALSE` with a `!!bool` tag is read. The value must reach `ReportConfig.IncludeKnownIssues` with no issues.
This scenario is tested by `BuildMarkConfigReader_ReadAsync_IncludeKnownIssues_CoreBoolean_IsRead`
(requirement `BuildMark-ConfigReader-CoreScalars`).

**BuildMarkConfigReader_ReadAsync_IncludeKnownIssues_NotCoreBoolean_ReportsError**: A `.buildmark.yaml`
whose `report.include-known-issues` is `tRuE`, `yes`, `on`, `1`, a quoted `"true"`, a padded `" true"`, a
`!!str` text, an empty value, or `~` is read. The result must have a null `Config` and a single error issue
on the value's line. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_IncludeKnownIssues_NotCoreBoolean_ReportsError` (requirement
`BuildMark-ConfigReader-CoreScalars`).

**BuildMarkConfigReader_ReadAsync_Depth_CoreInteger_IsRead**: A `.buildmark.yaml` whose `report.depth` is
`3`, `+3`, or `!!int 4` is read, and the number reaches `ReportConfig.Depth`. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_Depth_CoreInteger_IsRead` (requirement
`BuildMark-ConfigReader-CoreScalars`).

**BuildMarkConfigReader_ReadAsync_Depth_NotCoreInteger_ReportsError**: A `.buildmark.yaml` whose
`report.depth` is quoted, padded, tagged `!!str`, `0x3`, `0o3`, `1_0`, `3.0`, `0`, or too large is read.
The result must have a null `Config` and a single error issue on the value's line. This scenario is tested
by `BuildMarkConfigReader_ReadAsync_Depth_NotCoreInteger_ReportsError` (requirement
`BuildMark-ConfigReader-CoreScalars`).

**BuildMarkConfigReader_ReadAsync_SecondDocument_ReportsError**: A `.buildmark.yaml` with a second document
(valid, empty, or after a `...` end marker) is read. The result must have a null `Config` and a single error
issue, `Expected 'StreamEnd', got 'DocumentStart'`, on the line where the second document starts. This
scenario is tested by `BuildMarkConfigReader_ReadAsync_SecondDocument_ReportsError` (requirement
`BuildMark-ConfigReader-StrictYaml`).

**BuildMarkConfigReader_ReadAsync_TagOutsideCoreSchema_ReportsError**: A `.buildmark.yaml` with a tag
outside the Core schema on a value, a key, or a collection is read. The result must have a null `Config`
and a single error issue, `Encountered an unresolved tag`, on the line of the tagged node. This scenario is
tested by `BuildMarkConfigReader_ReadAsync_TagOutsideCoreSchema_ReportsError` (requirement
`BuildMark-ConfigReader-StrictYaml`).

**BuildMarkConfigReader_ReadAsync_TagNotMatchingValue_ReportsError**: A `.buildmark.yaml` with a Core tag
that does not match its node (`!!int abc`, `!!bool yes`, `!!seq` on a scalar, and so on) is read. The result
must have a null `Config` and a single error issue on the line of the tagged node. This scenario is tested
by `BuildMarkConfigReader_ReadAsync_TagNotMatchingValue_ReportsError` (requirement
`BuildMark-ConfigReader-StrictYaml`).

**BuildMarkConfigReader_ReadAsync_CoreTagsMatchingValue_AreAccepted**: A `.buildmark.yaml` whose nodes carry
Core tags that match them is read. It must load with no issues and every value must keep the text that was
written. This scenario is tested by `BuildMarkConfigReader_ReadAsync_CoreTagsMatchingValue_AreAccepted`
(requirement `BuildMark-ConfigReader-StrictYaml`).

**BuildMarkConfigReader_ReadAsync_MergeKey_IsNotExpanded**: A `.buildmark.yaml` whose `report` block holds
`<<: *b` is read. The key must be reported as an unsupported key at its line, never silently ignored. This
scenario is tested by `BuildMarkConfigReader_ReadAsync_MergeKey_IsNotExpanded` (requirement
`BuildMark-ConfigReader-StrictYaml`).
