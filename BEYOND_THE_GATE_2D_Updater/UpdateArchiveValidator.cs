using System.IO.Compression;

namespace BeyondTheGate.Updater;

public readonly record struct UpdateArchiveEntryMetadata(
    string FullName,
    long Length,
    int ExternalAttributes);

public static class UpdateArchiveValidator
{
    public const int MaximumEntries = 2_000;
    public const long MaximumUncompressedBytes = 1024L * 1024 * 1024;

    public static void Validate(ZipArchive archive)
    {
        ArgumentNullException.ThrowIfNull(archive);

        ValidateEntries(archive.Entries.Select(entry => new UpdateArchiveEntryMetadata(
            entry.FullName,
            entry.Length,
            entry.ExternalAttributes)));
    }

    public static void ValidateEntries(IEnumerable<UpdateArchiveEntryMetadata> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var entryCount = 0;
        long totalUncompressedBytes = 0;
        foreach (var entry in entries)
        {
            entryCount++;
            if (entryCount > MaximumEntries)
                throw new InvalidDataException("Update archive has an invalid number of entries.");

            if (string.IsNullOrWhiteSpace(entry.FullName) || entry.FullName.Contains('\0'))
                throw new InvalidDataException("Update archive contains an invalid entry name.");
            if (entry.Length < 0)
                throw new InvalidDataException("Update archive contains an invalid entry length.");

            var normalizedName = entry.FullName.Replace('\\', '/');
            var segments = normalizedName.Split('/');
            if (normalizedName.StartsWith("/", StringComparison.Ordinal)
                || normalizedName.Contains(':')
                || segments.Any(segment => segment == ".."))
                throw new InvalidDataException("Update archive contains an unsafe entry path.");

            var unixFileType = (entry.ExternalAttributes >> 16) & 0xF000;
            if (unixFileType == 0xA000)
                throw new InvalidDataException("Symbolic links are not allowed in update archives.");

            if (entry.Length > MaximumUncompressedBytes - totalUncompressedBytes)
                throw new InvalidDataException("Update archive exceeds the 1 GB extracted-size limit.");
            totalUncompressedBytes += entry.Length;
        }

        if (entryCount == 0)
            throw new InvalidDataException("Update archive has an invalid number of entries.");
    }
}
