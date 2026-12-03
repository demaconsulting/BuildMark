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

using System.Runtime.InteropServices;
using DemaConsulting.BuildMark.Cli;
using DemaConsulting.BuildMark.Configuration;
using DemaConsulting.BuildMark.RepoConnectors;
using DemaConsulting.BuildMark.RepoConnectors.Mock;
using DemaConsulting.BuildMark.Utilities;
using DemaConsulting.BuildMark.Version;
using DemaConsulting.TestResults.IO;

namespace DemaConsulting.BuildMark.SelfTest;

/// <summary>
///     Provides self-validation functionality for the BuildMark tool.
/// </summary>
internal static class Validation
{
    /// <summary>
    ///     Runs self-validation tests and optionally writes results to a file.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    public static void Run(Context context)
    {
        // Print validation header
        PrintValidationHeader(context);

        // Create test results collection
        var testResults = new DemaConsulting.TestResults.TestResults
        {
            Name = "BuildMark Self-Validation"
        };

        // Create mock connector factory
        var mockFactory = () => new MockRepoConnector() as IRepoConnector;

        // Run core functionality tests
        RunMarkdownReportGeneration(context, testResults, mockFactory);
        RunGitIntegration(context, testResults, mockFactory);
        RunIssueTracking(context, testResults, mockFactory);
        RunKnownIssuesReporting(context, testResults, mockFactory);
        RunRulesRouting(context, testResults);

        // Calculate totals
        var totalTests = testResults.Results.Count;
        var passedTests = testResults.Results.Count(t => t.Outcome == DemaConsulting.TestResults.TestOutcome.Passed);
        var failedTests = testResults.Results.Count(t => t.Outcome == DemaConsulting.TestResults.TestOutcome.Failed);

        // Print summary
        context.WriteLine("");
        context.WriteLine($"Total Tests: {totalTests}");
        context.WriteLine($"Passed: {passedTests}");
        if (failedTests > 0)
        {
            context.WriteError($"Failed: {failedTests}");
        }
        else
        {
            context.WriteLine($"Failed: {failedTests}");
        }

        // Write results file if requested
        if (context.ResultsFile != null)
        {
            WriteResultsFile(context, testResults);
        }
    }

    /// <summary>
    ///     Minimum width of the name column of the validation information table.
    /// </summary>
    private const int MinimumNameWidth = 19;

    /// <summary>
    ///     Minimum width of the value column of the validation information table.
    /// </summary>
    /// <remarks>
    ///     Typical values fit in 50 characters; a longer value widens the whole column so every line
    ///     of the table keeps the same width.
    /// </remarks>
    private const int MinimumValueWidth = 50;

