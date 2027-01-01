using System.IO;
using System.Text.Json;

namespace BeyondTheGate;
public sealed class ProgressStore
{
    private readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BeyondTheGate", "progress.json");
    public ProgressData Data { get; private set; } = new();
    public void Load()
    {
        try {
            if (File.Exists(_path))
                Data = JsonSerializer.Deserialize<ProgressData>(File.ReadAllText(_path)) ?? new();
        } catch { Data = new(); }
        if (Data.Words.Count == 0) Data.Words.AddRange(SeedWords());
    }
    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(Data, new JsonSerializerOptions { WriteIndented = true }));
    }
    private static IEnumerable<WordCard> SeedWords() => [
        new() { Word="accommodation", Meaning="жильё, размещение", Example="I am looking for affordable accommodation." },
        new() { Word="reliable", Meaning="надёжный", Example="Public transport in the city is reliable." },
        new() { Word="significant", Meaning="значительный, существенный", Example="There has been a significant improvement." },
        new() { Word="environment", Meaning="окружающая среда; обстановка", Example="A quiet environment helps me study." },
        new() { Word="although", Meaning="хотя, несмотря на то что", Example="Although it was raining, we went out." }
    ];
}