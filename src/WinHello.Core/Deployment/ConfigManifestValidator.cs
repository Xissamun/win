namespace WinHello.Core.Deployment;

/// <summary>Validates a <see cref="ManifestDocument"/> before it is applied.</summary>
public static class ConfigManifestValidator
{
    public static IReadOnlyList<string> Validate(ManifestDocument manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        var errors = new List<string>();

        if (manifest.SchemaVersion != ManifestDocument.CurrentSchemaVersion)
        {
            errors.Add(
                $"manifest: schemaVersion {manifest.SchemaVersion} is not supported " +
                $"(expected {ManifestDocument.CurrentSchemaVersion}).");
        }

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in manifest.Files)
        {
            if (string.IsNullOrWhiteSpace(entry.Id))
            {
                errors.Add("manifest: entry id is required.");
            }
            else if (!ids.Add(entry.Id))
            {
                errors.Add($"manifest: id '{entry.Id}' is duplicated.");
            }

            if (string.IsNullOrWhiteSpace(entry.Source))
            {
                errors.Add($"manifest: '{entry.Id}' has an empty source.");
            }
            else if (Path.IsPathRooted(entry.Source) || entry.Source.Contains("..", StringComparison.Ordinal))
            {
                errors.Add($"manifest: '{entry.Id}' source must stay inside the configs directory.");
            }

            if (string.IsNullOrWhiteSpace(entry.Target))
            {
                errors.Add($"manifest: '{entry.Id}' has an empty target.");
            }
            else if (!targets.Add(entry.Target))
            {
                errors.Add($"manifest: target '{entry.Target}' is used by more than one entry.");
            }

            foreach (var process in entry.Processes)
            {
                if (string.IsNullOrWhiteSpace(process))
                {
                    errors.Add($"manifest: '{entry.Id}' contains an empty process name.");
                }
            }
        }

        return errors;
    }
}
