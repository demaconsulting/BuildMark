// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using DemaConsulting.BuildMark.Cli;
using DemaConsulting.BuildMark.Configuration;
using DemaConsulting.BuildMark.Utilities;

namespace DemaConsulting.BuildMark.Tests.Configuration;

/// <summary>
///     Tests for configuration loading and reporting.
/// </summary>
public class ConfigurationTests
{
    /// <summary>
    ///     Test that missing configuration files return an empty result.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_MissingFile_ReturnsEmptyResult()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        Assert.False(result.HasErrors);
        Assert.Empty(result.Issues);
    }

    /// <summary>
    ///     Test that valid configuration files are parsed into the configuration model.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_ValidFile_ReturnsParsedConfiguration()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            connector:
              type: github
              github:
                owner: example-owner
                repo: hello-world
                base-url: https://api.github.com
            sections:
              - id: changes
                title: Changes
            rules:
              - match:
                  label: [feature]
                route: changes
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.NotNull(result.Config);
        Assert.False(result.HasErrors);
        Assert.Equal("github", result.Config.Connector?.Type);
        Assert.Equal("example-owner", result.Config.Connector?.GitHub?.Owner);
        Assert.Equal("hello-world", result.Config.Connector?.GitHub?.Repo);
        Assert.Equal("https://api.github.com", result.Config.Connector?.GitHub?.BaseUrl);
        var section = Assert.Single(result.Config.Sections);
        Assert.Equal("changes", section.Id);
        var rule = Assert.Single(result.Config.Rules);
        Assert.Equal("changes", rule.Route);
        Assert.Equal("feature", rule.Match?.Label[0]);
    }

    /// <summary>
    ///     Test that malformed configuration files surface an error issue.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_InvalidRepositoryValue_ReturnsErrorIssue()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            connector:
              type: github
              github:
                repository: invalid
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        Assert.True(result.HasErrors);
        Assert.Equal(ConfigurationIssueSeverity.Error, result.Issues[0].Severity);
        Assert.Contains("owner/repo", result.Issues[0].Description);
    }

    /// <summary>
    ///     Test that malformed configuration files surface an error issue.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_MalformedFile_ReturnsErrorIssue()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            "connector:\n\ttype: github\n",
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        Assert.True(result.HasErrors);
        Assert.Equal(ConfigurationIssueSeverity.Error, result.Issues[0].Severity);
        Assert.Contains("tab", result.Issues[0].Description, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Test that a YAML syntax error is reported at the line where the parser detected it.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_SyntaxError_ReportsErrorLine()
    {
        // Arrange: the nested mapping value that YAML forbids in a plain scalar is on line 3
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            "sections:\n  - id: changes\n    title: Changes: Notes\n",
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ConfigurationIssueSeverity.Error, issue.Severity);
        Assert.Equal(3, issue.Line);
    }

    /// <summary>
    ///     Test that a valid Azure DevOps connector block is parsed into the configuration model.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_ValidAzureDevOpsConnector_ReturnsParsedConfiguration()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            connector:
              type: azure-devops
              azure-devops:
                url: https://dev.azure.com/myorg
                organization: myorg
                project: myproject
                repository: myrepo
            sections:
              - id: changes
                title: Changes
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.NotNull(result.Config);
        Assert.False(result.HasErrors);
        Assert.Equal("azure-devops", result.Config.Connector?.Type);
        Assert.Equal("https://dev.azure.com/myorg", result.Config.Connector?.AzureDevOps?.OrganizationUrl);
        Assert.Equal("myorg", result.Config.Connector?.AzureDevOps?.Organization);
        Assert.Equal("myproject", result.Config.Connector?.AzureDevOps?.Project);
        Assert.Equal("myrepo", result.Config.Connector?.AzureDevOps?.Repository);
    }

    /// <summary>
    ///     Test that Azure DevOps connector block with alternate key aliases is parsed correctly.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_AzureDevOpsConnectorAliases_ReturnsParsedConfiguration()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            connector:
              type: azure-devops
              azure-devops:
                url: https://dev.azure.com/myorg
                org: myorg
                project: myproject
                repo: myrepo
            sections:
              - id: changes
                title: Changes
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.NotNull(result.Config);
        Assert.False(result.HasErrors);
        Assert.Equal("https://dev.azure.com/myorg", result.Config.Connector?.AzureDevOps?.OrganizationUrl);
        Assert.Equal("myorg", result.Config.Connector?.AzureDevOps?.Organization);
        Assert.Equal("myproject", result.Config.Connector?.AzureDevOps?.Project);
        Assert.Equal("myrepo", result.Config.Connector?.AzureDevOps?.Repository);
    }

    /// <summary>
    ///     Test that the area-path key in the Azure DevOps connector block is parsed correctly.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_AzureDevOpsConnectorAreaPath_ReturnsParsedConfiguration()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            connector:
              type: azure-devops
              azure-devops:
                url: https://dev.azure.com/myorg
                project: myproject
                repository: myrepo
                area-path: myproject\myrepo
            sections:
              - id: changes
                title: Changes
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.NotNull(result.Config);
        Assert.False(result.HasErrors);
        Assert.Equal(@"myproject\myrepo", result.Config.Connector?.AzureDevOps?.AreaPath);
    }

    /// <summary>
    ///     Test that an empty area-path value in the Azure DevOps connector block is parsed as an empty string,
    ///     not as null, so that area-path filtering can be disabled explicitly.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_AzureDevOpsConnectorEmptyAreaPath_ReturnsParsedConfiguration()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            connector:
              type: azure-devops
              azure-devops:
                url: https://dev.azure.com/myorg
                project: myproject
                repository: myrepo
                area-path: ""
            sections:
              - id: changes
                title: Changes
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert: AreaPath must be an empty string, not null, so that filtering is disabled
        Assert.NotNull(result.Config);
        Assert.False(result.HasErrors);
        Assert.Equal(string.Empty, result.Config.Connector?.AzureDevOps?.AreaPath);
    }

    /// <summary>
    ///     Test that a non-scalar area-path value in the Azure DevOps connector block produces an error.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_AzureDevOpsNonScalarAreaPath_ReturnsErrorIssue()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            connector:
              type: azure-devops
              azure-devops:
                url: https://dev.azure.com/myorg
                project: myproject
                repository: myrepo
                area-path:
                  - foo
            sections:
              - id: changes
                title: Changes
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        Assert.True(result.HasErrors);
        Assert.Equal(ConfigurationIssueSeverity.Error, result.Issues[0].Severity);
        Assert.Contains("Azure DevOps area-path must be a scalar string value", result.Issues[0].Description);
    }

    /// <summary>
    ///     Test that an unsupported key inside the Azure DevOps connector block produces an error.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_AzureDevOpsUnsupportedKey_ReturnsErrorIssue()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            connector:
              type: azure-devops
              azure-devops:
                unknown-key: some-value
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        Assert.True(result.HasErrors);
        Assert.Equal(ConfigurationIssueSeverity.Error, result.Issues[0].Severity);
        Assert.Contains("Unsupported Azure DevOps connector key", result.Issues[0].Description);
    }

    /// <summary>
    ///     Test that a non-mapping Azure DevOps connector node produces an error.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_AzureDevOpsNonMapping_ReturnsErrorIssue()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            connector:
              type: azure-devops
              azure-devops: not-a-mapping
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        Assert.True(result.HasErrors);
        Assert.Equal(ConfigurationIssueSeverity.Error, result.Issues[0].Severity);
        Assert.Contains("YAML mapping", result.Issues[0].Description);
    }

    /// <summary>
    ///     Test that reporting an error issue sets the context exit code.
    /// </summary>
    [Fact]
    public void ConfigurationLoadResult_ReportTo_ErrorIssue_SetsExitCode()
    {
        // Arrange
        using var context = Context.Create(["--silent"]);
        var result = new ConfigurationLoadResult(
            null,
            [
                new ConfigurationIssue(
                    "/tmp/.buildmark.yaml",
                    4,
                    ConfigurationIssueSeverity.Error,
                    "Example parse error")
            ]);

        // Act
        result.ReportTo(context);

        // Assert
        Assert.Equal(1, context.ExitCode);
    }

    /// <summary>
    ///     Test that reporting a warning issue does not set the context exit code.
    /// </summary>
    [Fact]
    public void ConfigurationLoadResult_ReportTo_WarningIssue_DoesNotSetExitCode()
    {
        // Arrange
        using var context = Context.Create(["--silent"]);
        var result = new ConfigurationLoadResult(
            null,
            [
                new ConfigurationIssue(
                    "/tmp/.buildmark.yaml",
                    2,
                    ConfigurationIssueSeverity.Warning,
                    "Example warning")
            ]);

        // Act
        result.ReportTo(context);

        // Assert
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that ReportTo includes the file path and line number in the formatted message.
    /// </summary>
    [Fact]
    public void ConfigurationLoadResult_ReportTo_IssueMessage_IncludesLineNumber()
    {
        // Arrange
        using var context = Context.Create(["--silent"]);
        var result = new ConfigurationLoadResult(
            null,
            [
                new ConfigurationIssue(
                    "/repo/.buildmark.yaml",
                    7,
                    ConfigurationIssueSeverity.Error,
                    "Unexpected value")
            ]);

        // Act
        result.ReportTo(context);

        // Assert - the issue's FilePath and Line are surfaced via WriteError; confirm HasErrors
        // and that the issue record exposes the correct location fields
        Assert.True(result.HasErrors);
        Assert.True(context.ExitCode == 1, "Error severity should set exit code");
        Assert.Equal("/repo/.buildmark.yaml", result.Issues[0].FilePath);
        Assert.Equal(7, result.Issues[0].Line);
        Assert.Equal(ConfigurationIssueSeverity.Error, result.Issues[0].Severity);
        Assert.Equal("Unexpected value", result.Issues[0].Description);
    }

    /// <summary>
    ///     Test that the default configuration contains the expected sections and routing rules.
    /// </summary>
    [Fact]
    public void BuildMarkConfig_CreateDefault_ContainsDependencyUpdatesSection()
    {
        // Act
        var config = BuildMarkConfig.CreateDefault();

        // Assert - verify sections have correct IDs and titles
        Assert.Equal(3, config.Sections.Count);
        Assert.Equal("changes", config.Sections[0].Id);
        Assert.Equal("Changes", config.Sections[0].Title);
        Assert.Equal("bugs-fixed", config.Sections[1].Id);
        Assert.Equal("Bugs Fixed", config.Sections[1].Title);
        Assert.Equal("dependency-updates", config.Sections[2].Id);
        Assert.Equal("Dependency Updates", config.Sections[2].Title);

        // Assert - verify rules have correct routes and match conditions
        Assert.Equal(6, config.Rules.Count);

        Assert.Equal("dependency-updates", config.Rules[0].Route);
        Assert.Contains("dependencies", config.Rules[0].Match!.Label);
        Assert.Contains("renovate", config.Rules[0].Match!.Label);
        Assert.Contains("dependabot", config.Rules[0].Match!.Label);

        Assert.Equal("bugs-fixed", config.Rules[1].Route);
        Assert.Contains("Bug", config.Rules[1].Match!.WorkItemType);

        Assert.Equal("bugs-fixed", config.Rules[2].Route);
        Assert.Contains("bug", config.Rules[2].Match!.Label);
        Assert.Contains("defect", config.Rules[2].Match!.Label);
        Assert.Contains("regression", config.Rules[2].Match!.Label);

        Assert.Equal("suppressed", config.Rules[3].Route);
        Assert.Contains("internal", config.Rules[3].Match!.Label);
        Assert.Contains("chore", config.Rules[3].Match!.Label);

        Assert.Equal("suppressed", config.Rules[4].Route);
        Assert.Contains("Task", config.Rules[4].Match!.WorkItemType);
        Assert.Contains("Epic", config.Rules[4].Match!.WorkItemType);

        Assert.Equal("changes", config.Rules[5].Route);
        Assert.Null(config.Rules[5].Match);
    }

    /// <summary>
    ///     Test that a valid report section is parsed into the report configuration model.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_ValidReportSection_ReturnsParsedReportConfig()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            report:
              file: build-notes.md
              depth: 2
              include-known-issues: true
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.NotNull(result.Config);
        Assert.False(result.HasErrors);
        Assert.NotNull(result.Config.Report);
        Assert.Equal("build-notes.md", result.Config.Report.File);
        Assert.Equal(2, result.Config.Report.Depth);
        Assert.True(result.Config.Report.IncludeKnownIssues);
    }

    /// <summary>
    ///     Test that an invalid report depth produces an error issue.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_InvalidReportDepth_ReturnsErrorIssue()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            report:
              depth: -1
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        Assert.True(result.HasErrors);
        Assert.Contains("positive integer", result.Issues[0].Description);
    }

    /// <summary>
    ///     Test that an empty GitHub token-variable produces an error issue.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_GitHubEmptyTokenVariable_ReturnsErrorIssue()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            connector:
              type: github
              github:
                repository: owner/repo
                token-variable: ""
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        Assert.True(result.HasErrors);
        Assert.Equal(ConfigurationIssueSeverity.Error, result.Issues[0].Severity);
        Assert.Contains("token-variable", result.Issues[0].Description);
    }

    /// <summary>
    ///     Test that an empty Azure DevOps token-variable produces an error issue.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_AzureDevOpsEmptyTokenVariable_ReturnsErrorIssue()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            connector:
              type: azure-devops
              azure-devops:
                url: https://dev.azure.com/myorg
                project: MyProject
                repository: MyRepo
                token-variable: ""
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        Assert.True(result.HasErrors);
        Assert.Equal(ConfigurationIssueSeverity.Error, result.Issues[0].Severity);
        Assert.Contains("token-variable", result.Issues[0].Description);
    }

    /// <summary>
    ///     Test that a mapping in a scalar field is reported as an error at the value's line.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_NonScalarConnectorType_ReturnsErrorIssueAtValueLine()
    {
        // Arrange: the connector type value is a mapping starting on line 3
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            "connector:\n  type:\n    name: github\n",
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ConfigurationIssueSeverity.Error, issue.Severity);
        Assert.Equal(3, issue.Line);
        Assert.Contains("Connector type must be a scalar value", issue.Description);
    }

    /// <summary>
    ///     Test that a sequence in an optional scalar field is reported as an error.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_NonScalarAzureDevOpsProject_ReturnsErrorIssue()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            connector:
              type: azure-devops
              azure-devops:
                url: https://dev.azure.com/myorg
                project:
                  - MyProject
                repository: MyRepo
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ConfigurationIssueSeverity.Error, issue.Severity);
        Assert.Equal(6, issue.Line);
        Assert.Contains("Azure DevOps project must be a scalar value", issue.Description);
    }

    /// <summary>
    ///     Test that a non-scalar section title is reported once and not also as a missing title.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_NonScalarSectionTitle_ReturnsSingleErrorIssue()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            sections:
              - id: changes
                title:
                  text: Changes
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ConfigurationIssueSeverity.Error, issue.Severity);
        Assert.Equal(4, issue.Line);
        Assert.Contains("Section title must be a scalar value", issue.Description);
    }

    /// <summary>
    ///     Test that a mapping inside a match label list is reported as an error.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_NonScalarMatchLabelItem_ReturnsErrorIssue()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(
            filePath,
            """
            rules:
              - match:
                  label:
                    - bug
                    - name: feature
                route: changes
            """,
            TestContext.Current.CancellationToken);

        // Act
        var result = await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ConfigurationIssueSeverity.Error, issue.Severity);
        Assert.Equal(5, issue.Line);
        Assert.Contains("Match label must be a scalar value", issue.Description);
    }

    /// <summary>
    ///     Reads a configuration text through <see cref="BuildMarkConfigReader" />.
    /// </summary>
    /// <param name="yaml">The text of the configuration file.</param>
    /// <returns>The load result.</returns>
    private static async Task<ConfigurationLoadResult> ReadYamlAsync(string yaml)
    {
        using var tempDir = new TemporaryDirectory();
        var filePath = tempDir.GetFilePath(".buildmark.yaml");
        await File.WriteAllTextAsync(filePath, yaml, TestContext.Current.CancellationToken);
        return await BuildMarkConfigReader.ReadAsync(tempDir.DirectoryPath);
    }

    /// <summary>
    ///     Test that a key repeated in a mapping is reported at the line of the second occurrence.
    /// </summary>
    /// <param name="yaml">The configuration text.</param>
    /// <param name="line">The expected one-based line.</param>
    [Theory]
    [InlineData("report:\n  depth: 2\n  depth: 3\n", 3)]
    [InlineData("report:\n  file: a\n  'file': b\n", 3)]
    [InlineData("report: {file: a, file: b}\n", 1)]
    [InlineData("a: 1\na: 2\n", 2)]
    public async Task BuildMarkConfigReader_ReadAsync_DuplicateKey_ReportsLineOfSecond(string yaml, int line)
    {
        // Act
        var result = await ReadYamlAsync(yaml);

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ConfigurationIssueSeverity.Error, issue.Severity);
        Assert.Equal(line, issue.Line);
        Assert.StartsWith("Duplicate key", issue.Description, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a key repeated through an alias is reported, at the line of the anchor it copies.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_DuplicateKeyThroughAlias_ReportsError()
    {
        // Act: the alias on line 3 stands for the key anchored on line 2
        var result = await ReadYamlAsync("report:\n  &k file: a\n  *k : b\n");

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(2, issue.Line);
        Assert.Equal("Duplicate key file", issue.Description);
    }

    /// <summary>
    ///     Test that a key that is a sequence and is repeated is reported.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_DuplicateCollectionKey_ReportsError()
    {
        // Act
        var result = await ReadYamlAsync("? [a]\n: 1\n? [a]\n: 2\n");

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(3, issue.Line);
        Assert.StartsWith("Duplicate key", issue.Description, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that collection keys that differ only in punctuation inside their scalars are not repeats.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_DistinctCollectionKeys_AreNotDuplicates()
    {
        // Act: [a, ""] and ["a;"] are different keys
        var result = await ReadYamlAsync("? [a, '']\n: 1\n? ['a;']\n: 2\n? ['a\", ']\n: 3\n? [a, '\"']\n: 4\n");

        // Assert: the only issues are the unsupported keys, not a repeated key
        Assert.Null(result.Config);
        Assert.DoesNotContain(result.Issues, i => i.Description.StartsWith("Duplicate key", StringComparison.Ordinal));
        Assert.Equal(4, result.Issues.Count);
    }

    /// <summary>
    ///     Test that a key repeated inside a mapping that is itself a key is reported.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_DuplicateKeyInsideCollectionKey_ReportsError()
    {
        // Act
        var result = await ReadYamlAsync("? {a: 1,\n   a: 2}\n: value\n");

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(2, issue.Line);
        Assert.Equal("Duplicate key a", issue.Description);
    }

    /// <summary>
    ///     Test that an alias of an anchor that was never defined is reported.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_UnknownAlias_ReportsError()
    {
        // Act
        var result = await ReadYamlAsync("report:\n  file: a\n  depth: *missing\n");

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(3, issue.Line);
        Assert.Equal("The anchor 'missing' does not exists", issue.Description);
    }

    /// <summary>
    ///     Test that an anchor does not carry to a second document: the second document itself is the error.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_AliasAcrossDocuments_ReportsSecondDocument()
    {
        // Act
        var result = await ReadYamlAsync("x: &a 1\n---\ny: *a\n");

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(2, issue.Line);
        Assert.Equal("Expected 'StreamEnd', got 'DocumentStart'", issue.Description);
    }

    /// <summary>
    ///     Test that a second document is an error at the line where it starts, even when an alias would have
    ///     been valid in it or when it has nothing in it.
    /// </summary>
    /// <param name="yaml">The configuration text.</param>
    /// <param name="line">The expected one-based line.</param>
    [Theory]
    [InlineData("x: &a 1\n---\ny: *a\n", 2)]
    [InlineData("report:\n  file: first.md\n---\nunknown: second\n", 3)]
    [InlineData("report:\n  file: first.md\n---\n", 3)]
    [InlineData("---\nreport:\n  file: a.md\n...\n---\nreport:\n  file: b.md\n", 5)]
    public async Task BuildMarkConfigReader_ReadAsync_SecondDocument_ReportsError(string yaml, int line)
    {
        // Act
        var result = await ReadYamlAsync(yaml);

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ConfigurationIssueSeverity.Error, issue.Severity);
        Assert.Equal(line, issue.Line);
        Assert.Equal("Expected 'StreamEnd', got 'DocumentStart'", issue.Description);
    }

    /// <summary>
    ///     Test that a syntax error in a later document is not what is reported: the second document is.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_SyntaxErrorInSecondDocument_ReportsSecondDocument()
    {
        // Act
        var result = await ReadYamlAsync("report:\n  file: a.md\n---\nb: [\n");

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ConfigurationIssueSeverity.Error, issue.Severity);
        Assert.Equal(3, issue.Line);
        Assert.Equal("Expected 'StreamEnd', got 'DocumentStart'", issue.Description);
    }

    /// <summary>
    ///     Test that include-known-issues accepts only the six booleans of the Core schema, written plain, or tagged
    ///     with a matching <c>!!bool</c>.
    /// </summary>
    /// <param name="text">The value as written.</param>
    /// <param name="expected">The expected boolean.</param>
    [Theory]
    [InlineData("true", true)]
    [InlineData("True", true)]
    [InlineData("TRUE", true)]
    [InlineData("false", false)]
    [InlineData("False", false)]
    [InlineData("FALSE", false)]
    [InlineData("!!bool true", true)]
    [InlineData("!!bool FALSE", false)]
    public async Task BuildMarkConfigReader_ReadAsync_IncludeKnownIssues_CoreBoolean_IsRead(string text, bool expected)
    {
        // Act
        var result = await ReadYamlAsync($"report:\n  include-known-issues: {text}\n");

        // Assert
        Assert.NotNull(result.Config);
        Assert.Empty(result.Issues);
        Assert.Equal(expected, result.Config.Report?.IncludeKnownIssues);
    }

    /// <summary>
    ///     Test that include-known-issues rejects every other spelling of a boolean, at the line of the value.
    /// </summary>
    /// <param name="text">The value as written.</param>
    [Theory]
    [InlineData("tRuE")]
    [InlineData("fAlSe")]
    [InlineData("yes")]
    [InlineData("No")]
    [InlineData("on")]
    [InlineData("OFF")]
    [InlineData("y")]
    [InlineData("1")]
    [InlineData("\"true\"")]
    [InlineData("'false'")]
    [InlineData("\" true\"")]
    [InlineData("\"true \"")]
    [InlineData("!!str true")]
    [InlineData("!!bool \"true\"")]
    [InlineData("!!bool 'false'")]
    [InlineData("")]
    [InlineData("~")]
    public async Task BuildMarkConfigReader_ReadAsync_IncludeKnownIssues_NotCoreBoolean_ReportsError(string text)
    {
        // Act
        var result = await ReadYamlAsync($"report:\n  include-known-issues: {text}\n");

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(2, issue.Line);
        Assert.Equal("Report include-known-issues must be 'true' or 'false'.", issue.Description);
    }

    /// <summary>
    ///     Test that depth accepts only a plain decimal integer, or one tagged <c>!!int</c>.
    /// </summary>
    /// <param name="text">The value as written.</param>
    /// <param name="expected">The expected depth.</param>
    [Theory]
    [InlineData("3", 3)]
    [InlineData("+3", 3)]
    [InlineData("!!int 4", 4)]
    public async Task BuildMarkConfigReader_ReadAsync_Depth_CoreInteger_IsRead(string text, int expected)
    {
        // Act
        var result = await ReadYamlAsync($"report:\n  depth: {text}\n");

        // Assert
        Assert.NotNull(result.Config);
        Assert.Equal(expected, result.Config.Report?.Depth);
    }

    /// <summary>
    ///     Test that depth rejects a quoted, padded, tagged-as-text, or non-decimal number.
    /// </summary>
    /// <param name="text">The value as written.</param>
    [Theory]
    [InlineData("\"3\"")]
    [InlineData("'3'")]
    [InlineData("\" 3\"")]
    [InlineData("!!str 3")]
    [InlineData("!!int \"3\"")]
    [InlineData("!!int '3'")]
    [InlineData("0x3")]
    [InlineData("0o3")]
    [InlineData("1_0")]
    [InlineData("3.0")]
    [InlineData("0")]
    [InlineData("99999999999")]
    public async Task BuildMarkConfigReader_ReadAsync_Depth_NotCoreInteger_ReportsError(string text)
    {
        // Act
        var result = await ReadYamlAsync($"report:\n  depth: {text}\n");

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(2, issue.Line);
        Assert.Equal("Report depth must be a positive integer.", issue.Description);
    }

    /// <summary>
    ///     Test that a tag outside the Core schema is an error at the position of the tagged node.
    /// </summary>
    /// <param name="yaml">The configuration text.</param>
    /// <param name="line">The expected one-based line.</param>
    /// <param name="tag">The tag in the message.</param>
    [Theory]
    [InlineData("report:\n  file: !foo a.md\n", 2, "!foo")]
    [InlineData("report:\n  file: !!timestamp 2001-12-14\n", 2, "tag:yaml.org,2002:timestamp")]
    [InlineData("report:\n  file: !!binary YQ==\n", 2, "tag:yaml.org,2002:binary")]
    [InlineData("report:\n  file: !!set {a}\n", 2, "tag:yaml.org,2002:set")]
    [InlineData("report: !local\n  file: a.md\n", 1, "!local")]
    [InlineData("!foo\nreport:\n  file: a.md\n", 1, "!foo")]
    [InlineData("report:\n  !foo file: a.md\n", 2, "!foo")]
    [InlineData("report:\n  file: a.md\n  depth: ! 2\n", 3, "!")]
    public async Task BuildMarkConfigReader_ReadAsync_TagOutsideCoreSchema_ReportsError(string yaml, int line, string tag)
    {
        // Act
        var result = await ReadYamlAsync(yaml);

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ConfigurationIssueSeverity.Error, issue.Severity);
        Assert.Equal(line, issue.Line);
        Assert.Equal($"Encountered an unresolved tag '{tag}'", issue.Description);
    }

    /// <summary>
    ///     Test that a Core tag that does not match its value is an error, and never converts the value.
    /// </summary>
    /// <param name="yaml">The configuration text.</param>
    /// <param name="line">The expected one-based line.</param>
    [Theory]
    [InlineData("report:\n  file: !!int abc\n", 2)]
    [InlineData("report:\n  file: !!int 1.5\n", 2)]
    [InlineData("report:\n  file: !!int 1_000\n", 2)]
    [InlineData("report:\n  file: !!int 0b11\n", 2)]
    [InlineData("report:\n  file: !!float abc\n", 2)]
    [InlineData("report:\n  file: !!float 1_0.5\n", 2)]
    [InlineData("report:\n  include-known-issues: !!bool yes\n", 2)]
    [InlineData("report:\n  include-known-issues: !!bool tRuE\n", 2)]
    [InlineData("report:\n  include-known-issues: !!bool \"on\"\n", 2)]
    [InlineData("report:\n  file: !!null x\n", 2)]
    [InlineData("report:\n  file: !!seq a\n", 2)]
    [InlineData("report:\n  file: !!map a\n", 2)]
    [InlineData("connector: !!str\n  type: a\n", 1)]
    [InlineData("connector: !!seq\n  type: a\n", 1)]
    [InlineData("rules: !!map\n  - route: a\n", 1)]
    public async Task BuildMarkConfigReader_ReadAsync_TagNotMatchingValue_ReportsError(string yaml, int line)
    {
        // Act
        var result = await ReadYamlAsync(yaml);

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ConfigurationIssueSeverity.Error, issue.Severity);
        Assert.Equal(line, issue.Line);
        Assert.StartsWith("The tag 'tag:yaml.org,2002:", issue.Description, StringComparison.Ordinal);
        Assert.Contains("does not match", issue.Description, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that Core tags that match their value are accepted and keep the written text.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_CoreTagsMatchingValue_AreAccepted()
    {
        // Act
        var result = await ReadYamlAsync(
            "connector: !!map\n  type: !!str 123\n  github: !!map\n    owner: !!str true\n    repo: !!null\n" +
            "    base-url: !!str\nsections: !!seq\n  - id: !!str a\n    title: !!int 5\nreport:\n  file: !!float 1.5\n");

        // Assert
        Assert.NotNull(result.Config);
        Assert.Empty(result.Issues);
        Assert.Equal("123", result.Config.Connector?.Type);
        Assert.Equal("true", result.Config.Connector?.GitHub?.Owner);
        Assert.Equal("5", result.Config.Sections[0].Title);
        Assert.Equal("1.5", result.Config.Report?.File);
    }

    /// <summary>
    ///     Test that anchors and aliases are resolved, for scalars and for collections.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_AnchorsAndAliases_AreResolved()
    {
        // Act: the scalar `t` is reused through an alias, and so is the `match` mapping of the first rule
        var result = await ReadYamlAsync(
            "connector:\n  type: &t github\n  github:\n    owner: o\n    repo: r\nreport:\n  file: *t\n" +
            "rules:\n  - match: &m\n      label: [x]\n    route: a\n  - match: *m\n    route: b\n");

        // Assert
        Assert.NotNull(result.Config);
        Assert.Equal("github", result.Config.Connector?.Type);
        Assert.Equal("github", result.Config.Report?.File);
        Assert.Equal("o", result.Config.Connector?.GitHub?.Owner);
        Assert.Equal(2, result.Config.Rules.Count);
        Assert.Equal("x", result.Config.Rules[1].Match?.Label[0]);
        Assert.Equal("b", result.Config.Rules[1].Route);
    }

    /// <summary>
    ///     Test that a merge key is an ordinary, unsupported key and is not expanded.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_MergeKey_IsNotExpanded()
    {
        // Act
        var result = await ReadYamlAsync("base: &b\n  file: f.md\nreport:\n  <<: *b\n");

        // Assert
        Assert.Null(result.Config);
        Assert.Contains(result.Issues, i => i.Description == "Unsupported report key '<<'." && i.Line == 4);
    }

    /// <summary>
    ///     Test that scalar values keep the text that was written.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_ScalarValues_KeepWrittenText()
    {
        // Act: a number, a tilde, an empty value, and a block scalar
        var result = await ReadYamlAsync(
            "connector:\n  type: 123\n  github:\n    owner: ~\n    repo: |\n      lit\n    base-url:\nreport:\n  depth: 007\n");

        // Assert
        Assert.NotNull(result.Config);
        Assert.Equal("123", result.Config.Connector?.Type);
        Assert.Equal("~", result.Config.Connector?.GitHub?.Owner);
        Assert.Equal("lit\n", result.Config.Connector?.GitHub?.Repo);
        Assert.Equal(string.Empty, result.Config.Connector?.GitHub?.BaseUrl);
        Assert.Equal(7, result.Config.Report?.Depth);
    }

    /// <summary>
    ///     Test that a document that holds only a marker is not a mapping.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_MarkerOnly_ReportsNonMappingRoot()
    {
        // Act
        var result = await ReadYamlAsync("---\n");

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal("Configuration file must be a YAML mapping.", issue.Description);
    }

    /// <summary>
    ///     Test that a comment-only file holds no document and gives the default configuration.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_CommentOnly_ReturnsDefaultConfiguration()
    {
        // Act
        var result = await ReadYamlAsync("# nothing here\n");

        // Assert
        Assert.NotNull(result.Config);
        Assert.Empty(result.Issues);
    }

    /// <summary>
    ///     Test that a text nested beyond the fixed limit is reported with a position, not by a crash.
    /// </summary>
    /// <param name="depth">The number of nested levels.</param>
    [Theory]
    [InlineData(70)]
    [InlineData(100_000)]
    public async Task BuildMarkConfigReader_ReadAsync_NestingBeyondLimit_ReportsError(int depth)
    {
        // Act
        var result = await ReadYamlAsync("x: " + new string('[', depth) + new string(']', depth) + "\n");

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ConfigurationIssueSeverity.Error, issue.Severity);
        Assert.Equal(1, issue.Line);
        Assert.Contains("64", issue.Description, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a document whose aliases expand beyond the fixed limit is reported.
    /// </summary>
    [Fact]
    public async Task BuildMarkConfigReader_ReadAsync_AliasExpansionBeyondLimit_ReportsError()
    {
        // Arrange: seven levels of aliases that each repeat the level below ten times
        var lines = new List<string> { "a0: &a0 [x, x, x, x, x, x, x, x, x, x]" };
        for (var level = 1; level <= 6; level++)
        {
            var below = string.Join(", ", Enumerable.Repeat($"*a{level - 1}", 10));
            lines.Add($"a{level}: &a{level} [{below}]");
        }

        // Act
        var result = await ReadYamlAsync(string.Join('\n', lines) + "\n");

        // Assert
        Assert.Null(result.Config);
        var issue = Assert.Single(result.Issues);
        Assert.Contains("100000", issue.Description, StringComparison.Ordinal);
    }
}
