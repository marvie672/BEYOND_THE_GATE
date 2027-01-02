namespace BeyondTheGate;

/// <summary>One vocabulary item. New fields are optional so prototype profiles migrate automatically.</summary>
public sealed class WordCard
{
    public string Word { get; set; } = "";
    public string Meaning { get; set; } = "";
    public string Example { get; set; } = "";
    public string Category { get; set; } = "Unsorted";
    public string Level { get; set; } = "B1";
    public List<string> Synonyms { get; set; } = [];
    public List<string> Collocations { get; set; } = [];
    public List<string> AcceptedAnswers { get; set; } = [];
    public int CorrectReviews { get; set; }
    public int IncorrectReviews { get; set; }
    public DateTime? LastReviewed { get; set; }
    public DateTime? NextReviewAt { get; set; }
    public int ReviewIntervalDays { get; set; }
}

public sealed class WordProgressData
{
    public int CorrectReviews { get; set; }
    public int IncorrectReviews { get; set; }
    public DateTime? LastReviewed { get; set; }
    public DateTime? NextReviewAt { get; set; }
    public int ReviewIntervalDays { get; set; }
}

public sealed class SkillProgressData
{
    public int Attempts { get; set; }
    public int CorrectAnswers { get; set; }
    public int QuestionsAnswered { get; set; }
    public int BestScore { get; set; }
    public int TotalScore { get; set; }
    public DateTime? LastPractisedAt { get; set; }
}

public sealed class IeltsAttempt
{
    public string Skill { get; set; } = "";
    public string Module { get; set; } = "";
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
    public int CorrectAnswers { get; set; }
    public int TotalQuestions { get; set; }
    public int DurationSeconds { get; set; }
    public List<string> ErrorTags { get; set; } = [];
}

public sealed class ProgressData
{
    public int SchemaVersion { get; set; } = 2;
    public int Xp { get; set; }
    public int Tiles { get; set; }
    public int GrammarTopics { get; set; }
    // Legacy and user-created entries stay in the profile. Curated vocabulary packs are shipped separately.
    public List<WordCard> Words { get; set; } = [];
    public Dictionary<string, WordProgressData> WordProgress { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> CompletedGrammar { get; set; } = [];
    public HashSet<int> ClaimedMilestones { get; set; } = [];
    public HashSet<string> DiscoveredCountries { get; set; } = [];
    public Dictionary<string, SkillProgressData> SkillProgress { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<IeltsAttempt> IeltsAttempts { get; set; } = [];
    public Dictionary<string, string> IeltsDrafts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
