## SharpYaml

### Verification Approach

SharpYaml is an OTS YAML parsing library used only by `BuildMarkConfigReader` to parse the
`.buildmark.yaml` configuration file. It is verified through the Configuration unit and subsystem
tests in `DemaConsulting.BuildMark.Tests`, which write real YAML files to a temporary directory and
load them through `BuildMarkConfigReader.ReadAsync`. SharpYaml is not mocked, so each test exercises
the library's parser, event reader, and node tree. SharpYaml is a runtime dependency on the critical
path of every configuration load, so it is verified by transitive evidence from these tests rather
than by a dedicated OTS test class: each scenario below names a specific test whose outcome can only
be correct if the library behaves as required. Source-line reporting is verified by the syntax-error,
repeated-key, and validation-error tests, which assert the reported line. The tests run on every
operating system and .NET version in the CI matrix. The version is a plain (minimum) version, so an upgrade that
changes a behavior fails these tests first and is then reviewed against the evidence below.

### Evidence

The tests run as part of `dotnet test` in `build.ps1` and in the CI `build` job. Their TRX results
are consumed by ReqStream to satisfy the SharpYaml OTS requirements.

### Test Scenarios

**SharpYaml parses a well-formed document**: A configuration file with nested mappings (`connector`,
`github`), a block sequence (`sections`, `rules`), and a flow sequence (`label: [feature]`) is loaded.
Every value must reach the parsed configuration with no issues. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_ValidFile_ReturnsParsedConfiguration` and
`Configuration_ReadAsync_ValidFile_ReturnsConfiguration` (requirement `BuildMark-OTS-SharpYaml-Parse`).

**SharpYaml resolves anchors and aliases**: A scalar and a mapping are each anchored and reused
through an alias, and the aliased values reach the configuration, confirming that SharpYaml resolves
aliases and keeps pairs in document order. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_AnchorsAndAliases_AreResolved` (requirement
`BuildMark-OTS-SharpYaml-Parse`).

**SharpYaml keeps scalar text**: A number, a tilde, an empty value, a block scalar, and a number with
leading zeros are read as the text that was written (`123`, `~`, the empty string, the lines of the
block, and `007`), confirming that SharpYaml presents the text of each scalar. This scenario is tested
by `BuildMarkConfigReader_ReadAsync_ScalarValues_KeepWrittenText` (requirement
`BuildMark-OTS-SharpYaml-Parse`).

**SharpYaml treats a merge key as an ordinary key**: A report block whose only entry is `<<: *b` is not
expanded: the key is reported as an unsupported key at its line, never silently ignored. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_MergeKey_IsNotExpanded` (requirement `BuildMark-OTS-SharpYaml-Parse`).

**SharpYaml rejects malformed YAML**: A configuration file indented with a tab is loaded. SharpYaml
must throw a `YamlException` whose reason identifies the tab, which BuildMark reports as an error issue
with no configuration. This scenario is tested by
`BuildMarkConfigReader_ReadAsync_MalformedFile_ReturnsErrorIssue` (requirement
`BuildMark-OTS-SharpYaml-SyntaxErrors`).

**SharpYaml reports the line of a syntax error**: A configuration file whose third line holds a mapping
value inside a plain scalar (`title: Changes: Notes`) is loaded. The single error issue must be reported
on line 3, confirming that the position of the `YamlException` is correct once converted to one-based.
This scenario is tested by `BuildMarkConfigReader_ReadAsync_SyntaxError_ReportsErrorLine` (requirement
`BuildMark-OTS-SharpYaml-SyntaxErrors`).

**SharpYaml reports a second document and invalid tags**: A second document is an error at the line where
it starts, whether it holds a valid mapping, a syntax error, an alias of an anchor of the first document,
or nothing at all. A tag outside the Core schema (`!foo`, `!!timestamp`, `!!binary`, `!`) is an error at
the tagged node, on a value, a key, or a collection. A Core tag that does not match its value (`!!int abc`,
`!!bool yes`, `!!null x`, `!!seq` on a scalar) is an error and never converts the value, and Core tags
that match are accepted and keep the written text. These scenarios are tested by
`BuildMarkConfigReader_ReadAsync_SecondDocument_ReportsError`,
`BuildMarkConfigReader_ReadAsync_SyntaxErrorInSecondDocument_ReportsSecondDocument`,
`BuildMarkConfigReader_ReadAsync_AliasAcrossDocuments_ReportsSecondDocument`,
`BuildMarkConfigReader_ReadAsync_TagOutsideCoreSchema_ReportsError`,
`BuildMarkConfigReader_ReadAsync_TagNotMatchingValue_ReportsError`, and
`BuildMarkConfigReader_ReadAsync_CoreTagsMatchingValue_AreAccepted` (requirement
`BuildMark-OTS-SharpYaml-SyntaxErrors`).

**SharpYaml reports node source lines**: A syntactically valid file with an unsupported key on line 3
is loaded. The validation error must be reported on line 3, confirming that the start position of a
node is correct and, once converted, one-based. A file whose `connector.type` value is a mapping
starting on line 3 reports the non-scalar value error on line 3, confirming the same for value nodes as
well as keys. These scenarios are tested by `Configuration_Issues_ValidationError_ReportsAccurateLine`
and `BuildMarkConfigReader_ReadAsync_NonScalarConnectorType_ReturnsErrorIssueAtValueLine` (requirement
`BuildMark-OTS-SharpYaml-NodeLocation`).

**SharpYaml positions a repeated key**: A key given twice is refused at the line of the second
occurrence, whether the repeat is plain, quoted, in a flow mapping, written through an alias (reported at
the line of the anchor it copies), a sequence, or inside a mapping that is itself a key. Collection keys
that differ only in the punctuation inside their scalars are not repeats. These scenarios are tested by
`BuildMarkConfigReader_ReadAsync_DuplicateKey_ReportsLineOfSecond`,
`BuildMarkConfigReader_ReadAsync_DuplicateKeyThroughAlias_ReportsError`,
`BuildMarkConfigReader_ReadAsync_DuplicateCollectionKey_ReportsError`,
`BuildMarkConfigReader_ReadAsync_DistinctCollectionKeys_AreNotDuplicates`, and
`BuildMarkConfigReader_ReadAsync_DuplicateKeyInsideCollectionKey_ReportsError` (requirement
`BuildMark-OTS-SharpYaml-NodeLocation`).

**SharpYaml positions an unknown alias**: An alias with no matching anchor fails at the line of the
alias. This scenario is tested by `BuildMarkConfigReader_ReadAsync_UnknownAlias_ReportsError`
(requirement `BuildMark-OTS-SharpYaml-NodeLocation`).

**SharpYaml refuses nesting beyond the limit**: A value nested 70 levels deep, with the nesting limit of
64, fails with a reason that names the limit, on the line of the value; a value nested 100,000 levels
deep fails the same way and the test process survives. These scenarios are tested by
`BuildMarkConfigReader_ReadAsync_NestingBeyondLimit_ReportsError` (requirement
`BuildMark-OTS-SharpYaml-Limits`).

**SharpYaml refuses alias expansion beyond the limit**: Seven levels of aliases, each repeating the level
below ten times, fail with a reason that names the limit of 100,000 nodes instead of building millions of
nodes. This scenario is tested by `BuildMarkConfigReader_ReadAsync_AliasExpansionBeyondLimit_ReportsError`
(requirement `BuildMark-OTS-SharpYaml-Limits`).
