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
        var existing = new HashSet<string>(Data.Words.Select(w => w.Word), StringComparer.OrdinalIgnoreCase);
        foreach (var word in SeedWords()) if (existing.Add(word.Word)) Data.Words.Add(word);
    }
    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(Data, new JsonSerializerOptions { WriteIndented = true }));
    }
    private static IEnumerable<WordCard> SeedWords() => [
        new() { Word="consequence", Meaning="последствие", Example="One consequence of traffic congestion is increased pollution." },
        new() { Word="beneficial", Meaning="полезный, благоприятный", Example="Regular reading is beneficial for language development." },
        new() { Word="challenge", Meaning="трудность; вызов", Example="Finding affordable housing is a major challenge." },
        new() { Word="opportunity", Meaning="возможность", Example="Studying abroad can create new opportunities." },
        new() { Word="maintain", Meaning="поддерживать, сохранять", Example="It is important to maintain a healthy balance." },
        new() { Word="increase", Meaning="увеличивать(ся); рост", Example="The number of international students continues to increase." },
        new() { Word="decrease", Meaning="уменьшать(ся); снижение", Example="The use of paper has decreased in recent years." },
        new() { Word="available", Meaning="доступный, имеющийся", Example="Several online resources are available to learners." },
        new() { Word="require", Meaning="требовать", Example="This course requires a good level of English." },
        new() { Word="achieve", Meaning="достигать", Example="Consistent practice helps learners achieve their goals." },
        new() { Word="approach", Meaning="подход, метод", Example="A practical approach can make studying more effective." },
        new() { Word="evidence", Meaning="доказательство, свидетельство", Example="The report provides evidence of climate change." },
        new() { Word="issue", Meaning="проблема, вопрос", Example="Air pollution is a serious issue in large cities." },
        new() { Word="impact", Meaning="влияние, воздействие", Example="Technology has a major impact on communication." },
        new() { Word="prevent", Meaning="предотвращать", Example="Education can help prevent common health problems." },
        new() { Word="develop", Meaning="развивать(ся)", Example="Students need time to develop critical thinking skills." },
        new() { Word="likely", Meaning="вероятный; вероятно", Example="Prices are likely to rise next year." },
        new() { Word="particular", Meaning="конкретный, определённый", Example="This issue is particularly important for young people." },
        new() { Word="consider", Meaning="рассматривать, учитывать", Example="Governments should consider the long-term effects." },
        new() { Word="essential", Meaning="необходимый, крайне важный", Example="Clear communication is essential in the workplace." },
        new() { Word="sustainable", Meaning="устойчивый, экологичный", Example="Cities need more sustainable transport systems." },
        new() { Word="significantly", Meaning="значительно, существенно", Example="The results improved significantly after regular practice." },
        new() { Word="however", Meaning="однако, тем не менее", Example="The plan is expensive; however, it may be effective." },
        new() { Word="therefore", Meaning="следовательно, поэтому", Example="The sample was small; therefore, the results are limited." },
        new() { Word="whereas", Meaning="тогда как, в то время как", Example="Some prefer city life, whereas others choose the countryside." },
        new() { Word="despite", Meaning="несмотря на", Example="Despite the rain, the event continued." },
        new() { Word="tend to", Meaning="иметь тенденцию, обычно", Example="People tend to learn faster with regular feedback." },
        new() { Word="take into account", Meaning="принимать во внимание", Example="We should take costs into account before deciding." },
        new() { Word="play a role", Meaning="играть роль", Example="Education plays a key role in social development." },
        new() { Word="in terms of", Meaning="с точки зрения, в плане", Example="The city has improved in terms of safety." },
        new() { Word="on the other hand", Meaning="с другой стороны", Example="Online learning is flexible; on the other hand, it requires discipline." },
        new() { Word="as a result", Meaning="в результате", Example="The road was closed; as a result, traffic increased." },
        new() { Word="a wide range of", Meaning="широкий спектр", Example="The library offers a wide range of materials." },
        new() { Word="to some extent", Meaning="в некоторой степени", Example="I agree with this statement to some extent." },
    ];
}
