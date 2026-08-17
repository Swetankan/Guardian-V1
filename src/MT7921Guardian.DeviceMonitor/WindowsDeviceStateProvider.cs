using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MT7921Guardian.Shared;

namespace MT7921Guardian.DeviceMonitor;

public sealed class ProcessRunner(ILogger<ProcessRunner> logger) : IProcessRunner
{
    public async Task<ProcessResult> RunAsync(string fileName, string arguments, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var process = new Process { StartInfo = new ProcessStartInfo(fileName, arguments) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true } };
        process.Start();
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        try { await process.WaitForExitAsync(timeoutSource.Token); }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { process.Kill(entireProcessTree: true); throw new TimeoutException($"{fileName} did not finish within {timeout}."); }
        var result = new ProcessResult(process.ExitCode, await output, await error);
        logger.LogDebug("{FileName} exited with {ExitCode}", fileName, result.ExitCode);
        return result;
    }
}

public sealed class WindowsDeviceStateProvider(IProcessRunner processRunner, ILogger<WindowsDeviceStateProvider> logger) : IDeviceStateProvider
{
    public async Task<DeviceSnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        try
        {
            var wifi = await GetWiFiStateFromNetshAsync(cancellationToken);
            if (wifi == WirelessState.Unknown) wifi = await GetWiFiStateFromPnpAsync(cancellationToken);
            var bluetoothState = await GetBluetoothStateAsync(cancellationToken);
            return new DeviceSnapshot(wifi, bluetoothState, DateTimeOffset.Now);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Unable to determine wireless device state");
            return new DeviceSnapshot(WirelessState.Unknown, WirelessState.Unknown, DateTimeOffset.Now);
        }
    }

    private async Task<WirelessState> GetWiFiStateFromNetshAsync(CancellationToken cancellationToken)
    {
        try
        {
            var result = await processRunner.RunAsync("netsh.exe", "wlan show interfaces", TimeSpan.FromSeconds(5), cancellationToken);
            if (result.StandardOutput.Contains("There is no wireless interface", StringComparison.OrdinalIgnoreCase)) return WirelessState.Missing;
            if (result.StandardOutput.Contains("interface on the system", StringComparison.OrdinalIgnoreCase)) return WirelessState.Available;
            return WirelessState.Unknown;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogDebug(ex, "netsh did not provide a wireless interface state; using PnP fallback");
            return WirelessState.Unknown;
        }
    }

    private async Task<WirelessState> GetWiFiStateFromPnpAsync(CancellationToken cancellationToken)
    {
        const string command = "$adapter = Get-PnpDevice -Class Net -ErrorAction Stop | Where-Object { $_.InstanceId -like 'PCI\\VEN_14C3&DEV_7961*' }; if ($null -eq $adapter) { 'MISSING' } elseif ($adapter.Status -eq 'OK' -and $adapter.Problem -eq 'CM_PROB_NONE') { 'AVAILABLE' } else { 'MISSING' }";
        var result = await processRunner.RunAsync("powershell.exe", $"-NoProfile -NonInteractive -Command \"{command}\"", TimeSpan.FromSeconds(5), cancellationToken);
        return result.Succeeded ? result.StandardOutput.Trim() switch { "AVAILABLE" => WirelessState.Available, "MISSING" => WirelessState.Missing, _ => WirelessState.Unknown } : WirelessState.Unknown;
    }

    private async Task<WirelessState> GetBluetoothStateAsync(CancellationToken cancellationToken)
    {
        try
        {
            var result = await processRunner.RunAsync("powershell.exe", "-NoProfile -NonInteractive -Command \"@(Get-PnpDevice -Class Bluetooth -Status OK -ErrorAction SilentlyContinue).Count\"", TimeSpan.FromSeconds(5), cancellationToken);
            return int.TryParse(result.StandardOutput.Trim(), out var count) ? count > 0 ? WirelessState.Available : WirelessState.Missing : WirelessState.Unknown;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Unable to determine Bluetooth device state");
            return WirelessState.Unknown;
        }
    }
}
