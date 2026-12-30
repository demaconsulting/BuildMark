## DemaConsulting.TestResults Integration Design

### Purpose

`DemaConsulting.TestResults` is a NuGet library produced by DEMA Consulting. It provides the
in-memory test-result model and the TRX and JUnit serializers that BuildMark uses to write its
self-validation results (`--validate --results <file>`).

### Classification

`DemaConsulting.TestResults` is produced by another repository with its own requirements and release
lifecycle, and BuildMark does not change it. It is linked into the tool and ships in its package, so
it is classified as a runtime OTS software item.

### Features Used

| Feature | Usage in BuildMark |
| --- | --- |
| `TestResults`, `TestResult`, `TestOutcome` | Collect the name and outcome of each self-validation test |
| `TrxSerializer.Serialize` | Writes the results as a TRX file for a `.trx` results path |
| `JUnitSerializer.Serialize` | Writes the results as JUnit XML for a `.xml` results path |

### Integration Pattern

`Validation` is the only unit that uses the library. It builds a `TestResults` collection while the
self-tests run, serializes it in the format selected by the extension of the results path, and
writes the text to that path. No TestResults type appears in any public signature. The package
version is a plain (minimum) version in the project file; upgrading it requires re-running the validation tests and a
review of this design.
