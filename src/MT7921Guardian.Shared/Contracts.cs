namespace MT7921Guardian.Shared;

public enum GuardianStatus { Healthy, Recovering, Failed, Paused }
public enum WirelessState { Available, Missing, Unknown }

public sealed record DeviceSnapshot(WirelessState WiFi, WirelessState Bluetooth, DateTimeOffset ObservedAt, string? WiFiDriverVersion = null, string? BluetoothDriverVersion = null)
{
    public bool IsWirelessAvailable => WiFi == WirelessState.Available;
}

public sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError) { public bool Succeeded => ExitCode == 0; }
public sealed record RecoveryResult(string Strategy, bool Succeeded, TimeSpan Duration, string Message);
public sealed record RecoveryHistoryEntry(DateTimeOffset StartedAt, string Strategy, TimeSpan Duration, bool Succeeded, string Message);

public sealed class GuardianOptions
{
    public TimeSpan MonitorInterval { get; set; } = TimeSpan.FromSeconds(5);
    public TimeSpan RecoveryCooldown { get; set; } = TimeSpan.FromSeconds(30);
    public int MaximumAutomaticAttempts { get; set; } = 3;
    public bool NotificationsEnabled { get; set; } = true;
    public bool StartWithWindows { get; set; } = true;
    public bool IsDarkMode { get; set; }
    public int LogRetentionDays { get; set; } = 30;
}

public interface IDeviceStateProvider { Task<DeviceSnapshot> GetSnapshotAsync(CancellationToken cancellationToken); }
public interface IProcessRunner { Task<ProcessResult> RunAsync(string fileName, string arguments, TimeSpan timeout, CancellationToken cancellationToken); }
public interface IRecoveryStrategy
{
    string Name { get; }
    Task<bool> CanHandleAsync(DeviceSnapshot snapshot, CancellationToken cancellationToken);
    Task<RecoveryResult> ExecuteAsync(CancellationToken cancellationToken);
    Task<bool> VerifyRecoveryAsync(CancellationToken cancellationToken);
}
public interface IRecoveryEngine { Task<RecoveryResult> RecoverAsync(DeviceSnapshot snapshot, CancellationToken cancellationToken); }
public interface INotificationService { void Show(string title, string message); }
public interface IDiagnosticsService { Task<string> ExportAsync(CancellationToken cancellationToken); }
public interface IRecoveryHistoryStore { IReadOnlyList<RecoveryHistoryEntry> GetAll(); void Add(RecoveryHistoryEntry entry); }
