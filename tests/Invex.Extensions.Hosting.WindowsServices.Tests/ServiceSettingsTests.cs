namespace Invex.Extensions.Hosting.WindowsServices.Tests;

[TestFixture]
public class ServiceSettingsTests
{
    [Test]
    public void Default_Recovery_Restarts_Twice_After_A_Minute_Then_Takes_No_Action()
    {
        // Act
        var actions = ServiceRecovery.Default.ToActions();

        // Assert
        actions.ShouldBe([(ScActionType.Restart, 60_000), (ScActionType.Restart, 60_000), (ScActionType.None, 0)]);
        ServiceRecovery.Default.ResetPeriod.ShouldBe(TimeSpan.FromDays(1));
        ServiceRecovery.Default.KeepRestarting.ShouldBeFalse();
    }

    [Test]
    public void None_Recovery_Has_No_Actions() =>
        ServiceRecovery.None.ToActions().ShouldBeEmpty();

    [Test]
    public void KeepRestarting_Leaves_The_Last_Restart_To_Repeat()
    {
        // Arrange
        var recovery = new ServiceRecovery([TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30)], TimeSpan.FromHours(1), true);

        // Act
        var actions = recovery.ToActions();

        // Assert
        actions.ShouldBe([(ScActionType.Restart, 5_000), (ScActionType.Restart, 30_000)]);
    }

    [Test]
    public void KeepRestarting_Is_False_Without_Delays() =>
        new ServiceRecovery([], TimeSpan.Zero, true).KeepRestarting.ShouldBeFalse();

    [Test]
    public void Recovery_Rejects_Negative_Delays() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new ServiceRecovery([TimeSpan.FromSeconds(-1)], TimeSpan.Zero));

    [Test]
    public void Recovery_Rejects_Negative_Reset_Period() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new ServiceRecovery([], TimeSpan.FromSeconds(-1)));

    [TestCase("LocalService", @"NT AUTHORITY\LocalService")]
    [TestCase("localservice", @"NT AUTHORITY\LocalService")]
    [TestCase(@"NT AUTHORITY\LocalService", @"NT AUTHORITY\LocalService")]
    [TestCase("NetworkService", @"NT AUTHORITY\NetworkService")]
    [TestCase(@"nt authority\networkservice", @"NT AUTHORITY\NetworkService")]
    [TestCase("LocalSystem", null)]
    [TestCase(@"NT AUTHORITY\SYSTEM", null)]
    [TestCase(@"DOMAIN\worker", @"DOMAIN\worker")]
    public void Account_Parse_Recognises_Built_In_Accounts(string value, string? expectedName) =>
        ServiceAccount.Parse(value).Name.ShouldBe(expectedName);

    [Test]
    public void Account_Parse_Keeps_The_Password_For_User_Accounts_Only()
    {
        ServiceAccount.Parse(@".\worker", "secret").Password.ShouldBe("secret");
        ServiceAccount.Parse("LocalService", "secret").Password.ShouldBeNull();
    }

    [Test]
    public void Account_ToString_Never_Includes_The_Password()
    {
        ServiceAccount.User(@".\worker", "secret").ToString().ShouldBe(@".\worker");
        ServiceAccount.LocalSystem.ToString().ShouldBe("LocalSystem");
    }

    [TestCase("")]
    [TestCase("  ")]
    public void Account_User_Requires_A_Name(string name) =>
        Should.Throw<ArgumentException>(() => ServiceAccount.User(name));

    [Test]
    public void Options_Have_Expected_Defaults()
    {
        // Act
        var options = new WindowsServiceOptions();

        // Assert
        options.StartType.ShouldBe(ServiceStartType.Automatic);
        options.Account.ShouldBeSameAs(ServiceAccount.LocalService);
        options.Recovery.ShouldBeSameAs(ServiceRecovery.Default);
        options.Dependencies.ShouldBeEmpty();
        options.Arguments.ShouldBeEmpty();
    }

    [Test]
    public void ApplyDefaults_Fills_Only_Unset_Names()
    {
        // Arrange
        var options = new WindowsServiceOptions
        {
            ServiceName = "Configured",
        };

        // Act
        options.ApplyDefaults("App");

        // Assert
        options.ServiceName.ShouldBe("Configured");
        options.EventLogSourceName.ShouldBe("App");
    }

    [Test]
    public void Install_Defaults_The_Event_Log_Source_To_The_Application_Name_On_A_Copy()
    {
        // Arrange
        var options = new WindowsServiceOptions
        {
            ServiceName = "Worker",
        };

        // Act
        var installed = WindowsServiceInstaller.WithDefaultEventLogSource(options, "WorkerApp");

        // Assert
        installed.EventLogSourceName.ShouldBe("WorkerApp");
        installed.ServiceName.ShouldBe("Worker");
        options.EventLogSourceName.ShouldBeNull();
    }

    [Test]
    public void Install_Keeps_A_Configured_Event_Log_Source()
    {
        // Arrange
        var options = new WindowsServiceOptions
        {
            ServiceName = "Worker",
            EventLogSourceName = "Custom",
        };

        // Act + Assert
        WindowsServiceInstaller.WithDefaultEventLogSource(options, "WorkerApp").ShouldBeSameAs(options);
    }

    [TestCase(@"C:\app\worker.exe", @"C:\app\worker.exe")]
    [TestCase(@"C:\Program Files\app\worker.exe", @"""C:\Program Files\app\worker.exe""")]
    [TestCase("", @"""""")]
    [TestCase(@"say ""hi""", @"""say \""hi\""""")]
    [TestCase(@"C:\my dir\", @"""C:\my dir\\""")]
    [TestCase(@"a\\""b", @"""a\\\\\""b""")]
    public void Quote_Follows_The_Windows_Argument_Rules(string argument, string expected) =>
        ServiceCommandLine.Quote(argument).ShouldBe(expected);

    [Test]
    public void Build_Joins_The_Program_And_Arguments() =>
        ServiceCommandLine
            .Build([@"C:\Program Files\dotnet\dotnet.exe", @"C:\app\worker.dll"], ["--queue", "two words"])
            .ShouldBe(@"""C:\Program Files\dotnet\dotnet.exe"" C:\app\worker.dll --queue ""two words""");

    [Test]
    public void Dependencies_Become_A_Double_Null_Terminated_List()
    {
        ServiceCommandLine.ToMultiString(["Tcpip", "Dnscache"]).ShouldBe("Tcpip\0Dnscache\0\0");
        ServiceCommandLine.ToMultiString([]).ShouldBeNull();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(@"bad\name")]
    [TestCase("bad/name")]
    public void Service_Names_Are_Validated(string? name) =>
        Should.Throw<ArgumentException>(() => ServiceValidation.ValidateServiceName(name, "name"));

    [Test]
    public void Control_Names_Allow_Display_Names_Up_To_256_Characters()
    {
        Should.NotThrow(() => ServiceValidation.ValidateControlName(new string('x', 256), "name"));
        Should.NotThrow(() => ServiceValidation.ValidateControlName("Worker / Primary", "name"));
        Should.Throw<ArgumentException>(() => ServiceValidation.ValidateControlName(new string('x', 257), "name"));
    }
}
