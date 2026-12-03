## YamlLint Integration Design

### Purpose

YamlLint checks every YAML file of the repository (workflows, requirements, review, and tool
configuration) and repairs fixable formatting problems. It runs on .NET, so the toolchain needs no
Python environment.

### Features Used

- Checking the YAML files against the rules configured in `.yamllint.yaml`.
- Fixing formatting in place with `--fix`, used by `fix.ps1`.
- `--validate --results <trx>` self-validation.

### Integration Pattern

YamlLint is the dotnet local tool `DemaConsulting.YamlLint.Tool`, restored from
`.config/dotnet-tools.json` and configured by `.yamllint.yaml`, whose `ignore` globs exclude
vendored and generated YAML.

- `lint.ps1` runs `dotnet yamllint .`; any reported problem fails the lint gate.
- `fix.ps1` runs `dotnet yamllint --fix` on the changed YAML files, or on the whole repository.
- The `quality-checks` job runs `dotnet yamllint --validate --results
  artifacts/yamllint-self-validation.trx` before `lint.ps1`, so its results are the evidence for
  the YamlLint OTS requirements.
