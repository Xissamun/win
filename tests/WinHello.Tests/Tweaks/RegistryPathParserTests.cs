using WinHello.Core.Tweaks;

namespace WinHello.Tests.Tweaks;

public sealed class RegistryPathParserTests
{
    [Theory]
    [InlineData("HKLM\\Software\\Test", RegistryRoot.Hklm, RegistryViewEx.Default, "Software\\Test")]
    [InlineData("HKLM64\\Software\\Test", RegistryRoot.Hklm, RegistryViewEx.Registry64, "Software\\Test")]
    [InlineData("HKLM32\\Software\\Test", RegistryRoot.Hklm, RegistryViewEx.Registry32, "Software\\Test")]
    [InlineData("hkcU\\Software\\Test", RegistryRoot.Hkcu, RegistryViewEx.Default, "Software\\Test")]
    [InlineData("HKCR\\Test", RegistryRoot.Hkcr, RegistryViewEx.Default, "Test")]
    [InlineData("HKU64\\S-1-5-21", RegistryRoot.Hku, RegistryViewEx.Registry64, "S-1-5-21")]
    [InlineData("HKCC\\System", RegistryRoot.Hkcc, RegistryViewEx.Default, "System")]
    public void Parses_Valid_Paths(string input, RegistryRoot root, RegistryViewEx view, string path)
    {
        var parsed = RegistryPathParser.Parse(input);

        Assert.Equal(root, parsed.Root);
        Assert.Equal(view, parsed.View);
        Assert.Equal(path, parsed.Path);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("HKLM")]
    [InlineData("HKLM\\")]
    [InlineData("HKLM\\Software\\")]
    [InlineData("HKEY_LOCAL_MACHINE\\Software")]
    public void Rejects_Invalid_Paths(string input)
    {
        Assert.Throws<FormatException>(() => RegistryPathParser.Parse(input));
    }
}
