using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;

namespace BeyondTheGate;

public sealed class GrammarQuizView : UserControl
{
    private sealed record Question(string Prompt, string[] Options, int Correct, string Explanation);
    private readonly Question[] _questions;
    private readonly TextBlock _progress = new();
    private readonly TextBlock _prompt = new();
    private readonly TextBlock _feedback = new();
    private readonly StackPanel _answers = new();
    private int _index;
    private int _score;
    private bool _answered;

    public bool Passed { get; private set; }
    public event Action<bool>? Completed;

    public GrammarQuizView(string topicId, string title)
    {
        Background = new SolidColorBrush(Color.FromRgb(8, 13, 20));
        Foreground = Brushes.White;
        _questions = BuildQuestions(topicId);
        var root = new StackPanel { Margin = new Thickness(30) };
        root.Children.Add(new TextBlock { Text = "GRAMMAR PATH  /  KNOWLEDGE CHECK", Foreground = new SolidColorBrush(Color.FromRgb(128,183,255)), FontSize = 11, FontWeight = FontWeights.Bold });
        root.Children.Add(new TextBlock { Text = title, FontSize = 27, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0,12,0,8) });
        _progress.FontSize = 12; _progress.Foreground = new SolidColorBrush(Color.FromRgb(137,157,181)); _progress.Margin = new Thickness(0,0,0,25); root.Children.Add(_progress);
        _prompt.FontSize = 19; _prompt.TextWrapping = TextWrapping.Wrap; _prompt.Margin = new Thickness(0,0,0,22); root.Children.Add(_prompt);
        root.Children.Add(_answers);
        _feedback.TextWrapping = TextWrapping.Wrap; _feedback.Margin = new Thickness(0,18,0,12); _feedback.Foreground = new SolidColorBrush(Color.FromRgb(160,198,235)); root.Children.Add(_feedback);
        Content = root;
        ShowQuestion();
    }

    private void ShowQuestion()
    {
        _answered = false; _feedback.Text = "";
        var q = _questions[_index];
        _progress.Text = $"QUESTION {_index + 1} OF {_questions.Length}   ·   SCORE {_score}";
        _prompt.Text = q.Prompt;
        _answers.Children.Clear();
        for (int i = 0; i < q.Options.Length; i++)
        {
            int choice = i;
            var button = new Button { Content = q.Options[i], Tag = i, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(16,13,16,13), Margin = new Thickness(0,0,0,9), Background = new SolidColorBrush(Color.FromRgb(22,39,57)), Foreground = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(53,76,103)), BorderThickness = new Thickness(1), FontSize = 14, Template = BuildAnswerTemplate() };
            button.Click += (_, _) => Answer(choice);
            _answers.Children.Add(button);
        }
    }

    private static ControlTemplate BuildAnswerTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetBinding(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetBinding(ContentPresenter.ContentProperty, new System.Windows.Data.Binding("Content") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        content.SetBinding(ContentPresenter.ContentTemplateProperty, new System.Windows.Data.Binding("ContentTemplate") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        content.SetBinding(ContentPresenter.RecognizesAccessKeyProperty, new System.Windows.Data.Binding("RecognizesAccessKey") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        content.SetValue(ContentPresenter.MarginProperty, new Thickness(16, 13, 16, 13));
        content.SetBinding(System.Windows.Documents.TextElement.ForegroundProperty, new System.Windows.Data.Binding("Foreground") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.AppendChild(content);
        return new ControlTemplate(typeof(Button)) { VisualTree = border };
    }

    private void Answer(int choice)
    {
        if (_answered) return;
        _answered = true;
        var q = _questions[_index];
        bool correct = choice == q.Correct;
        if (correct) _score++;
        _feedback.Text = (correct ? "Correct. " : "Not quite. ") + q.Explanation;
        foreach (Button b in _answers.Children) b.IsEnabled = false;
        var next = new Button { Content = _index == _questions.Length - 1 ? "Finish assessment" : "Next question  →", Padding = new Thickness(16,12,16,12), Background = new SolidColorBrush(Color.FromRgb(55,125,205)), Foreground = Brushes.White, BorderThickness = new Thickness(0), Margin = new Thickness(0,8,0,0) };
        next.Click += (_, _) =>
        {
            if (_index < _questions.Length - 1) { _index++; ShowQuestion(); return; }
            Passed = _score >= 2;
            _feedback.Text = $"Result: {_score}/{_questions.Length}. " +
                (Passed ? "Assessment passed. Your progress will be saved." : "Review the topic and try again.");
            Completed?.Invoke(Passed);
        };
        _answers.Children.Add(next);
    }

    private static readonly string[] TopicIds =
    [
        "present-simple", "past-simple", "articles", "subject-verb",
        "present-perfect", "passive", "future-simple", "relative-clauses",
        "complex-sentences", "inversion", "singular-plural", "collocations"
    ];

    private static readonly IReadOnlyList<string> ReadOnlyTopicIds = Array.AsReadOnly(TopicIds);
    public static IReadOnlyList<string> SupportedTopicIds => ReadOnlyTopicIds;

    public static int GetQuestionCount(string topicId) => BuildQuestions(topicId).Length;

    private static Question[] BuildQuestions(string id) => id switch
    {
        "present-simple" => [
            new("She ___ to school every weekday.", ["go", "goes", "is go"], 1, "With he, she or it, Present Simple normally takes -s or -es."),
            new("Which sentence describes a general fact?", ["Water boils at 100°C at sea level.", "Water is boiling yesterday.", "Water boil now."], 0, "Present Simple is used for general truths."),
            new("They ___ not work on Sundays.", ["does", "do", "are"], 1, "Use do with I, you, we and they.")
        ],
        "past-simple" => [
            new("We ___ the museum last Saturday.", ["visit", "visited", "have visit"], 1, "A finished action at a definite past time uses Past Simple."),
            new("Choose the correct negative form.", ["I didn't went.", "I don't went.", "I didn't go."], 2, "After didn't, use the base form of the verb."),
            new("What is the past form of 'buy'?", ["buyed", "bought", "buy"], 1, "'Buy' is an irregular verb: bought.")
        ],
        "articles" => [
            new("I saw ___ interesting documentary yesterday.", ["a", "an", "the"], 1, "Use an before a vowel sound."),
            new("___ sun is a star.", ["A", "An", "The"], 2, "The is used for unique things in this context."),
            new("She wants to become ___ engineer.", ["a", "an", "the"], 1, "Engineer begins with a vowel sound.")
        ],
        "subject-verb" => [
            new("The list of items ___ on the desk.", ["are", "is", "were"], 1, "The subject is 'list', which is singular."),
            new("Neither of the answers ___ correct.", ["are", "is", "be"], 1, "Neither is normally treated as singular in formal English."),
            new("The students ___ ready.", ["is", "was", "are"], 2, "Students is plural, so use are.")
        ],
        "present-perfect" => [
            new("I ___ lived here for five years.", ["have", "has", "did"], 0, "Use have with I, you, we and they."),
            new("She has ___ finished her homework.", ["yet", "already", "ever"], 1, "Already is natural in affirmative sentences."),
            new("Which time expression commonly goes with Present Perfect?", ["yesterday", "last year", "since 2020"], 2, "Since introduces the starting point of a period continuing to now.")
        ],
        "passive" => [
            new("The emails ___ every morning.", ["send", "are sent", "are sending"], 1, "Present Simple passive uses am/is/are + past participle."),
            new("The bridge was ___ in 1998.", ["build", "building", "built"], 2, "Was is followed by the past participle in the passive."),
            new("Choose the passive sentence.", ["Someone cleaned the room.", "The room was cleaned.", "Someone is cleaning the room."], 1, "The subject receives the action: was + cleaned.")
        ],
        "future-simple" => [
            new("I think it ___ later, so take an umbrella.", ["rains", "will rain", "rained"], 1, "Use will + base verb for a prediction or decision about the future."),
            new("We ___ our teacher after school tomorrow.", ["are meeting", "met", "have meet"], 0, "Present Continuous can describe a fixed personal arrangement in the near future."),
            new("I'll send you a message when I ___ home.", ["will get", "got", "get"], 2, "After when in a future time clause, use Present Simple rather than will.")
        ],
        "relative-clauses" => [
            new("The woman ___ lives next door is a doctor.", ["which", "who", "where"], 1, "Use who for people in defining relative clauses."),
            new("This is the book ___ I mentioned yesterday.", ["where", "who", "that"], 2, "That can refer to a thing in a defining relative clause."),
            new("The town ___ I grew up has changed a lot.", ["where", "which", "who"], 0, "Use where to introduce a relative clause about a place.")
        ],
        "complex-sentences" => [
            new("___ it was raining, they continued the match.", ["Although", "Because of", "Despite"], 0, "Although introduces a subordinate clause with a subject and verb to show contrast."),
            new("I stayed at home ___ I was feeling unwell.", ["although", "because", "however"], 1, "Because introduces the reason for an action."),
            new("If people use public transport more often, traffic ___ lighter.", ["would be", "will be", "was"], 1, "The first conditional uses if + Present Simple, followed by will + base verb.")
        ],
        "inversion" => [
            new("Rarely ___ such a useful explanation.", ["I have heard", "have I heard", "I heard"], 1, "Negative adverbials such as rarely at the beginning of a sentence require subject–auxiliary inversion."),
            new("Not only ___ the course, but she also received a scholarship.", ["she completed", "did she complete", "she did complete"], 1, "After not only at the beginning, invert the auxiliary and subject."),
            new("Under no circumstances ___ personal details with strangers.", ["you should share", "should you share", "you share"], 1, "Under no circumstances triggers inversion: modal verb before the subject.")
        ],
        "singular-plural" => [
            new("A number of students ___ interested in the exchange programme.", ["is", "are", "be"], 1, "A number of + plural noun normally takes a plural verb: are."),
            new("The information ___ available on the university website.", ["is", "are", "be"], 0, "Information is an uncountable noun and takes a singular verb."),
            new("There are ___ reasons to improve public transport.", ["much", "many", "a little"], 1, "Use many with plural countable nouns such as reasons.")
        ],
        "collocations" => [
            new("Which phrase is the natural collocation?", ["do a decision", "make a decision", "build a decision"], 1, "Make a decision is the standard verb–noun collocation."),
            new("We should ___ attention to the main trend in the graph.", ["make", "do", "pay"], 2, "Pay attention is the natural collocation."),
            new("The study provides ___ evidence of a link between sleep and concentration.", ["strong", "tall", "deep"], 0, "Strong evidence is a common adjective–noun collocation.")
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Unsupported grammar topic.")
    };
}
