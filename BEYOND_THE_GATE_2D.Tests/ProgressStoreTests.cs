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
    [TestMethod]
    public void Save_RoundTripsIeltsDraftsPracticeHistoryAndSkillProgress()
    {
        var store = new ProgressStore(ProfilePath);
        store.Load();
        store.Data.IeltsDrafts["WritingTask1"] = "The table shows a steady increase.";
        store.Data.IeltsDrafts["WritingTask2"] = "I partly agree with this statement.";
        store.Data.IeltsDrafts["SpeakingNotes"] = "Use a specific example.";
        store.Data.IeltsDrafts["SpeakingTranscript"] = "I would like to describe a public park.";
        store.Data.IeltsDrafts["LastSpeakingRecording"] = Path.Combine(_testDirectory, "speaking.wav");
        store.Data.SkillProgress["Speaking"] = new SkillProgressData
        {
            Attempts = 2,
            CorrectAnswers = 4,
            QuestionsAnswered = 6,
            BestScore = 3,
            TotalScore = 4
        };
        store.Data.IeltsAttempts.Add(new IeltsAttempt
        {
            Skill = "Speaking",
            Module = "Part 2 · Long turn",
            CompletedAt = new DateTime(2027, 1, 2, 10, 30, 0, DateTimeKind.Utc),
            DurationSeconds = 87,
            ErrorTags = ["verb-tense", "articles"]
        });

        store.Save();

        var reloaded = new ProgressStore(ProfilePath);
        reloaded.Load();

        Assert.AreEqual("The table shows a steady increase.", reloaded.Data.IeltsDrafts["WritingTask1"]);
        Assert.AreEqual("I partly agree with this statement.", reloaded.Data.IeltsDrafts["WritingTask2"]);
        Assert.AreEqual("Use a specific example.", reloaded.Data.IeltsDrafts["SpeakingNotes"]);
        Assert.AreEqual("I would like to describe a public park.", reloaded.Data.IeltsDrafts["SpeakingTranscript"]);
        Assert.AreEqual(Path.Combine(_testDirectory, "speaking.wav"), reloaded.Data.IeltsDrafts["LastSpeakingRecording"]);
        Assert.AreEqual(2, reloaded.Data.SkillProgress["Speaking"].Attempts);
        Assert.AreEqual(3, reloaded.Data.SkillProgress["Speaking"].BestScore);
        Assert.AreEqual(1, reloaded.Data.IeltsAttempts.Count);
        Assert.AreEqual("Part 2 · Long turn", reloaded.Data.IeltsAttempts[0].Module);
        Assert.AreEqual(87, reloaded.Data.IeltsAttempts[0].DurationSeconds);
        CollectionAssert.AreEqual(new[] { "verb-tense", "articles" }, reloaded.Data.IeltsAttempts[0].ErrorTags);
    }


    [TestMethod]
    public void Load_NormalizesNullCollectionsAndInvalidCountersWithoutCrashing()
    {
        File.WriteAllText(ProfilePath,
            """{"Xp":-5,"Tiles":-2,"Words":[null,{"Word":null,"Meaning":null,"Example":null},{"Word":"retained","Meaning":"сохранить","CorrectReviews":-3}],"WordProgress":{"orphan":null,"retained":{"CorrectReviews":-4,"IncorrectReviews":2,"ReviewIntervalDays":-3}},"CompletedGrammar":[null,"present-simple"," "],"DiscoveredCountries":[null,"CH"],"SkillProgress":{"broken":null,"Reading":{"Attempts":-1,"CorrectAnswers":2,"QuestionsAnswered":-2,"BestScore":-3,"TotalScore":4}},"IeltsAttempts":[null,{"Skill":null,"Module":null,"DurationSeconds":-4,"ErrorTags":null}],"IeltsDrafts":{"SpeakingTranscript":null}}""");

        var store = new ProgressStore(ProfilePath);
        store.Load();

        Assert.AreEqual(0, store.Data.Xp);
        Assert.AreEqual(0, store.Data.Tiles);
        Assert.IsTrue(store.Data.Words.Any(word => word.Word == "retained"));
        Assert.IsFalse(store.Data.Words.Any(word => word is null));
        Assert.IsFalse(store.Data.WordProgress.ContainsKey("orphan"));
        Assert.AreEqual(0, store.Data.WordProgress["retained"].CorrectReviews);
        Assert.AreEqual(1, store.Data.CompletedGrammar.Count);
        Assert.IsTrue(store.Data.CompletedGrammar.Contains("present-simple"));
        CollectionAssert.AreEqual(new[] { "CH" }, store.Data.DiscoveredCountries.ToArray());
        Assert.IsFalse(store.Data.SkillProgress.ContainsKey("broken"));
        Assert.AreEqual(0, store.Data.SkillProgress["Reading"].Attempts);
        Assert.AreEqual(0, store.Data.SkillProgress["Reading"].QuestionsAnswered);
        Assert.AreEqual(1, store.Data.IeltsAttempts.Count);
        Assert.AreEqual("", store.Data.IeltsAttempts[0].Skill);
        Assert.AreEqual(0, store.Data.IeltsAttempts[0].DurationSeconds);
        Assert.AreEqual(0, store.Data.IeltsAttempts[0].ErrorTags.Count);
        Assert.AreEqual("", store.Data.IeltsDrafts["SpeakingTranscript"]);
    }


}
