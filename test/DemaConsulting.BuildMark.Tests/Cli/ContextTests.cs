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
using DemaConsulting.BuildMark.Utilities;

namespace DemaConsulting.BuildMark.Tests.Cli;

/// <summary>
///     Tests for the Context class.
/// </summary>
[Collection(ConsoleCollection.Name)]
public class ContextTests
{
    /// <summary>
    ///     Test that Context.Create with empty arguments creates a valid context.
    /// </summary>
    [Fact]
    public void Context_Create_EmptyArguments_CreatesValidContext()
    {
        // Create context with empty arguments
        using var context = Context.Create([]);

        // Verify properties have expected default values
        Assert.False(context.Version);
        Assert.False(context.Help);
        Assert.False(context.Silent);
        Assert.False(context.Validate);
        Assert.False(context.Lint);
        Assert.Null(context.BuildVersion);
        Assert.Null(context.ReportFile);
        Assert.Null(context.Depth);
        Assert.False(context.IncludeKnownIssues);
        Assert.Null(context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that Context.Create with -v flag sets Version property.
    /// </summary>
    [Fact]
    public void Context_Create_ShortVersionFlag_SetsVersionProperty()
    {
        // Create context with -v flag
        using var context = Context.Create(["-v"]);

        // Verify Version property is set
        Assert.True(context.Version);
    }

    /// <summary>
    ///     Test that Context.Create with --version flag sets Version property.
    /// </summary>
    [Fact]
    public void Context_Create_LongVersionFlag_SetsVersionProperty()
    {
        // Create context with --version flag
        using var context = Context.Create(["--version"]);

        // Verify Version property is set
        Assert.True(context.Version);
    }

    /// <summary>
    ///     Test that Context.Create with -? flag sets Help property.
    /// </summary>
    [Fact]
    public void Context_Create_QuestionMarkHelpFlag_SetsHelpProperty()
    {
        // Create context with -? flag
        using var context = Context.Create(["-?"]);

        // Verify Help property is set
        Assert.True(context.Help);
    }

    /// <summary>
    ///     Test that Context.Create with -h flag sets Help property.
    /// </summary>
    [Fact]
    public void Context_Create_ShortHelpFlag_SetsHelpProperty()
    {
        // Create context with -h flag
        using var context = Context.Create(["-h"]);

        // Verify Help property is set
        Assert.True(context.Help);
    }

    /// <summary>
    ///     Test that Context.Create with --help flag sets Help property.
    /// </summary>
    [Fact]
    public void Context_Create_LongHelpFlag_SetsHelpProperty()
    {
        // Create context with --help flag
        using var context = Context.Create(["--help"]);

        // Verify Help property is set
        Assert.True(context.Help);
    }

    /// <summary>
    ///     Test that Context.Create with --silent flag sets Silent property.
    /// </summary>
    [Fact]
    public void Context_Create_SilentFlag_SetsSilentProperty()
    {
        // Create context with --silent flag
        using var context = Context.Create(["--silent"]);

        // Verify Silent property is set
        Assert.True(context.Silent);
    }

    /// <summary>
    ///     Test that Context.Create with --validate flag sets Validate property.
    /// </summary>
    [Fact]
    public void Context_Create_ValidateFlag_SetsValidateProperty()
    {
        // Create context with --validate flag
        using var context = Context.Create(["--validate"]);

        // Verify Validate property is set
        Assert.True(context.Validate);
    }

    /// <summary>
    ///     Test that Context.Create with --lint flag sets Lint property.
    /// </summary>
    [Fact]
    public void Context_Create_LintFlag_SetsLintProperty()
    {
        // Create context with --lint flag
        using var context = Context.Create(["--lint"]);

        // Verify Lint property is set
        Assert.True(context.Lint);
    }

    /// <summary>
    ///     Test that Context.Create with --build-version argument sets BuildVersion property.
    /// </summary>
    [Fact]
    public void Context_Create_BuildVersionArgument_SetsBuildVersionProperty()
    {
        // Create context with --build-version argument
        using var context = Context.Create(["--build-version", "1.2.3"]);

        // Verify BuildVersion property is set
        Assert.Equal("1.2.3", context.BuildVersion);
    }

    /// <summary>
    ///     Test that Context.Create with --report argument sets ReportFile property.
    /// </summary>
    [Fact]
    public void Context_Create_ReportArgument_SetsReportFileProperty()
    {
        // Create context with --report argument
        using var context = Context.Create(["--report", "report.md"]);

        // Verify ReportFile property is set
        Assert.Equal("report.md", context.ReportFile);
    }

    /// <summary>
    ///     Test that Context.Create with --depth argument sets Depth property.
    /// </summary>
    [Fact]
    public void Context_Create_DepthArgument_SetsDepthProperty()
    {
        // Create context with --depth argument
        using var context = Context.Create(["--depth", "3"]);

        // Verify Depth property is set
        Assert.Equal(3, context.Depth);
    }

    /// <summary>
    ///     Test that Context.Create with legacy --report-depth argument sets Depth property.
    /// </summary>
    [Fact]
    public void Context_Create_LegacyReportDepthArgument_SetsDepthProperty()
    {
        // Create context with legacy --report-depth argument
        using var context = Context.Create(["--report-depth", "3"]);

        // Verify Depth property is set (legacy alias)
        Assert.Equal(3, context.Depth);
    }

    /// <summary>
    ///     Test that Context.Create with --include-known-issues flag sets IncludeKnownIssues property.
    /// </summary>
    [Fact]
    public void Context_Create_IncludeKnownIssuesFlag_SetsIncludeKnownIssuesProperty()
    {
        // Create context with --include-known-issues flag
        using var context = Context.Create(["--include-known-issues"]);

        // Verify IncludeKnownIssues property is set
        Assert.True(context.IncludeKnownIssues);
    }

    /// <summary>
    ///     Test that Context.Create with --results argument sets ResultsFile property.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsArgument_SetsResultsFileProperty()
    {
        // Create context with --results argument
        using var context = Context.Create(["--results", "results.trx"]);

        // Verify ResultsFile property is set
        Assert.Equal("results.trx", context.ResultsFile);
    }

    /// <summary>
    ///     Test that Context.Create with --result (alias) argument sets ResultsFile property.
    /// </summary>
    [Fact]
    public void Context_Create_ResultArgument_SetsResultsFileProperty()
    {
        // Create context with --result alias argument
        using var context = Context.Create(["--result", "results.trx"]);

        // Verify ResultsFile property is set
        Assert.Equal("results.trx", context.ResultsFile);
    }

    /// <summary>
    ///     Test that Context.Create with --log argument creates log file.
    /// </summary>
    [Fact]
    public void Context_Create_LogArgument_CreatesLogFile()
    {
        // Arrange: create a temporary log file path
        using var tempDir = new TemporaryDirectory();
        var logFile = tempDir.GetFilePath("output.log");

        // Act: create context with --log argument
        using var context = Context.Create(["--log", logFile]);

        // Assert: log file exists
        Assert.True(File.Exists(logFile));
    }

    /// <summary>
    ///     Test that Context.Create with multiple arguments sets all properties correctly.
    /// </summary>
    [Fact]
    public void Context_Create_MultipleArguments_SetsAllPropertiesCorrectly()
    {
        // Create context with multiple arguments
        using var context = Context.Create(
        [
            "--silent",
            "--validate",
            "--lint",
            "--build-version", "1.2.3",
            "--report", "report.md",
            "--depth", "2",
            "--include-known-issues",
            "--results", "results.trx"
        ]);

        // Verify all properties are set correctly
        Assert.True(context.Silent);
        Assert.True(context.Validate);
        Assert.True(context.Lint);
        Assert.Equal("1.2.3", context.BuildVersion);
        Assert.Equal("report.md", context.ReportFile);
        Assert.Equal(2, context.Depth);
        Assert.True(context.IncludeKnownIssues);
        Assert.Equal("results.trx", context.ResultsFile);
    }

    /// <summary>
    ///     Test that Context.Create throws ArgumentException for unsupported argument.
    /// </summary>
    [Fact]
    public void Context_Create_UnsupportedArgument_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--unsupported"]));
        Assert.Contains("Unsupported argument '--unsupported'", exception.Message);
    }

    /// <summary>
    ///     Test that Context.Create throws ArgumentException when --build-version has no value.
    /// </summary>
    [Fact]
    public void Context_Create_BuildVersionWithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--build-version"]));
        Assert.Contains("--build-version requires a version argument", exception.Message);
    }

