using System.IO;

namespace BeyondTheGate;

public static class ReleaseAssetUrlValidator
{
    public static Uri Validate(string? value, string releaseTag, string assetName)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
            || !uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
            || !uri.IsDefaultPort
            || !string.IsNullOrEmpty(uri.UserInfo)
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment)
            || !uri.AbsolutePath.Equals(
                $"/marvie672/BEYOND_THE_GATE/releases/download/{Uri.EscapeDataString(releaseTag)}/{assetName}",
                StringComparison.Ordinal))
            throw new InvalidDataException($"The release contains an untrusted download URL for {assetName}.");

        return uri;
    }
}
