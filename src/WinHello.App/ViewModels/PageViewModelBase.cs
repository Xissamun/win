using CommunityToolkit.Mvvm.ComponentModel;
using WinHello.App.Services;
using WinHello.Core.Abstractions;

namespace WinHello.App.ViewModels;

/// <summary>Shared busy/status/error state and safe execution for page view models.</summary>
public abstract partial class PageViewModelBase : ObservableObject
{
    protected PageViewModelBase(SessionState session, IAppLogger logger)
    {
        Session = session ?? throw new ArgumentNullException(nameof(session));
        Logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected SessionState Session { get; }

    protected IAppLogger Logger { get; }

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _status = string.Empty;

    [ObservableProperty]
    private string? _error;

    protected async Task RunAsync(string startMessage, Func<Task> action)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Error = null;
        Status = startMessage;

        try
        {
            await action().ConfigureAwait(true);
            Status = startMessage.EndsWith("...", StringComparison.Ordinal)
                ? startMessage[..^3] + " — готово."
                : startMessage;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            Logger.Error(startMessage, ex);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
