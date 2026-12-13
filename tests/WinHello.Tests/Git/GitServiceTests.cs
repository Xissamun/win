using WinHello.Core.Abstractions;
using WinHello.Infrastructure.Git;
using WinHello.Tests.Support;

namespace WinHello.Tests.Git;

public sealed class GitServiceTests
{
    [Fact]
    public async Task Status_Parses_Branch_And_Changed_Files()
    {
        var runner = new FakeProcessRunner
        {
            Handler = _ => new ProcessResult(
                0,
                "## main...origin/main\n M src/App.cs\n?? configs/new.json\n",
                string.Empty,
                TimeSpan.Zero),
        };

        var status = await new GitService(runner).GetStatusAsync(@"C:\repo");

        Assert.True(status.IsRepository);
        Assert.Equal("main", status.Branch);
        Assert.Equal(new[] { "src/App.cs", "configs/new.json" }, status.ChangedFiles);
        Assert.True(status.HasChanges);
    }

    [Fact]
    public async Task Status_Reports_Not_Repository_On_Failure()
    {
        var runner = new FakeProcessRunner
        {
            Handler = _ => new ProcessResult(128, string.Empty, "not a git repository", TimeSpan.Zero),
        };

        var status = await new GitService(runner).GetStatusAsync(@"C:\none");

        Assert.False(status.IsRepository);
        Assert.Contains("not a git repository", status.Error);
    }

    [Fact]
    public async Task Commit_Stages_Everything_First()
    {
        var runner = new FakeProcessRunner();
        var commits = 0;
        runner.Handler = request =>
        {
            if (request.Arguments.Contains("commit"))
            {
                commits++;
            }

            return new ProcessResult(0, "ok", string.Empty, TimeSpan.Zero);
        };

        var result = await new GitService(runner).CommitAsync(@"C:\repo", "configs: sync");

        Assert.True(result.Succeeded);
        Assert.Equal(1, commits);
        Assert.Equal("add", runner.Requests[0].Arguments[0]);
        Assert.Equal("-A", runner.Requests[0].Arguments[1]);
        Assert.Equal("commit", runner.Requests[1].Arguments[0]);
        Assert.Equal("configs: sync", runner.Requests[1].Arguments[2]);
    }

    [Fact]
    public async Task Missing_Git_Returns_Failure_Instead_Of_Throwing()
    {
        var runner = new FakeProcessRunner
        {
            Handler = _ => throw new System.ComponentModel.Win32Exception("git not found"),
        };

        var result = await new GitService(runner).PushAsync(@"C:\repo");

        Assert.False(result.Succeeded);
        Assert.Contains("git недоступен", result.Error);
    }
}
