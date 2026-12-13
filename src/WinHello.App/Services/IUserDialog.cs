namespace WinHello.App.Services;

/// <summary>Blocking user prompts, isolated so view models stay testable.</summary>
public interface IUserDialog
{
    bool Confirm(string title, string message);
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
}
