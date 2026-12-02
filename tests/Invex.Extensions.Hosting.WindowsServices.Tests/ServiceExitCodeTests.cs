namespace Invex.Extensions.Hosting.WindowsServices.Tests;

[TestFixture]
public class ServiceExitCodeTests
{
    [Test]
    public void An_Explicit_Exit_Code_Wins() =>
        ServiceExitCode.Resolve(3, false, []).ShouldBe(3);

    [Test]
    public void A_Clean_Stop_Reports_Zero() =>
        ServiceExitCode.Resolve(0, true, [new CompletedService()]).ShouldBe(0);

    [Test]
    public async Task A_Failed_Background_Service_Reports_One_When_The_App_Stopped_Itself()
    {
        // Arrange
        var failed = await StartAsync(new FailingService());

        // Act + Assert
        ServiceExitCode.Resolve(0, true, [new CompletedService(), failed]).ShouldBe(ServiceExitCode.BackgroundServiceFailed);
    }

    [Test]
    public async Task A_Failed_Background_Service_Is_Ignored_When_Windows_Stopped_The_Service()
    {
        // Arrange
        var failed = await StartAsync(new FailingService());

        // Act + Assert
        ServiceExitCode.Resolve(0, false, [failed]).ShouldBe(0);
    }

    private static async Task<BackgroundService> StartAsync(BackgroundService service)
    {
        await service.StartAsync(CancellationToken.None);

        try
        {
            await service.ExecuteTask!;
        }
        catch (InvalidOperationException)
        {
            // Expected.
        }

        return service;
    }

    private sealed class FailingService : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Yield();

            throw new InvalidOperationException("Failed.");
        }
    }

    private sealed class CompletedService : BackgroundService
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
            Task.CompletedTask;
    }
}
