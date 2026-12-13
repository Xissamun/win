using System.IO;
using System.Windows;
using Microsoft.Win32;
using WinHello.Core.Deployment;
using WinHello.Core.Models;

namespace WinHello.App.Views;

public partial class AddConfigWindow : Window
{
    public AddConfigWindow()
    {
        InitializeComponent();
    }

    public ConfigCatalogAddRequest? Result { get; private set; }

    private void BrowseClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выбери файл настроек",
            CheckFileExists = true,
            Multiselect = false,
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        SourceBox.Text = dialog.FileName;
        TargetBox.Text = dialog.FileName;

        if (string.IsNullOrWhiteSpace(IdBox.Text))
        {
            IdBox.Text = Path.GetFileNameWithoutExtension(dialog.FileName).ToLowerInvariant();
        }
    }

    private void AddClick(object sender, RoutedEventArgs e)
    {
        var source = SourceBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
        {
            ShowError("Выбери существующий файл настроек.");
            return;
        }

        var id = IdBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(id))
        {
            ShowError("Укажи идентификатор конфига.");
            return;
        }

        var target = TargetBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(target))
        {
            ShowError("Укажи путь назначения.");
            return;
        }

        var strategy = (StrategyBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Tag as string;
        var profileName = (ProfileBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Tag as string;

        var profile = profileName switch
        {
            "desktop" => DeviceProfile.Desktop,
            "laptop" => DeviceProfile.Laptop,
            _ => DeviceProfile.Common,
        };

        var processes = ProcessesBox.Text
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Result = new ConfigCatalogAddRequest(
            Path.GetFullPath(source),
            target,
            id,
            strategy switch
            {
                "jsonMerge" => ConfigApplyStrategy.JsonMerge,
                "textAppend" => ConfigApplyStrategy.TextAppend,
                _ => ConfigApplyStrategy.Overwrite,
            },
            new[] { profile },
            processes);

        DialogResult = true;
    }

    private void CancelClick(object sender, RoutedEventArgs e) => DialogResult = false;

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}