    /// <summary>
    ///     Prints the validation header with system information.
    /// </summary>
    /// <param name="context">The context for output.</param>
    private static void PrintValidationHeader(Context context)
    {
        var depth = context.Depth ?? 1;
        var heading = new string('#', depth);
        context.WriteLine($"{heading} DEMA Consulting BuildMark Self-validation");
        context.WriteLine("");

        // Collect the rows first so each column can be as wide as its longest entry
        (string Name, string Value)[] rows =
        [
            ("BuildMark Version", Program.Version),
            ("Machine Name", Environment.MachineName),
            ("OS Version", RuntimeInformation.OSDescription),
            ("DotNet Runtime", RuntimeInformation.FrameworkDescription),
            ("Time Stamp", $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC")
        ];

        // Write the header, separator, and rows from the same computed widths so every line is equally wide
        foreach (var line in FormatInformationTable(rows))
        {
            context.WriteLine(line);
        }

        context.WriteLine("");
    }

    /// <summary>
    ///     Formats the validation information table as Markdown lines of equal width.
    /// </summary>
    /// <param name="rows">The name and value of each row. Must not be null.</param>
    /// <returns>The header line, the separator line, and one line per row, all of the same length.</returns>
    /// <remarks>
    ///     The name column is at least <see cref="MinimumNameWidth"/> characters and the value column at
    ///     least <see cref="MinimumValueWidth"/> characters; a longer name, value, or column heading
    ///     widens its whole column, so the header and separator always match the rows.
    /// </remarks>
    internal static IReadOnlyList<string> FormatInformationTable(IReadOnlyList<(string Name, string Value)> rows)
    {
        const string nameHeading = "Information";
        const string valueHeading = "Value";

        // Compute each column width from its heading, its entries, and its minimum
        var nameWidth = Math.Max(MinimumNameWidth, Math.Max(nameHeading.Length, rows.Max(row => row.Name.Length)));
        var valueWidth = Math.Max(MinimumValueWidth, Math.Max(valueHeading.Length, rows.Max(row => row.Value.Length)));

        // The separator is left-aligned (':' followed by dashes) and padded to the same widths
        var lines = new List<string>(rows.Count + 2)
        {
            $"| {nameHeading.PadRight(nameWidth)} | {valueHeading.PadRight(valueWidth)} |",
            $"| :{new string('-', nameWidth - 1)} | :{new string('-', valueWidth - 1)} |"
        };
        lines.AddRange(rows.Select(row => $"| {row.Name.PadRight(nameWidth)} | {row.Value.PadRight(valueWidth)} |"));
        return lines;
    }

    /// <summary>
    ///     Runs a test for markdown report generation functionality.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    /// <param name="mockFactory">The mock connector factory.</param>
    private static void RunMarkdownReportGeneration(
        Context context,
        DemaConsulting.TestResults.TestResults testResults,
        Func<IRepoConnector> mockFactory)
    {
        RunValidationTest(
            context,
            testResults,
            "BuildMark_MarkdownReportGeneration",
            mockFactory,
            "build-report.md",
            (logContent, reportContent) =>
            {
                if (reportContent == null)
                {
                    return "Report file not created";
                }

                if (reportContent.Contains("# Build Report") &&
                    reportContent.Contains("## Version Information") &&
                    reportContent.Contains("v2.0.0") &&
                    reportContent.Contains("mno345pqr678"))
                {
                    return null;
                }

                return "Report file missing expected content";
            });
    }

    /// <summary>
    ///     Runs a test for git integration functionality.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    /// <param name="mockFactory">The mock connector factory.</param>
    private static void RunGitIntegration(
        Context context,
        DemaConsulting.TestResults.TestResults testResults,
        Func<IRepoConnector> mockFactory)
    {
        RunValidationTest(
            context,
            testResults,
            "BuildMark_GitIntegration",
            mockFactory,
            null,
            (logContent, _) =>
            {
                if (logContent.Contains("Build Version: v2.0.0") &&
                    logContent.Contains("Commit Hash: mno345pqr678") &&
                    logContent.Contains("Previous Version: ver-1.1.0"))
                {
                    return null;
                }

                return "Expected git information not found in log";
            });
    }

    /// <summary>
    ///     Runs a test for issue tracking functionality.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    /// <param name="mockFactory">The mock connector factory.</param>
    private static void RunIssueTracking(
        Context context,
        DemaConsulting.TestResults.TestResults testResults,
        Func<IRepoConnector> mockFactory)
    {
        RunValidationTest(
            context,
            testResults,
            "BuildMark_IssueTracking",
            mockFactory,
            null,
            (logContent, _) =>
            {
                if (logContent.Contains("Changes: ") &&
                    logContent.Contains("Bugs Fixed: "))
                {
                    return null;
                }

                return "Expected issue tracking information not found in log";
            });
    }

    /// <summary>
    ///     Runs a test for known issues reporting functionality.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    /// <param name="mockFactory">The mock connector factory.</param>
    private static void RunKnownIssuesReporting(
        Context context,
        DemaConsulting.TestResults.TestResults testResults,
        Func<IRepoConnector> mockFactory)
    {
        RunValidationTest(
            context,
            testResults,
            "BuildMark_KnownIssuesReporting",
            mockFactory,
            "known-issues-report.md",
            (logContent, reportContent) =>
            {
                if (reportContent == null)
                {
                    return "Report file not created";
                }

                if (logContent.Contains("Known Issues: 2") &&
                    reportContent.Contains("## Known Issues"))
                {
                    return null;
                }

                return "Expected known issues not found in report";
            });
    }

    /// <summary>
    ///     Runs a test for rules-based routing functionality.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunRulesRouting(
        Context context,
        DemaConsulting.TestResults.TestResults testResults)
    {
        // Create a factory that configures the mock connector with routing rules
        var rulesFactory = () =>
        {
            // Create a mock connector with rules that route bugs to a bugs section and everything else to features
            var mc = new MockRepoConnector();
            mc.Configure(
                [
                    new() { Match = new RuleMatchConfig { Label = { "bug" } }, Route = "bugs" },
                    new() { Route = "features" }
                ],
                [
                    new() { Id = "features", Title = "Features" },
                    new() { Id = "bugs", Title = "Bugs" }
                ]);

            // Return the configured connector as the interface type
            return (IRepoConnector)mc;
        };

        RunValidationTest(
            context,
            testResults,
            "BuildMark_RulesRouting",
            rulesFactory,
            "rules-report.md",
            (logContent, reportContent) =>
            {
                if (reportContent == null)
                {
                    return "Report file not created";
                }

                if (reportContent.Contains("## Features") &&
                    reportContent.Contains("## Bugs"))
                {
                    return null;
                }

                return "Report file missing expected routed section headings";
            });
    }

