using System.IO;
using System.Text.Json;

namespace BeyondTheGate;

/// <summary>
/// Local-first progress persistence. Writes are staged and the previous good file is retained as .bak.
/// Older prototype JSON remains compatible because new properties are additive.
/// </summary>
public sealed class ProgressStore
{
    private readonly string _path;

    public ProgressStore(string? storagePath = null)
    {
        _path = storagePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BeyondTheGate", "progress.json");
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public ProgressData Data { get; private set; } = new();
    public string? RecoveryNotice { get; private set; }

    public void Load()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var backupPath = _path + ".bak";
        var recovered = false;

        if (File.Exists(_path))
        {
            try
            {
                Data = ReadData(_path);
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or NotSupportedException)
            {
                var preserved = _path + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
                try { File.Move(_path, preserved, overwrite: false); }
                catch
                {
                    try { File.Copy(_path, preserved, overwrite: false); }
                    catch { /* Never delete the only remaining copy if preservation fails. */ }
                }

                if (File.Exists(backupPath))
                {
                    try
                    {
                        Data = ReadData(backupPath);
                        recovered = true;
                        RecoveryNotice = $"The previous progress file could not be read. Your last valid backup was restored. The damaged file was preserved as {Path.GetFileName(preserved)}.";
                    }
                    catch (Exception backupError) when (backupError is IOException or JsonException or UnauthorizedAccessException or NotSupportedException)
                    {
                        Data = new ProgressData();
                        RecoveryNotice = "The progress file and its backup are unreadable. A new profile was created; the original files were preserved for recovery.";
                    }
                }
                else
                {
                    Data = new ProgressData();
                    RecoveryNotice = "The progress file was unreadable and no backup existed. A new profile was created; the original file was preserved for recovery.";
                }
            }
        }
        else if (File.Exists(backupPath))
        {
            try
            {
                Data = ReadData(backupPath);
                recovered = true;
                RecoveryNotice = "The progress file was missing. Your last valid backup was restored.";
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or NotSupportedException)
            {
                Data = new ProgressData();
                RecoveryNotice = "A backup file exists but could not be read. A new profile was created; the backup was preserved.";
            }
        }

        NormalizeData();
        AddSeedWords();
        Data.SchemaVersion = 2;
        if (recovered || RecoveryNotice is not null) SaveCore(createBackup: false);
    }

    private static ProgressData ReadData(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<ProgressData>(json, JsonOptions)
            ?? throw new JsonException("Progress data was empty.");
    }

    private void NormalizeData()
    {
        // Older or partially damaged profiles can contain explicit JSON nulls even
        // for non-nullable model properties. Normalize collections before using them.
        Data.Words = (Data.Words ?? []).Where(word => word is not null).ToList();
        foreach (var word in Data.Words)
        {
            word.Word ??= "";
            word.Meaning ??= "";
            word.Example ??= "";
            word.Category = string.IsNullOrWhiteSpace(word.Category) ? "Unsorted" : word.Category.Trim();
            word.Level = string.IsNullOrWhiteSpace(word.Level) ? "B1" : word.Level.Trim().ToUpperInvariant();
            word.Synonyms ??= [];
            word.Collocations ??= [];
            word.AcceptedAnswers ??= [];
            word.CorrectReviews = Math.Max(0, word.CorrectReviews);
            word.IncorrectReviews = Math.Max(0, word.IncorrectReviews);
            word.ReviewIntervalDays = Math.Max(0, word.ReviewIntervalDays);
        }

        Data.WordProgress ??= new Dictionary<string, WordProgressData>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in Data.WordProgress.Where(pair => pair.Value is null).Select(pair => pair.Key).ToArray())
            Data.WordProgress.Remove(key);
        foreach (var progress in Data.WordProgress.Values)
        {
            progress.CorrectReviews = Math.Max(0, progress.CorrectReviews);
            progress.IncorrectReviews = Math.Max(0, progress.IncorrectReviews);
            progress.ReviewIntervalDays = Math.Max(0, progress.ReviewIntervalDays);
        }

