namespace BeyondTheGate;
public sealed class WordCard
{
    public string Word { get; set; } = "";
    public string Meaning { get; set; } = "";
    public string Example { get; set; } = "";
    public int CorrectReviews { get; set; }
    public DateTime? LastReviewed { get; set; }
    public DateTime? NextReviewAt { get; set; }
    public int ReviewIntervalDays { get; set; }
}
public sealed class ProgressData
{
    public int Xp { get; set; }
    public int Tiles { get; set; }
    public int GrammarTopics { get; set; }
    public List<WordCard> Words { get; set; } = [];
    public HashSet<string> CompletedGrammar { get; set; } = [];
    public HashSet<int> ClaimedMilestones { get; set; } = [];
}