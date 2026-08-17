using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MT7921Guardian.Core;
using MT7921Guardian.DeviceMonitor;
using MT7921Guardian.Diagnostics;
using MT7921Guardian.Logging;
using MT7921Guardian.Notifications;
using MT7921Guardian.Recovery;
using MT7921Guardian.Shared;

namespace MT7921Guardian.UI;

public partial class App : System.Windows.Application
{
    private IHost? host;
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        host = Host.CreateDefaultBuilder().ConfigureServices(services =>
        {
            services.AddSingleton<GuardianOptions>();
            services.AddLogging(builder => builder.AddProvider(new DailyFileLoggerProvider()).AddDebug());
            services.AddSingleton<IProcessRunner, ProcessRunner>(); services.AddSingleton<IDeviceStateProvider, WindowsDeviceStateProvider>();
            services.AddSingleton<IRecoveryHistoryStore, RecoveryHistoryStore>(); services.AddSingleton<TrayNotificationService>();
            services.AddSingleton<INotificationService>(provider => provider.GetRequiredService<TrayNotificationService>()); services.AddSingleton<IDiagnosticsService, DiagnosticsService>();
            services.AddSingleton<IRecoveryStrategy, PnpScanRecoveryStrategy>(); services.AddSingleton<IRecoveryStrategy, WlanRestartRecoveryStrategy>(); services.AddSingleton<IRecoveryStrategy, BluetoothRecoveryStrategy>(); services.AddSingleton<IRecoveryEngine, RecoveryEngine>();
            services.AddSingleton<GuardianMonitorService>(); services.AddHostedService(provider => provider.GetRequiredService<GuardianMonitorService>());
            services.AddSingleton<DashboardViewModel>(); services.AddSingleton<MainWindow>(); services.AddSingleton<TrayIconService>();
        }).Build();
        await host.StartAsync(); host.Services.GetRequiredService<TrayIconService>().Start();
        WindowsStartupRegistration.EnsureRegistered();
    }
    protected override async void OnExit(ExitEventArgs e) { if (host is not null) { await host.StopAsync(); host.Dispose(); } base.OnExit(e); }
}
