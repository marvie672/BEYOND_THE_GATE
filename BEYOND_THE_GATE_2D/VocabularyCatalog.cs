using System.IO;
using System.Text.Json;

namespace BeyondTheGate;

/// <summary>
/// Loads curated vocabulary content separately from the learner profile.
/// Large word banks can be shipped or added as independent JSON content packs
/// without copying their full definitions into progress.json.
/// </summary>
public sealed class VocabularyCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly List<string> _warnings = [];
    public IReadOnlyList<string> Warnings => _warnings;

    public IReadOnlyList<WordCard> Load(
        IEnumerable<WordCard>? personalEntries = null,
        IEnumerable<string>? additionalPackDirectories = null,
        bool includeBundledPackDirectories = true)
    {
        _warnings.Clear();
        var entries = new Dictionary<string, WordCard>(StringComparer.OrdinalIgnoreCase);
        var directories = (includeBundledPackDirectories
            ? new[]
            {
                Path.Combine(AppContext.BaseDirectory, "Content", "Vocabulary"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BeyondTheGate", "VocabularyPacks")
            }
            : [])
            .Concat(additionalPackDirectories ?? [])
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var directory in directories)
        {
            if (!Directory.Exists(directory)) continue;
            IEnumerable<string> files;
            try { files = Directory.EnumerateFiles(directory, "*.json", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _warnings.Add($"Could not list vocabulary pack folder '{directory}': {ex.Message}");
                continue;
            }

            foreach (var file in files)
            {
                try
                {
                    var pack = JsonSerializer.Deserialize<List<WordCard>>(File.ReadAllText(file), JsonOptions);
                    if (pack is null) throw new JsonException("Pack must contain a JSON array.");
                    foreach (var entry in pack)
                    {
                        if (entry is null || string.IsNullOrWhiteSpace(entry.Word) || string.IsNullOrWhiteSpace(entry.Meaning))
                            continue;
                        NormalizeEntry(entry);
                        entries[Key(entry.Word)] = entry;
                    }
                }
                catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
                {
                    _warnings.Add($"Skipped invalid vocabulary pack '{Path.GetFileName(file)}': {ex.Message}");
                }
            }
        }

        // Personal and migrated legacy entries take precedence over packaged definitions.
        if (personalEntries is not null)
        {
            foreach (var entry in personalEntries)
            {
                if (entry is null || string.IsNullOrWhiteSpace(entry.Word) || string.IsNullOrWhiteSpace(entry.Meaning))
                    continue;
                NormalizeEntry(entry);
                entries[Key(entry.Word)] = entry;
            }
        }

        return entries.Values
            .OrderBy(entry => entry.Category, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.Word, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static string Key(string word) =>
        string.Join(" ", word.Trim().ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static IReadOnlyList<string> GetCategories(IEnumerable<WordCard> entries) =>
        entries.Select(entry => string.IsNullOrWhiteSpace(entry.Category) ? "Unsorted" : entry.Category.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(category => category, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static void NormalizeEntry(WordCard entry)
    {
        entry.Word = entry.Word.Trim();
        entry.Meaning = entry.Meaning.Trim();
        entry.Example = entry.Example?.Trim() ?? "";
        entry.Category = string.IsNullOrWhiteSpace(entry.Category) ? "Unsorted" : entry.Category.Trim();
        entry.Level = string.IsNullOrWhiteSpace(entry.Level) ? "B1" : entry.Level.Trim().ToUpperInvariant();
        entry.Synonyms ??= [];
        entry.Collocations ??= [];
        entry.AcceptedAnswers ??= [];
    }
}
