namespace Invex.Extensions.Hosting.WindowsServices.Native;

/// <summary>
///     The <c>advapi32</c> Service Control Manager functions <see cref="ServiceController" /> does not cover.
/// </summary>
internal static class NativeMethods
{
    public const int ErrorAccessDenied = 5;
    public const int ErrorServiceMarkedForDelete = 1072;
    public const int ErrorServiceExists = 1073;
    public const int ErrorServiceDoesNotExist = 1060;

    public const uint ScManagerConnect = 0x0001;
    public const uint ScManagerCreateService = 0x0002;

    public const uint ServiceAllAccess = 0xF01FF;
    public const uint Delete = 0x10000;

    public const uint ServiceWin32OwnProcess = 0x00000010;
    public const uint ServiceErrorNormal = 0x00000001;

    public const uint ServiceAutoStart = 0x00000002;
    public const uint ServiceDemandStart = 0x00000003;
    public const uint ServiceDisabled = 0x00000004;

    public const uint ServiceConfigDescription = 1;
    public const uint ServiceConfigFailureActions = 2;
    public const uint ServiceConfigDelayedAutoStartInfo = 3;
    public const uint ServiceConfigFailureActionsFlag = 4;

    [DllImport("advapi32.dll", EntryPoint = "OpenSCManagerW", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr OpenSCManager(string? machineName, string? databaseName, uint desiredAccess);

    [DllImport("advapi32.dll", EntryPoint = "CreateServiceW", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr CreateService(
        IntPtr scManager,
        string serviceName,
        string displayName,
        uint desiredAccess,
        uint serviceType,
        uint startType,
        uint errorControl,
        string binaryPathName,
        string? loadOrderGroup,
        IntPtr tagId,
        string? dependencies,
        string? serviceStartName,
        string? password);

    [DllImport("advapi32.dll", EntryPoint = "OpenServiceW", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr OpenService(IntPtr scManager, string serviceName, uint desiredAccess);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DeleteService(IntPtr service);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool CloseServiceHandle(IntPtr handle);

    [DllImport("advapi32.dll", EntryPoint = "ChangeServiceConfig2W", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ChangeServiceConfig2(IntPtr service, uint infoLevel, IntPtr info);

    /// <summary>
    ///     <c>SERVICE_DESCRIPTIONW</c>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ServiceDescription
    {
        public IntPtr Description;
    }

    /// <summary>
    ///     <c>SERVICE_FAILURE_ACTIONSW</c>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ServiceFailureActions
    {
        public int ResetPeriod;
        public IntPtr RebootMessage;
        public IntPtr Command;
        public int ActionCount;
        public IntPtr Actions;
    }

    /// <summary>
    ///     <c>SC_ACTION</c>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ScAction
    {
        public int Type;
        public int Delay;
    }

    /// <summary>
    ///     <c>SERVICE_DELAYED_AUTO_START_INFO</c> and <c>SERVICE_FAILURE_ACTIONS_FLAG</c>, both a single <c>BOOL</c>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct BoolInfo
    {
        public int Value;
    }
}
