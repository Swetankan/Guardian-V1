using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using MT7921Guardian.Shared;

namespace MT7921Guardian.Diagnostics;

public sealed class DiagnosticsService : IDiagnosticsService
{
    public async Task<string> ExportAsync(CancellationToken cancellationToken)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MT7921Guardian");
        var exportDirectory = Path.Combine(root, "Diagnostics");
        Directory.CreateDirectory(exportDirectory);
        var work = Path.Combine(Path.GetTempPath(), $"MT7921Guardian-{Guid.NewGuid():N}");
        Directory.CreateDirectory(work);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(work, "system.txt"), $"Windows: {Environment.OSVersion}\nMachine: {Environment.MachineName}\nCollected: {DateTimeOffset.Now:O}", cancellationToken);
            await CaptureAsync("netsh.exe", "wlan show interfaces", Path.Combine(work, "netsh-wlan.txt"), cancellationToken);
            await CaptureAsync("ipconfig.exe", "/all", Path.Combine(work, "ipconfig.txt"), cancellationToken);
            await CaptureAsync("powershell.exe", "-NoProfile -Command \"Get-CimInstance Win32_BIOS | Format-List *\"", Path.Combine(work, "bios.txt"), cancellationToken);
            await CaptureAsync("powershell.exe", "-NoProfile -Command \"Get-PnpDevice -Class Net,Bluetooth | Format-List *\"", Path.Combine(work, "pnp-devices.txt"), cancellationToken);
            var logs = Path.Combine(root, "Logs");
            if (Directory.Exists(logs)) Directory.CreateDirectory(Path.Combine(work, "Logs"));
            if (Directory.Exists(logs)) foreach (var log in Directory.EnumerateFiles(logs, "*.log")) File.Copy(log, Path.Combine(work, "Logs", Path.GetFileName(log)), true);
            var destination = Path.Combine(exportDirectory, $"MT7921Guardian-Diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.zip");
            ZipFile.CreateFromDirectory(work, destination);
            return destination;
        }
        finally { if (Directory.Exists(work)) Directory.Delete(work, recursive: true); }
    }
    private static async Task CaptureAsync(string fileName, string arguments, string destination, CancellationToken cancellationToken)
    {
        using var process = new Process { StartInfo = new ProcessStartInfo(fileName, arguments) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true } };
        process.Start();
        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken) + await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        await File.WriteAllTextAsync(destination, output, Encoding.UTF8, cancellationToken);
    }
}
