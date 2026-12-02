using Invex.Extensions.Hosting.Control;
using Invex.Extensions.Hosting.WindowsServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Invex.Extensions.Hosting.WindowsServices.TestService;

/// <summary>
///     Appends a "started" line to the file given by <c>--marker</c> each time it starts, then behaves as <c>--mode</c>
///     says: <c>run</c> (keep running), <c>exit-code</c> (stop itself with exit code 3) or <c>throw</c> (fail a
///     background service).
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        builder.AddWindowsServiceIntegration(options => options.ServiceName = "InvexHostingTestService");

        if (WindowsServiceCommands.TryRun(builder, args, out var exitCode))
            return exitCode;

        builder.Services.AddHostedService<Worker>();

        var host = builder.Build();

        try
        {
            host.Run();
        }
        catch (Exception)
        {
            // The 11.0 hosting packages (used by the net11.0 build) rethrow a failed background service from Run;
            // the service has already reported its exit code.
            return Environment.ExitCode != 0 ? Environment.ExitCode : 1;
        }

        return Environment.ExitCode;
    }
}

internal sealed class Worker(IConfiguration configuration, IHostControl hostControl) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var marker = configuration["marker"];

        if (!string.IsNullOrEmpty(marker))
            await AppendAsync(marker!, $"started {Environment.CurrentDirectory}{Environment.NewLine}", stoppingToken);

        var mode = configuration["mode"] ?? "run";

        if (mode == "run")
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);

            return;
        }

        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

        if (mode == "exit-code")
            hostControl.StopApplication(3);
        else
            throw new InvalidOperationException("Failing on purpose.");
    }

    /// <summary>
    ///     Appends to the marker file, retrying while the test has it open, so that only the failure the mode asks for
    ///     stops the service.
    /// </summary>
    private static async Task AppendAsync(string path, string text, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                using var writer = new StreamWriter(stream);
                await writer.WriteAsync(text);

                return;
            }
            catch (IOException) when (attempt < 20)
            {
                await Task.Delay(100, cancellationToken);
            }
        }
    }
}
