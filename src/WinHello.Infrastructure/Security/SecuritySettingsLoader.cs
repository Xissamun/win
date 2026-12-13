using System.Text.Json;
using WinHello.Core.Json;
using WinHello.Core.Security;

namespace WinHello.Infrastructure.Security;

/// <summary>Loads the ASR, Defender and exploit-protection documents.</summary>
public sealed class SecuritySettingsLoader
{
    public SecuritySettings Load(string asrPath, string defenderPath, string exploitPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(asrPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(defenderPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(exploitPath);

        return new SecuritySettings(
            LoadFile<AsrRulesDocument>(asrPath),
            LoadFile<DefenderSettingsDocument>(defenderPath),
            LoadFile<ExploitProtectionDocument>(exploitPath));
    }

    public T LoadFile<T>(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize<T>(stream, JsonDefaults.Options)
            ?? throw new InvalidDataException($"Файл '{path}' пуст или содержит некорректный JSON.");
    }
}