        Data.CompletedGrammar ??= [];
        Data.CompletedGrammar.RemoveWhere(topic => string.IsNullOrWhiteSpace(topic));
        Data.ClaimedMilestones ??= [];
        Data.DiscoveredCountries ??= [];
        Data.DiscoveredCountries.RemoveWhere(country => string.IsNullOrWhiteSpace(country));

        Data.SkillProgress ??= new Dictionary<string, SkillProgressData>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in Data.SkillProgress.Where(pair => pair.Value is null).Select(pair => pair.Key).ToArray())
            Data.SkillProgress.Remove(key);
        foreach (var progress in Data.SkillProgress.Values)
        {
            progress.Attempts = Math.Max(0, progress.Attempts);
            progress.CorrectAnswers = Math.Max(0, progress.CorrectAnswers);
            progress.QuestionsAnswered = Math.Max(0, progress.QuestionsAnswered);
            progress.BestScore = Math.Max(0, progress.BestScore);
            progress.TotalScore = Math.Max(0, progress.TotalScore);
        }

        Data.IeltsAttempts = (Data.IeltsAttempts ?? []).Where(attempt => attempt is not null).ToList();
        foreach (var attempt in Data.IeltsAttempts)
        {
            attempt.Skill ??= "";
            attempt.Module ??= "";
            attempt.ErrorTags ??= [];
            attempt.ErrorTags = attempt.ErrorTags.Where(tag => !string.IsNullOrWhiteSpace(tag)).ToList();
            attempt.CorrectAnswers = Math.Max(0, attempt.CorrectAnswers);
            attempt.TotalQuestions = Math.Max(0, attempt.TotalQuestions);
            if (attempt.TotalQuestions > 0)
                attempt.CorrectAnswers = Math.Min(attempt.CorrectAnswers, attempt.TotalQuestions);
            attempt.DurationSeconds = Math.Max(0, attempt.DurationSeconds);
        }

        Data.IeltsDrafts ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in Data.IeltsDrafts.Where(pair => pair.Value is null).Select(pair => pair.Key).ToArray())
            Data.IeltsDrafts[key] = "";

        // Migrate review scheduling fields from legacy WordCard entries into compact keyed state.
        foreach (var word in Data.Words)
        {
            var key = word.Word.Trim().ToLowerInvariant();
            if (key.Length == 0 || Data.WordProgress.ContainsKey(key)) continue;
            if (word.CorrectReviews > 0 || word.IncorrectReviews > 0 ||
                word.LastReviewed is not null || word.NextReviewAt is not null || word.ReviewIntervalDays > 0)
            {
                Data.WordProgress[key] = new WordProgressData
                {
                    CorrectReviews = word.CorrectReviews,
                    IncorrectReviews = word.IncorrectReviews,
                    LastReviewed = word.LastReviewed,
                    NextReviewAt = word.NextReviewAt,
                    ReviewIntervalDays = word.ReviewIntervalDays
                };
            }
        }

        Data.Xp = Math.Max(0, Data.Xp);
        Data.Tiles = Math.Max(0, Data.Tiles);
    }

    private void AddSeedWords()
    {
        var existing = new HashSet<string>(Data.Words.Select(w => w.Word), StringComparer.OrdinalIgnoreCase);
        foreach (var word in SeedWords())
            if (existing.Add(word.Word)) Data.Words.Add(word);
    }

    public void Save() => SaveCore(createBackup: true);

    private void SaveCore(bool createBackup)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        Data.SchemaVersion = 2;

        var tempPath = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var backupPath = _path + ".bak";
        try
        {
            File.WriteAllText(tempPath, JsonSerializer.Serialize(Data, JsonOptions));
            if (createBackup && File.Exists(_path))
                File.Copy(_path, backupPath, overwrite: true);
            File.Move(tempPath, _path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    private static IEnumerable<WordCard> SeedWords() => [
        new() { Word="consequence", Meaning="последствие", Example="One consequence of traffic congestion is increased pollution.", Category="Society" },
        new() { Word="beneficial", Meaning="полезный, благоприятный", Example="Regular reading is beneficial for language development.", Category="Education" },
        new() { Word="challenge", Meaning="трудность; вызов", Example="Finding affordable housing is a major challenge.", Category="Society" },
        new() { Word="opportunity", Meaning="возможность", Example="Studying abroad can create new opportunities.", Category="Education" },
        new() { Word="maintain", Meaning="поддерживать, сохранять", Example="It is important to maintain a healthy balance.", Category="General Academic" },
        new() { Word="increase", Meaning="увеличивать(ся); рост", Example="The number of international students continues to increase.", Category="General Academic" },
        new() { Word="decrease", Meaning="уменьшать(ся); снижение", Example="The use of paper has decreased in recent years.", Category="Environment" },
        new() { Word="available", Meaning="доступный, имеющийся", Example="Several online resources are available to learners.", Category="General Academic" },
        new() { Word="require", Meaning="требовать", Example="This course requires a good level of English.", Category="General Academic" },
        new() { Word="achieve", Meaning="достигать", Example="Consistent practice helps learners achieve their goals.", Category="Education" },
        new() { Word="approach", Meaning="подход, метод", Example="A practical approach can make studying more effective.", Category="General Academic" },
        new() { Word="evidence", Meaning="доказательство, свидетельство", Example="The report provides evidence of climate change.", Category="Academic Writing" },
        new() { Word="issue", Meaning="проблема, вопрос", Example="Air pollution is a serious issue in large cities.", Category="Society" },
        new() { Word="impact", Meaning="влияние, воздействие", Example="Technology has a major impact on communication.", Category="Technology" },
        new() { Word="prevent", Meaning="предотвращать", Example="Education can help prevent common health problems.", Category="Health" },
        new() { Word="develop", Meaning="развивать(ся)", Example="Students need time to develop critical thinking skills.", Category="Education" },
        new() { Word="likely", Meaning="вероятный; вероятно", Example="Prices are likely to rise next year.", Category="General Academic" },
        new() { Word="particular", Meaning="конкретный, определённый", Example="This issue is particularly important for young people.", Category="General Academic" },
        new() { Word="consider", Meaning="рассматривать, учитывать", Example="Governments should consider the long-term effects.", Category="Academic Writing" },
        new() { Word="essential", Meaning="необходимый, крайне важный", Example="Clear communication is essential in the workplace.", Category="General Academic" },
        new() { Word="sustainable", Meaning="устойчивый, экологичный", Example="Cities need more sustainable transport systems.", Category="Environment" },
        new() { Word="significantly", Meaning="значительно, существенно", Example="The results improved significantly after regular practice.", Category="Academic Writing" },
        new() { Word="however", Meaning="однако, тем не менее", Example="The plan is expensive; however, it may be effective.", Category="Academic Writing" },
        new() { Word="therefore", Meaning="следовательно, поэтому", Example="The sample was small; therefore, the results are limited.", Category="Academic Writing" },
        new() { Word="whereas", Meaning="тогда как, в то время как", Example="Some prefer city life, whereas others choose the countryside.", Category="Academic Writing" },
        new() { Word="despite", Meaning="несмотря на", Example="Despite the rain, the event continued.", Category="Academic Writing" },
        new() { Word="tend to", Meaning="иметь тенденцию, обычно", Example="People tend to learn faster with regular feedback.", Category="Academic Writing" },
        new() { Word="take into account", Meaning="принимать во внимание", Example="We should take costs into account before deciding.", Category="Academic Writing" },
        new() { Word="play a role", Meaning="играть роль", Example="Education plays a key role in social development.", Category="Academic Writing" },
        new() { Word="in terms of", Meaning="с точки зрения, в плане", Example="The city has improved in terms of safety.", Category="Academic Writing" },
        new() { Word="on the other hand", Meaning="с другой стороны", Example="Online learning is flexible; on the other hand, it requires discipline.", Category="Academic Writing" },
        new() { Word="as a result", Meaning="в результате", Example="The road was closed; as a result, traffic increased.", Category="Academic Writing" },
        new() { Word="a wide range of", Meaning="широкий спектр", Example="The library offers a wide range of materials.", Category="Academic Writing" },
        new() { Word="to some extent", Meaning="в некоторой степени", Example="I agree with this statement to some extent.", Category="Academic Writing" },
    ];
}
