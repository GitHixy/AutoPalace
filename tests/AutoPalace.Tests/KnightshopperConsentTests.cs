using AutoPalace.Ipc;
using Xunit;

namespace AutoPalace.Tests;

public class KnightshopperConsentTests
{
    private static string File(bool on, params string[] plugins)
        => $$"""{ "Version": 1, "AllowGeneralIpcs": {{(on ? "true" : "false")}}, "AllowedPlugins": [{{string.Join(",", plugins.Select(p => $"\"{p}\""))}}] }""";

    [Fact]
    public void NothingMissingOnceAllowed() => Assert.Null(KnightshopperConsent.Read(File(true, "Artisan", "autopalace"), "AutoPalace"));

    [Fact]
    public void AsksToBeAdded() => Assert.Equal(string.Format(KnightshopperConsent.AddUs, "AutoPalace"), KnightshopperConsent.Read(File(true, "Artisan"), "AutoPalace"));

    [Fact]
    public void AsksForTheSwitch() => Assert.Equal(KnightshopperConsent.Switch, KnightshopperConsent.Read(File(false, "AutoPalace"), "AutoPalace"));

    [Fact]
    public void AsksForBoth()
    {
        var missing = KnightshopperConsent.Read(File(false), "AutoPalace");
        Assert.Contains(KnightshopperConsent.Switch, missing);
        Assert.Contains("AutoPalace", missing);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{ "AllowGeneralIpcs": "yes", "AllowedPlugins": 3 }""")]
    public void SaysNothingAboutAFileItDoesntKnow(string json) => Assert.Null(KnightshopperConsent.Read(json, "AutoPalace"));
}
