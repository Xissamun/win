using WinHello.Infrastructure.Paths;

namespace WinHello.Tests;

public sealed class AppPathsTests
{
    [Fact]
    public void Creates_Directories_Under_Custom_Root()
    {
        var root = Path.Combine(Path.GetTempPath(), "winhello-paths-" + Guid.NewGuid().ToString("N"));

        try
        {
            var paths = new AppPaths(root);

            Assert.Equal(root, paths.RootDirectory);
            Assert.True(Directory.Exists(paths.RootDirectory));
            Assert.True(Directory.Exists(paths.StateDirectory));
            Assert.True(Directory.Exists(paths.LogDirectory));
            Assert.True(Directory.Exists(paths.CacheDirectory));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
