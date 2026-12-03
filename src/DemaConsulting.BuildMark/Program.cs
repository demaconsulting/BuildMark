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

using System.Reflection;
using System.Text.Json;
using DemaConsulting.BuildMark.BuildNotes;
using DemaConsulting.BuildMark.Cli;
using DemaConsulting.BuildMark.Configuration;
using DemaConsulting.BuildMark.RepoConnectors;
using DemaConsulting.BuildMark.SelfTest;
using DemaConsulting.BuildMark.Utilities;
using DemaConsulting.BuildMark.Version;
using GraphQL.Client.Http;
using YamlDotNet.Core;

namespace DemaConsulting.BuildMark;

/// <summary>
///     Main program entry point for the BuildMark tool.
/// </summary>
internal static class Program
{
    /// <summary>
    ///     Gets the application version string.
    /// </summary>
    /// <remarks>
    ///     The version is resolved using the following fallback chain:
    ///     <list type="number">
    ///         <item><see cref="AssemblyInformationalVersionAttribute"/> — preferred because it includes
    ///         pre-release labels and build metadata (e.g., <c>1.2.3-beta.1+abc123</c>).</item>
    ///         <item><c>assembly.GetName().Version</c> — numeric fallback when the informational
    ///         attribute is absent.</item>
    ///         <item><c>"0.0.0"</c> — final safety net for test assemblies or stripped builds that
    ///         carry neither attribute.</item>
    ///     </list>
    /// </remarks>
    public static string Version
    {
        get
        {
            // Get the assembly containing this program
            var assembly = typeof(Program).Assembly;

            // Try to get version from assembly attributes, fallback to AssemblyVersion, or default to 0.0.0
            return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                   ?? assembly.GetName().Version?.ToString()
                   ?? "0.0.0";
        }
    }

