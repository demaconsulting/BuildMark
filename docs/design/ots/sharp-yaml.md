## SharpYaml Integration Design

### Purpose

SharpYaml is a YAML parser for .NET. BuildMark uses it to parse the optional `.buildmark.yaml`
configuration file inside `BuildMarkConfigReader`. It is chosen because it exposes a node tree
(mappings, sequences, and scalars) and parsing events in which every node and every syntax error
carries a line and column, which is what the `ConfigurationIssue` records need; because the tree and
the events do not rely on reflection; and because it lets the reader bound what it reads: a nesting
limit, a limit on alias expansion, and the YAML 1.2 Core schema. It is faster and uses less memory
than the library it replaced, which has no limit on nesting (a deeply nested file overflows the
stack, which ends the process and cannot be caught). It is a runtime dependency that ships with the
tool.

### Features Used

- `YamlSerializer.Deserialize<YamlElement>(string, YamlSerializerOptions)` to build the node tree of
  the first document, with `MaxDepth`, `MaxAliasExpansion`, and `Schema = YamlSchemaKind.Core` set
  explicitly
- `YamlMapping`, `YamlSequence`, and `YamlValue` to traverse the root mapping and the structural
  blocks, and to read the written text of scalars
- The `Scalar`, `MappingStart`, and `SequenceStart` events of a node to obtain the zero-based start
  `Mark` (line and column) of each node for issue locations
- `Parser.CreateParser(TextReader, int)` and its events to read the whole text with the same nesting
  limit, without building a tree, to find a repeated key, an alias of an unknown anchor, and a syntax
  error in any document
- `YamlException` (`Reason` and `Start`) to catch every parse failure, including the ones that the
  reader raises itself, and convert it to an error `ConfigurationIssue`

Deliberately not used: the unbounded model loader (`YamlStream.Load`), which has no limit on alias
expansion; the overloads that take a `Stream`, which decode strictly and throw for a byte that is
not UTF-8; and the typed deserializer, which would make the reader reflection-dependent and hide
node positions.

### Integration Pattern

SharpYaml is consumed as an exact-pin package reference of the tool. `BuildMarkConfigReader` is the
only unit that uses it, with the YAML-loading part in `BuildMarkConfigReader.Yaml.cs`: each
`ReadAsync` reads the configuration text as events once, to find what the tree does not check, and
then builds the tree with the bounded deserializer, and the rest of `BuildMarkConfigReader` reads the
nodes by hand. No state is shared between reads and nothing needs disposal or initialization. No
SharpYaml type appears in any public signature, so callers see only BuildMark configuration types.

1. If the configuration file does not exist, SharpYaml is not invoked and an empty result is
   returned.
2. The file text is read with `File.ReadAllTextAsync` and given to SharpYaml as a string. The nesting
   limit is 64 levels, on the event parser and on the deserializer, and the alias expansion limit is
   100,000 nodes; both are stated explicitly because a fresh `YamlSerializerOptions` means the
   defaults of the library. The nesting limit is the only protection between a hostile file and a
   stack overflow.
3. `Deserialize` reads the first document and ignores the rest, even a malformed one, and it accepts
   a repeated key. The reader therefore reads the whole text as events first: a syntax error in any
   document fails the load, an alias must name an anchor defined earlier in its own document, and a
   repeated key in any mapping is refused with the position of the second occurrence (keys are
   compared by their text, plain or quoted, an alias of a scalar key included, and a sequence or
   mapping key by what it holds, written unambiguously; the keys of a mapping inside such a key are
   checked on their own; an alias is not a `NodeEvent` in SharpYaml, so it is checked
   explicitly). Only the first document is used.
4. A `YamlException` is converted to an error `ConfigurationIssue` using the line of its `Start` and
   its `Reason` for the text. The `Reason` is used rather than the message because the message
   starts with a position of its own. A syntax error is worded by SharpYaml; the repeated key and
   unknown alias reasons are worded by the reader.
5. A file with no document (empty or comment-only) produces a default `BuildMarkConfig`. The first
   document's root node must be a `YamlMapping`. Structural nodes are then checked for their
   expected type before they are read: the `connector`, `github`, `azure-devops`, and `report`
   blocks and each section, rule, and `match` entry must be mappings, and `sections` and `rules`
   must be sequences. A wrong structural node type or an unsupported key produces an error
   `ConfigurationIssue` at the line where the node starts; parsing continues so that all issues are
   reported together. `<<` is an ordinary key, not a merge.
6. Scalar fields must be `YamlValue` nodes, read as the text that was written. A mapping or sequence
   in a scalar field, such as `connector.type`, the GitHub and Azure DevOps connector settings,
   `sections[].id`, `sections[].title`, `rules[].route`, or an entry of a `match` `label` or
   `work-item-type` list, produces an error `ConfigurationIssue` at the value's line. Fields with
   their own value checks report a wrong node type through those checks: `area-path` (must be a
   scalar), `token-variable` (must be a non-empty string), and the `report` `file`, `depth`, and
   `include-known-issues` values.
7. Marks count from zero; the reader converts them to the one-based line of its issues in one place.
8. If any error issue was recorded the result carries a `null` configuration; otherwise it carries
   the parsed `BuildMarkConfig`.

The package version is an exact pin because the behavior that the reader relies on (the limits, the
reasons and positions of errors) can change between releases. An upgrade is a deliberate change that,
in the same change, reviews the license in the package SBOM and the license conclusion of the project
file, and updates this design, the OTS requirements, and the verification evidence.
