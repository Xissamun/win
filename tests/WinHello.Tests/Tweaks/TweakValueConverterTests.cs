using System.Text.Json;
using WinHello.Core.Json;
using WinHello.Core.Tweaks;

namespace WinHello.Tests.Tweaks;

public sealed class TweakValueConverterTests
{
    [Fact]
    public void Parses_Dword()
    {
        var data = TweakValueConverter.FromJson(TweakValueKind.Dword, Json(1));

        Assert.Equal(TweakValueKind.Dword, data.Kind);
        Assert.Equal(1, Assert.IsType<int>(data.Value));
    }

    [Fact]
    public void Parses_Qword()
    {
        var data = TweakValueConverter.FromJson(TweakValueKind.Qword, Json(5_000_000_000L));

        Assert.Equal(5_000_000_000L, Assert.IsType<long>(data.Value));
    }

    [Fact]
    public void Parses_String()
    {
        var data = TweakValueConverter.FromJson(TweakValueKind.String, Json("hello"));

        Assert.Equal("hello", Assert.IsType<string>(data.Value));
    }

    [Fact]
    public void Parses_MultiString()
    {
        var data = TweakValueConverter.FromJson(TweakValueKind.MultiString, Json(new[] { "a", "b" }));

        Assert.Equal(new[] { "a", "b" }, Assert.IsType<string[]>(data.Value));
    }

    [Fact]
    public void Parses_Binary_From_Hex_String()
    {
        var data = TweakValueConverter.FromJson(TweakValueKind.Binary, Json("0A FF 10"));

        Assert.Equal(new byte[] { 0x0A, 0xFF, 0x10 }, Assert.IsType<byte[]>(data.Value));
    }

    [Fact]
    public void Parses_Binary_From_Array()
    {
        var data = TweakValueConverter.FromJson(TweakValueKind.Binary, Json(new[] { 0, 255, 16 }));

        Assert.Equal(new byte[] { 0, 0xFF, 0x10 }, Assert.IsType<byte[]>(data.Value));
    }

    [Fact]
    public void Rejects_Wrong_Type()
    {
        Assert.Throws<FormatException>(() =>
            TweakValueConverter.FromJson(TweakValueKind.Dword, Json("not-a-number")));
    }

    [Fact]
    public void Snapshot_RoundTrips_All_Kinds()
    {
        var cases = new[]
        {
            new RegistryValueData(TweakValueKind.Dword, 42),
            new RegistryValueData(TweakValueKind.Qword, 1_234_567_890_123L),
            new RegistryValueData(TweakValueKind.String, "hello"),
            new RegistryValueData(TweakValueKind.ExpandString, "%TEMP%"),
            new RegistryValueData(TweakValueKind.MultiString, new[] { "a", "b" }),
            new RegistryValueData(TweakValueKind.Binary, new byte[] { 0x00, 0xFF, 0x10 }),
        };

        foreach (var original in cases)
        {
            var snapshot = TweakValueConverter.ToSnapshot(original);
            var restored = TweakValueConverter.FromSnapshot(snapshot);

            Assert.True(
                RegistryValueComparer.AreEqual(original, restored),
                $"Round-trip failed for {original.Kind}.");
        }
    }

    [Fact]
    public void Snapshot_Survives_Json_Serialization()
    {
        var original = new RegistryValueData(TweakValueKind.MultiString, new[] { "a", "b" });
        var snapshot = TweakValueConverter.ToSnapshot(original);

        var json = JsonSerializer.Serialize(snapshot, JsonDefaults.Options);
        var reloaded = JsonSerializer.Deserialize<RegistryValueSnapshot>(json, JsonDefaults.Options);

        Assert.NotNull(reloaded);
        var restored = TweakValueConverter.FromSnapshot(reloaded!);
        Assert.True(RegistryValueComparer.AreEqual(original, restored));
    }

    [Fact]
    public void Comparer_Compares_Arrays_By_Content()
    {
        Assert.True(RegistryValueComparer.AreEqual(
            new RegistryValueData(TweakValueKind.Binary, new byte[] { 1, 2 }),
            new RegistryValueData(TweakValueKind.Binary, new byte[] { 1, 2 })));

        Assert.False(RegistryValueComparer.AreEqual(
            new RegistryValueData(TweakValueKind.Binary, new byte[] { 1, 2 }),
            new RegistryValueData(TweakValueKind.Binary, new byte[] { 1, 3 })));

        Assert.True(RegistryValueComparer.AreEqual(
            new RegistryValueData(TweakValueKind.MultiString, new[] { "a", "b" }),
            new RegistryValueData(TweakValueKind.MultiString, new[] { "a", "b" })));
    }

    [Fact]
    public void Comparer_Treats_Different_Kinds_As_Not_Equal()
    {
        Assert.False(RegistryValueComparer.AreEqual(
            new RegistryValueData(TweakValueKind.Dword, 1),
            new RegistryValueData(TweakValueKind.Qword, 1L)));
    }

    private static JsonElement Json(object value) => JsonSerializer.SerializeToElement(value);
}
