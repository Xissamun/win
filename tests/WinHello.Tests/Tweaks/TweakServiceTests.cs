using System.Text.Json;
using WinHello.Core.Models;
using WinHello.Core.Tweaks;
using WinHello.Tests.Support;

namespace WinHello.Tests.Tweaks;

public sealed class TweakServiceTests
{
    private const string TestKey = "HKLM\\Software\\WinHelloTests";

    [Fact]
    public async Task Apply_Writes_Value_And_Records_Original_Absence()
    {
        var registry = new FakeRegistryService();
        var service = new TweakService(registry, new InMemoryStateStore());
        var document = Document(Tweak("t1", "Value", TweakValueKind.Dword, 1));

        var result = await service.ApplyAsync(document, DeviceProfile.Common);

        Assert.Equal(1, result.Applied);
        var applied = registry.ReadValue(Address("Value"));
        Assert.NotNull(applied);
        Assert.Equal(1, Assert.IsType<int>(applied!.Value));

        var journal = await service.GetJournalAsync();
        Assert.NotNull(journal);
        var entry = Assert.Single(journal!.Entries);
        Assert.Equal("t1", entry.TweakId);
        Assert.False(entry.ExistedBefore);
        Assert.Null(entry.PreviousValue);
    }

    [Fact]
    public async Task Revert_Deletes_Value_That_Did_Not_Exist_Before()
    {
        var registry = new FakeRegistryService();
        var service = new TweakService(registry, new InMemoryStateStore());
        var document = Document(Tweak("t1", "Value", TweakValueKind.Dword, 1));

        await service.ApplyAsync(document, DeviceProfile.Common);
        var result = await service.RevertAsync();

        Assert.Equal(1, result.Reverted);
        Assert.Null(registry.ReadValue(Address("Value")));
        Assert.Null(await service.GetJournalAsync());
    }

    [Fact]
    public async Task Revert_Restores_Previous_Value()
    {
        var registry = new FakeRegistryService();
        registry.Seed(Address("Value"), new RegistryValueData(TweakValueKind.Dword, 5));
        var service = new TweakService(registry, new InMemoryStateStore());
        var document = Document(Tweak("t1", "Value", TweakValueKind.Dword, 1));

        await service.ApplyAsync(document, DeviceProfile.Common);
        Assert.Equal(1, Assert.IsType<int>(registry.ReadValue(Address("Value"))!.Value));

        await service.RevertAsync();

        var restored = registry.ReadValue(Address("Value"));
        Assert.NotNull(restored);
        Assert.Equal(5, Assert.IsType<int>(restored!.Value));
    }

    [Fact]
    public async Task Apply_Twice_Keeps_Original_Previous_Value()
    {
        var registry = new FakeRegistryService();
        registry.Seed(Address("Value"), new RegistryValueData(TweakValueKind.Dword, 5));
        var service = new TweakService(registry, new InMemoryStateStore());

        await service.ApplyAsync(Document(Tweak("t1", "Value", TweakValueKind.Dword, 1)), DeviceProfile.Common);
        await service.ApplyAsync(Document(Tweak("t1", "Value", TweakValueKind.Dword, 2)), DeviceProfile.Common);

        var journal = await service.GetJournalAsync();
        var entry = Assert.Single(journal!.Entries);
        Assert.True(entry.ExistedBefore);

        await service.RevertAsync();

        Assert.Equal(5, Assert.IsType<int>(registry.ReadValue(Address("Value"))!.Value));
    }

    [Fact]
    public async Task AlreadyApplied_Is_Skipped()
    {
        var registry = new FakeRegistryService();
        registry.Seed(Address("Value"), new RegistryValueData(TweakValueKind.Dword, 1));
        var service = new TweakService(registry, new InMemoryStateStore());

        var result = await service.ApplyAsync(
            Document(Tweak("t1", "Value", TweakValueKind.Dword, 1)),
            DeviceProfile.Common);

        Assert.Equal(0, result.Applied);
        Assert.Equal(1, result.AlreadyApplied);
        Assert.Equal(0, registry.WriteCount);
        Assert.Null(await service.GetJournalAsync());
    }

    [Fact]
    public async Task Write_Failure_Is_Captured()
    {
        var registry = new FakeRegistryService
        {
            WriteException = new UnauthorizedAccessException("denied"),
        };
        var service = new TweakService(registry, new InMemoryStateStore());

        var result = await service.ApplyAsync(
            Document(Tweak("t1", "Value", TweakValueKind.Dword, 1)),
            DeviceProfile.Common);

        Assert.Equal(0, result.Applied);
        Assert.Equal(1, result.Failed);
        var error = Assert.Single(result.Errors);
        Assert.Equal("t1", error.TweakId);
        Assert.Null(await service.GetJournalAsync());
    }

    [Fact]
    public async Task Profile_Filter_Only_Applies_Matching_Tweaks()
    {
        var registry = new FakeRegistryService();
        var service = new TweakService(registry, new InMemoryStateStore());

        var document = Document(
            Tweak("desktop", "DesktopValue", TweakValueKind.Dword, 1, DeviceProfile.Desktop),
            Tweak("laptop", "LaptopValue", TweakValueKind.Dword, 1, DeviceProfile.Laptop));

        var result = await service.ApplyAsync(document, DeviceProfile.Desktop);

        Assert.Equal(1, result.Applied);
        Assert.NotNull(registry.ReadValue(Address("DesktopValue")));
        Assert.Null(registry.ReadValue(Address("LaptopValue")));
    }

    [Fact]
    public void Plan_Reports_NeedsChange()
    {
        var registry = new FakeRegistryService();
        registry.Seed(Address("Equal"), new RegistryValueData(TweakValueKind.Dword, 1));
        var service = new TweakService(registry, new InMemoryStateStore());

        var document = Document(
            Tweak("equal", "Equal", TweakValueKind.Dword, 1),
            Tweak("different", "Different", TweakValueKind.Dword, 2));

        var items = service.Plan(document, DeviceProfile.Common);

        Assert.Equal(2, items.Count);
        Assert.False(items[0].NeedsChange);
        Assert.True(items[1].NeedsChange);
        Assert.Equal("(absent)", items[1].Current is null ? "(absent)" : "present");
    }

    [Fact]
    public void Plan_With_Common_Profile_Skips_Profile_Specific_Tweaks()
    {
        var registry = new FakeRegistryService();
        var service = new TweakService(registry, new InMemoryStateStore());

        var document = Document(
            Tweak("common", "CommonValue", TweakValueKind.Dword, 1, DeviceProfile.Common),
            Tweak("desktop", "DesktopValue", TweakValueKind.Dword, 1, DeviceProfile.Desktop));

        var items = service.Plan(document, DeviceProfile.Common);

        var item = Assert.Single(items);
        Assert.Equal("common", item.Tweak.Id);
    }

    private static TweaksDocument Document(params TweakDefinition[] tweaks) =>
        new() { Tweaks = tweaks };

    private static TweakDefinition Tweak(
        string id,
        string valueName,
        TweakValueKind kind,
        object data,
        params DeviceProfile[] tags) =>
        new()
        {
            Id = id,
            Name = id,
            Registry = TestKey,
            Value = valueName,
            Type = kind,
            Data = JsonSerializer.SerializeToElement(data),
            Tags = tags,
        };

    private static RegistryValueAddress Address(string valueName)
    {
        var key = RegistryPathParser.Parse(TestKey);
        return new RegistryValueAddress(key.Root, key.View, key.Path, valueName);
    }
}
