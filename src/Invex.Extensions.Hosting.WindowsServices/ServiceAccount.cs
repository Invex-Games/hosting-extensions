namespace Invex.Extensions.Hosting.WindowsServices;

/// <summary>
///     The account a Windows service runs as.
/// </summary>
/// <remarks>
///     <para>
///         Use one of the built-in accounts (<see cref="LocalService" />, <see cref="NetworkService" /> or
///         <see cref="LocalSystem" />) or <see cref="User" /> for a specific user or group managed service account.
///     </para>
///     <para>
///         <see cref="LocalService" /> is the default for new installs because it has the fewest privileges. It cannot
///         write to most folders, including <c>Program Files</c>, so grant it write access to any folder the service
///         writes to (such as a log folder), or choose another account.
///     </para>
/// </remarks>
[PublicAPI]
public sealed class ServiceAccount
{
    private const string LocalServiceName = @"NT AUTHORITY\LocalService";
    private const string NetworkServiceName = @"NT AUTHORITY\NetworkService";

    private ServiceAccount(string? name, string? password)
    {
        Name = name;
        Password = password;
    }

    /// <summary>
    ///     The built-in Local Service account: minimal privileges on the local computer and anonymous network access.
    /// </summary>
    public static ServiceAccount LocalService { get; } = new(LocalServiceName, null);

    /// <summary>
    ///     The built-in Network Service account: minimal local privileges, and the computer's identity on the network.
    /// </summary>
    public static ServiceAccount NetworkService { get; } = new(NetworkServiceName, null);

    /// <summary>
    ///     The built-in Local System account: full privileges on the local computer. This is what nssm uses by default.
    /// </summary>
    public static ServiceAccount LocalSystem { get; } = new(null, null);

    /// <summary>
    ///     The account name passed to the Service Control Manager, such as <c>NT AUTHORITY\LocalService</c> or
    ///     <c>DOMAIN\user</c>, or <see langword="null" /> for <see cref="LocalSystem" />.
    /// </summary>
    public string? Name { get; }

    /// <summary>
    ///     The account's password, or <see langword="null" /> for built-in and group managed service accounts.
    /// </summary>
    public string? Password { get; }

    /// <summary>
    ///     Creates an account for a specific user or group managed service account.
    /// </summary>
    /// <param name="name">
    ///     The account name, such as <c>DOMAIN\user</c>, <c>.\user</c> for a local account, or <c>DOMAIN\gmsa$</c>.
    /// </param>
    /// <param name="password">
    ///     The account's password, or <see langword="null" /> for a group managed service account.
    /// </param>
    /// <returns>The account.</returns>
    /// <exception cref="ArgumentException"><paramref name="name" /> is <see langword="null" />, empty or white space.</exception>
    /// <remarks>
    ///     The account needs the "Log on as a service" right. The installer does not grant it, so the service fails
    ///     to start with error 1069 if the account lacks it.
    /// </remarks>
    public static ServiceAccount User(string name, string? password = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("An account name is required.", nameof(name));

        return new(name, password);
    }

    /// <summary>
    ///     Parses an account from text, as given to the <c>--account</c> option of the <c>service install</c> command.
    /// </summary>
    /// <param name="value">
    ///     <c>LocalService</c>, <c>NetworkService</c> or <c>LocalSystem</c> (case-insensitive, with or without the
    ///     <c>NT AUTHORITY\</c> prefix), or any other account name.
    /// </param>
    /// <param name="password">The password for a user account; ignored for the built-in accounts.</param>
    /// <returns>The matching built-in account, or a user account named <paramref name="value" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="value" /> is <see langword="null" />, empty or white space.</exception>
    public static ServiceAccount Parse(string value, string? password = null)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("An account name is required.", nameof(value));

        var name = value.Trim();

        const string prefix = @"NT AUTHORITY\";

        var unprefixed = name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? name.Substring(prefix.Length)
            : name;

        return unprefixed.ToUpperInvariant() switch
        {
            "LOCALSERVICE" => LocalService,
            "NETWORKSERVICE" => NetworkService,
            "LOCALSYSTEM" or "SYSTEM" => LocalSystem,
            _ => User(name, password),
        };
    }

    /// <summary>
    ///     Returns the account name, or <c>LocalSystem</c> for <see cref="LocalSystem" />. The password is never included.
    /// </summary>
    /// <returns>The account name.</returns>
    public override string ToString() =>
        Name ?? "LocalSystem";
}
