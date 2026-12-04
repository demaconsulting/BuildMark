---
title: Connectors and tokens
summary: How BuildMark reaches GitHub or Azure DevOps, and where it gets its token.
aliases:
  - github
  - azure-devops
  - azure
  - tokens
  - token
  - authentication
tags:
  - reference
order: 5
see-also:
  - configuration
  - troubleshooting
examples:
  - name: github-step
    kind: snippet
    language: yaml
    save-as: buildmark-github-step.yaml
    description: A GitHub Actions step that writes the build notes with the token of the job.
    content: |
      - name: Write build notes
        shell: bash
        env:
          GH_TOKEN: ${{ github.token }}
          BRANCH: ${{ github.ref_name }}
        run: dotnet buildmark --build-version "$BRANCH" --report build-notes.md
  - name: azure-step
    kind: snippet
    language: yaml
    save-as: buildmark-azure-step.yaml
    description: An Azure Pipelines step that writes the build notes with the token of the pipeline.
    content: |
      - script: dotnet buildmark --build-version $(Build.SourceBranchName) --report build-notes.md
        displayName: Write build notes
        env:
          SYSTEM_ACCESSTOKEN: $(System.AccessToken)
---
A connector reads the history of the repository from GitHub or Azure DevOps.
Both connectors run git to read the origin remote URL and the current commit,
so run {{tool}} in a clone that has an origin remote. In CI, pass the token in
an environment variable:

- GitHub Actions: Set `GH_TOKEN` to the token of the job (full step:
  [[#github-step]]).
- Azure Pipelines: Set `SYSTEM_ACCESSTOKEN` to the token of the pipeline (full
  step: [[#azure-step]]).

## Choice of connector

The first of these that applies picks the connector:

1. `connector.type: azure-devops` in .buildmark.yaml picks Azure DevOps.
2. The `TF_BUILD` environment variable (set in Azure Pipelines) picks Azure
   DevOps.
3. The `GITHUB_ACTIONS` or `GITHUB_WORKSPACE` environment variable picks
   GitHub.
4. An origin URL that contains dev.azure.com or visualstudio.com picks Azure
   DevOps.
5. Otherwise GitHub.

## GitHub

Without `token-variable`, the token comes from `GH_TOKEN`, then `GITHUB_TOKEN`,
then `gh auth token`. With it, only that variable is read, and a variable that
is not set or empty is an error.

The keys go below `connector.github` in .buildmark.yaml, and every key is
optional:

- `repository`: `owner/repo`, or the keys `owner` and `repo`. By default
  taken from the origin URL.
- `url`: The API base URL for GitHub Enterprise. GraphQL is then at
  `URL/api/graphql` (`URL/graphql` for api.github.com).
- `token-variable`: The environment variable that holds the token.

## Azure DevOps

Without `token-variable`, the token comes from `AZURE_DEVOPS_PAT`,
`AZURE_DEVOPS_TOKEN`, `AZURE_DEVOPS_EXT_PAT`, or `SYSTEM_ACCESSTOKEN`, in that
order, then from `az account get-access-token`. With it, only that variable is
read, and a variable that is not set or empty is an error.

The keys go below `connector.azure-devops`, and every key is optional:

- `url`, `project`, `repository`: The organization URL, the project, and the
  repository. By default taken from the origin URL.
- `area-path`: The area path that known issues are taken from. By default the
  project, and `""` for the whole project without a filter.
- `token-variable`: The environment variable that holds the token.
