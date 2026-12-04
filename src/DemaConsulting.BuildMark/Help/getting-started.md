---
title: Getting started
summary: Install the tool, check that it works, and write first build notes.
aliases:
  - start
  - quickstart
  - examples
tags:
  - tutorial
order: 1
see-also:
  - command-line
  - build-notes
  - connectors
examples:
  - name: install-local
    kind: snippet
    language: shell
    save-as: install-local.sh
    description: Add the tool to the tool manifest of a repository.
    content: |
      dotnet new tool-manifest
      dotnet tool install --local DemaConsulting.BuildMark
  - name: run-in-ci
    kind: snippet
    language: shell
    save-as: run-in-ci.sh
    description: Restore the manifest tools in CI, then run the tool.
    content: |
      dotnet tool restore
      dotnet {{tool}} --build-version v1.2.3 --report build-notes.md
  - name: version
    kind: command
    language: shell
    description: Print the version and exit.
    content: '{{tool}} --version'
  - name: validate
    kind: command
    language: shell
    description: Run the built-in self-tests. Exits 0 when every test passes.
    content: '{{tool}} --validate'
    expect: 'Failed: 0'
  - name: topic
    kind: command
    language: shell
    description: Print a help topic, here the list of options.
    content: '{{tool}} help command-line'
    expect: '--build-version'
---
{{tool}} writes Markdown build notes for a Git repository hosted on GitHub or
Azure DevOps. It reads the history of the clone in the current folder, asks
the host for the pull requests, issues, and work items since the previous
version, and writes them to a report file.

1. Install it in your repository as a local tool (needs the .NET 10 SDK or
   later). A local tool runs as `dotnet {{tool}}`, as in every command below:

   ```shell
   dotnet new tool-manifest
   dotnet tool install --local DemaConsulting.BuildMark
   ```

2. Check that it works. The first command prints the version. The second runs
   the self-tests on built-in sample data, without network access, and exits 0
   when all pass (more in [[self-validation]]):

   ```shell
   dotnet {{tool}} --version
   dotnet {{tool}} --validate
   ```

3. Write build notes. Run it in a clone of the repository that has an origin
   remote, with an access token for GitHub or Azure DevOps (more in
   [[connectors]]):

   ```shell
   dotnet {{tool}} --build-version v1.2.3 --report build-notes.md
   ```

   The report lists the changes since the previous version (more in
   [[build-notes]]). An optional .buildmark.yaml file sets the sections and
   routing rules (more in [[configuration]]).

The other topics write commands as `{{tool}} ...`, the global form; with a
local tool, start them with `dotnet {{tool}}`. Print a topic with
`{{tool}} help TOPIC`, find one with `{{tool}} help --search WORDS`, and add
--json to get any help answer as JSON.

## Install details

Skip `dotnet new tool-manifest` when .config/dotnet-tools.json already exists,
and commit that file. In CI, set up .NET 10 first when the runner has an older
one (for example actions/setup-dotnet with `dotnet-version: 10.x`), then
restore the tools and run them with the `dotnet` prefix:

```shell
dotnet tool restore
dotnet {{tool}} --build-version v1.2.3 --report build-notes.md
```

For one machine, install it globally with
`dotnet tool install -g DemaConsulting.BuildMark` and run it as {{tool}},
without the `dotnet` prefix. This help describes {{tool}} {{version}}.
