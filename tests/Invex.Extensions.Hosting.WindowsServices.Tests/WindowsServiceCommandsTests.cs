namespace Invex.Extensions.Hosting.WindowsServices.Tests;

[TestFixture]
public class WindowsServiceCommandsTests
{
    private const string Program = @"C:\Program Files\Worker\worker.exe";

    private IWindowsServiceManager _manager = null!;
    private StringWriter _output = null!;
    private StringWriter _error = null!;
    private WindowsServiceOptions _configured = null!;

    [SetUp]
    public void SetUp()
    {
        _manager = A.Fake<IWindowsServiceManager>();
        _output = new();
        _error = new();

        _configured = new()
        {
            ServiceName = "Worker",
            DisplayName = "Worker Service",
        };
    }

    [TearDown]
    public void TearDown()
    {
        _output.Dispose();
        _error.Dispose();
    }

    private int Run(params string[] args) =>
        WindowsServiceCommands.Run(_configured, args, _manager, () => [Program], _output, _error);

    [TestCase(new string[0], false)]
    [TestCase(new[] { "--urls", "http://*:5000" }, false)]
    [TestCase(new[] { "service" }, true)]
    [TestCase(new[] { "SERVICE", "install" }, true)]
    public void IsServiceCommand_Checks_The_First_Argument(string[] args, bool expected) =>
        WindowsServiceCommands.IsServiceCommand(args).ShouldBe(expected);

    [Test]
    public void TryRun_Ignores_Other_Arguments()
    {
        // Act
        var handled = WindowsServiceCommands.TryRun(_configured, ["--urls", "http://*:5000"], out var exitCode);

        // Assert
        handled.ShouldBeFalse();
        exitCode.ShouldBe(0);
    }

    [Test]
    public void TryRun_Ignores_Other_Arguments_Without_The_Integration()
    {
        // Arrange
        IHostApplicationBuilder builder = Host.CreateApplicationBuilder([]);
        var hostBuilder = Host.CreateDefaultBuilder();

        // Act + Assert
        WindowsServiceCommands.TryRun(builder, ["run"], out var exitCode).ShouldBeFalse();
        exitCode.ShouldBe(0);
        WindowsServiceCommands.TryRun(hostBuilder, ["run"], out exitCode).ShouldBeFalse();
        exitCode.ShouldBe(0);
    }

    [Test]
    public void TryRun_Requires_The_Integration_To_Be_Added()
    {
        // Arrange
        var builder = Host.CreateApplicationBuilder([]);

        // Act + Assert
        Should.Throw<InvalidOperationException>(() => WindowsServiceCommands.TryRun(builder, ["service", "status"], out _));
    }

    [TestCase(null)]
    [TestCase("help")]
    [TestCase("--help")]
    public void Help_Prints_Usage(string? verb)
    {
        // Act
        var exitCode = verb is null
            ? Run("service")
            : Run("service", verb);

        // Assert
        exitCode.ShouldBe(0);
        _output.ToString().ShouldContain("Usage: <program> service <command>");
    }

    [Test]
    public void Install_Uses_The_Configured_Options()
    {
        // Act
        var exitCode = Run("service", "install");

        // Assert
        exitCode.ShouldBe(0);

        A
            .CallTo(() => _manager.Install(A<WindowsServiceOptions>.That.Matches(o => o.ServiceName == "Worker"
                                                                                      && o.DisplayName == "Worker Service"
                                                                                      && o.Account == ServiceAccount.LocalService
                                                                                      && o.Recovery == ServiceRecovery.Default),
                $"\"{Program}\""))
            .MustHaveHappenedOnceExactly();

        _output.ToString().ShouldContain("Installed service 'Worker'");
    }

    [Test]
    public void Install_Applies_Command_Line_Overrides_Without_Changing_The_Configured_Options()
    {
        // Arrange
        WindowsServiceOptions? installed = null;

        A
            .CallTo(() => _manager.Install(A<WindowsServiceOptions>._, A<string>._))
            .Invokes((WindowsServiceOptions options, string _) => installed = options);

        // Act
        var exitCode = Run("service",
            "install",
            "--name",
            "Worker2",
            "--display-name=Worker Two",
            "--description",
            "Second worker",
            "--start",
            "delayed",
            "--account",
            @".\svc",
            "--password",
            "secret",
            "--depends-on",
            "Tcpip",
            "--recovery",
            "10,30",
            "--recovery-reset",
            "3600",
            "--keep-restarting",
            "--",
            "--queue",
            "two words");

        // Assert
        exitCode.ShouldBe(0, _error.ToString());
        installed.ShouldNotBeNull();
        installed.ServiceName.ShouldBe("Worker2");
        installed.DisplayName.ShouldBe("Worker Two");
        installed.Description.ShouldBe("Second worker");
        installed.StartType.ShouldBe(ServiceStartType.AutomaticDelayed);
        installed.Account.Name.ShouldBe(@".\svc");
        installed.Account.Password.ShouldBe("secret");
        installed.Dependencies.ShouldBe(["Tcpip"]);
        installed.Recovery.RestartDelays.ShouldBe([TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30)]);
        installed.Recovery.ResetPeriod.ShouldBe(TimeSpan.FromHours(1));
        installed.Recovery.KeepRestarting.ShouldBeTrue();
        installed.Arguments.ShouldBe(["--queue", "two words"]);

