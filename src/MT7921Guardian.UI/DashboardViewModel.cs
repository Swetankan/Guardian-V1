using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MT7921Guardian.Core;
using MT7921Guardian.Shared;
namespace MT7921Guardian.UI;
public partial class DashboardViewModel : ObservableObject
{
    private readonly GuardianMonitorService monitor; private readonly IDiagnosticsService diagnostics; private readonly IRecoveryHistoryStore history;
    [ObservableProperty] private string wiFiState = "Checking";
    [ObservableProperty] private string bluetoothState = "Checking";
    [ObservableProperty] private string lastScan = "Not yet scanned";
    [ObservableProperty] private string recoveriesToday = "0";
    [ObservableProperty] private string statusText = "Monitoring wireless devices";
    [ObservableProperty] private System.Windows.Media.Brush statusBrush = System.Windows.Media.Brushes.SeaGreen;
    public string WindowsVersion => Environment.OSVersion.VersionString;
    public DashboardViewModel(GuardianMonitorService monitor, IDiagnosticsService diagnostics, IRecoveryHistoryStore history)
    { this.monitor = monitor; this.diagnostics = diagnostics; this.history = history; monitor.SnapshotUpdated += (_, snapshot) => System.Windows.Application.Current.Dispatcher.Invoke(() => Update(snapshot)); }
    [RelayCommand] private async Task RecoverNowAsync() => await monitor.RecoverNowAsync(CancellationToken.None);
    [RelayCommand] private async Task ExportDiagnosticsAsync() { var path = await diagnostics.ExportAsync(CancellationToken.None); System.Windows.MessageBox.Show($"Diagnostics exported to:\n{path}", "MT7921 Guardian", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information); }
    [RelayCommand] private void OpenLogs() { var logs = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MT7921Guardian", "Logs"); System.IO.Directory.CreateDirectory(logs); Process.Start(new ProcessStartInfo(logs) { UseShellExecute = true }); }
    private void Update(DeviceSnapshot snapshot)
    {
        WiFiState = snapshot.WiFi.ToString(); BluetoothState = snapshot.Bluetooth.ToString(); LastScan = snapshot.ObservedAt.LocalDateTime.ToString("T"); RecoveriesToday = history.GetAll().Count(item => item.StartedAt.Date == DateTimeOffset.Now.Date).ToString();
        (StatusText, StatusBrush) = monitor.Status switch { GuardianStatus.Healthy => ("Wireless devices are available", System.Windows.Media.Brushes.SeaGreen), GuardianStatus.Recovering => ("Recovery in progress", System.Windows.Media.Brushes.Goldenrod), GuardianStatus.Failed => ("Recovery needs attention", System.Windows.Media.Brushes.IndianRed), _ => ("Monitoring paused", System.Windows.Media.Brushes.Gray) };
    }
}
