using Microsoft.Extensions.Logging;

namespace MT7921Guardian.Logging;

public sealed class DailyFileLoggerProvider(string? rootPath = null) : ILoggerProvider
{
    private readonly string root = rootPath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MT7921Guardian", "Logs");
    public ILogger CreateLogger(string categoryName) => new DailyFileLogger(root, categoryName);
    public void Dispose() { }
}

internal sealed class DailyFileLogger(string root, string categoryName) : ILogger
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;
    public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        var line = $"{DateTimeOffset.Now:O}\t{categoryName}\t{level}\t{formatter(state, exception)}{(exception is null ? string.Empty : Environment.NewLine + exception)}{Environment.NewLine}";
        _ = WriteAsync(line);
    }
    private async Task WriteAsync(string line)
    {
        try { Directory.CreateDirectory(root); await Gate.WaitAsync(); await File.AppendAllTextAsync(Path.Combine(root, $"guardian-{DateTime.Today:yyyy-MM-dd}.log"), line); }
        catch { }
        finally { if (Gate.CurrentCount == 0) Gate.Release(); }
    }
}
