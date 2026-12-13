using System.Text.RegularExpressions;

namespace WinHello.Core.Software;

/// <summary>Validates software catalogues before any installer runs.</summary>
public static class SoftwareValidator
{
    public static IReadOnlyList<string> Validate(WingetDocument document)
    {
        var errors = new List<string>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var package in document.Packages)
        {
            if (string.IsNullOrWhiteSpace(package.Id))
            {
                errors.Add("winget: package id is required.");
            }
            else if (!ids.Add(package.Id))
            {
                errors.Add($"winget: package '{package.Id}' is duplicated.");
            }

            if (package.Scope is not (null or "machine" or "user"))
            {
                errors.Add($"winget: package '{package.Id}' has unsupported scope '{package.Scope}'.");
            }

            if (!SoftwareCategories.IsKnown(package.Category))
            {
                errors.Add($"winget: package '{package.Id}' has unknown category '{package.Category}'.");
            }
        }

        return errors;
    }

    public static IReadOnlyList<string> Validate(GithubDocument document)
    {
        var errors = new List<string>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var package in document.Packages)
        {
            if (string.IsNullOrWhiteSpace(package.Id))
            {
                errors.Add("github: package id is required.");
            }
            else if (!ids.Add(package.Id))
            {
                errors.Add($"github: package '{package.Id}' is duplicated.");
            }

            if (string.IsNullOrWhiteSpace(package.Repo) || package.Repo.Count(c => c == '/') != 1)
            {
                errors.Add($"github: '{package.Id}' repo must look like 'owner/name'.");
            }

            try
            {
                _ = new Regex(package.AssetPattern, RegexOptions.None, TimeSpan.FromSeconds(1));
            }
            catch (ArgumentException)
            {
                errors.Add($"github: '{package.Id}' assetPattern is not a valid regular expression.");
            }

            if (package.Sha256 is { Length: > 0 } sha && !IsSha256(sha))
            {
                errors.Add($"github: '{package.Id}' sha256 must contain 64 hex characters.");
            }

            if (!SoftwareCategories.IsKnown(package.Category))
            {
                errors.Add($"github: '{package.Id}' has unknown category '{package.Category}'.");
            }
        }

        return errors;
    }

    public static IReadOnlyList<string> Validate(ManualDocument document)
    {
        var errors = new List<string>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in document.Items)
        {
            if (string.IsNullOrWhiteSpace(item.Id))
            {
                errors.Add("manual: item id is required.");
            }
            else if (!ids.Add(item.Id))
            {
                errors.Add($"manual: item '{item.Id}' is duplicated.");
            }

            if (!Uri.TryCreate(item.Url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            {
                errors.Add($"manual: '{item.Id}' url must be an absolute HTTP(S) URL.");
            }

            if (!SoftwareCategories.IsKnown(item.Category))
            {
                errors.Add($"manual: '{item.Id}' has unknown category '{item.Category}'.");
            }
        }

        return errors;
    }

    private static bool IsSha256(string value) =>
        value.Length == 64 && value.All(Uri.IsHexDigit);
}
