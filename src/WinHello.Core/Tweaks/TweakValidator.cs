namespace WinHello.Core.Tweaks;

/// <summary>Structural validation of a tweak document, independent of the JSON schema.</summary>
public static class TweakValidator
{
    public static IReadOnlyList<string> Validate(TweaksDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var errors = new List<string>();
        var ids = new HashSet<string>(StringComparer.Ordinal);

        foreach (var tweak in document.Tweaks)
        {
            if (string.IsNullOrWhiteSpace(tweak.Id))
            {
                errors.Add("A tweak has an empty id.");
                continue;
            }

            if (!ids.Add(tweak.Id))
            {
                errors.Add($"Duplicate tweak id '{tweak.Id}'.");
            }

            if (string.IsNullOrWhiteSpace(tweak.Name))
            {
                errors.Add($"Tweak '{tweak.Id}' has an empty name.");
            }

            try
            {
                RegistryPathParser.Parse(tweak.Registry);
            }
            catch (FormatException ex)
            {
                errors.Add($"Tweak '{tweak.Id}': {ex.Message}");
            }

            try
            {
                _ = TweakValueConverter.FromJson(tweak.Type, tweak.Data);
            }
            catch (FormatException ex)
            {
                errors.Add($"Tweak '{tweak.Id}': {ex.Message}");
            }
        }

        return errors;
    }
}
