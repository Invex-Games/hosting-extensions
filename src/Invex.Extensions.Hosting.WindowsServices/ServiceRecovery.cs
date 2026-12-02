namespace Invex.Extensions.Hosting.WindowsServices;

/// <summary>
///     What the Service Control Manager does when a Windows service fails: the recovery options on the service's
///     Recovery tab.
/// </summary>
/// <remarks>
///     <para>
///         The service counts as failed when its process ends without reporting that it stopped, or when it stops with
///         a non-zero exit code. The second case relies on the service's "enable actions for stops with errors" flag,
///         which the installer turns on whenever restarts are configured. Apps using
///         <see cref="WindowsServiceHostingExtensions" /> report a non-zero exit code when they stop because of
///         <see cref="IHostControl.StopApplication(int)" /> with a non-zero code or a failed
///         <see cref="BackgroundService" />.
///     </para>
///     <para>
///         After each failure the Service Control Manager runs the next action in order: the first failure uses the
///         first restart delay, the second failure the second, and so on. The failure count goes back to zero after
///         <see cref="ResetPeriod" /> passes without a failure.
///     </para>
/// </remarks>
/// <example>
///     <code>
///         // Restart after 10 seconds, then after a minute, then every 5 minutes for as long as it keeps failing.
///         options.Recovery = new ServiceRecovery(
///             [TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5)],
///             resetPeriod: TimeSpan.FromDays(1),
///             keepRestarting: true);
///     </code>
/// </example>
[PublicAPI]
public sealed class ServiceRecovery
{
    /// <summary>
    ///     Creates recovery options.
    /// </summary>
    /// <param name="restartDelays">
    ///     How long to wait before restarting the service after the first, second and later failures. Empty means the
    ///     service is never restarted.
    /// </param>
    /// <param name="resetPeriod">
    ///     How long the service must run without failing before the failure count resets. Rounded down to whole
    ///     seconds.
    /// </param>
    /// <param name="keepRestarting">
    ///     <see langword="true" /> to repeat the last restart delay for every later failure;
    ///     <see langword="false" /> to stop restarting once every delay in <paramref name="restartDelays" /> is used.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="restartDelays" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     A restart delay is negative or longer than <see cref="int.MaxValue" /> milliseconds, or
    ///     <paramref name="resetPeriod" /> is negative or longer than <see cref="int.MaxValue" /> seconds.
    /// </exception>
    public ServiceRecovery(IEnumerable<TimeSpan> restartDelays, TimeSpan resetPeriod, bool keepRestarting = false)
    {
        if (restartDelays is null)
            throw new ArgumentNullException(nameof(restartDelays));

        var delays = restartDelays.ToArray();

        foreach (var delay in delays)
            if (delay < TimeSpan.Zero || delay.TotalMilliseconds > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(restartDelays),
                    delay,
                    "Restart delays must be between zero and int.MaxValue milliseconds.");

        if (resetPeriod < TimeSpan.Zero || resetPeriod.TotalSeconds > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(resetPeriod),
                resetPeriod,
                "The reset period must be between zero and int.MaxValue seconds.");

        RestartDelays = Array.AsReadOnly(delays);
        ResetPeriod = resetPeriod;
        KeepRestarting = keepRestarting && delays.Length > 0;
    }

    /// <summary>
    ///     The default: restart one minute after the first and second failures, then leave the service stopped, and
    ///     reset the failure count after a day without failures.
    /// </summary>
    public static ServiceRecovery Default { get; } =
        new([TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1)], TimeSpan.FromDays(1));

    /// <summary>
    ///     Never restart the service after a failure.
    /// </summary>
    public static ServiceRecovery None { get; } = new([], TimeSpan.Zero);

    /// <summary>
    ///     How long to wait before restarting the service after the first, second and later failures.
    /// </summary>
    public IReadOnlyList<TimeSpan> RestartDelays { get; }

    /// <summary>
    ///     How long the service must run without failing before the failure count resets.
    /// </summary>
    public TimeSpan ResetPeriod { get; }

    /// <summary>
    ///     Whether the last restart delay repeats for every later failure. Always <see langword="false" /> when
    ///     <see cref="RestartDelays" /> is empty.
    /// </summary>
    public bool KeepRestarting { get; }

    /// <summary>
    ///     The Service Control Manager actions: one restart per delay, followed by a "take no action" entry unless
    ///     <see cref="KeepRestarting" /> is set (the Service Control Manager repeats the last action for later failures).
    /// </summary>
    internal IReadOnlyList<(ScActionType Type, int DelayMs)> ToActions()
    {
        var actions = RestartDelays
            .Select(delay => (ScActionType.Restart, (int)delay.TotalMilliseconds))
            .ToList();

        if (actions.Count > 0 && !KeepRestarting)
            actions.Add((ScActionType.None, 0));

        return actions;
    }
}

/// <summary>
///     The <c>SC_ACTION_TYPE</c> values the installer uses.
/// </summary>
internal enum ScActionType
{
    None = 0,
    Restart = 1,
}
