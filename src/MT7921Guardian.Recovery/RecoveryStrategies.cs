using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MT7921Guardian.Shared;

namespace MT7921Guardian.Recovery;

public abstract class RecoveryStrategyBase(IDeviceStateProvider deviceStateProvider, ILogger logger) : IRecoveryStrategy
{
    protected IDeviceStateProvider DeviceStateProvider { get; } = deviceStateProvider;
    protected ILogger Logger { get; } = logger;
    public abstract string Name { get; }
    public abstract Task<bool> CanHandleAsync(DeviceSnapshot snapshot, CancellationToken cancellationToken);
    public abstract Task<RecoveryResult> ExecuteAsync(CancellationToken cancellationToken);
    public virtual async Task<bool> VerifyRecoveryAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
        return (await DeviceStateProvider.GetSnapshotAsync(cancellationToken)).IsWirelessAvailable;
    }
    protected static RecoveryResult Result(string name, Stopwatch stopwatch, bool succeeded, string message) => new(name, succeeded, stopwatch.Elapsed, message);
}

public sealed class PnpScanRecoveryStrategy(IProcessRunner processRunner, IDeviceStateProvider deviceStateProvider, ILogger<PnpScanRecoveryStrategy> logger) : RecoveryStrategyBase(deviceStateProvider, logger)
{
    public override string Name => "PnP device scan";
    public override Task<bool> CanHandleAsync(DeviceSnapshot snapshot, CancellationToken cancellationToken) => Task.FromResult(snapshot.WiFi == WirelessState.Missing);
    public override async Task<RecoveryResult> ExecuteAsync(CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        var result = await processRunner.RunAsync("pnputil.exe", "/scan-devices", TimeSpan.FromSeconds(30), cancellationToken);
        Logger.LogInformation("PnP scan finished with exit code {ExitCode}", result.ExitCode);
        return Result(Name, watch, result.Succeeded, result.Succeeded ? "PnP device scan completed." : result.StandardError);
    }
    public override async Task<bool> VerifyRecoveryAsync(CancellationToken cancellationToken)
    {
        // Device enumeration can continue briefly after pnputil returns.
        for (var attempt = 0; attempt < 8; attempt++)
        {
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            if ((await DeviceStateProvider.GetSnapshotAsync(cancellationToken)).WiFi == WirelessState.Available) return true;
        }
        return false;
    }
}

public sealed class WlanRestartRecoveryStrategy(IProcessRunner processRunner, IDeviceStateProvider deviceStateProvider, ILogger<WlanRestartRecoveryStrategy> logger) : RecoveryStrategyBase(deviceStateProvider, logger)
{
    public override string Name => "WLAN AutoConfig restart";
    public override Task<bool> CanHandleAsync(DeviceSnapshot snapshot, CancellationToken cancellationToken) => Task.FromResult(snapshot.WiFi == WirelessState.Missing);
    public override async Task<RecoveryResult> ExecuteAsync(CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        var result = await processRunner.RunAsync("sc.exe", "stop WlanSvc", TimeSpan.FromSeconds(20), cancellationToken);
        if (result.ExitCode is 0 or 1062) result = await processRunner.RunAsync("sc.exe", "start WlanSvc", TimeSpan.FromSeconds(20), cancellationToken);
        return Result(Name, watch, result.Succeeded, result.Succeeded ? "WLAN AutoConfig service restarted." : result.StandardError);
    }
}

public sealed class BluetoothRecoveryStrategy(IProcessRunner processRunner, IDeviceStateProvider deviceStateProvider, ILogger<BluetoothRecoveryStrategy> logger) : RecoveryStrategyBase(deviceStateProvider, logger)
{
    public override string Name => "Bluetooth service restart";
    public override Task<bool> CanHandleAsync(DeviceSnapshot snapshot, CancellationToken cancellationToken) => Task.FromResult(snapshot.Bluetooth == WirelessState.Missing);
    public override async Task<RecoveryResult> ExecuteAsync(CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        var stop = await processRunner.RunAsync("sc.exe", "stop bthserv", TimeSpan.FromSeconds(20), cancellationToken);
        var result = stop.ExitCode is 0 or 1062 ? await processRunner.RunAsync("sc.exe", "start bthserv", TimeSpan.FromSeconds(20), cancellationToken) : stop;
        return Result(Name, watch, result.Succeeded, result.Succeeded ? "Bluetooth Support Service restarted." : result.StandardError);
    }
}

public sealed class RecoveryEngine(IEnumerable<IRecoveryStrategy> strategies, ILogger<RecoveryEngine> logger) : IRecoveryEngine
{
    public async Task<RecoveryResult> RecoverAsync(DeviceSnapshot snapshot, CancellationToken cancellationToken)
    {
        foreach (var strategy in strategies)
        {
            if (!await strategy.CanHandleAsync(snapshot, cancellationToken)) continue;
            try
            {
                var result = await strategy.ExecuteAsync(cancellationToken);
                if (result.Succeeded && await strategy.VerifyRecoveryAsync(cancellationToken)) return result with { Succeeded = true, Message = $"{result.Message} Wireless adapter is available." };
                logger.LogWarning("{Strategy} did not restore the wireless adapter", strategy.Name);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogError(ex, "{Strategy} failed", strategy.Name); }
        }
        return new RecoveryResult("All recovery strategies", false, TimeSpan.Zero, "No recovery strategy restored the wireless adapter.");
    }
}
