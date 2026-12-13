using WinHello.Core.Deployment;
using WinHello.Core.Models;

namespace WinHello.App.Services;

/// <summary>Blocking user prompts, isolated so view models stay testable.</summary>
public interface IUserDialog
{
    bool Confirm(string title, string message);

    /// <summary>Opens the "add managed config" dialog; returns <see langword="null"/> when cancelled.</summary>
    ConfigCatalogAddRequest? PromptForConfig(string configsRoot);
}

internal sealed class WpfDialogService : IUserDialog
{
    public bool Confirm(string title, string message) =>
        System.Windows.MessageBox.Show(
            message,
            title,
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning,
            System.Windows.MessageBoxResult.No) == System.Windows.MessageBoxResult.Yes;

    public ConfigCatalogAddRequest? PromptForConfig(string configsRoot)
    {
        var window = new Views.AddConfigWindow
        {
            Owner = System.Windows.Application.Current.MainWindow,
        };

        return window.ShowDialog() == true ? window.Result : null;
    }
}
