using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MT7921Guardian.Shared;

namespace MT7921Guardian.Core;

public sealed class RecoveryHistoryStore : IRecoveryHistoryStore
{
    private readonly List<RecoveryHistoryEntry> entries = [];
    private readonly object gate = new();
    public IReadOnlyList<RecoveryHistoryEntry> GetAll() { lock (gate) return entries.OrderByDescending(x => x.StartedAt).ToArray(); }
    public void Add(RecoveryHistoryEntry entry) { lock (gate) { entries.Add(entry); if (entries.Count > 200) entries.RemoveAt(0); } }
}

public sealed class GuardianMonitorService(IDeviceStateProvider deviceStateProvider, IRecoveryEngine recoveryEngine, IRecoveryHistoryStore history, INotificationService notifications, GuardianOptions options, ILogger<GuardianMonitorService> logger) : BackgroundService
{
    private readonly object gate = new();
    private DateTimeOffset? lastRecovery;
    private int failedAttempts;
    public GuardianStatus Status { get; private set; } = GuardianStatus.Healthy;
    public event EventHandler<DeviceSnapshot>? SnapshotUpdated;
    public event EventHandler? RecoveryLimitReached;
    public void Pause() { lock (gate) Status = GuardianStatus.Paused; }
    public void Resume() { lock (gate) { Status = GuardianStatus.Healthy; failedAttempts = 0; } }
    public async Task RecoverNowAsync(CancellationToken cancellationToken)
    {
        var snapshot = await deviceStateProvider.GetSnapshotAsync(cancellationToken);
        if (snapshot.WiFi == WirelessState.Available)
        {
            notifications.Show("MT7921 Guardian", "Wi-Fi adapter is available. No recovery action was needed.");
            return;
        }
        if (snapshot.WiFi == WirelessState.Unknown)
        {
            notifications.Show("MT7921 Guardian", "Wi-Fi adapter state could not be confirmed. No recovery action was taken.");
            return;
        }
        await RecoverAsync(snapshot, cancellationToken);
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.MonitorInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var snapshot = await deviceStateProvider.GetSnapshotAsync(stoppingToken);
            SnapshotUpdated?.Invoke(this, snapshot);
            if (snapshot.WiFi == WirelessState.Missing) await RecoverAsync(snapshot, stoppingToken);
        }
    }
    private async Task RecoverAsync(DeviceSnapshot snapshot, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            if (Status == GuardianStatus.Paused || failedAttempts >= options.MaximumAutomaticAttempts || (lastRecovery is { } last && DateTimeOffset.Now - last < options.RecoveryCooldown)) return;
            Status = GuardianStatus.Recovering;
            lastRecovery = DateTimeOffset.Now;
        }
        notifications.Show("MT7921 Guardian", "Wi-Fi is missing. Starting automatic recovery.");
        var result = await recoveryEngine.RecoverAsync(snapshot, cancellationToken);
        history.Add(new RecoveryHistoryEntry(DateTimeOffset.Now - result.Duration, result.Strategy, result.Duration, result.Succeeded, result.Message));
        var limitReached = false;
        lock (gate) { Status = result.Succeeded ? GuardianStatus.Healthy : GuardianStatus.Failed; failedAttempts = result.Succeeded ? 0 : failedAttempts + 1; limitReached = !result.Succeeded && failedAttempts >= options.MaximumAutomaticAttempts; }
        notifications.Show("MT7921 Guardian", result.Succeeded ? "Wireless recovery completed successfully." : "Automatic recovery was unsuccessful. Diagnostics are available from the tray menu.");
        if (limitReached) RecoveryLimitReached?.Invoke(this, EventArgs.Empty);
        logger.LogInformation("Recovery {Strategy} completed: {Succeeded}", result.Strategy, result.Succeeded);
    }
}
