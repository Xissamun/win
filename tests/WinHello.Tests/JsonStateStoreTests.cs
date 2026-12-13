using WinHello.Infrastructure.State;

namespace WinHello.Tests;

public sealed class JsonStateStoreTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "winhello-state-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Write_Then_Read_RoundTrips()
    {
        var store = new JsonStateStore(_directory);
        var value = new SampleState("hello", 42);

        await store.WriteAsync("sample", value);
        var restored = await store.ReadAsync<SampleState>("sample");

        Assert.NotNull(restored);
        Assert.Equal(value, restored);
    }

    [Fact]
    public async Task Delete_Removes_Entry()
    {
        var store = new JsonStateStore(_directory);
        await store.WriteAsync("sample", new SampleState("x", 1));

        Assert.True(await store.DeleteAsync("sample"));
        Assert.False(await store.DeleteAsync("sample"));
        Assert.Null(await store.ReadAsync<SampleState>("sample"));
    }

    [Fact]
    public async Task Unsafe_Key_Does_Not_Escape_Directory()
    {
        var store = new JsonStateStore(_directory);
        await store.WriteAsync("../../evil", new SampleState("x", 1));

        var files = Directory.GetFiles(_directory, "*.json", SearchOption.AllDirectories);
        Assert.Single(files);
        Assert.Equal(_directory, Path.GetDirectoryName(files[0]), ignoreCase: true);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    public sealed record SampleState(string Name, int Count);
}
