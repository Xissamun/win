using WinHello.Core.Security;

namespace WinHello.Tests.Security;

public sealed class DefenderValueMappingTests
{
    [Theory]
    [InlineData("PUAProtection", "Enabled", 1)]
    [InlineData("PUAProtection", "disabled", 0)]
    [InlineData("EnableNetworkProtection", "AuditMode", 2)]
    [InlineData("CloudBlockLevel", "High", 2)]
    [InlineData("CloudBlockLevel", "ZeroTolerance", 6)]
    [InlineData("SubmitSamplesConsent", "SendSafeSamples", 1)]
    [InlineData("SubmitSamplesConsent", "SendAllSamples", 3)]
    public void Maps_Friendly_Values(string name, string value, int expected)
    {
        Assert.True(DefenderValueMapping.TryGetValue(name, value, out var actual));
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("PUAProtection", "Bogus")]
    [InlineData("PUAProtection", "9")]
    [InlineData("Unknown", "Enabled")]
    public void Rejects_Unknown_Values(string name, string value)
    {
        Assert.False(DefenderValueMapping.TryGetValue(name, value, out _));
    }

    [Fact]
    public void Formats_Numeric_Values()
    {
        Assert.Equal("Enabled", DefenderValueMapping.Format("PUAProtection", 1));
        Assert.Equal("High", DefenderValueMapping.Format("CloudBlockLevel", 2));
        Assert.Equal("77", DefenderValueMapping.Format("PUAProtection", 77));
    }

    [Fact]
    public void Supports_All_Schema_Names()
    {
        Assert.Equal(4, DefenderValueMapping.SupportedNames.Count);
    }
}
