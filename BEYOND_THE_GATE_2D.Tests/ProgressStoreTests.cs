using System.Text.Json;
using BeyondTheGate;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BeyondTheGate.Tests;

[TestClass]
public sealed class ProgressStoreTests
{
    private string _testDirectory = "";
    private string ProfilePath => Path.Combine(_testDirectory, "progress.json");

    [TestInitialize]
    public void Initialize()
    {
        _testDirectory = Path.Combine(Path.GetTempPath(), "BTG-Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testDirectory);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_testDirectory))
            Directory.Delete(_testDirectory, recursive: true);
    }

    [TestMethod]
    public void Load_MigratesLegacyProfileWithoutDiscardingExistingProgress()
    {
        File.WriteAllText(ProfilePath,
            """{"Xp":135,"Tiles":7,"Words":[{"Word":"legacy-entry","Meaning":"старое слово","Example":"A legacy example."}],"CompletedGrammar":["present-simple"]}""");

        var store = new ProgressStore(ProfilePath);
        store.Load();

        Assert.AreEqual(135, store.Data.Xp);
        Assert.AreEqual(7, store.Data.Tiles);
        Assert.IsTrue(store.Data.CompletedGrammar.Contains("present-simple"));
        Assert.IsTrue(store.Data.Words.Any(word => word.Word == "legacy-entry"));
        Assert.IsTrue(store.Data.Words.Any(word => word.Word == "consequence"));
        Assert.AreEqual(2, store.Data.SchemaVersion);
    }

    [TestMethod]
    public void Save_RetainsPreviousValidProfileAsBackup()
    {
        var store = new ProgressStore(ProfilePath);
        store.Load();
        store.Data.Xp = 10;
        store.Save();

        store.Data.Xp = 25;
        store.Save();

        var backup = JsonSerializer.Deserialize<ProgressData>(File.ReadAllText(ProfilePath + ".bak"));
        var current = JsonSerializer.Deserialize<ProgressData>(File.ReadAllText(ProfilePath));

        Assert.IsNotNull(backup);
        Assert.IsNotNull(current);
        Assert.AreEqual(10, backup.Xp);
        Assert.AreEqual(25, current.Xp);
    }

    [TestMethod]
    public void Load_RestoresBackupAndPreservesCorruptedPrimaryFile()
    {
        var backupData = new ProgressData { Xp = 74, Tiles = 19 };
        File.WriteAllText(ProfilePath + ".bak", JsonSerializer.Serialize(backupData));
        File.WriteAllText(ProfilePath, "{ this is not valid JSON");

        var store = new ProgressStore(ProfilePath);
        store.Load();

        Assert.AreEqual(74, store.Data.Xp);
        Assert.AreEqual(19, store.Data.Tiles);
        Assert.IsFalse(string.IsNullOrWhiteSpace(store.RecoveryNotice));
        Assert.IsTrue(File.Exists(ProfilePath));
        Assert.IsTrue(File.Exists(ProfilePath + ".bak"));
        Assert.IsTrue(Directory.EnumerateFiles(_testDirectory, "progress.json.corrupt-*").Any());

        var retainedBackup = JsonSerializer.Deserialize<ProgressData>(File.ReadAllText(ProfilePath + ".bak"));
        Assert.IsNotNull(retainedBackup);
        Assert.AreEqual(74, retainedBackup.Xp);
    }

    [TestMethod]
    public void Load_WithOnlyCorruptedPrimaryFile_CreatesRecoverableNewProfile()
    {
        File.WriteAllText(ProfilePath, "{ incomplete");
        var store = new ProgressStore(ProfilePath);

        store.Load();

        Assert.AreEqual(0, store.Data.Xp);
        Assert.IsFalse(string.IsNullOrWhiteSpace(store.RecoveryNotice));
        Assert.IsTrue(File.Exists(ProfilePath));
        Assert.IsTrue(Directory.EnumerateFiles(_testDirectory, "progress.json.corrupt-*").Any());
    }

    [TestMethod]
    public void Save_CleansTemporaryFilesAfterSuccessfulWrite()
    {
        var store = new ProgressStore(ProfilePath);
        store.Load();
        store.Data.Xp = 9;

        store.Save();

        Assert.IsTrue(File.Exists(ProfilePath));
        Assert.IsFalse(Directory.EnumerateFiles(_testDirectory, "progress.json.*.tmp").Any());
    }
}
