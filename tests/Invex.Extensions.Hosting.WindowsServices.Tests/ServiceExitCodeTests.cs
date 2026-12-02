namespace Invex.Extensions.Hosting.WindowsServices.Tests;

[TestFixture]
public class ServiceExitCodeTests
{
    [Test]
    public void An_Explicit_Exit_Code_Wins() =>
        ServiceExitCode.Resolve(3, false, true).ShouldBe(3);

    [Test]
    public void A_Clean_Stop_Reports_Zero() =>
        ServiceExitCode.Resolve(0, true, false).ShouldBe(0);

    [Test]
    public void A_Failed_Background_Service_Reports_One_When_The_App_Stopped_Itself() =>
        ServiceExitCode.Resolve(0, true, true).ShouldBe(ServiceExitCode.BackgroundServiceFailed);

    [Test]
    public void A_Failed_Background_Service_Is_Ignored_When_Windows_Stopped_The_Service() =>
        ServiceExitCode.Resolve(0, false, true).ShouldBe(0);

    [Test]
    public async Task Faulted_Background_Services_Count_As_Failed()
    {
        var failed = await StartAsync(new FailingService());

        ServiceExitCode.AnyBackgroundServiceFailed([new CompletedService(), failed]).ShouldBeTrue();
    }

    [Test]
    public async Task Canceled_Background_Services_Count_As_Failed()
    {
        var canceled = await StartAsync(new CanceledService());

        ServiceExitCode.AnyBackgroundServiceFailed([canceled]).ShouldBeTrue();
    }

    [Test]
    public async Task Running_And_Completed_Background_Services_Are_Healthy()
    {
        var completed = await StartAsync(new CompletedService());
        var running = new RunningService();
        await running.StartAsync(CancellationToken.None);

        try
        {
            ServiceExitCode.AnyBackgroundServiceFailed([completed, running]).ShouldBeFalse();
        }
        finally
        {
            await running.StopAsync(CancellationToken.None);
        }
    }

    [Test]
    public async Task An_Ignored_Failure_Does_Not_Count_As_Stopping_The_Host()
    {
        var failed = await StartAsync(new FailingService());

        var options = new HostOptions
        {
            BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore,
        };

        ServiceExitCode.BackgroundServiceStoppedHost(options, [failed]).ShouldBeFalse();
    }

    [Test]
    public async Task A_Failure_Under_StopHost_Counts_As_Stopping_The_Host()
    {
        var failed = await StartAsync(new FailingService());

        ServiceExitCode.BackgroundServiceStoppedHost(new HostOptions(), [failed]).ShouldBeTrue();
    }

    private static async Task<BackgroundService> StartAsync(BackgroundService service)
    {
        await service.StartAsync(CancellationToken.None);

        try
        {
            await service.ExecuteTask!;
        }
        catch (Exception ex) when (ex is InvalidOperationException or OperationCanceledException)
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

    private sealed class CanceledService : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Yield();

            throw new TaskCanceledException("Timed out.");
        }
    }

    private sealed class RunningService : BackgroundService
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
            Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private sealed class CompletedService : BackgroundService
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
            Task.CompletedTask;
    }
}
