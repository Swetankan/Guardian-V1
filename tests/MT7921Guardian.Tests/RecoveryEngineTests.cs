using Microsoft.Extensions.Logging.Abstractions;
using MT7921Guardian.Recovery;
using MT7921Guardian.Shared;

namespace MT7921Guardian.Tests;

public sealed class RecoveryEngineTests
{
    [Fact]
    public async Task RecoverAsync_UsesFirstStrategyThatVerifies()
    {
        var skipped = new TestStrategy("Skipped", canHandle: false, verifies: false);
        var successful = new TestStrategy("PnP", canHandle: true, verifies: true);
        var engine = new RecoveryEngine([skipped, successful], NullLogger<RecoveryEngine>.Instance);

        var result = await engine.RecoverAsync(new DeviceSnapshot(WirelessState.Missing, WirelessState.Available, DateTimeOffset.Now), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal("PnP", result.Strategy);
        Assert.Equal(0, skipped.Executions);
        Assert.Equal(1, successful.Executions);
    }

    [Fact]
    public async Task RecoverAsync_ContinuesWhenVerificationFails()
    {
        var first = new TestStrategy("Scan", canHandle: true, verifies: false);
        var second = new TestStrategy("Restart", canHandle: true, verifies: true);
        var engine = new RecoveryEngine([first, second], NullLogger<RecoveryEngine>.Instance);

        var result = await engine.RecoverAsync(new DeviceSnapshot(WirelessState.Missing, WirelessState.Available, DateTimeOffset.Now), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal("Restart", result.Strategy);
        Assert.Equal(1, first.Executions);
        Assert.Equal(1, second.Executions);
    }

    private sealed class TestStrategy(string name, bool canHandle, bool verifies) : IRecoveryStrategy
    {
        public string Name => name;
        public int Executions { get; private set; }
        public Task<bool> CanHandleAsync(DeviceSnapshot snapshot, CancellationToken cancellationToken) => Task.FromResult(canHandle);
        public Task<RecoveryResult> ExecuteAsync(CancellationToken cancellationToken) { Executions++; return Task.FromResult(new RecoveryResult(Name, true, TimeSpan.Zero, "completed")); }
        public Task<bool> VerifyRecoveryAsync(CancellationToken cancellationToken) => Task.FromResult(verifies);
    }
}