    /// <summary>
    ///     Runs a validation test with common test execution logic.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    /// <param name="testName">The name of the test.</param>
    /// <param name="mockFactory">The mock connector factory.</param>
    /// <param name="reportFileName">Optional report file name to generate.</param>
    /// <param name="validator">Function to validate test results. Returns null on success or error message on failure.</param>
    private static void RunValidationTest(
        Context context,
        DemaConsulting.TestResults.TestResults testResults,
        string testName,
        Func<IRepoConnector> mockFactory,
        string? reportFileName,
        Func<string, string?, string?> validator)
    {
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult(testName);

        try
        {
            using var tempDir = new TemporaryDirectory();
            var logFile = tempDir.GetFilePath($"{testName}.log");
            var reportFile = reportFileName != null ? tempDir.GetFilePath(reportFileName) : null;

            // Build command line arguments
            List<string> args =
            [
                "--silent",
                "--log", logFile,
                "--build-version", "2.0.0"
            ];

            if (reportFile != null)
            {
                args.Add("--report");
                args.Add(reportFile);

                // Include known issues if this is the known issues test
                if (testName.Contains("KnownIssues"))
                {
                    args.Add("--include-known-issues");
                }
            }

            // Run the program
            int exitCode;
            using (var testContext = Context.Create([.. args], mockFactory))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            // Check if execution succeeded
            if (exitCode == 0)
            {
                // Read log and report contents
                var logContent = File.ReadAllText(logFile);
                var reportContent = reportFile != null && File.Exists(reportFile)
                    ? File.ReadAllText(reportFile)
                    : null;

                // Validate the results
                var errorMessage = validator(logContent, reportContent);

                if (errorMessage == null)
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                    context.WriteLine($"✓ {testName} - Passed");
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = errorMessage;
                    context.WriteError($"✗ {testName} - Failed: {errorMessage}");
                }
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Program exited with code {exitCode}";
                context.WriteError($"✗ {testName} - Failed: Exit code {exitCode}");
            }
        }
        // Generic catch is justified here to handle any exception during test execution
        catch (Exception ex)
        {
            HandleTestException(test, context, testName, ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Writes test results to a file in TRX or JUnit format.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results to write.</param>
    private static void WriteResultsFile(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        if (context.ResultsFile == null)
        {
            return;
        }

        try
        {
            var extension = Path.GetExtension(context.ResultsFile).ToLowerInvariant();
            string content;

            if (extension == ".trx")
            {
                content = TrxSerializer.Serialize(testResults);
            }
            else if (extension == ".xml")
            {
                // Assume JUnit format for .xml extension
                content = JUnitSerializer.Serialize(testResults);
            }
            else
            {
                context.WriteError($"Error: Unsupported results file format '{extension}'. Use .trx or .xml extension.");
                return;
            }

            // Create the folder of the results file when it does not exist, then write the file
            PathHelpers.CreateParentDirectory(context.ResultsFile);
            File.WriteAllText(context.ResultsFile, content);
            context.WriteLine($"Results written to {context.ResultsFile}");
        }
        // Generic catch is justified here as a top-level handler to log file write errors
        catch (Exception ex)
        {
            context.WriteError($"Error: Failed to write results file: {ex.Message}");
        }
    }

    /// <summary>
    ///     Creates a new test result object with common properties.
    /// </summary>
    /// <param name="testName">The name of the test.</param>
    /// <returns>A new test result object.</returns>
    private static DemaConsulting.TestResults.TestResult CreateTestResult(string testName)
    {
        return new DemaConsulting.TestResults.TestResult
        {
            Name = testName,
            ClassName = "Validation",
            CodeBase = "BuildMark"
        };
    }

    /// <summary>
    ///     Finalizes a test result by setting its duration and adding it to the collection.
    /// </summary>
    /// <param name="test">The test result to finalize.</param>
    /// <param name="startTime">The start time of the test.</param>
    /// <param name="testResults">The test results collection to add to.</param>
    private static void FinalizeTestResult(
        DemaConsulting.TestResults.TestResult test,
        DateTime startTime,
        DemaConsulting.TestResults.TestResults testResults)
    {
        test.Duration = DateTime.UtcNow - startTime;
        testResults.Results.Add(test);
    }

    /// <summary>
    ///     Handles test exceptions by setting failure information and logging the error.
    /// </summary>
    /// <param name="test">The test result to update.</param>
    /// <param name="context">The context for output.</param>
    /// <param name="displayName">The display name for console output.</param>
    /// <param name="ex">The exception that occurred.</param>
    private static void HandleTestException(
        DemaConsulting.TestResults.TestResult test,
        Context context,
        string displayName,
        Exception ex)
    {
        test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
        test.ErrorMessage = $"Exception: {ex.Message}";
        context.WriteError($"✗ {displayName} - Failed: {ex.Message}");
    }
}
