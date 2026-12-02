using static Invex.Extensions.Hosting.WindowsServices.Native.NativeMethods;

namespace Invex.Extensions.Hosting.WindowsServices.Native;

/// <summary>
///     <see cref="IWindowsServiceManager" /> on the real Service Control Manager: <c>advapi32</c> calls to create,
///     configure and delete services, and <see cref="ServiceController" /> to start, stop and query them.
/// </summary>
#if NET
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
#endif
internal sealed class Win32WindowsServiceManager : IWindowsServiceManager
{
    public static Win32WindowsServiceManager Instance { get; } = new();

    public void Install(WindowsServiceOptions options, string binaryPath)
    {
        var serviceName = options.ServiceName!;

        // Register the event source first: it needs administrator rights the service account usually lacks, and a
        // failure here leaves nothing behind.
        if (!string.IsNullOrWhiteSpace(options.EventLogSourceName) && !EventLog.SourceExists(options.EventLogSourceName))
            EventLog.CreateEventSource(options.EventLogSourceName, "Application");

        var scManager = OpenScManager(ScManagerConnect | ScManagerCreateService, "install a service");

        try
        {
            var service = CreateService(scManager,
                serviceName,
                string.IsNullOrWhiteSpace(options.DisplayName)
                    ? serviceName
                    : options.DisplayName!,
                ServiceAllAccess,
                ServiceWin32OwnProcess,
                ToNativeStartType(options.StartType),
                ServiceErrorNormal,
                binaryPath,
                null,
                IntPtr.Zero,
                ServiceCommandLine.ToMultiString(options.Dependencies),
                options.Account.Name,
                options.Account.Password);

            if (service == IntPtr.Zero)
            {
                var error = Marshal.GetLastWin32Error();

                if (error == ErrorServiceExists)
                    throw new InvalidOperationException(
                        $"A service named '{serviceName}' is already installed. Uninstall it first.");

                throw Win32Error(error, $"Could not create the service '{serviceName}'");
            }

            try
            {
                Configure(service, options);
            }
            catch
            {
                // Don't leave a half-configured service behind.
                DeleteService(service);

                throw;
            }
            finally
            {
                CloseServiceHandle(service);
            }
        }
        finally
        {
            CloseServiceHandle(scManager);
        }
    }

    public void Uninstall(string serviceName, TimeSpan timeout)
    {
        if (GetStatus(serviceName) is null)
            throw NotInstalled(serviceName);

        Stop(serviceName, timeout);

        var scManager = OpenScManager(ScManagerConnect, "uninstall a service");

        try
        {
            var service = OpenService(scManager, serviceName, Delete);

            if (service == IntPtr.Zero)
            {
                var error = Marshal.GetLastWin32Error();

                throw error == ErrorServiceDoesNotExist
                    ? NotInstalled(serviceName)
                    : Win32Error(error, $"Could not open the service '{serviceName}'");
            }

            try
            {
                if (!DeleteService(service))
                {
                    var error = Marshal.GetLastWin32Error();

                    // Already being deleted: the outcome the caller asked for.
                    if (error != ErrorServiceMarkedForDelete)
                        throw Win32Error(error, $"Could not delete the service '{serviceName}'");
                }
            }
            finally
            {
                CloseServiceHandle(service);
            }
        }
        finally
        {
            CloseServiceHandle(scManager);
        }
    }

    public void Start(string serviceName, TimeSpan timeout)
    {
        using var controller = OpenController(serviceName);

        if (controller.Status is ServiceControllerStatus.Running)
            return;

        if (controller.Status is not ServiceControllerStatus.StartPending)
            controller.Start();

        controller.WaitForStatus(ServiceControllerStatus.Running, timeout);
    }

    public void Stop(string serviceName, TimeSpan timeout)
    {
        using var controller = OpenController(serviceName);

        if (controller.Status is ServiceControllerStatus.Stopped)
            return;

        if (controller.Status is not ServiceControllerStatus.StopPending)
            controller.Stop();

        controller.WaitForStatus(ServiceControllerStatus.Stopped, timeout);
    }

