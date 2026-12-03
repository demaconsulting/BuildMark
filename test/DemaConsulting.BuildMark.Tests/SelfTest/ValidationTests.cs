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
using DemaConsulting.BuildMark.RepoConnectors.Mock;
using DemaConsulting.BuildMark.SelfTest;
using DemaConsulting.BuildMark.Utilities;

namespace DemaConsulting.BuildMark.Tests.SelfTest;

/// <summary>
///     Tests for the Validation class.
/// </summary>
[Collection(ConsoleCollection.Name)]
public class ValidationTests
{
    /// <summary>
    ///     Test that Validation.Run writes TRX results file when specified.
    /// </summary>
    [Fact]
    public void Validation_Run_WithTrxResultsFile_WritesTrxFile()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var trxFile = tempDir.GetFilePath("results.trx");
        var args = new[] { "--validate", "--results", trxFile };

        using var outputWriter = new StringWriter();
        using var errorWriter = new StringWriter();

        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            // Capture console output
            Console.SetOut(outputWriter);
            Console.SetError(errorWriter);

            // Act
            using var context = Context.Create(args, () => new MockRepoConnector());
            Validation.Run(context);

            // Assert - Verify TRX file was created
            Assert.True(File.Exists(trxFile), "TRX file should be created");

            // Verify TRX file contains expected content
            var trxContent = File.ReadAllText(trxFile);
            Assert.Contains("TestRun", trxContent);
            Assert.Contains("BuildMark Self-Validation", trxContent);
        }
        finally
        {
            // Restore console output
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Validation.Run writes JUnit XML results file when specified.
    /// </summary>
    [Fact]
    public void Validation_Run_WithXmlResultsFile_WritesJUnitFile()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var xmlFile = tempDir.GetFilePath("results.xml");
        var args = new[] { "--validate", "--results", xmlFile };

        using var outputWriter = new StringWriter();
        using var errorWriter = new StringWriter();

        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            // Capture console output
            Console.SetOut(outputWriter);
            Console.SetError(errorWriter);

            // Act
            using var context = Context.Create(args, () => new MockRepoConnector());
            Validation.Run(context);

            // Assert - Verify XML file was created
            Assert.True(File.Exists(xmlFile), "XML file should be created");

            // Verify XML file contains expected content
            var xmlContent = File.ReadAllText(xmlFile);
            Assert.Contains("testsuites", xmlContent);
            Assert.Contains("BuildMark Self-Validation", xmlContent);
        }
        finally
        {
            // Restore console output
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Validation.Run handles unsupported results file extension.
    /// </summary>
    [Fact]
    public void Validation_Run_WithUnsupportedResultsFileExtension_ShowsError()
    {
        // Arrange
        using var tempDir = new TemporaryDirectory();
        var unsupportedFile = tempDir.GetFilePath("results.json");
        var args = new[] { "--validate", "--results", unsupportedFile };

        using var errorWriter = new StringWriter();

        var originalError = Console.Error;
        try
        {
            // Capture console error output
            Console.SetError(errorWriter);

            // Act
            using var context = Context.Create(args, () => new MockRepoConnector());
            Validation.Run(context);

            // Assert - Verify error message in error output (WriteError writes to Console.Error)
            var output = errorWriter.ToString();
            Assert.Contains("Unsupported results file format", output);

            // Assert - Verify exit code is 1 when an error is reported
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            // Restore console error output
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Validation.Run handles write failure for results file.
    /// </summary>
    [Fact]
    public void Validation_Run_WithInvalidResultsFilePath_ShowsError()
    {
        // Arrange: a file that stands where the folder of the results file must be
        using var tempDir = new TemporaryDirectory();
        var blockingFile = tempDir.GetFilePath("blocker.txt");
        File.WriteAllText(blockingFile, "not a folder");
        var invalidPath = Path.Combine(blockingFile, "results.trx");
        var args = new[] { "--validate", "--results", invalidPath };

        using var errorWriter = new StringWriter();

        var originalError = Console.Error;
        try
        {
            // Capture console error output
            Console.SetError(errorWriter);

            // Act
            using var context = Context.Create(args, () => new MockRepoConnector());
            Validation.Run(context);

            // Assert - Verify error message in error output (WriteError writes to Console.Error)
            var output = errorWriter.ToString();
            Assert.Contains("Failed to write results file", output);

            // Assert - Verify exit code is 1 when a write error is reported
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            // Restore console error output
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Validation.Run writes the results file into a folder that does not exist yet.
    /// </summary>
    [Fact]
    public void Validation_Run_WithResultsFileInMissingFolder_WritesFile()
    {
        // Arrange: a TRX path below a folder that does not exist
        using var tempDir = new TemporaryDirectory();
        var trxFile = Path.Combine(tempDir.DirectoryPath, "results", "validation.trx");
        using var context = Context.Create(["--silent", "--validate", "--results", trxFile], () => new MockRepoConnector());

        // Act: run validation with the results file in the missing folder
        Validation.Run(context);

        // Assert: the folder and the TRX file were created, and no error was reported
        Assert.Contains("<TestRun", File.ReadAllText(trxFile));
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that every line of the validation information table, including the header and separator, has the
    ///     same width.
    /// </summary>
    [Fact]
    public void Validation_Run_InformationTable_AllLinesHaveSameWidth()
    {
        // Arrange: a silent context that logs the output to a file
        using var tempDir = new TemporaryDirectory();
        var logFile = tempDir.GetFilePath("validation.log");
        using (var context = Context.Create(["--silent", "--validate", "--log", logFile], () => new MockRepoConnector()))
        {
            // Act: run validation, which writes the information table
            Validation.Run(context);
        }

        // Assert: the header, separator, and all five value rows have one width
        var lines = File.ReadAllLines(logFile).Where(line => line.StartsWith('|')).ToList();
        Assert.Equal(7, lines.Count);
        Assert.All(lines, line => Assert.Equal(lines[0].Length, line.Length));
        Assert.StartsWith("| Information ", lines[0], StringComparison.Ordinal);
        Assert.StartsWith("| :---", lines[1], StringComparison.Ordinal);
        Assert.Contains(lines, line => line.StartsWith("| Time Stamp", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Test that a name or value longer than its column minimum widens the header and separator with the rows.
    /// </summary>
    [Fact]
    public void Validation_FormatInformationTable_LongNameAndValue_AllLinesHaveSameWidth()
    {
        // Arrange: a name longer than 19 characters and a value longer than 50 characters
        (string Name, string Value)[] rows =
        [
            ("Short", "value"),
            ("A name that is longer than the minimum", new string('x', 80))
        ];

        // Act: format the table
        var lines = Validation.FormatInformationTable(rows);

        // Assert: header, separator, and rows are all as wide as the widest row, with matching column borders
        Assert.Equal(4, lines.Count);
        Assert.All(lines, line => Assert.Equal(lines[3].Length, line.Length));
        Assert.All(lines, line => Assert.Equal(lines[3].IndexOf(" | ", StringComparison.Ordinal), line.IndexOf(" | ", StringComparison.Ordinal)));
        Assert.Matches(@"^\| :-+ \| :-+ \|$", lines[1]);
    }
    /// <summary>
    ///     Test that Validation.Run completes successfully when no results file is specified.
    /// </summary>
    [Fact]
    public void Validation_Run_WithoutResultsFile_CompletesSuccessfully()
    {
        // Arrange - no --results argument
        var args = new[] { "--validate", "--silent" };

        // Act
        using var context = Context.Create(args, () => new MockRepoConnector());
        Validation.Run(context);

        // Assert - validation should complete without error
        Assert.True(context.ExitCode == 0, "Validation should succeed with exit code 0");
    }
}
