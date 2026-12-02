using System.Security.Principal;

namespace Invex.Extensions.Hosting.WindowsServices.Tests;

/// <summary>
///     Installs the test service for real and checks the Service Control Manager restarts it after it stops itself
///     with an error. Needs Windows and an elevated process (GitHub's Windows runners are both); otherwise ignored.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ServiceIntegrationTests
{
    private static readonly TimeSpan RestartWait = TimeSpan.FromSeconds(60);

    private string _serviceName = null!;
    private string _marker = null!;

    [SetUp]
    public void SetUp()
    {
        if (!ServiceValidation.IsWindows)
            Assert.Ignore("Windows only.");

#if NET
        if (!OperatingSystem.IsWindows())
            return;
#endif

        using (var identity = WindowsIdentity.GetCurrent())
            if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
                Assert.Ignore("Needs an elevated process.");

        _serviceName = $"InvexHostingTest-{Guid.NewGuid():N}".Substring(0, 32);
        _marker = Path.Combine(Path.GetTempPath(), $"{_serviceName}.log");
    }

    [TearDown]
    public void TearDown()
    {
#if NET
        if (!OperatingSystem.IsWindows())
            return;
#endif

        if (_serviceName is null)
            return;

        try
        {
            if (WindowsServiceInstaller.GetStatus(_serviceName) is not null)
                WindowsServiceInstaller.Uninstall(_serviceName, TimeSpan.FromSeconds(30));
        }
        catch (Exception ex)
        {
            TestContext.Out.WriteLine($"Cleanup failed: {ex}");
        }

        if (File.Exists(_marker))
            File.Delete(_marker);
    }

    [TestCase("exit-code")]
    [TestCase("throw")]
    public async Task Service_Is_Restarted_After_Stopping_Itself_With_An_Error(string mode)
    {
#if NET
        if (!OperatingSystem.IsWindows())
            return;
#endif

        // Arrange
        Install(mode);

        // Act
        WindowsServiceInstaller.Start(_serviceName);

        // Assert
        var started = await WaitForStartsAsync(2, RestartWait);
        started.ShouldBeGreaterThanOrEqualTo(2, "The Service Control Manager should restart the service.");
    }

    [Test]
    public async Task Service_Runs_In_Its_Own_Folder_And_Stays_Stopped_After_A_Normal_Stop()
    {
#if NET
        if (!OperatingSystem.IsWindows())
            return;
#endif

        // Arrange
        var program = Install("run");
        WindowsServiceInstaller.Start(_serviceName);
        (await WaitForStartsAsync(1, TimeSpan.FromSeconds(30))).ShouldBe(1);

        // Act
        WindowsServiceInstaller.Stop(_serviceName);
        await Task.Delay(TimeSpan.FromSeconds(5));

        // Assert
        WindowsServiceInstaller.GetStatus(_serviceName).ShouldBe(ServiceControllerStatus.Stopped);
        var lines = ReadStarts();
        lines.Length.ShouldBe(1);

        lines[0]
            .Substring("started ".Length)
            .TrimEnd('\\')
            .ShouldBe(Path.GetDirectoryName(program)!.TrimEnd('\\'), StringCompareShould.IgnoreCase);
    }

    [Test]
    public void Status_Command_Reports_A_Missing_Service()
    {
        // Arrange
        var (program, leadingArguments) = TestServiceProgram();

        var startInfo = new ProcessStartInfo(program)
        {
            Arguments = string.Join(" ",
                leadingArguments.Concat(["service", "status", "--name", _serviceName]).Select(ServiceCommandLine.Quote)),
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };

        // Act
        using var process = Process.Start(startInfo)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        // Assert
        process.ExitCode.ShouldBe(0, output);
        output.ShouldContain($"Service '{_serviceName}' is not installed.");
    }

#if NET
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
#endif
    private string Install(string mode)
    {
        var (program, leadingArguments) = TestServiceProgram();

        var options = new WindowsServiceOptions
        {
            ServiceName = _serviceName,
            Description = "Invex.Extensions.Hosting.WindowsServices integration test",
            StartType = ServiceStartType.Manual,
            Account = ServiceAccount.LocalSystem,
            Recovery = new([TimeSpan.FromSeconds(1)], TimeSpan.FromDays(1), true),
            EventLogSourceName = "InvexHostingTestService",
        };

        foreach (var argument in leadingArguments.Concat(["--mode", mode, "--marker", _marker]))
            options.Arguments.Add(argument);

        WindowsServiceInstaller.Install(options, program);

        return leadingArguments.Count > 0
            ? leadingArguments[0]
            : program;
    }

    /// <summary>
    ///     The test service's executable, or <c>dotnet</c> and its assembly when no app host was copied.
    /// </summary>
    private static (string Program, IReadOnlyList<string> LeadingArguments) TestServiceProgram()
    {
        var directory = AppContext.BaseDirectory;
        var exe = Path.Combine(directory, "Invex.Extensions.Hosting.WindowsServices.TestService.exe");

        if (File.Exists(exe))
            return (exe, []);

        var dll = Path.ChangeExtension(exe, ".dll");

        var dotnet = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH")
                     ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "dotnet.exe");

        return (dotnet, [dll]);
    }

    private string[] ReadStarts() =>
        File.Exists(_marker)
            ? File
                .ReadAllLines(_marker)
                .Where(line => line.StartsWith("started ", StringComparison.Ordinal))
                .ToArray()
            : [];

    private async Task<int> WaitForStartsAsync(int count, TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();

        while (stopwatch.Elapsed < timeout)
        {
            try
            {
                if (ReadStarts().Length >= count)
                    break;
            }
            catch (IOException)
            {
                // The service is writing the file.
            }

            await Task.Delay(250);
        }

        return ReadStarts().Length;
    }
}
