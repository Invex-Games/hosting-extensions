namespace Invex.Extensions.Hosting.WindowsServices.Tests;

[TestFixture]
public class WindowsServiceHostingExtensionsTests
{
    private Func<bool> _originalIsWindowsService = null!;
    private string _originalDirectory = null!;

    [SetUp]
    public void SetUp()
    {
        _originalIsWindowsService = WindowsServiceHostingExtensions.IsWindowsService;
        _originalDirectory = Environment.CurrentDirectory;
    }

    [TearDown]
    public void TearDown()
    {
        WindowsServiceHostingExtensions.IsWindowsService = _originalIsWindowsService;
        Environment.CurrentDirectory = _originalDirectory;
    }

    [Test]
    public void AddWindowsServiceIntegration_Defaults_Names_To_The_Application_Name()
    {
        // Arrange
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = "Sample.Worker",
        });

        // Act
        builder.AddWindowsServiceIntegration();

        // Assert
        var options = (WindowsServiceOptions)((IHostApplicationBuilder)builder).Properties[WindowsServiceHostingExtensions.OptionsKey];
        options.ServiceName.ShouldBe("Sample.Worker");
        options.EventLogSourceName.ShouldBe("Sample.Worker");
    }

    [Test]
    public void AddWindowsServiceIntegration_Registers_IHostControl_Once()
    {
        // Arrange
        var builder = Host.CreateApplicationBuilder([]);
        builder.Services.AddHostControl();

        // Act
        builder.AddWindowsServiceIntegration(options => options.ServiceName = "Worker");

        // Assert
        builder.Services.Count(descriptor => descriptor.ServiceType == typeof(IHostControl)).ShouldBe(1);

        using var host = builder.Build();
        host.Services.GetRequiredService<IHostControl>().ShouldNotBeNull();
    }

    [Test]
    public void Outside_A_Service_The_Lifetime_And_Directory_Are_Unchanged()
    {
        // Arrange
        WindowsServiceHostingExtensions.IsWindowsService = () => false;
        var builder = Host.CreateApplicationBuilder([]);

        // Act
        builder.AddWindowsServiceIntegration(options => options.ServiceName = "Worker");

        // Assert
        builder
            .Services
            .ShouldNotContain(descriptor => descriptor.ServiceType == typeof(IHostLifetime)
                                            && descriptor.ImplementationType == typeof(ExitCodeWindowsServiceLifetime));

        Environment.CurrentDirectory.ShouldBe(_originalDirectory);
    }

    [Test]
    public void As_A_Service_The_Exit_Code_Lifetime_Is_Used_And_The_Directory_Is_The_Program_Folder()
    {
        if (!ServiceValidation.IsWindows)
            Assert.Ignore("Windows only.");

        // Arrange
        WindowsServiceHostingExtensions.IsWindowsService = () => true;
        var builder = Host.CreateApplicationBuilder([]);

        // Act
        builder.AddWindowsServiceIntegration(options => options.ServiceName = "Worker");

        // Assert
        builder
            .Services
            .Where(descriptor => descriptor.ServiceType == typeof(IHostLifetime))
            .Select(descriptor => descriptor.ImplementationType)
            .ShouldBe([typeof(ExitCodeWindowsServiceLifetime)]);

        Path
            .GetFullPath(Environment.CurrentDirectory)
            .TrimEnd(Path.DirectorySeparatorChar)
            .ShouldBe(Path.GetFullPath(AppContext.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar));
    }

    [Test]
    public void AddWindowsServiceIntegration_Rejects_Names_ServiceBase_Cannot_Run()
    {
        // Arrange
        var builder = Host.CreateApplicationBuilder([]);

        // Act + Assert
        Should.Throw<ArgumentException>(() => builder.AddWindowsServiceIntegration(options => options.ServiceName = new string('x', 81)));
    }

    [Test]
    public void UseWindowsServiceIntegration_Stores_Options_For_The_Commands()
    {
        // Arrange
        var hostBuilder = Host.CreateDefaultBuilder([]);

        // Act
        hostBuilder.UseWindowsServiceIntegration(options => options.ServiceName = "Worker");

        // Assert
        var handled = WindowsServiceCommands.TryRun(hostBuilder, ["run"], out _);
        handled.ShouldBeFalse();
        ((WindowsServiceOptions)hostBuilder.Properties[WindowsServiceHostingExtensions.OptionsKey]).ServiceName.ShouldBe("Worker");

        using var host = hostBuilder.Build();
        host.Services.GetRequiredService<IHostControl>().ShouldNotBeNull();
    }
}
