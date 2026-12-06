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

using DemaConsulting.BuildMark.BuildNotes;
using DemaConsulting.BuildMark.Cli;
using DemaConsulting.BuildMark.RepoConnectors;
using DemaConsulting.BuildMark.RepoConnectors.Mock;
using DemaConsulting.BuildMark.Utilities;
using DemaConsulting.BuildMark.Version;

namespace DemaConsulting.BuildMark.Tests;

/// <summary>
///     Tests for the Program class.
/// </summary>
[Collection(ConsoleCollection.Name)]
public class ProgramTests
{
    /// <summary>
    ///     Test that the version property returns a valid version string.
    /// </summary>
    [Fact]
    public void Program_Version_ReturnsValidVersion()
    {
        // Retrieve version string from Program
        var version = Program.Version;

        // Verify version is not null or empty
        Assert.NotNull(version);
        Assert.False(string.IsNullOrWhiteSpace(version));
    }

    /// <summary>
    ///     Test that Run with version flag outputs version to console.
    /// </summary>
    [Fact]
    public void Program_Run_VersionFlag_OutputsVersionToConsole()
    {
        // Create context with version flag
        using var context = Context.Create(["-v"]);

        // Capture console output
        var originalOut = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            // Run program
            Program.Run(context);

            // Verify version is written to console
            var output = writer.ToString();
            Assert.Contains(Program.Version, output);
        }
        finally
        {
            // Restore console output
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with help flag outputs help message.
    /// </summary>
    [Fact]
    public void Program_Run_HelpFlag_OutputsHelpMessage()
    {
        AssertHelpFlagOutputsHelpMessage("-h");
    }

    /// <summary>
    ///     Test that Run with question-mark help flag outputs help message.
    /// </summary>
    [Fact]
    public void Program_Run_QuestionMarkFlag_OutputsHelpMessage()
    {
        AssertHelpFlagOutputsHelpMessage("-?");
    }

    /// <summary>
    ///     Test that Run with long help flag outputs help message.
    /// </summary>
    [Fact]
    public void Program_Run_LongHelpFlag_OutputsHelpMessage()
    {
        AssertHelpFlagOutputsHelpMessage("--help");
    }

    /// <summary>
    ///     Asserts that running the program with the specified help flag outputs the standard help message.
    /// </summary>
    /// <param name="helpFlag">The help flag to test (e.g. "-?", "-h", "--help").</param>
    private static void AssertHelpFlagOutputsHelpMessage(string helpFlag)
    {
        // Create context with the specified help flag
        using var context = Context.Create([helpFlag]);

        // Capture console output
        var originalOut = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            // Run program
            Program.Run(context);

            // Verify help is written to console
            var output = writer.ToString();
            Assert.Contains("Usage: buildmark", output);
            Assert.Contains("Options:", output);
            Assert.Contains("--lint", output);
            Assert.Contains($"{HelpCommand.ToolName} help [topic]", output);
            Assert.EndsWith(HelpCommand.Default.Footer, output.TrimEnd());
        }
        finally
        {
            // Restore console output
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Main prints an argument error as exactly 'Error: ' and the intended message.
    /// </summary>
    [Fact]
    public void Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName()
    {
        // Arrange: capture stderr
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with an invalid argument
            var result = Program.Main(["--invalid-argument"]);

            // Assert: exit code 1 and the message carries no "(Parameter 'args')" suffix
            Assert.Equal(1, result);
            Assert.Equal("Error: Unsupported argument '--invalid-argument'", errWriter.ToString().Trim());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main reports a file failure (a log file that cannot be opened) as one 'Error:' line with exit code 1.
    /// </summary>
    [Fact]
    public void Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne()
    {
        // Arrange: a file that stands where the folder of the log file must be; capture stderr
        using var tempDir = new TemporaryDirectory();
        var blockingFile = tempDir.GetFilePath("blocker.txt");
        File.WriteAllText(blockingFile, "not a folder");
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with a log file that cannot be created
            var result = Program.Main(["--log", Path.Combine(blockingFile, "tool.log")]);

            // Assert: Main's expected-error catch printed one 'Error:' line and returned 1
            var error = errWriter.ToString().Trim();
            Assert.Equal(1, result);
            Assert.StartsWith("Error: Failed to open log file", error, StringComparison.Ordinal);
            Assert.Single(error.Split('\n'));
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that the classification used by Main's expected-error catch includes every argument, file, data,
    ///     parser, and network failure type.
    /// </summary>
    /// <remarks>
    ///     Only the classification is verified here. Main's catch, stderr format, and exit code are verified end to
    ///     end by the Program_Main_* tests with an argument failure and a file failure.
    /// </remarks>
    [Fact]
    public void Program_IsExpectedError_ExpectedFailure_ReturnsTrue()
    {
        // Arrange: one failure of every expected kind, including IOException subclasses
        Exception[] failures =
        [
            new ArgumentException("message"),
            new InvalidOperationException("message"),
            new IOException("message"),
            new FileNotFoundException("message"),
            new DirectoryNotFoundException("message"),
            new UnauthorizedAccessException("message"),
            new FormatException("message"),
            new InvalidDataException("message"),
            new System.Text.Json.JsonException("message"),
            new YamlDotNet.Core.YamlException("message"),
            new HttpRequestException("message"),
            new GraphQL.Client.Http.GraphQLHttpRequestException(System.Net.HttpStatusCode.BadGateway, null!, "message")
        ];

        // Act & Assert: each is classed as an expected error
        Assert.All(failures, failure => Assert.True(Program.IsExpectedError(failure), failure.GetType().Name));
    }

    /// <summary>
    ///     Test that a programming fault is not classed as an expected error.
    /// </summary>
    [Fact]
    public void Program_IsExpectedError_UnexpectedFailure_ReturnsFalse()
    {
        // Arrange: a failure that indicates a defect, not bad input
        var exception = new NullReferenceException("message");

        // Act: classify the failure
        var expected = Program.IsExpectedError(exception);

        // Assert: it is not classed as expected, so it stays on the unexpected-error path
        Assert.False(expected);
    }
    /// <summary>
    ///     Test that Main answers the help verb from the help cards before the options are parsed.
    /// </summary>
    [Fact]
    public void Program_Main_HelpVerb_PrintsHelpIndex()
    {
        // Arrange: capture console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act: invoke Main with the help verb, which is not an option
            var result = Program.Main(["help"]);

            // Assert: the topic index is printed without the banner, and the exit code is success
            var output = outWriter.ToString();
            Assert.Equal(0, result);
            Assert.Contains($"{HelpCommand.ToolName} help <topic>", output);
            foreach (var topic in HelpCommand.RootCardIds)
            {
                Assert.Contains(topic, output);
            }

            Assert.DoesNotContain("Copyright", output);
        }
        finally
        {
            // Restore console output
            Console.SetOut(originalOut);
        }
    }


    /// <summary>
    ///     Test that Run with validate flag outputs validation message.
    /// </summary>
    [Fact]
    public void Program_Run_ValidateFlag_OutputsValidationMessage()
    {
        // Create context with validate flag
        using var context = Context.Create(["--validate"]);

        // Capture console output
        var originalOut = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            // Run program
            Program.Run(context);

            // Verify validation message is written to console
            var output = writer.ToString();
            Assert.Contains("Self-validation", output);
        }
        finally
        {
            // Restore console output
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with report and include-known-issues flags generates report with known issues.
    /// </summary>
    [Fact]
    public void Program_Run_ReportWithIncludeKnownIssuesFlag_GeneratesReportWithKnownIssues()
    {
        // Create temporary report file path
        using var tempDir = new TemporaryDirectory();
        var reportFile = tempDir.GetFilePath("report.md");

        // Create context with report and include-known-issues flags
        using var context = Context.Create(
            ["--build-version", "2.0.0", "--report", reportFile, "--include-known-issues", "--silent"],
            () => new MockRepoConnector());

        // Verify IncludeKnownIssues property is set
        Assert.True(context.IncludeKnownIssues);

        // Capture console output
        var originalOut = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            // Run program
            Program.Run(context);

            // Verify report file was created
            Assert.True(File.Exists(reportFile));

            // Verify the context flag was set correctly
            Assert.True(context.IncludeKnownIssues);
        }
        finally
        {
            // Restore console output
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with lint flag succeeds when no configuration file is present.
    /// </summary>
    [Fact]
    public void Program_Run_LintFlagWithoutConfiguration_LeavesExitCodeAtZero()
    {
        // Arrange
        using var context = Context.Create(["--lint", "--silent"]);

        // Act
        Program.Run(context);

        // Assert
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that Run with silent flag suppresses banner output.
    /// </summary>
    [Fact]
    public void Program_Run_WithSilentFlag_SuppressesOutput()
    {
        // Arrange: create context with --silent and --help flags
        using var context = Context.Create(["--silent", "--help"]);

        // Capture console output
        var originalOut = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            // Act: run program
            Program.Run(context);

            // Assert: banner text is suppressed in output
            var output = writer.ToString();
            Assert.DoesNotContain("BuildMark version", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with log flag writes output to the specified log file.
    /// </summary>
    [Fact]
    public void Program_Run_WithLogFlag_WritesToLogFile()
    {
        // Arrange: create a temporary log file path and context with --log flag
        using var tempDir = new TemporaryDirectory();
        var logFile = tempDir.GetFilePath("output.log");

        // Dispose context before reading file so the log file handle is released
        using (var context = Context.Create(["--log", logFile, "--help"]))
        {
            // Act: run the program (help output is written to log file via context)
            Program.Run(context);
        }

        // Assert: log file exists and contains output (checked after context is disposed)
        Assert.True(File.Exists(logFile), "Log file should have been created");
        var logContent = File.ReadAllText(logFile);
        Assert.False(string.IsNullOrWhiteSpace(logContent), "Log file should contain output");
    }

    /// <summary>
    ///     Test that Run with results flag writes a results file when --validate is specified.
    /// </summary>
    [Fact]
    public void Program_Run_WithResultsFlag_WritesResultsFile()
    {
        // Arrange: create a temporary TRX results file path and context with --validate and --results flags
        using var tempDir = new TemporaryDirectory();
        var resultsFile = tempDir.GetFilePath("results.trx");

        using var context = Context.Create(["--validate", "--results", resultsFile, "--silent"]);

        // Act: run the program in validate mode
        Program.Run(context);

        // Assert: results file was created by the validation run
        Assert.Equal(0, context.ExitCode);
        Assert.True(File.Exists(resultsFile), "Results file should have been created");
    }

    /// <summary>
    ///     Test that Run with build-version flag accepts and processes a valid version string.
    /// </summary>
    [Fact]
    public void Program_Run_WithBuildVersionFlag_AcceptsBuildVersion()
    {
        // Arrange: create a temporary report file path and context with --build-version flag
        using var tempDir = new TemporaryDirectory();
        var reportFile = tempDir.GetFilePath("report.md");

        using var context = Context.Create(
            ["--build-version", "3.2.1", "--report", reportFile, "--silent"],
            () => new MockRepoConnector());

        // Act: run the program
        Program.Run(context);

        // Assert: program succeeds and the build version appears in the report
        Assert.Equal(0, context.ExitCode);
        var content = File.ReadAllText(reportFile);
        Assert.Contains("3.2.1", content);
    }

    /// <summary>
    ///     Test that Run with depth flag applies the configured heading depth to the generated report.
    /// </summary>
    [Fact]
    public void Program_Run_WithDepthFlag_SetsHeadingDepth()
    {
        // Arrange: create a temporary report file path and context with --depth 3 flag
        using var tempDir = new TemporaryDirectory();
        var reportFile = tempDir.GetFilePath("report.md");

        using var context = Context.Create(
            ["--build-version", "1.0.0", "--report", reportFile, "--depth", "3", "--silent"],
            () => new MockRepoConnector());

        // Act: run the program
        Program.Run(context);

        // Assert: report uses level-three heading for the title (depth 3 = ###)
        Assert.Equal(0, context.ExitCode);
        var content = File.ReadAllText(reportFile);
        Assert.Contains("### Build Report", content);
    }

    /// <summary>
    ///     Test that Run with an invalid build version format writes an error and exits with code 1.
    /// </summary>
    [Fact]
    public void Program_Run_InvalidBuildVersion_WritesErrorAndSetsExitCode()
    {
        // Arrange
        using var context = Context.Create(
            ["--build-version", "not-a-version"],
            () => new MockRepoConnector());

        // Capture Console.Error and Console.Out
        using var errorOutput = new StringWriter();
        using var stdOutput = new StringWriter();
        var originalError = Console.Error;
        var originalOut = Console.Out;
        try
        {
            Console.SetError(errorOutput);
            Console.SetOut(stdOutput);

            // Act
            Program.Run(context);
        }
        finally
        {
            Console.SetError(originalError);
            Console.SetOut(originalOut);
        }

        // Assert
        Assert.Equal(1, context.ExitCode);
        Assert.Contains("Error", errorOutput.ToString());
    }

    /// <summary>
    ///     Test that Run when the connector throws InvalidOperationException during data retrieval
    ///     writes an error and exits with code 1.
    /// </summary>
    [Fact]
    public void Program_Run_ConnectorThrowsInvalidOperationException_WritesErrorAndSetsExitCode()
    {
        // Arrange: inject a connector whose GetBuildInformationAsync throws
        using var context = Context.Create(
            ["--build-version", "2.0.0"],
            () => new ThrowingConnector());

        // Capture Console.Error and Console.Out
        using var errorOutput = new StringWriter();
        using var stdOutput = new StringWriter();
        var originalError = Console.Error;
        var originalOut = Console.Out;
        try
        {
            Console.SetError(errorOutput);
            Console.SetOut(stdOutput);

            // Act
            Program.Run(context);
        }
        finally
        {
            Console.SetError(originalError);
            Console.SetOut(originalOut);
        }

        // Assert
        Assert.Equal(1, context.ExitCode);
        Assert.Contains("Error", errorOutput.ToString());
    }

    /// <summary>
    ///     Stub connector that throws <see cref="InvalidOperationException"/> on
    ///     <see cref="GetBuildInformationAsync"/> to simulate a connector failure.
    /// </summary>
    private sealed class ThrowingConnector : IRepoConnector
    {
        /// <inheritdoc/>
        public Task<BuildInformation> GetBuildInformationAsync(VersionTag? version = null)
        {
            throw new InvalidOperationException("Simulated connector failure");
        }
    }
}