    public ServiceControllerStatus? GetStatus(string serviceName)
    {
        using var controller = new ServiceController(serviceName);

        try
        {
            return controller.Status;
        }
        catch (InvalidOperationException ex) when (ex.InnerException is Win32Exception
                                                   {
                                                       NativeErrorCode: ErrorServiceDoesNotExist,
                                                   })
        {
            return null;
        }
    }

    private ServiceController OpenController(string serviceName)
    {
        if (GetStatus(serviceName) is null)
            throw NotInstalled(serviceName);

        return new(serviceName);
    }

    private static void Configure(IntPtr service, WindowsServiceOptions options)
    {
        if (!string.IsNullOrEmpty(options.Description))
        {
            var text = Marshal.StringToHGlobalUni(options.Description);

            try
            {
                SetConfig(service,
                    ServiceConfigDescription,
                    new ServiceDescription
                    {
                        Description = text,
                    });
            }
            finally
            {
                Marshal.FreeHGlobal(text);
            }
        }

        if (options.StartType is ServiceStartType.AutomaticDelayed)
            SetConfig(service,
                ServiceConfigDelayedAutoStartInfo,
                new BoolInfo
                {
                    Value = 1,
                });

        var actions = options.Recovery.ToActions();
        var actionSize = Marshal.SizeOf<ScAction>();
        var actionArray = actions.Count > 0
            ? Marshal.AllocHGlobal(actionSize * actions.Count)
            : IntPtr.Zero;

        try
        {
            for (var i = 0; i < actions.Count; i++)
                Marshal.StructureToPtr(new ScAction
                    {
                        Type = (int)actions[i].Type,
                        Delay = actions[i].DelayMs,
                    },
                    actionArray + i * actionSize,
                    false);

            SetConfig(service,
                ServiceConfigFailureActions,
                new ServiceFailureActions
                {
                    ResetPeriod = (int)options.Recovery.ResetPeriod.TotalSeconds,
                    ActionCount = actions.Count,
                    Actions = actionArray,
                });
        }
        finally
        {
            if (actionArray != IntPtr.Zero)
                Marshal.FreeHGlobal(actionArray);
        }

        // Also count a stop with a non-zero exit code as a failure, not only a crash.
        SetConfig(service,
            ServiceConfigFailureActionsFlag,
            new BoolInfo
            {
                Value = actions.Count > 0
                    ? 1
                    : 0,
            });
    }

    private static void SetConfig<T>(IntPtr service, uint infoLevel, T info)
        where T : struct
    {
        var buffer = Marshal.AllocHGlobal(Marshal.SizeOf<T>());

        try
        {
            Marshal.StructureToPtr(info, buffer, false);

            if (!ChangeServiceConfig2(service, infoLevel, buffer))
                throw Win32Error(Marshal.GetLastWin32Error(), "Could not configure the service");
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static IntPtr OpenScManager(uint access, string action)
    {
        var scManager = OpenSCManager(null, null, access);

        if (scManager != IntPtr.Zero)
            return scManager;

        var error = Marshal.GetLastWin32Error();

        if (error == ErrorAccessDenied)
            throw new UnauthorizedAccessException(
                $"You need administrator rights to {action}. Run the command from an elevated prompt.");

        throw Win32Error(error, "Could not connect to the Service Control Manager");
    }

    private static uint ToNativeStartType(ServiceStartType startType) =>
        startType switch
        {
            ServiceStartType.Automatic or ServiceStartType.AutomaticDelayed => ServiceAutoStart,
            ServiceStartType.Manual => ServiceDemandStart,
            ServiceStartType.Disabled => ServiceDisabled,
            _ => throw new ArgumentOutOfRangeException(nameof(startType), startType, "Unknown start type."),
        };

    private static InvalidOperationException NotInstalled(string serviceName) =>
        new($"No service named '{serviceName}' is installed.");

    private static Win32Exception Win32Error(int error, string message) =>
        new(error, $"{message}: {new Win32Exception(error).Message}");
}
