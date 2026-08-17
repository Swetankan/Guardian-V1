using System.Diagnostics;
using System.Drawing;
using System.Windows;
using Forms = System.Windows.Forms;
using MT7921Guardian.Core;
using MT7921Guardian.Notifications;
using MT7921Guardian.Shared;
namespace MT7921Guardian.UI;
public sealed class TrayIconService(MainWindow window, GuardianMonitorService monitor, TrayNotificationService notifications, IDiagnosticsService diagnostics) : IDisposable
{
    private readonly Forms.NotifyIcon icon = new() { Icon = SystemIcons.Shield, Text = "MT7921 Guardian", Visible = true };
    public void Start()
    {
        var menu = new Forms.ContextMenuStrip(); menu.Items.Add("Open Dashboard", null, (_, _) => ShowWindow()); menu.Items.Add("Recover Now", null, async (_, _) => await monitor.RecoverNowAsync(CancellationToken.None)); menu.Items.Add("Pause Monitoring", null, (_, _) => monitor.Pause()); menu.Items.Add("Resume Monitoring", null, (_, _) => monitor.Resume()); menu.Items.Add("Open Log Folder", null, (_, _) => OpenLogs()); menu.Items.Add("Export Diagnostics", null, async (_, _) => await diagnostics.ExportAsync(CancellationToken.None)); menu.Items.Add(new Forms.ToolStripSeparator()); menu.Items.Add("Exit", null, (_, _) => System.Windows.Application.Current.Shutdown()); icon.ContextMenuStrip = menu;
        icon.DoubleClick += (_, _) => ShowWindow(); notifications.NotificationRequested += (_, message) => icon.ShowBalloonTip(4000, message.Title, message.Message, Forms.ToolTipIcon.Info);
        monitor.RecoveryLimitReached += (_, _) => ShowRestartDialog();
    }
    private void ShowWindow() => System.Windows.Application.Current.Dispatcher.Invoke(() => { window.Show(); window.Activate(); });
    private void ShowRestartDialog() => System.Windows.Application.Current.Dispatcher.Invoke(() =>
    {
        var response = System.Windows.MessageBox.Show("Automatic recovery was unsuccessful. The wireless adapter may require a reboot. Would you like to restart now?", "MT7921 Guardian", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning);
        if (response == System.Windows.MessageBoxResult.Yes) Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 0") { UseShellExecute = true });
    });
    private static void OpenLogs() { var logs = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MT7921Guardian", "Logs"); System.IO.Directory.CreateDirectory(logs); Process.Start(new ProcessStartInfo(logs) { UseShellExecute = true }); }
    public void Dispose() { icon.Visible = false; icon.Dispose(); }
}