    /// <summary>
    ///     Test that Context.Create throws ArgumentException when --report has no value.
    /// </summary>
    [Fact]
    public void Context_Create_ReportWithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--report"]));
        Assert.Contains("--report requires a filename argument", exception.Message);
    }

    /// <summary>
    ///     Test that Context.Create throws ArgumentException when --depth has no value.
    /// </summary>
    [Fact]
    public void Context_Create_DepthWithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth"]));
        Assert.Contains("--depth requires a depth argument", exception.Message);
    }

    /// <summary>
    ///     Test that Context.Create throws ArgumentException when --depth has non-integer value.
    /// </summary>
    [Fact]
    public void Context_Create_DepthWithNonIntegerValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "abc"]));
        Assert.Contains("--depth requires a positive integer", exception.Message);
    }

    /// <summary>
    ///     Test that Context.Create throws ArgumentException when --depth has zero value.
    /// </summary>
    [Fact]
    public void Context_Create_DepthWithZeroValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "0"]));
        Assert.Contains("--depth requires a positive integer", exception.Message);
    }

    /// <summary>
    ///     Test that Context.Create throws ArgumentException when --depth has negative value.
    /// </summary>
    [Fact]
    public void Context_Create_DepthWithNegativeValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "-1"]));
        Assert.Contains("--depth requires a positive integer", exception.Message);
    }

    /// <summary>
    ///     Test that Context.Create throws ArgumentOutOfRangeException when --depth exceeds maximum value.
    /// </summary>
    [Fact]
    public void Context_Create_DepthExceedingMaximum_ThrowsArgumentOutOfRangeException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Context.Create(["--depth", "7"]));
        Assert.Contains("'--depth' must be between 1 and 6", exception.Message);
    }

    /// <summary>
    ///     Test that Context.Create throws ArgumentException when --results has no value.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsWithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--results"]));
        Assert.Contains("--results requires a results filename argument", exception.Message);
    }

    /// <summary>
    ///     Test that Context.Create throws ArgumentException when --result (alias) has no value.
    /// </summary>
    [Fact]
    public void Context_Create_ResultWithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--result"]));
        Assert.Contains("--result requires a results filename argument", exception.Message);
    }

    /// <summary>
    ///     Test that Context.Create throws ArgumentException when --log has no value.
    /// </summary>
    [Fact]
    public void Context_Create_LogWithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--log"]));
        Assert.Contains("--log requires a filename argument", exception.Message);
    }

    /// <summary>
    ///     Test that Context.Create throws InvalidOperationException when log file cannot be created.
    /// </summary>
    [Fact]
    public void Context_Create_InvalidLogFilePath_ThrowsInvalidOperationException()
    {
        // Arrange: a file that stands where the folder of the log file must be
        using var tempDir = new TemporaryDirectory();
        var blockingFile = tempDir.GetFilePath("blocker.txt");
        File.WriteAllText(blockingFile, "not a folder");

        // Act & Assert: the folder cannot be created, so the log file cannot be opened
        var exception = Assert.Throws<InvalidOperationException>(
            () => Context.Create(["--log", Path.Combine(blockingFile, "log.txt")]));
        Assert.Contains("Failed to open log file", exception.Message);
    }

    /// <summary>
    ///     Test that --log creates the folder of the log file when it does not exist.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_MissingFolder_CreatesLogFile()
    {
        // Arrange: a log file path below a folder that does not exist
        using var tempDir = new TemporaryDirectory();
        var logFile = Path.Combine(tempDir.DirectoryPath, "missing", "output.log");

        // Act: open the log and write to it
        using (var context = Context.Create(["--log", logFile]))
        {
            context.WriteLine("Test message");
        }

        // Assert: the folder and the log file were created
        Assert.Contains("Test message", File.ReadAllText(logFile));
    }

    /// <summary>
    ///     Test that an argument error message is exactly the intended text, with no parameter-name suffix.
    /// </summary>
    [Fact]
    public void Context_Create_UnsupportedArgument_MessageHasNoParameterName()
    {
        // Act: parse an unknown argument
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--unknown"]));

        // Assert: the message is the intended text only, as Program prints it to the user
        Assert.Equal("Unsupported argument '--unknown'", exception.Message);
    }

    /// <summary>
    ///     Test that an out-of-range depth message is exactly the intended text, with no parameter-name suffix.
    /// </summary>
    [Fact]
    public void Context_Create_DepthExceedingMaximum_MessageHasNoParameterName()
    {
        // Act: parse a depth above the maximum
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Context.Create(["--depth", "7"]));

        // Assert: the message is the intended text only, as Program prints it to the user
        Assert.Equal("Argument '--depth' must be between 1 and 6.", exception.Message);
    }

    /// <summary>
    ///     Test that an option of the tool given in place of the --log value is reported as a missing value.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_FollowedByOption_ThrowsArgumentException()
    {
        // Act: give another option of the tool where the log file name belongs
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--log", "--silent"]));

        // Assert: the usual missing-value error is reported instead of taking '--silent' as the file name
        Assert.Equal("--log requires a filename argument", exception.Message);
    }

    /// <summary>
    ///     Test that an option of the tool given in place of the --report value is reported as a missing value.
    /// </summary>
    [Fact]
    public void Context_Create_ReportFlag_FollowedByOption_ThrowsArgumentException()
    {
        // Act: give another option of the tool where the report file name belongs
        var exception = Assert.Throws<ArgumentException>(
            () => Context.Create(["--report", "--include-known-issues"]));

        // Assert: the usual missing-value error is reported
        Assert.Equal("--report requires a filename argument", exception.Message);
    }

    /// <summary>
    ///     Test that an option of the tool given in place of the --depth value is reported as a missing value.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_FollowedByOption_ThrowsArgumentException()
    {
        // Act: give another option of the tool where the depth belongs
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "--silent"]));

        // Assert: the usual missing-value error is reported
        Assert.Equal("--depth requires a depth argument", exception.Message);
    }

    /// <summary>
    ///     Test that a value starting with '-' that is not an option of the tool is still accepted.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_DashPrefixedValue_SetsResultsFile()
    {
        // Act: give a file name that starts with '-' but is not an option name
        using var context = Context.Create(["--results", "-results.trx"]);

        // Assert: the value is taken as the file name
        Assert.Equal("-results.trx", context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that Context.WriteLine writes to console when not in silent mode.
    /// </summary>
    [Fact]
    public void Context_WriteLine_NotSilent_WritesToConsole()
    {
        // Create context without silent flag
        using var context = Context.Create([]);

        // Capture console output
        using var output = new StringWriter();
        var originalOut = Console.Out;
        try
        {
            Console.SetOut(output);

            // Write a line
            context.WriteLine("Test message");

            // Verify message was written to console
            Assert.Equal("Test message" + Environment.NewLine, output.ToString());
        }
        finally
        {
            // Restore console output
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context.WriteLine does not write to console when in silent mode.
    /// </summary>
    [Fact]
    public void Context_WriteLine_Silent_DoesNotWriteToConsole()
    {
        // Create context with silent flag
        using var context = Context.Create(["--silent"]);

        // Capture console output
        using var output = new StringWriter();
        var originalOut = Console.Out;
        try
        {
            Console.SetOut(output);

            // Write a line
            context.WriteLine("Test message");

            // Verify no output to console
            Assert.Equal(string.Empty, output.ToString());
        }
        finally
        {
            // Restore console output
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context.WriteLine writes to log file when logging is enabled.
    /// </summary>
    [Fact]
    public void Context_WriteLine_WithLogFile_WritesToLogFile()
    {
        // Arrange: create a temporary log file path
        using var tempDir = new TemporaryDirectory();
        var logFile = tempDir.GetFilePath("output.log");

        // Act: create context with log file and write a message
        using (var context = Context.Create(["--log", logFile]))
        {
            // Write a line
            context.WriteLine("Test message");
        }

        // Assert: message was written to log file
        var logContent = File.ReadAllText(logFile);
        Assert.Equal("Test message" + Environment.NewLine, logContent);
    }

    /// <summary>
    ///     Test that Context.WriteError writes to console when not in silent mode.
    /// </summary>
    [Fact]
    public void Context_WriteError_NotSilent_WritesToConsole()
    {
        // Create context without silent flag
        using var context = Context.Create([]);

        // Capture console error output
        using var output = new StringWriter();
        var originalError = Console.Error;
        try
        {
            Console.SetError(output);

            // Write an error
            context.WriteError("Error message");

            // Verify message was written to error console
            Assert.Equal("Error message" + Environment.NewLine, output.ToString());
        }
        finally
        {
            // Restore console error output
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Context.WriteError does not write to console when in silent mode.
    /// </summary>
    [Fact]
    public void Context_WriteError_Silent_DoesNotWriteToConsole()
    {
        // Create context with silent flag
        using var context = Context.Create(["--silent"]);

        // Capture console error output
        using var output = new StringWriter();
        var originalError = Console.Error;
        try
        {
            Console.SetError(output);

            // Write an error
            context.WriteError("Error message");

            // Verify no output to console
            Assert.Equal(string.Empty, output.ToString());
        }
        finally
        {
            // Restore console error output
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Context.WriteError writes to log file when logging is enabled.
    /// </summary>
    [Fact]
    public void Context_WriteError_WithLogFile_WritesToLogFile()
    {
        // Arrange: create a temporary log file path
        using var tempDir = new TemporaryDirectory();
        var logFile = tempDir.GetFilePath("output.log");

        // Act: create context with log file and write an error
        using (var context = Context.Create(["--log", logFile]))
        {
            // Write an error
            context.WriteError("Error message");
        }

        // Assert: message was written to log file
        var logContent = File.ReadAllText(logFile);
        Assert.Equal("Error message" + Environment.NewLine, logContent);
    }

    /// <summary>
    ///     Test that Context.WriteError sets ExitCode to 1.
    /// </summary>
    [Fact]
    public void Context_WriteError_SetsExitCodeToOne()
    {
        // Create context
        using var context = Context.Create([]);

        // Verify initial exit code is 0
        Assert.Equal(0, context.ExitCode);

        // Capture console error output to avoid displaying error during test
        using var output = new StringWriter();
        var originalError = Console.Error;
        try
        {
            Console.SetError(output);

            // Write an error
            context.WriteError("Error message");

            // Verify exit code is now 1
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            // Restore console error output
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Context.ExitCode remains 0 when no errors are written.
    /// </summary>
    [Fact]
    public void Context_ExitCode_NoErrors_RemainsZero()
    {
        // Create context
        using var context = Context.Create([]);

        // Capture console output to avoid displaying messages
        using var output = new StringWriter();
        var originalOut = Console.Out;
        try
        {
            Console.SetOut(output);

            // Write some normal messages
            context.WriteLine("Message 1");
            context.WriteLine("Message 2");

            // Verify exit code remains 0
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            // Restore console output
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context.Dispose closes log file properly.
    /// </summary>
    [Fact]
    public void Context_Dispose_ClosesLogFileProperly()
    {
        // Arrange: create a temporary log file path
        using var tempDir = new TemporaryDirectory();
        var logFile = tempDir.GetFilePath("output.log");

        // Act: create and dispose context with log file
        using (var context = Context.Create(["--log", logFile]))
        {
            context.WriteLine("Test message");
        }

        // Assert: log file can be deleted (it's been closed by Dispose)
        File.Delete(logFile);
        Assert.False(File.Exists(logFile));
    }
}



