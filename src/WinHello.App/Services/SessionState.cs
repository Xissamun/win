using CommunityToolkit.Mvvm.ComponentModel;
using WinHello.Core.Abstractions;
using WinHello.Core.Models;

namespace WinHello.App.Services;

/// <summary>Selected device profile shared by every page and persisted in state.</summary>
public sealed partial class SessionState : ObservableObject
{
    private const string SettingsKey = "settings";

    private readonly IStateStore _state;
    private readonly IAppLogger _logger;
    private bool _suppressSave;

    public SessionState(IStateStore state, IAppLogger logger)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public IReadOnlyList<DeviceProfile> Profiles { get; } = new[]
    {
        DeviceProfile.Desktop,
        DeviceProfile.Laptop,
    };

    [ObservableProperty]
    private DeviceProfile _profile = DeviceProfile.Desktop;

    public async Task LoadAsync()
    {
        try
        {
            var settings = await _state.ReadAsync<AppSettings>(SettingsKey).ConfigureAwait(false);
            if (settings?.Profile is { } profile && profile != DeviceProfile.Common)
            {
                _suppressSave = true;
                Profile = profile;
                _suppressSave = false;
            }
        }
        catch (Exception ex)
        {
            _logger.Error("Не удалось прочитать настройки.", ex);
        }
    }

    partial void OnProfileChanged(DeviceProfile value)
    {
        if (_suppressSave)
        {
            return;
        }

        _ = SaveAsync();
    }

    private async Task SaveAsync()
    {
        try
        {
            await _state.WriteAsync(SettingsKey, new AppSettings { Profile = Profile })
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.Error("Не удалось сохранить настройки.", ex);
        }
    }
}
