using System.IO.Compression;
using BeyondTheGate.Updater;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BeyondTheGate.Tests;

[TestClass]
public sealed class UpdateArchiveValidatorTests
{
    private static UpdateArchiveEntryMetadata Entry(string path, long length = 0, int attributes = 0) =>
        new(path, length, attributes);

    [TestMethod]
    public void Validate_AcceptsNormalWindowsUpdateArchive()
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            archive.CreateEntry("BeyondTheGate.exe");
            archive.CreateEntry("BeyondTheGate.Updater.exe");
            archive.CreateEntry("Content/Vocabulary/academic-core.json");
            archive.CreateEntry("Content/");
        }

        stream.Position = 0;
        using var readableArchive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        UpdateArchiveValidator.Validate(readableArchive);
    }

    [DataTestMethod]
    [DataRow("../outside.txt")]
    [DataRow("folder/../../outside.txt")]
    [DataRow("..\\outside.txt")]
    [DataRow("/absolute/path.txt")]
    [DataRow("C:/Windows/startup.exe")]
    [DataRow("folder/file.txt:stream")]
    public void ValidateEntries_RejectsUnsafePaths(string path)
    {
        Assert.ThrowsException<InvalidDataException>(
            () => UpdateArchiveValidator.ValidateEntries([Entry(path)]),
            path);
    }

    [TestMethod]
    public void ValidateEntries_RejectsSymbolicLinks()
    {
        var symbolicLinkAttributes = unchecked((int)0xA0000000);

        Assert.ThrowsException<InvalidDataException>(
            () => UpdateArchiveValidator.ValidateEntries([Entry("linked-file", 10, symbolicLinkAttributes)]));
    }

    [TestMethod]
    public void ValidateEntries_RejectsEmptyAndExcessiveEntryCounts()
    {
        Assert.ThrowsException<InvalidDataException>(
            () => UpdateArchiveValidator.ValidateEntries(Array.Empty<UpdateArchiveEntryMetadata>()));

        var tooMany = Enumerable.Range(0, UpdateArchiveValidator.MaximumEntries + 1)
            .Select(index => Entry($"file-{index}.txt"));
        Assert.ThrowsException<InvalidDataException>(
            () => UpdateArchiveValidator.ValidateEntries(tooMany));
    }

    [TestMethod]
    public void ValidateEntries_AllowsUncompressedSizeAtLimit()
    {
        UpdateArchiveValidator.ValidateEntries(
        [
            Entry("large-content.bin", UpdateArchiveValidator.MaximumUncompressedBytes)
        ]);
    }

    [TestMethod]
    public void ValidateEntries_RejectsUncompressedSizeAboveLimitWithoutAllocatingLargeFiles()
    {
        Assert.ThrowsException<InvalidDataException>(
            () => UpdateArchiveValidator.ValidateEntries(
            [
                Entry("large-content.bin", UpdateArchiveValidator.MaximumUncompressedBytes),
                Entry("one-byte-too-much.bin", 1)
            ]));
    }

    [TestMethod]
    public void ValidateEntries_RejectsNegativeEntryLengths()
    {
        Assert.ThrowsException<InvalidDataException>(
            () => UpdateArchiveValidator.ValidateEntries([Entry("invalid.bin", -1)]));
    }

    [TestMethod]
    public void ValidateEntries_StopsEnumerationAtTheFirstEntryBeyondLimit()
    {
        var visited = 0;

        IEnumerable<UpdateArchiveEntryMetadata> Entries()
        {
            for (var index = 0; index < UpdateArchiveValidator.MaximumEntries + 10; index++)
            {
                visited++;
                yield return Entry($"file-{index}.txt");
            }
        }

        Assert.ThrowsException<InvalidDataException>(
            () => UpdateArchiveValidator.ValidateEntries(Entries()));
        Assert.AreEqual(UpdateArchiveValidator.MaximumEntries + 1, visited);
    }


}
