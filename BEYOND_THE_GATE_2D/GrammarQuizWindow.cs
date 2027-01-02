using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;

namespace BeyondTheGate;

public sealed record GrammarExample(string English, string Russian);

public sealed record GrammarLessonContent(
    string Rule,
    string Form,
    IReadOnlyList<string> Uses,
    IReadOnlyList<GrammarExample> Examples,
    string CommonMistake,
    string IeltsTip);

public sealed class GrammarQuizView : UserControl
{
    private sealed record Question(string Prompt, string[] Options, int Correct, string Explanation);

    private readonly Question[] _questions;
    private readonly GrammarLessonContent _lesson;
    private readonly string _title;
    private readonly StackPanel _root = new() { Margin = new Thickness(30) };
    private readonly TextBlock _progress = new();
    private readonly TextBlock _prompt = new();
    private readonly TextBlock _feedback = new();
    private readonly StackPanel _answers = new();
    private int _index;
    private int _score;
    private bool _answered;
    private bool _practiceStarted;

    public bool Passed { get; private set; }
    public event Action<bool>? Completed;

    public GrammarQuizView(string topicId, string title)
    {
        Background = Brush("#080D14");
        Foreground = Brushes.White;
        _title = title;
        _lesson = GetLesson(topicId);
        _questions = BuildQuestions(topicId);
        Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _root
        };
        ShowLesson();
    }

    private void ShowLesson()
    {
        _root.Children.Clear();
        _root.Children.Add(Eyebrow("GRAMMAR PATH  /  LESSON"));
        _root.Children.Add(new TextBlock
        {
            Text = _title,
            FontFamily = new FontFamily("Georgia"),
            FontSize = 31,
            FontWeight = FontWeights.Bold,
            Foreground = Brush("#F3F0E8"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 10, 0, 7)
        });
        _root.Children.Add(new TextBlock
        {
            Text = "Understand the rule first. Study the examples, then check what you have learned.",
            Foreground = Brush("#AAB9CB"),
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 20)
        });

        _root.Children.Add(InfoCard("THE RULE", _lesson.Rule, "#263F60"));
        _root.Children.Add(InfoCard("FORM", _lesson.Form, "#1E4A4A"));
        
        var usesPanel = new StackPanel();
        usesPanel.Children.Add(Eyebrow("WHEN TO USE IT"));
        foreach (var use in _lesson.Uses)
            usesPanel.Children.Add(Bullet(use));
        _root.Children.Add(CardPanel(usesPanel));

        var examplesPanel = new StackPanel();
        examplesPanel.Children.Add(Eyebrow("EXAMPLES"));
        foreach (var example in _lesson.Examples)
        {
            var item = new StackPanel { Margin = new Thickness(0, 8, 0, 8) };
            item.Children.Add(new TextBlock
            {
                Text = example.English,
                Foreground = Brush("#F0F4FA"),
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap
            });
            item.Children.Add(new TextBlock
            {
                Text = example.Russian,
                Foreground = Brush("#9FB2C8"),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            });
            examplesPanel.Children.Add(item);
        }
        _root.Children.Add(CardPanel(examplesPanel));

        _root.Children.Add(InfoCard("COMMON MISTAKE", _lesson.CommonMistake, "#59442B"));
        _root.Children.Add(InfoCard("IELTS TIP", _lesson.IeltsTip, "#263F60"));

        var start = ActionButton(
            _practiceStarted ? "Continue practice  →" : "Start 3-question practice  →",
            "#426BFF");
        start.Margin = new Thickness(0, 7, 0, 22);
        start.Click += (_, _) =>
        {
            _practiceStarted = true;
            ShowQuestion();
        };
        _root.Children.Add(start);
    }

    private void ShowQuestion()
    {
        _answered = false;
        _root.Children.Clear();
        _root.Children.Add(Eyebrow("GRAMMAR PATH  /  KNOWLEDGE CHECK"));
        _root.Children.Add(new TextBlock
        {
            Text = _title,
            FontFamily = new FontFamily("Georgia"),
            FontSize = 27,
            FontWeight = FontWeights.Bold,
            Foreground = Brush("#F3F0E8"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 10, 0, 8)
        });

        var topRow = new DockPanel { Margin = new Thickness(0, 0, 0, 21) };
        _progress.FontSize = 12;
        _progress.Foreground = Brush("#91A5BE");
        DockPanel.SetDock(_progress, Dock.Left);
        topRow.Children.Add(_progress);
        var review = ActionButton("Review rule", "#243B55");
        review.Padding = new Thickness(11, 6, 11, 6);
        review.Margin = new Thickness(0);
        review.Click += (_, _) => ShowLesson();
        DockPanel.SetDock(review, Dock.Right);
        topRow.Children.Add(review);
        _root.Children.Add(topRow);

        var q = _questions[_index];
        _progress.Text = $"QUESTION {_index + 1} OF {_questions.Length}   ·   SCORE {_score}";
        _prompt.FontSize = 19;
        _prompt.Foreground = Brush("#F0F4FA");
        _prompt.TextWrapping = TextWrapping.Wrap;
        _prompt.Margin = new Thickness(0, 0, 0, 22);
        _prompt.Text = q.Prompt;
        _root.Children.Add(_prompt);

        _answers.Children.Clear();
        for (int i = 0; i < q.Options.Length; i++)
        {
            int choice = i;
            var button = new Button
            {
                Content = q.Options[i],
                Tag = i,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(16, 13, 16, 13),
                Margin = new Thickness(0, 0, 0, 9),
                Background = Brush("#162739"),
                Foreground = Brushes.White,
                BorderBrush = Brush("#354C66"),
                BorderThickness = new Thickness(1),
                FontSize = 14,
                Template = BuildAnswerTemplate()
            };
            button.Click += (_, _) => Answer(choice);
            _answers.Children.Add(button);
        }
        _root.Children.Add(_answers);

        _feedback.TextWrapping = TextWrapping.Wrap;
        _feedback.Margin = new Thickness(0, 18, 0, 12);
        _feedback.Foreground = Brush("#AFC8E3");
        _root.Children.Add(_feedback);
    }

    private static Border InfoCard(string heading, string text, string accent)
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = heading,
            Foreground = Brush("#91A8FF"),
            FontSize = 10,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 9)
        });
        stack.Children.Add(new TextBlock
        {
            Text = text,
            Foreground = Brush("#E2EAF5"),
            FontSize = 14,
            LineHeight = 22,
            TextWrapping = TextWrapping.Wrap
        });
        return new Border
        {
            Background = Brush("#17273A"),
            BorderBrush = Brush(accent),
            BorderThickness = new Thickness(1, 1, 1, 1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(17),
            Margin = new Thickness(0, 0, 0, 12),
            Child = stack
        };
    }

    private static Border CardPanel(UIElement content)
    {
        return new Border
        {
            Background = Brush("#121F30"),
            BorderBrush = Brush("#2B405A"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(17),
            Margin = new Thickness(0, 0, 0, 12),
            Child = content
        };
    }

    private static UIElement Bullet(string text)
    {
        var row = new DockPanel { Margin = new Thickness(0, 4, 0, 5) };
        var marker = new TextBlock
        {
            Text = "•",
            Foreground = Brush("#84C4FF"),
            FontSize = 16,
            Margin = new Thickness(0, 0, 10, 0)
        };
        DockPanel.SetDock(marker, Dock.Left);
        row.Children.Add(marker);
        row.Children.Add(new TextBlock
        {
            Text = text,
            Foreground = Brush("#D8E4F2"),
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap
        });
        return row;
    }

    private static TextBlock Eyebrow(string text) => new()
    {
        Text = text,
        Foreground = Brush("#91A8FF"),
        FontSize = 10,
        FontWeight = FontWeights.Bold
    };

    private static Button ActionButton(string text, string color) => new()
    {
        Content = text,
        Background = Brush(color),
        Foreground = Brushes.White,
        Padding = new Thickness(16, 11, 16, 11),
        Margin = new Thickness(0, 0, 9, 0),
        BorderThickness = new Thickness(0),
        FontWeight = FontWeights.SemiBold,
        HorizontalAlignment = HorizontalAlignment.Stretch
    };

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
        var next = ActionButton(_index == _questions.Length - 1 ? "Finish assessment" : "Next question  →", "#377DCB");
        next.Click += (_, _) =>
        {
            if (_index < _questions.Length - 1)
            {
                _index++;
                ShowQuestion();
                return;
            }

            Passed = _score >= 2;
            _feedback.Text = $"Result: {_score}/{_questions.Length}. " +
                (Passed ? "Assessment passed. Your progress will be saved." : "Review the lesson and try again.");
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

    public static GrammarLessonContent GetLesson(string topicId) => topicId switch
    {
        "present-simple" => new(
            "Use the Present Simple for habits, repeated actions, permanent situations and general facts. It is also used for timetables and scheduled events.",
            "Positive: subject + base verb (add -s/-es with he, she or it).\nNegative: do/does + not + base verb.\nQuestion: Do/Does + subject + base verb?",
            ["Habits and routines: actions that happen regularly.", "General facts and states: information that is usually true.", "Timetables: fixed schedules such as trains or lessons."],
            [new("Public transport reduces traffic congestion.", "Общественный транспорт уменьшает дорожные пробки."), new("She studies English every evening.", "Она изучает английский каждый вечер."), new("The library opens at nine.", "Библиотека открывается в девять.")],
            "Do not forget -s/-es with he, she and it: She work is incorrect; She works is correct. After does not, use the base verb: She doesn't works is incorrect.",
            "Use the Present Simple for general statements in IELTS Writing Task 2 and for describing facts that are still true."),
        "past-simple" => new(
            "Use the Past Simple for actions and situations that began and finished in the past. The time may be stated directly or understood from the context.",
            "Positive: subject + past form of the verb.\nNegative: subject + did not + base verb.\nQuestion: Did + subject + base verb?",
            ["A completed action at a finished time: yesterday, in 2010, last week.", "A sequence of events in a story or historical description.", "Past habits or states that are no longer true."],
            [new("The government introduced the policy in 2018.", "Правительство ввело эту политику в 2018 году."), new("We visited the science museum last Saturday.", "Мы посетили музей науки в прошлую субботу."), new("The number of visitors fell after 2020.", "Количество посетителей снизилось после 2020 года.")],
            "After did or didn't, use the base verb: Did you see it? / I didn't see it. Do not write did you saw or didn't went.",
            "Use the Past Simple when reporting completed research, historical events or figures from a finished period."),
        "articles" => new(
            "Articles show whether a noun is general or specific. Use a/an with a singular countable noun when mentioning it for the first time; use the when the reader knows which one you mean.",
            "a + consonant sound: a university.\nan + vowel sound: an hour.\nthe + a specific or unique noun.\nNo article: plural or uncountable nouns used generally.",
            ["First mention of one non-specific countable thing: a solution.", "A specific thing already mentioned or clear from context: the solution.", "General plural and uncountable ideas: education, cars, information."],
            [new("A student needs a quiet place to study.", "Студенту нужно тихое место для учёбы."), new("The place should have reliable internet access.", "В этом месте должен быть надёжный доступ к интернету."), new("Education can reduce inequality.", "Образование может уменьшить неравенство.")],
            "A/an cannot be used with an uncountable noun in its general meaning: an information is incorrect. Use some information or a piece of information.",
            "Articles matter in every IELTS Writing task. Check singular countable nouns, especially in introductions and topic sentences."),
        "subject-verb" => new(
            "The verb must agree with the grammatical subject, not simply with the nearest noun. A singular subject normally takes a singular verb; a plural subject takes a plural verb.",
            "Present Simple: he/she/it + verb-s; I/you/we/they + base verb.\nBe: I am; he/she/it is; you/we/they are.\nWith a long subject, identify the main noun before choosing the verb.",
            ["A singular person, object or idea: The result is clear.", "Plural subjects: The results are clear.", "Words such as each, everyone and neither are normally singular."],
            [new("The quality of public services is important.", "Качество государственных услуг важно."), new("Several factors influence the final result.", "На итоговый результат влияют несколько факторов."), new("Each participant receives a questionnaire.", "Каждый участник получает анкету.")],
            "Do not let a noun inside an of-phrase control the verb: The list of problems is correct, not The list of problems are.",
            "Long subjects are common in academic writing. Find the head noun before deciding whether the verb is singular or plural."),
        "present-perfect" => new(
            "Use the Present Perfect to connect a past action or experience with the present. The exact finished time is not the focus; the result, experience or period continuing to now is important.",
            "Positive: have/has + past participle.\nNegative: have/has not + past participle.\nQuestion: Have/Has + subject + past participle?\nFor = duration; since = starting point.",
            ["Life experience without a finished time: I have visited Rome.", "A recent action with a present result: She has lost her key.", "A situation that began in the past and continues: They have lived here for five years."],
            [new("Researchers have identified several causes.", "Исследователи выявили несколько причин."), new("The city has changed considerably since 2000.", "Город значительно изменился с 2000 года."), new("I have studied English for three years.", "Я изучаю английский три года.")],
            "Do not normally use the Present Perfect with a finished past time such as yesterday or in 2019. Use the Past Simple: I visited Rome in 2019.",
            "Use it to discuss changes up to the present, recent developments and personal experience. Be precise with since and for."),
        "passive" => new(
            "Use the passive when the action, process or result is more important than the person doing it. The object of an active sentence becomes the subject of the passive sentence.",
            "Passive = a form of be + past participle.\nPresent Simple: is/are produced.\nPast Simple: was/were produced.\nPresent Perfect: has/have been produced.\nModal: can be produced.",
            ["The agent is unknown or unimportant.", "A process or procedure is being described.", "The focus is on a result, product or affected object."],
            [new("The samples were collected in three regions.", "Образцы были собраны в трёх регионах."), new("The new rules are reviewed every year.", "Новые правила пересматриваются каждый год."), new("More funding should be provided to schools.", "Школам следует выделять больше финансирования.")],
            "Do not omit the form of be: The report published yesterday is active but has a different meaning from The report was published yesterday.",
            "The passive is especially useful for IELTS Academic Writing Task 1 processes and for formal descriptions of systems."),
        "future-simple" => new(
            "English uses several forms for future meaning. Choose a form according to whether you are predicting, describing an intention, talking about an arrangement or referring to a timetable.",
            "will + base verb: prediction, instant decision or offer.\nbe going to + base verb: intention or prediction based on evidence.\nPresent Continuous: arranged future event.\nPresent Simple: timetable or future time clause.",
            ["Prediction or opinion: I think prices will rise.", "Prior intention or visible evidence: They are going to expand the service.", "Personal arrangement: We are meeting the tutor tomorrow.", "After when, if, before and as soon as in a future time clause, use Present Simple."],
            [new("The demand for electricity will increase.", "Спрос на электроэнергию вырастет."), new("The government is going to introduce a new scheme.", "Правительство собирается ввести новую программу."), new("I will call you when I arrive.", "Я позвоню тебе, когда приеду.")],
            "Do not put will in the if-clause or time clause in a standard first conditional: If it rains, we will stay home; not If it will rain.",
            "For IELTS essays, use future forms carefully when discussing predictions, proposed solutions and likely consequences."),
        "relative-clauses" => new(
            "A relative clause gives more information about a noun. Defining clauses identify which person or thing we mean; non-defining clauses add extra information and are separated by commas.",
            "who = people.\nwhich = things or animals.\nthat = people or things in defining clauses.\nwhere = places.\nwhose = possession.\nUse commas around non-defining clauses; do not use that in them.",
            ["Identify a person or thing: The student who won the prize...", "Add information about an object: The method, which was developed recently,...", "Describe a place: The town where I grew up..."],
            [new("People who use public transport can save money.", "Люди, которые пользуются общественным транспортом, могут экономить деньги."), new("The report, which was published in May, examined air quality.", "В отчёте, опубликованном в мае, изучалось качество воздуха."), new("This is the school where my mother studied.", "Это школа, в которой училась моя мама.")],
            "Do not use a comma in a defining clause if the information is necessary to identify the noun. Also, do not use that in a non-defining clause.",
            "Relative clauses help combine ideas and add precision without repeating the same nouns in IELTS essays."),
        "complex-sentences" => new(
            "A complex sentence contains one independent clause and at least one subordinate clause. Subordinating conjunctions show relationships such as reason, contrast, time and condition.",
            "Reason: because + subject + verb.\nContrast: although/while + subject + verb.\nConcession with a noun: despite + noun or -ing form.\nCondition: if + present, will + base verb.",
            ["Give a reason: People cycle because it is inexpensive.", "Show contrast: Although the plan is costly, it may be effective.", "Describe a condition: If investment increases, services will improve."],
            [new("Although public transport is convenient, some people prefer to drive.", "Хотя общественный транспорт удобен, некоторые предпочитают водить машину."), new("The project was delayed because funding was limited.", "Проект задержали, потому что финансирование было ограничено."), new("If cities build more cycle lanes, fewer people may drive.", "Если города построят больше велодорожек, меньше людей могут ездить на машине.")],
            "Do not combine although and but in the same clause: Although it was expensive, we bought it. Or: It was expensive, but we bought it.",
            "Use a mixture of simple and complex sentences in IELTS Writing. Accuracy is more important than making every sentence long."),
        "inversion" => new(
            "Inversion changes the usual subject–auxiliary order. It is used after certain negative or restrictive expressions placed at the beginning of a formal sentence.",
            "Negative expression + auxiliary/modal + subject + main verb.\nNever have I seen...\nRarely do people consider...\nNot only did the policy reduce costs, but it also improved access.",
            ["Add formal emphasis with rarely, never and seldom.", "Emphasise a restriction with under no circumstances or at no time.", "Use not only...but also when the first part begins the sentence."],
            [new("Rarely do people consider the long-term effects.", "Люди редко задумываются о долгосрочных последствиях."), new("Not only did the policy save money, but it also improved access.", "Политика не только сэкономила деньги, но и улучшила доступ."), new("Under no circumstances should personal data be shared.", "Ни при каких обстоятельствах нельзя передавать личные данные.")],
            "Do not use normal word order after a fronted negative expression: Rarely people consider is incorrect. Use Rarely do people consider.",
            "Inversion is an advanced structure. Use it sparingly and only when it sounds natural; clarity matters more than complexity."),
        "singular-plural" => new(
            "Countable nouns can be singular or plural. Uncountable nouns normally have no plural form and use a singular verb. Determiners such as many, much, few and little depend on the noun type.",
            "Countable plural: many/few + plural noun.\nUncountable: much/little + uncountable noun.\nA number of + plural noun + plural verb.\nInformation, advice, equipment and research are normally uncountable.",
            ["Countable things can be counted individually: a reason, three reasons.", "Uncountable ideas or materials are treated as a mass: information, advice, furniture.", "Use a few/a little for a small positive amount; few/little often suggests not enough."],
            [new("There are many reasons to improve the system.", "Есть много причин улучшить систему."), new("The information is available online.", "Информация доступна в интернете."), new("A number of students are studying abroad.", "Ряд студентов учится за границей.")],
            "Do not add -s to uncountable nouns in their usual meaning: advices and informations are incorrect. Say some advice or pieces of information.",
            "Check countability carefully in IELTS Writing, especially with common academic nouns such as research, evidence, information and equipment."),
        "collocations" => new(
            "A collocation is a group of words that commonly occur together. Natural collocations make English sound accurate and fluent; the choice of verb, adjective or preposition is often fixed.",
            "Verb + noun: make a decision, conduct research.\nAdjective + noun: strong evidence, significant impact.\nVerb + preposition: depend on, contribute to.\nLearn useful phrases as complete units.",
            ["Choose a natural verb for a noun: make a mistake, take action, pay attention.", "Choose precise adjectives: strong evidence, heavy traffic, major challenge.", "Learn common prepositions as part of the phrase: responsible for, interested in."],
            [new("Governments should take effective action to reduce pollution.", "Правительствам следует принять эффективные меры для снижения загрязнения."), new("The study provides strong evidence of a link.", "Исследование предоставляет убедительные доказательства связи."), new("Education can have a significant impact on employment.", "Образование может существенно повлиять на занятость.")],
            "Avoid translating word for word from Russian: do a decision is incorrect; make a decision is the natural collocation.",
            "Collocations improve Lexical Resource in IELTS. Prefer accurate, topic-specific combinations over rare words used unnaturally."),
        _ => throw new ArgumentOutOfRangeException(nameof(topicId), topicId, "Unsupported grammar topic.")
    };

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

    private static SolidColorBrush Brush(string hex) =>
        new((Color)ColorConverter.ConvertFromString(hex));
}