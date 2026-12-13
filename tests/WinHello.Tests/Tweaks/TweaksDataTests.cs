using WinHello.Core.Models;
using WinHello.Core.Tweaks;
using WinHello.Infrastructure.Tweaks;

namespace WinHello.Tests.Tweaks;

public sealed class TweaksDataTests
{
    private static string DataFile => Path.Combine(AppContext.BaseDirectory, "data", "tweaks.json");

    [Fact]
    public void Bundled_Tweaks_Are_Valid()
    {
        Assert.True(File.Exists(DataFile), $"Bundled data file not found: {DataFile}");

        var document = new TweaksLoader().Load(DataFile);

        Assert.Equal(TweaksDocument.CurrentSchemaVersion, document.SchemaVersion);
        Assert.NotEmpty(document.Tweaks);
        Assert.Empty(TweakValidator.Validate(document));
    }

    [Fact]
    public void Bundled_Tweaks_Have_Unique_Ids_And_Convertible_Data()
    {
        var document = new TweaksLoader().Load(DataFile);
        var ids = document.Tweaks.Select(tweak => tweak.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());

        foreach (var tweak in document.Tweaks)
        {
            RegistryPathParser.Parse(tweak.Registry);
            _ = TweakValueConverter.FromJson(tweak.Type, tweak.Data);
        }
    }

    [Fact]
    public void Bundled_Tweaks_Cover_Common_And_Profile_Specific()
    {
        var document = new TweaksLoader().Load(DataFile);

        Assert.Contains(
            document.Tweaks,
            tweak => tweak.Tags.Count == 0 || tweak.Tags.Contains(DeviceProfile.Common));
        Assert.Contains(document.Tweaks, tweak => tweak.Tags.Contains(DeviceProfile.Desktop));
        Assert.Contains(document.Tweaks, tweak => tweak.Tags.Contains(DeviceProfile.Laptop));
    }

    [Fact]
    public void Bundled_Tweaks_Do_Not_Touch_Clipboard()
    {
        var document = new TweaksLoader().Load(DataFile);

        Assert.DoesNotContain(
            document.Tweaks,
            tweak =>
                tweak.Id.Contains("clipboard", StringComparison.OrdinalIgnoreCase) ||
                tweak.Registry.Contains("clipboard", StringComparison.OrdinalIgnoreCase) ||
                (tweak.Value?.Contains("clipboard", StringComparison.OrdinalIgnoreCase) ?? false));
    }
}
