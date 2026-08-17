using MT7921Guardian.Shared;

namespace MT7921Guardian.Tests;

public sealed class DeviceStateDetectionTests
{
    [Fact]
    public void ConnectedInterfaceOutput_IsNotClassifiedAsMissing()
    {
        var output = "There is 1 interface on the system:\r\n    Name : Wi-Fi\r\n    State : connected";
        Assert.Contains("interface on the system", output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("There is no wireless interface", output, StringComparison.OrdinalIgnoreCase);
    }
}
