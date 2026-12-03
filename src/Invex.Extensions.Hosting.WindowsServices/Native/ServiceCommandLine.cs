using System.Reflection;
using System.Text;

namespace Invex.Extensions.Hosting.WindowsServices.Native;

/// <summary>
///     Builds the command line the Service Control Manager runs to start a service (its "path to executable").
/// </summary>
internal static class ServiceCommandLine
{
    /// <summary>
    ///     The program and leading arguments that start the current app: the executable, or <c>dotnet</c> and the entry
    ///     assembly when the app was started with <c>dotnet app.dll</c>.
    /// </summary>
    public static IReadOnlyList<string> CurrentProgram()
    {
#if NET
        var processPath = Environment.ProcessPath;
#else
        string? processPath;

        using (var process = Process.GetCurrentProcess())
            processPath = process.MainModule?.FileName;
#endif

        if (string.IsNullOrEmpty(processPath))
            throw new InvalidOperationException("Could not determine the path of the current program.");

        if (!string.Equals(Path.GetFileNameWithoutExtension(processPath), "dotnet", StringComparison.OrdinalIgnoreCase))
            return [processPath!];

        var entryAssemblyPath = GetEntryAssemblyPath();

        return string.IsNullOrEmpty(entryAssemblyPath)
            ? [processPath!]
            : [processPath!, entryAssemblyPath!];
    }

    /// <summary>
    ///     Joins the program and arguments into one command line, quoting each part so that it parses back to the same
    ///     arguments under the Windows <c>CommandLineToArgvW</c> rules.
    /// </summary>
    public static string Build(IEnumerable<string> program, IEnumerable<string> arguments) =>
        string.Join(" ", program.Concat(arguments).Select(Quote));

    /// <summary>
    ///     Quotes one argument when it is empty or contains white space or quotes, escaping embedded quotes and the
    ///     backslashes that precede them.
    /// </summary>
    public static string Quote(string argument)
    {
        if (argument.Length > 0 && argument.IndexOfAny([' ', '\t', '\n', '\v', '"']) < 0)
            return argument;

        var builder = new StringBuilder(argument.Length + 2);
        builder.Append('"');

        var backslashes = 0;

        foreach (var c in argument)
        {
            if (c == '\\')
            {
                backslashes++;

                continue;
            }

            if (c == '"')
            {
                // Backslashes before a quote are escaped, then the quote itself.
                builder.Append('\\', backslashes * 2 + 1);
                builder.Append('"');
            }
            else
            {
                builder.Append('\\', backslashes);
                builder.Append(c);
            }

            backslashes = 0;
        }

        // Backslashes before the closing quote are escaped so they don't escape it.
        builder.Append('\\', backslashes * 2);
        builder.Append('"');

        return builder.ToString();
    }

    /// <summary>
    ///     A double-null-terminated list, as <c>CreateService</c> expects for dependencies, or <see langword="null" />
    ///     for none.
    /// </summary>
    public static string? ToMultiString(ICollection<string> values) =>
        values.Count is 0
            ? null
            : string.Concat(values.Select(value => value + "\0")) + "\0";

#if NET
    [UnconditionalSuppressMessage("SingleFile",
        "IL3000:Avoid accessing Assembly file path when publishing as a single file",
        Justification = "Only used when the app runs through the dotnet host, which is never single-file.")]
#endif
    private static string? GetEntryAssemblyPath() =>
        Assembly.GetEntryAssembly()?.Location;
}
