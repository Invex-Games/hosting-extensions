namespace Invex.Extensions.Hosting.WindowsServices.Native;

/// <summary>
///     Installs and controls Windows services. Lets the commands be tested without touching the real Service Control
///     Manager.
/// </summary>
internal interface IWindowsServiceManager
{
    void Install(WindowsServiceOptions options, string binaryPath);

    void Uninstall(string serviceName, TimeSpan timeout);

    void Start(string serviceName, TimeSpan timeout);

    void Stop(string serviceName, TimeSpan timeout);

    ServiceControllerStatus? GetStatus(string serviceName);
}