    /// <summary>
    ///     Main entry point for the BuildMark tool.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code: 0 for success, non-zero for failure.</returns>
    /// <remarks>
    ///     <para>
    ///         The <c>help</c> command is answered first, by <see cref="HelpCommand"/>, before the
    ///         command-line options are parsed: <c>help</c> is a command and not an option, so
    ///         <see cref="Context.Create(string[])"/> would reject it. Its exit code is returned as is.
    ///     </para>
    ///     <para>
    ///         Expected failures (see <see cref="IsExpectedError"/>) have their messages written to
    ///         <see cref="Console.Error"/> as <c>Error: {message}</c>, and exit code 1 is returned without
    ///         a stack trace. Any other exception type is re-thrown after logging so that the runtime can
    ///         generate event logs for unexpected failures.
    ///         The method itself runs on the main thread; no async execution occurs at this level.
    ///     </para>
    /// </remarks>
    internal static int Main(string[] args)
    {
        try
        {
            // Answer the help command before the options are parsed
            if (HelpCommand.Default.TryRun(args, out var helpExitCode))
            {
                return helpExitCode;
            }

            // Create context from command-line arguments
            using var context = Context.Create(args);

            // Run the program logic
            Run(context);

            // Return the exit code from the context
            return context.ExitCode;
        }
        catch (Exception ex) when (IsExpectedError(ex))
        {
            // Print expected failures (bad arguments, file, data, or network problems) and return error code
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            // Print unexpected exceptions and re-throw to generate event logs
            Console.Error.WriteLine($"Unexpected error: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    ///     Determines whether an exception is an expected failure that is reported as a plain error.
    /// </summary>
    /// <param name="ex">The exception that reached <see cref="Main"/>. Must not be null.</param>
    /// <returns>
    ///     <see langword="true"/> for argument and operation errors, file-system errors
    ///     (<see cref="IOException"/> and its subclasses, <see cref="UnauthorizedAccessException"/>),
    ///     bad-data errors (<see cref="FormatException"/>, <see cref="InvalidDataException"/>, and the
    ///     <see cref="JsonException"/> and <see cref="YamlException"/> of the parsers the tool uses), and
    ///     network errors (<see cref="HttpRequestException"/> and <see cref="GraphQLHttpRequestException"/>);
    ///     otherwise <see langword="false"/>.
    /// </returns>
    /// <remarks>
    ///     These failures come from what the user supplied (arguments, files, data) or from the
    ///     repository service the tool queries, so a one-line <c>Error:</c> message and exit code 1 serve
    ///     the user better than a stack trace and a runtime crash code. Stateless and thread-safe.
    /// </remarks>
    internal static bool IsExpectedError(Exception ex) =>
        ex is ArgumentException
            or InvalidOperationException
            or IOException
            or UnauthorizedAccessException
            or FormatException
            or InvalidDataException
            or JsonException
            or YamlException
            or HttpRequestException
            or GraphQLHttpRequestException;

    /// <summary>
    ///     Runs the program logic based on the provided context.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    /// <remarks>
    ///     <para>
    ///         This method is <see langword="public"/> to serve as the test injection point.
    ///         Unit and integration tests construct a pre-configured <see cref="Context"/> and
    ///         call <c>Run</c> directly, bypassing the argument-parsing step in <c>Main</c> and
    ///         allowing individual code paths to be exercised in isolation.
    ///     </para>
    ///     <para>
    ///         As a side effect, the method mutates <see cref="Context.ExitCode"/> — callers
    ///         must read <c>context.ExitCode</c> after <c>Run</c> returns to determine success
    ///         or failure; the method itself has no return value.
    ///     </para>
    /// </remarks>
    public static void Run(Context context)
    {
        // Priority 1: Version query
        if (context.Version)
        {
            context.WriteLine(Version);
            return;
        }

        // Print application banner
        PrintBanner(context);

        // Priority 2: Help
        if (context.Help)
        {
            PrintHelp(context);
            return;
        }

        // Priority 3: Self-Validation
        if (context.Validate)
        {
            Validation.Run(context);
            return;
        }

        // Priority 4: Configuration linting
        if (context.Lint)
        {
            var loadResult = LoadConfiguration();
            loadResult.ReportTo(context);
            return;
        }

        // Priority 5: Build notes processing
        ProcessBuildNotes(context);
    }

    /// <summary>
    ///     Prints the application banner.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <remarks>
    ///     Called unconditionally after the version-flag check in the <see cref="Run"/> dispatch
    ///     sequence, so the banner is visible for every execution path except <c>--version</c>.
    ///     Factored out from <see cref="Run"/> to keep the dispatch sequence readable and to
    ///     allow the banner format to change without modifying the dispatch logic.
    /// </remarks>
    private static void PrintBanner(Context context)
    {
        context.WriteLine($"BuildMark version {Version}");
        context.WriteLine("Copyright (c) DEMA Consulting");
        context.WriteLine("");
    }

    /// <summary>
    ///     Prints usage information, ending with a pointer to the built-in help topics.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <remarks>
    ///     Called for all three help-flag variants (<c>-?</c>, <c>-h</c>, <c>--help</c>) from
    ///     the <see cref="Run"/> dispatch sequence.  Factored out from <see cref="Run"/> so that
    ///     the help text can evolve independently of the dispatch logic and so that a single
    ///     method is the authoritative source of the usage message.
    /// </remarks>
    private static void PrintHelp(Context context)
    {
        context.WriteLine($"Usage: {HelpCommand.ToolName} [options]");
        context.WriteLine($"       {HelpCommand.ToolName} help [topic]");
        context.WriteLine("");
        context.WriteLine("Options:");
        context.WriteLine("  -v, --version                Display version information");
        context.WriteLine("  -?, -h, --help               Display this help message");
        context.WriteLine("  --silent                     Suppress console output");
        context.WriteLine("  --validate                   Run self-validation");
        context.WriteLine("  --lint                       Validate .buildmark.yaml and exit");
        context.WriteLine("  --results <file>             Write validation results (TRX or JUnit format)");
        context.WriteLine("  --log <file>                 Write output to log file");
        context.WriteLine("  --build-version <version>    Specify the build version");
        context.WriteLine("  --report <file>              Specify the report file name");
        context.WriteLine("  --depth <depth>              Specify the markdown heading depth (default: 1)");
        context.WriteLine("  --include-known-issues       Include known issues in the report");
        context.WriteLine("");
        context.WriteLine(HelpCommand.Default.Footer);
    }

    /// <summary>
    ///     Processes build notes and generates markdown output.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    /// <remarks>
    ///     This method is called on the UI thread and blocks until the connector completes.
    ///     Side effects include: writing build summary lines to the context output, writing
    ///     the markdown report file to <c>effectiveReportFile</c>, and setting
    ///     <see cref="Context.ExitCode"/> to 1 on any error.
    ///     When <see cref="Context.ConnectorFactory"/> is non-null, configuration-based
    ///     routing is not applied (test isolation path). When it is null, the connector
    ///     is configured via
    ///     <see cref="RepoConnectorBase.Configure"/> before use.
    /// </remarks>
    private static void ProcessBuildNotes(Context context)
    {
        // Load the optional configuration before attempting report generation.
        var loadResult = LoadConfiguration();
        loadResult.ReportTo(context);
        if (loadResult.HasErrors)
        {
            return;
        }

        // Use the default configuration when no file was found (absence of errors means file is simply missing)
        var effectiveConfig = loadResult.Config ?? BuildMarkConfig.CreateDefault();

        // Resolve effective report options: CLI arguments override config file values
        var effectiveReportFile = context.ReportFile ?? effectiveConfig.Report?.File;
        var effectiveReportDepth = context.Depth ?? effectiveConfig.Report?.Depth ?? 1;
        var effectiveIncludeKnownIssues = context.IncludeKnownIssues || (effectiveConfig.Report?.IncludeKnownIssues ?? false);

        // Create repository connector using factory if provided, otherwise use the configured connector.
        var connector = context.ConnectorFactory?.Invoke() ?? RepoConnectorFactory.Create(effectiveConfig.Connector);

        // Configure routing rules on the connector when not using a test factory
        if (context.ConnectorFactory == null && connector is RepoConnectorBase configurableConnector)
        {
            // Pass rules and sections from configuration to the connector
            configurableConnector.Configure(
                effectiveConfig.Rules,
                effectiveConfig.Sections);
        }

        // Parse build version if provided
        VersionTag? buildVersion = null;
        if (context.BuildVersion != null)
        {
            try
            {
                buildVersion = VersionTag.Create(context.BuildVersion);
            }
            catch (ArgumentException)
            {
                context.WriteError($"Error: Invalid build version format: {context.BuildVersion}");
                return;
            }
        }

        // Create build information
        context.WriteLine("Generating build information...");
        BuildInformation buildInfo;
        try
        {
            buildInfo = connector.GetBuildInformationAsync(buildVersion).GetAwaiter().GetResult();
        }
        catch (InvalidOperationException ex)
        {
            context.WriteError($"Error: {ex.Message}");
            return;
        }

        // Display build information summary
        context.WriteLine($"Build Version: {buildInfo.CurrentVersionTag.VersionTag.Tag}");
        context.WriteLine($"Commit Hash: {buildInfo.CurrentVersionTag.CommitHash}");
        if (buildInfo.BaselineVersionTag != null)
        {
            context.WriteLine($"Previous Version: {buildInfo.BaselineVersionTag.VersionTag.Tag}");
            context.WriteLine($"Previous Commit Hash: {buildInfo.BaselineVersionTag.CommitHash}");
        }
        context.WriteLine($"Changes: {buildInfo.Changes.Count}");
        context.WriteLine($"Bugs Fixed: {buildInfo.Bugs.Count}");
        context.WriteLine($"Known Issues: {buildInfo.KnownIssues.Count}");

        // Export markdown report if requested
        if (effectiveReportFile != null)
        {
            context.WriteLine($"Writing build report to {effectiveReportFile}...");
            try
            {
                var markdown = buildInfo.ToMarkdown(effectiveReportDepth, effectiveIncludeKnownIssues);

                // Create the folder of the report file when it does not exist, then write the file
                PathHelpers.CreateParentDirectory(effectiveReportFile);
                File.WriteAllText(effectiveReportFile, markdown);
                context.WriteLine("Build report generated successfully.");
            }
            // Generic catch is justified here to handle any file system exception gracefully
            // and allow the program to continue execution rather than crashing
            catch (Exception ex)
            {
                context.WriteError($"Error: Failed to write report: {ex.Message}");
            }
        }
    }

    /// <summary>
    ///     Loads the optional repository configuration.
    /// </summary>
    /// <returns>The configuration load result.</returns>
    /// <remarks>
    ///     Uses a sync-over-async pattern (<c>GetAwaiter().GetResult()</c>) to call the
    ///     async <see cref="BuildMarkConfigReader.ReadAsync"/> method. This is safe because
    ///     the method is always called from the UI/main thread, which does not hold a
    ///     synchronization context that could cause a deadlock.
    /// </remarks>
    private static ConfigurationLoadResult LoadConfiguration()
    {
        return BuildMarkConfigReader.ReadAsync(Environment.CurrentDirectory).GetAwaiter().GetResult();
    }
}
