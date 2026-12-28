### BuildMarkConfigReader

![Configuration Structure](ConfigurationView.svg)

#### Purpose

`BuildMarkConfigReader` is a static utility class responsible for reading and deserializing
the optional `.buildmark.yaml` file from the repository root. It uses the SharpYaml library's
node tree to parse YAML content, then walks the resulting node tree
to produce a strongly-typed `BuildMarkConfig` object. The class always returns a
`ConfigurationLoadResult` and never throws; parse errors and validation warnings are captured
as `ConfigurationIssue` records within the result. The class is partial: the part in
`BuildMarkConfigReader.Yaml.cs` holds everything that depends on how SharpYaml loads text (the
fixed limits, the checks that the node tree does not make, and the conversion of positions and
failures), and the part in `BuildMarkConfigReader.cs` reads the node tree.

#### Data Model

N/A — `BuildMarkConfigReader` is a static utility class with no instance state.

#### Key Methods

**ReadAsync(path)**: Reads and deserializes the `.buildmark.yaml` file at the given path.

- *Parameters*: `string path` — a repository root directory or a direct `.buildmark.yaml` file
  path.
- *Returns*: `Task<ConfigurationLoadResult>` — always returns a result; never throws.
- *Preconditions*: `path` must be a valid file system path string (either an existing directory
  or a file path).
- *Postconditions*: If the file is absent, `Config = null` and `Issues` is empty. If parsing
  fails, `Config = null` and `Issues` contains one or more `Error`-severity records. If the file
  is valid, `Config` is a fully populated `BuildMarkConfig` and `Issues` contains any warnings
  collected during the walk.

Resolves `path` to the `.buildmark.yaml` file via `ResolveFilePath` (appending `.buildmark.yaml` when `path` is a
directory). Reads file content asynchronously, then passes it to `LoadDocument`, which reads the whole text as parsing
events first (a syntax error, a second document, a repeated key, an alias of an unknown anchor, a tag outside the Core
schema, and a Core tag that does not match its value are refused) and then builds the node tree of the document with a
nesting limit of 64 levels and an alias expansion limit of 100,000 nodes. An empty or comment-only file returns a result
with a default `BuildMarkConfig` and no issues. On a `YamlException`, the line of the exception's start position and its
reason are captured as an `Error`-severity `ConfigurationIssue` and a `null`-config result is returned. For a successful
parse, `ParseDocument` dispatches each top-level YAML key to a dedicated private parser that populates the corresponding
data record; unrecognized keys and invalid node types produce `Error`-severity issues. Scalar fields are read through
`ReadScalarValue`, which reports a mapping or sequence value as an `Error`-severity issue at the value's line (for
example `Connector type must be a scalar value.`) instead of reading it as an empty string. The `report` `depth` and
`include-known-issues` values are typed: `TryReadInt` and `TryReadBool` accept only a scalar written plain, with no tag
(or with the matching `!!int` or `!!bool` tag), a decimal integer or one of the six Core booleans, and anything else (a
quoted or padded value, `tRuE`, `yes`) is an `Error`-severity issue at the value's line. The YAML merge key `<<` is an
ordinary key and is reported as an unsupported key. A section whose `id` or `title` was reported as non-scalar is not
also reported as missing that field. If any errors were collected, `Config` is returned as `null`.

#### Error Handling

`ReadAsync` never throws. All `YamlException` parse errors are caught and converted to `ConfigurationIssue` records with
`Severity = Error`. A text nested beyond the fixed limit or whose aliases expand beyond the fixed limit is reported the
same way, as is a second document, a repeated key, an alias of an unknown anchor, or a tag that is outside the Core
schema or does not match its value. Node-walk failures — including invalid node types for structural blocks and scalar
fields, and unsupported configuration keys — also produce `Error`-severity issues. When any error-severity issue is
present, `Config` is `null` in the returned result.

#### Dependencies

- **SharpYaml** — provides `YamlSerializer`, `YamlElement`, `YamlMapping`, `YamlSequence`,
  `YamlValue`, the parsing events, and `YamlException` used for YAML parsing.
- **BuildMarkConfig** — produced and returned when parsing succeeds.
- **ConfigurationLoadResult** — always returned as the result of `ReadAsync`.
- **ConfigurationIssue** — created for each parse error or validation warning.
- **ConnectorConfig** — produced by the connector YAML block parser.
- **ReportConfig** — produced by the report YAML block parser.
- **SectionConfig** — produced by the sections YAML sequence parser.
- **RuleConfig** — produced by the rules YAML sequence parser.

#### Callers

- **Program** — calls `ReadAsync(Environment.CurrentDirectory)` via `LoadConfiguration()`.
