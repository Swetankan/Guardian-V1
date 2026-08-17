# MT7921 Guardian

MT7921 Guardian is an open-source Windows application for detecting and recovering MediaTek MT7921 Wi-Fi and Bluetooth adapter failures, especially after sleep, resume, or driver faults.

It runs from the notification area, detects when the MT7921 adapter disappears, and applies a measured recovery sequence with diagnostics and clear user feedback.

## Features

- Watches the MT7921 adapter every five seconds.
- Detects adapter presence using Windows PnP state, with a conservative `netsh` fallback that does not require Location Services.
- Attempts recovery in order: PnP device rescan, WLAN AutoConfig restart, then Bluetooth Support Service restart when appropriate.
- Verifies recovery after each step, enforces a cooldown, and stops automatic retries after the configured limit.
- Runs elevated because Windows device scanning and service operations require Administrator permission.
- Creates an elevated logon task on first launch so automatic recovery works after restart.
- Provides a WPF dashboard, tray menu, daily logs, recovery history, and diagnostic ZIP exports.

## Requirements

- Windows 10 or Windows 11
- .NET 8 SDK for development
- Administrator approval through Windows UAC when running the application

Location Services may remain disabled. Guardian does not depend on detailed WLAN information from `netsh` to decide whether the MT7921 adapter exists.

## Build

```powershell
git clone https://github.com/Swetankan/Guardian-V1.git
cd Guardian-V1
dotnet restore .\MT7921Guardian.sln
dotnet build .\MT7921Guardian.sln
dotnet test .\MT7921Guardian.sln
```

## Run

Run the desktop project from an elevated terminal, or start the published executable and approve the UAC prompt:

```powershell
dotnet run --project .\src\MT7921Guardian.UI\MT7921Guardian.UI.csproj
```

To produce a portable self-contained executable:

```powershell
dotnet publish .\src\MT7921Guardian.UI\MT7921Guardian.UI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Published executables, logs, and diagnostics are intentionally excluded from this source repository.

## Architecture

| Project | Responsibility |
| --- | --- |
| `MT7921Guardian.DeviceMonitor` | Reads MT7921 PnP, network, and Bluetooth state. |
| `MT7921Guardian.Core` | Schedules monitoring, cooldowns, retry limits, and recovery history. |
| `MT7921Guardian.Recovery` | Provides pluggable recovery strategies through `IRecoveryStrategy`. |
| `MT7921Guardian.Diagnostics` | Builds ZIP exports with Windows, network, PnP, and log data. |
| `MT7921Guardian.Logging` | Writes daily logs under `%LOCALAPPDATA%\MT7921Guardian\Logs`. |
| `MT7921Guardian.UI` | Hosts the WPF dashboard, tray integration, notifications, and elevated startup task. |

## Diagnostics and Privacy

Diagnostics can contain machine names, IP addresses, BIOS details, and device identifiers. Review an exported ZIP before sharing it in an issue.

## Contributing

Contributions are welcome. Bug reports, recovery-strategy improvements, documentation updates, and test coverage are all useful.

Before opening a pull request:

1. Keep hardware and Windows process calls behind interfaces.
2. Add or update tests for changed recovery behavior.
3. Run `dotnet test MT7921Guardian.sln`.
4. Explain the observed Windows behavior and how the change was verified.

Read [CONTRIBUTING.md](CONTRIBUTING.md) for the contribution guidelines and [SECURITY.md](SECURITY.md) for responsible vulnerability reporting.

## License

This project is open source under the [MIT License](LICENSE).
