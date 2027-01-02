using System.Text.Json;
using BeyondTheGate;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BeyondTheGate.Tests;

[TestClass]
public sealed class VocabularyCatalogTests
{
    private string _testDirectory = "";

    [TestInitialize]
    public void Initialize()
    {
        _testDirectory = Path.Combine(Path.GetTempPath(), "BTG-Vocabulary-Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testDirectory);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_testDirectory))
            Directory.Delete(_testDirectory, recursive: true);
    }

    [TestMethod]
    public void Load_CombinesPacksAndPersonalEntries_AndPersonalEntryWinsDuplicates()
    {
        var pack = new[]
        {
            new WordCard
            {
                Word = "allocate",
                Meaning = "распределять",
                Example = "The council will allocate funding.",
                Category = "Academic Core",
                Level = "C1",
                Collocations = ["allocate resources"]
            },
            new WordCard
            {
                Word = "biodiversity",
                Meaning = "биоразнообразие",
                Example = "Biodiversity supports healthy ecosystems.",
                Category = "Environment",
                Level = "C1"
            }
        };
        File.WriteAllText(Path.Combine(_testDirectory, "academic.json"), JsonSerializer.Serialize(pack));

        var personal = new[]
        {
            new WordCard
            {
                Word = "allocate",
                Meaning = "выделять",
                Example = "The school will allocate more time.",
                Category = "Personal Collection"
            },
            new WordCard
            {
                Word = "my own word",
                Meaning = "моё слово",
                Example = "This is my personal example.",
                Category = "Personal Collection"
            }
        };

        var catalog = new VocabularyCatalog();
        var result = catalog.Load(personal, [_testDirectory], includeBundledPackDirectories: false);

        Assert.AreEqual(3, result.Count);
        Assert.AreEqual("выделять", result.Single(word => word.Word == "allocate").Meaning);
        Assert.IsTrue(result.Any(word => word.Word == "biodiversity"));
        Assert.IsTrue(result.Any(word => word.Word == "my own word"));
        Assert.IsTrue(result.Single(word => word.Word == "biodiversity").Collocations is not null);
    }

    [TestMethod]
    public void Load_SkipsMalformedPackAndReportsWarning()
    {
        File.WriteAllText(Path.Combine(_testDirectory, "broken.json"), "{ not valid json");
        File.WriteAllText(Path.Combine(_testDirectory, "valid.json"),
            """[{"Word":"reliable","Meaning":"надёжный","Example":"Use a reliable source.","Category":"Academic Core"}]""");

        var catalog = new VocabularyCatalog();
        var result = catalog.Load(additionalPackDirectories: [_testDirectory], includeBundledPackDirectories: false);

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual("reliable", result[0].Word);
        Assert.AreEqual(1, catalog.Warnings.Count);
    }

    [TestMethod]
    public void Load_ReadsAllBundledThematicPacksWithoutDuplicateWords()
    {
        var catalog = new VocabularyCatalog();
        var result = LoadBundledVocabulary(catalog);

        Assert.IsTrue(result.Count >= 600, $"Expected the bundled vocabulary packs to contain at least 600 unique entries, got {result.Count}.");
        Assert.IsTrue(result.Any(word => word.Category == "Academic Core"));
        Assert.IsTrue(result.Any(word => word.Category == "Education"));
        Assert.IsTrue(result.Any(word => word.Category == "Environment"));
        Assert.IsTrue(result.Any(word => word.Category == "Technology"));
        Assert.IsTrue(result.Any(word => word.Category == "Globalisation & Culture"));
        Assert.IsTrue(result.Any(word => word.Category == "Tourism & Travel"));
        Assert.IsTrue(result.Any(word => word.Category == "Law & Crime"));
        Assert.IsTrue(result.Any(word => word.Category == "Housing & Architecture"));
        Assert.IsTrue(result.Any(word => word.Category == "Food & Agriculture"));
        Assert.IsTrue(result.Any(word => word.Category == "Media & Communication"));
        Assert.IsTrue(result.Any(word => word.Category == "Science & Innovation"));
        Assert.IsTrue(result.Any(word => word.Category == "Business & Employment"));
        Assert.IsTrue(result.Any(word => word.Category == "Government & Public Policy"));
        Assert.IsTrue(result.Any(word => word.Category == "Community & Social Change"));
        Assert.IsTrue(result.Any(word => word.Category == "Academic Writing & Argumentation"));
        Assert.IsTrue(result.Any(word => word.Category == "Data, Trends & Statistics"));
        Assert.IsTrue(result.Any(word => word.Category == "Environment & Climate Policy"));
        Assert.IsTrue(result.Any(word => word.Category == "Education & Learning Methods"));
        Assert.IsTrue(result.Any(word => word.Category == "Public Health & Well-being"));
        Assert.IsTrue(result.Any(word => word.Category == "Economy, Finance & Markets"));
        Assert.IsTrue(result.Any(word => word.Category == "Employment & Workplace"));
        Assert.IsTrue(result.Any(word => word.Category == "Digital Society & Technology"));
        Assert.IsTrue(result.Any(word => word.Category == "Population & Community"));
        Assert.IsTrue(result.Any(word => word.Category == "Government & Citizenship"));
        Assert.IsTrue(result.Any(word => word.Category == "Law, Justice & Courts"));
        Assert.IsTrue(result.Any(word => word.Category == "Transport & Mobility"));
        Assert.IsTrue(result.Any(word => word.Category == "Housing & Urban Development"));
        Assert.IsTrue(result.Any(word => word.Category == "Travel, Tourism & Global Movement"));
        Assert.IsTrue(result.Any(word => word.Category == "Media, Journalism & Public Debate"));
        Assert.AreEqual(result.Count, result.Select(word => VocabularyCatalog.Key(word.Word))
            .Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.AreEqual(0, catalog.Warnings.Count);
    }

    [TestMethod]
    public void GetCategories_ReturnsDistinctSortedCategories()
    {
        var entries = new[]
        {
            new WordCard { Word = "a", Meaning = "a", Category = "Technology" },
            new WordCard { Word = "b", Meaning = "b", Category = "Education" },
            new WordCard { Word = "c", Meaning = "c", Category = "technology" }
        };

        var categories = VocabularyCatalog.GetCategories(entries);

        CollectionAssert.AreEqual(new[] { "Education", "Technology" }, categories.ToArray());
    }
    [TestMethod]
    public void Load_BundledVocabularyEntriesHaveCompleteLearningContent()
    {
        var catalog = new VocabularyCatalog();
        var result = LoadBundledVocabulary(catalog);

        var packDirectory = Path.Combine(AppContext.BaseDirectory, "Content", "Vocabulary");
        var rawPackEntries = Directory.EnumerateFiles(packDirectory, "*.json")
            .SelectMany(path => JsonSerializer.Deserialize<List<WordCard>>(File.ReadAllText(path)) ?? [])
            .ToArray();
        Assert.AreEqual(600, rawPackEntries.Length, "The bundled packs should contain exactly 600 source entries.");
        Assert.AreEqual(rawPackEntries.Length, rawPackEntries.Select(entry => VocabularyCatalog.Key(entry.Word))
            .Distinct(StringComparer.OrdinalIgnoreCase).Count(), "Source packs must not contain duplicate words.");

        var incompleteWords = result
            .Where(entry =>
                string.IsNullOrWhiteSpace(entry.Word) ||
                string.IsNullOrWhiteSpace(entry.Meaning) ||
                string.IsNullOrWhiteSpace(entry.Example) ||
                string.IsNullOrWhiteSpace(entry.Category) ||
                string.IsNullOrWhiteSpace(entry.Level) ||
                entry.Synonyms is null || entry.Synonyms.Count == 0 ||
                entry.Synonyms.Any(string.IsNullOrWhiteSpace) ||
                entry.Collocations is null || entry.Collocations.Count == 0 ||
                entry.Collocations.Any(string.IsNullOrWhiteSpace) ||
                entry.AcceptedAnswers is null || entry.AcceptedAnswers.Count == 0 ||
                entry.AcceptedAnswers.Any(string.IsNullOrWhiteSpace))
            .Select(entry => entry.Word)
            .ToArray();

        Assert.AreEqual(0, catalog.Warnings.Count, "Bundled vocabulary packs should load without warnings.");
        CollectionAssert.AreEqual(
            Array.Empty<string>(),
            incompleteWords,
            $"Every bundled word must include a definition, example, category, level, synonyms, collocations and accepted answers. Incomplete entries: {string.Join(", ", incompleteWords)}");
    }

    private static IReadOnlyList<WordCard> LoadBundledVocabulary(VocabularyCatalog catalog) =>
        catalog.Load(
            additionalPackDirectories: [Path.Combine(AppContext.BaseDirectory, "Content", "Vocabulary")],
            includeBundledPackDirectories: false);

}