        A
            .CallTo(() => _manager.Install(A<WindowsServiceOptions>._, $"\"{Program}\" --queue \"two words\""))
            .MustHaveHappenedOnceExactly();

        _configured.ServiceName.ShouldBe("Worker");
        _configured.Dependencies.ShouldBeEmpty();
        _output.ToString().ShouldContain("service start --name Worker2");
    }

    [Test]
    public void Unknown_Commands_Are_Reported_Before_Options()
    {
        // Act
        Run("service", "instal", "--start", "delayed");

        // Assert
        _error.ToString().ShouldContain("unknown service command 'instal'");
    }

    [Test]
    public void Install_Password_Applies_To_A_Configured_User_Account()
    {
        // Arrange
        _configured.Account = ServiceAccount.User(@"CORP\svc-worker");
        WindowsServiceOptions? installed = null;

        A
            .CallTo(() => _manager.Install(A<WindowsServiceOptions>._, A<string>._))
            .Invokes((WindowsServiceOptions options, string _) => installed = options);

        // Act
        var exitCode = Run("service", "install", "--password", "s3cret");

        // Assert
        exitCode.ShouldBe(0, _error.ToString());
        installed!.Account.Name.ShouldBe(@"CORP\svc-worker");
        installed.Account.Password.ShouldBe("s3cret");
        _configured.Account.Password.ShouldBeNull();
    }

    [Test]
    public void Install_Recovery_None_Disables_Restarts()
    {
        // Arrange
        WindowsServiceOptions? installed = null;

        A
            .CallTo(() => _manager.Install(A<WindowsServiceOptions>._, A<string>._))
            .Invokes((WindowsServiceOptions options, string _) => installed = options);

        // Act
        Run("service", "install", "--recovery", "none");

        // Assert
        installed!.Recovery.RestartDelays.ShouldBeEmpty();
    }

    [TestCase("uninstall")]
    [TestCase("start")]
    [TestCase("stop")]
    public void Control_Commands_Use_The_Name_And_Timeout(string verb)
    {
        // Act
        var exitCode = Run("service", verb, "--name", "Other", "--timeout", "5");

        // Assert
        exitCode.ShouldBe(0, _error.ToString());

        var call = verb switch
        {
            "uninstall" => A.CallTo(() => _manager.Uninstall("Other", TimeSpan.FromSeconds(5))),
            "start" => A.CallTo(() => _manager.Start("Other", TimeSpan.FromSeconds(5))),
            _ => A.CallTo(() => _manager.Stop("Other", TimeSpan.FromSeconds(5))),
        };

        call.MustHaveHappenedOnceExactly();
    }

    [Test]
    public void Control_Commands_Accept_Long_Display_Names()
    {
        // Arrange
        var displayName = new string('x', 100);

        // Act
        var exitCode = Run("service", "status", "--name", displayName);

        // Assert
        exitCode.ShouldBe(0, _error.ToString());

        A
            .CallTo(() => _manager.GetStatus(displayName))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public void Control_Commands_Default_To_A_30_Second_Timeout()
    {
        // Act
        Run("service", "start");

        // Assert
        A
            .CallTo(() => _manager.Start("Worker", TimeSpan.FromSeconds(30)))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public void Status_Reports_The_State()
    {
        // Arrange
        A
            .CallTo(() => _manager.GetStatus("Worker"))
            .Returns(ServiceControllerStatus.Running);

        // Act
        var exitCode = Run("service", "status");

        // Assert
        exitCode.ShouldBe(0);
        _output.ToString().ShouldContain("Service 'Worker' is Running.");
    }

    [Test]
    public void Status_Reports_A_Missing_Service()
    {
        // Arrange
        A
            .CallTo(() => _manager.GetStatus("Worker"))
            .Returns(null);

        // Act
        Run("service", "status");

        // Assert
        _output.ToString().ShouldContain("Service 'Worker' is not installed.");
    }

    [TestCase("service", "bogus")]
    [TestCase("service", "install", "--unknown", "x")]
    [TestCase("service", "start", "--display-name", "x")]
    [TestCase("service", "install", "--start", "sometimes")]
    [TestCase("service", "install", "--recovery", "soon")]
    [TestCase("service", "install", "--password", "secret")]
    [TestCase("service", "install", "--name")]
    [TestCase("service", "install", "--name", "a", "--name", "b")]
    [TestCase("service", "start", "--", "x")]
    [TestCase("service", "install", "--name", @"bad\name")]
    [TestCase("service", "start", "stray")]
    [TestCase("service", "instal", "--start", "delayed")]
    [TestCase("service", "install", "--name", "a123456789b123456789c123456789d123456789e123456789f123456789g123456789h123456789X")]
    [TestCase("service", "install", "--display-name", "x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789x123456789X")]
    public void Invalid_Usage_Returns_2(params string[] args)
    {
        // Act
        var exitCode = Run(args);

        // Assert
        exitCode.ShouldBe(2);
        _error.ToString().ShouldStartWith("error: ");

        A
            .CallTo(_manager)
            .MustNotHaveHappened();
    }

    [Test]
    public void Failures_Return_1_With_The_Message()
    {
        // Arrange
        A
            .CallTo(() => _manager.Install(A<WindowsServiceOptions>._, A<string>._))
            .Throws(new UnauthorizedAccessException("You need administrator rights to install a service."));

        // Act
        var exitCode = Run("service", "install");

        // Assert
        exitCode.ShouldBe(1);
        _error.ToString().ShouldContain("error: You need administrator rights to install a service.");
    }
}
