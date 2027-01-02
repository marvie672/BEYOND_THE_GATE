namespace BeyondTheGate;

/// <summary>
/// Compares stable GitHub release tags with the installed informational version.
/// AssemblyVersion is intentionally not used: preview and stable builds can share
/// the same numeric AssemblyVersion while differing in their release channel.
/// </summary>
public static class ReleaseVersionPolicy
{
    public static bool IsNewerRelease(string releaseTag, string installedInformationalVersion)
    {
        var latest = ParseReleaseTag(releaseTag);
        var installed = ParseInstalledVersion(installedInformationalVersion);

        var comparison = latest.Version.CompareTo(installed.Version);
        return comparison > 0 || (comparison == 0 && installed.IsPrerelease);
    }

    private static ParsedVersion ParseReleaseTag(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < 2 || value[0] != 'v')
            throw new FormatException("Release tag must use the vMAJOR.MINOR.PATCH format.");

        var numeric = value[1..];
        if (!TryParseNumericCore(numeric, allowFourParts: false, out var version)
            || numeric.Contains('-')
            || numeric.Contains('+'))
            throw new FormatException("Release tag must use the stable vMAJOR.MINOR.PATCH format.");

        return new ParsedVersion(version, IsPrerelease: false);
    }

    private static ParsedVersion ParseInstalledVersion(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new FormatException("Installed application version is missing.");

        var normalized = value.Trim();
        if (normalized.StartsWith('v') || normalized.StartsWith('V'))
            normalized = normalized[1..];

        var metadataIndex = normalized.IndexOf('+');
        if (metadataIndex >= 0)
        {
            var buildMetadata = normalized[(metadataIndex + 1)..];
            if (!HasValidIdentifiers(buildMetadata))
                throw new FormatException("Installed application version has invalid build metadata.");

            normalized = normalized[..metadataIndex];
        }

        var prereleaseIndex = normalized.IndexOf('-');
        var isPrerelease = prereleaseIndex >= 0;
        var core = isPrerelease ? normalized[..prereleaseIndex] : normalized;

        if (isPrerelease)
        {
            var label = normalized[(prereleaseIndex + 1)..];
            if (!HasValidIdentifiers(label))
                throw new FormatException("Installed application version has an invalid prerelease label.");

            var identifiers = label.Split('.');
            if (identifiers.Any(identifier =>
                    identifier.Length > 1
                    && identifier.All(char.IsAsciiDigit)
                    && identifier[0] == '0'))
                throw new FormatException("Numeric prerelease identifiers must not contain leading zeroes.");
        }

        if (!TryParseNumericCore(core, allowFourParts: true, out var version))
            throw new FormatException("Installed application version is invalid.");

        return new ParsedVersion(version, isPrerelease);
    }

    private static bool HasValidIdentifiers(string value) =>
        value.Length > 0
        && value.Split('.').All(identifier =>
            identifier.Length > 0
            && identifier.All(character =>
                char.IsAsciiLetterOrDigit(character) || character == '-'));

    private static bool TryParseNumericCore(string value, bool allowFourParts, out Version version)
    {
        version = new Version(0, 0, 0);
        var parts = value.Split('.');
        if (parts.Length != 3 && !(allowFourParts && parts.Length == 4))
            return false;

        var numbers = new int[parts.Length];
        for (var index = 0; index < parts.Length; index++)
        {
            var part = parts[index];
            if (part.Length == 0 || (part.Length > 1 && part[0] == '0')
                || part.Any(character => !char.IsAsciiDigit(character))
                || !int.TryParse(part, System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out numbers[index]))
                return false;
        }

        version = new Version(numbers[0], numbers[1], numbers[2]);
        return true;
    }

    private readonly record struct ParsedVersion(Version Version, bool IsPrerelease);
}
