using System.IO;
using System.Speech.Synthesis;
using System.Speech.Recognition;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NAudio.Wave;

namespace BeyondTheGate;

/// <summary>
/// IELTS practice workspace. Reading/Listening answers are checked locally against authored keys;
/// Writing drafts and Speaking notes stay on the user's device. AI feedback is optional.
/// </summary>
public sealed class IeltsPracticeView : UserControl, IDisposable
{
    private sealed record PracticeQuestion(string Prompt, string[] Options, int Correct, string Explanation, string Evidence);
    private sealed record QuestionGroup(PracticeQuestion Question, RadioButton[] Choices);

    private readonly ProgressStore _store;
    private readonly List<QuestionGroup> _readingControls = [];
    private readonly List<QuestionGroup> _listeningControls = [];
    private readonly TextBlock _readingResult = new();
    private readonly StackPanel _readingReview = new();
    private readonly TextBlock _listeningResult = new();
    private readonly StackPanel _listeningReview = new();
    private readonly ComboBox _writingTaskSelector = new();
    private readonly TextBlock _writingPrompt = new();
    private readonly TextBlock _writingInstructions = new();
    private readonly Border _writingDataPanel = new();
    private readonly TextBox _writingText = new();
    private readonly TextBlock _writingWordCount = new();
    private string _activeWritingDraftKey = "WritingTask2";
    private int _writingWordTarget = 250;
    private readonly TextBlock _writingTimerText = new();
    private readonly TextBlock _listeningStatus = new();
    private readonly TextBlock _speakingStatus = new();
    private readonly TextBlock _prepTimerText = new();
    private readonly TextBlock _recordTimerText = new();
    private readonly ComboBox _speakingPartSelector = new();
    private readonly TextBlock _speakingPromptText = new();
    private readonly TextBlock _speakingGuidanceText = new();
    private readonly Button _preparationButton = new();
    private readonly TextBox _speakingNotes = new();
    private readonly TextBox _speakingTranscript = new();
    private readonly ComboBox _voicePicker = new();
    private readonly DispatcherTimer _writingTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _prepTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _recordTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _transcriptAutosaveTimer = new() { Interval = TimeSpan.FromMilliseconds(900) };
    private SpeechSynthesizer? _speech;
    private WaveIn? _waveIn;
    private WaveFileWriter? _waveWriter;
    private readonly MediaPlayer _playback = new();
    private TimeSpan _writingRemaining = TimeSpan.FromMinutes(40);
    private int _prepSeconds = 60;
    private int _recordSeconds = 120;
    private int _speakingRecordLimitSeconds = 120;
    private int _listeningPlays;
    private bool _readingSubmitted;
    private bool _listeningSubmitted;
    private string? _lastRecordingPath;
    private readonly object _recordingGate = new();
    private ManualResetEventSlim? _recordingStoppedSignal;
    private bool _isDisposed;
    private DateTime? _readingStartedAt;
    private DateTime? _listeningStartedAt;

    private const string ReadingPassage = """
    A. Green roofs have moved from specialist architectural projects into ordinary city planning. A green roof is a building roof partly or completely covered with vegetation. Depending on its design, it can absorb rainwater, provide insulation and create habitats for insects. City planners increasingly view these roofs as one practical response to denser urban development, although their benefits depend on local conditions.

    B. A three-year pilot programme compared eight public buildings fitted with green roofs with eight similar buildings that kept their original surfaces. Researchers recorded roof temperatures, indoor conditions on upper floors and rainwater runoff after storms. On hot summer days, the planted roof surfaces were substantially cooler. Indoor temperatures on the highest floors were also modestly lower, although the difference varied between buildings.

    C. The results were less dramatic at neighbourhood level. Sensors did not identify a consistent reduction in the surrounding air temperature, and the researchers warned against treating one building as a solution for an entire district. Runoff also varied: deeper growing layers generally held more water, while long dry periods reduced the effect. Maintenance quality mattered as much as the original design.

    D. The programme recorded more insects on roofs planted with native species than on roofs with decorative plants alone. However, not every building could support the extra weight, and older structures sometimes required expensive engineering work. The report therefore described green roofs as one element of a wider climate strategy, alongside street trees, public parks and careful water management.
    """;

    private const string ListeningScript = "Good morning. This is a message for students joining the campus welcome tour. The tour will take place on Friday, beginning at ten fifteen in the morning. Please meet outside the main library, near the east entrance. The walk usually lasts about forty five minutes. Students who need step-free access should contact Ms Green by Wednesday evening. There is no charge, but everyone must complete the online registration form before attending. Thank you.";

    private static readonly PracticeQuestion[] ReadingQuestions =
    [
        new("According to paragraph B, what did the pilot programme compare?",
            ["Eight buildings with green roofs and eight similar buildings without them.", "Buildings in eight different cities.", "New buildings with buildings more than a century old.", "Green roofs with underground gardens."],
            0, "The study used two groups of eight similar public buildings, with only one group receiving green roofs.",
            "Paragraph B: “eight public buildings fitted with green roofs with eight similar buildings that kept their original surfaces.”"),
        new("The planted roof surfaces were cooler on hot summer days.",
            ["True", "False", "Not Given"],
            0, "The passage directly states that planted roof surfaces were substantially cooler during hot summer days.",
            "Paragraph B: “On hot summer days, the planted roof surfaces were substantially cooler.”"),
        new("The pilot programme proved that green roofs consistently lowered air temperature across the whole city.",
            ["True", "False", "Not Given"],
            1, "The researchers did not find a consistent reduction in surrounding air temperature, so the statement contradicts the passage.",
            "Paragraph C: “Sensors did not identify a consistent reduction in the surrounding air temperature.”"),
        new("Which factor affected how much rainwater a roof could retain?",
            ["The colour of nearby buildings.", "The depth of the growing layer and dry weather.", "The number of people working inside.", "The age of the plants only."],
            1, "The text links runoff performance to the depth of the growing layer and long dry periods.",
            "Paragraph C: “deeper growing layers generally held more water, while long dry periods reduced the effect.”"),
        new("What is the writer's overall conclusion about green roofs?",
            ["They should replace parks and street trees.", "They work equally well on every building.", "They can contribute to a broader climate strategy but are not a complete solution.", "They are useful only for attracting insects."],
            2, "The final paragraph explicitly places green roofs alongside other urban measures rather than presenting them as a complete solution.",
            "Paragraph D: “one element of a wider climate strategy, alongside street trees, public parks and careful water management.”")
    ];

    private static readonly PracticeQuestion[] ListeningQuestions =
    [
        new("On which day will the campus tour take place?", ["Thursday", "Friday", "Saturday", "Sunday"], 1,
            "The speaker says the tour will take place on Friday.", "Audio: “The tour will take place on Friday.”"),
        new("What time does the tour begin?", ["9:45", "10:00", "10:15", "10:45"], 2,
            "The start time is ten fifteen in the morning.", "Audio: “beginning at ten fifteen in the morning.”"),
        new("Where should students meet?", ["Outside the main library", "At the sports centre", "Inside the student café", "At the east car park"], 0,
            "Students are asked to meet outside the main library near the east entrance.", "Audio: “Please meet outside the main library, near the east entrance.”"),
        new("By when should students contact Ms Green about step-free access?", ["Monday morning", "Tuesday afternoon", "Wednesday evening", "Friday morning"], 2,
            "The deadline is Wednesday evening.", "Audio: “contact Ms Green by Wednesday evening.”")
    ];

    public event Action<string>? AiFeedbackRequested;

    public IeltsPracticeView(ProgressStore store)
    {
        _store = store;
        BuildInterface();
        LoadDrafts();
        UpdateWritingWordCount();
        UpdateWritingTimerText();
        _writingTimer.Tick += (_, _) =>
        {
            if (_writingRemaining > TimeSpan.Zero) _writingRemaining -= TimeSpan.FromSeconds(1);
            UpdateWritingTimerText();
            if (_writingRemaining <= TimeSpan.Zero) _writingTimer.Stop();
        };
        _prepTimer.Tick += (_, _) =>
        {
            _prepSeconds--;
            _prepTimerText.Text = $"Preparation time: {_prepSeconds / 60:00}:{_prepSeconds % 60:00}";
            if (_prepSeconds <= 0)
            {
                _prepTimer.Stop();
                _speakingStatus.Text = "Preparation finished. Start your two-minute answer recording.";
            }
        };
        _recordTimer.Tick += (_, _) =>
        {
            _recordSeconds--;
            _recordTimerText.Text = $"Recording limit: {_recordSeconds / 60:00}:{_recordSeconds % 60:00}";
            if (_recordSeconds <= 0) StopRecording();
        };
        _transcriptAutosaveTimer.Tick += (_, _) =>
        {
            _transcriptAutosaveTimer.Stop();
            try { _store.Save(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _speakingStatus.Text = "Could not autosave the speaking transcript: " + ex.Message;
            }
        };
        InitializeSpeech();
    }

    private void BuildInterface()
    {
        var root = new Grid { Background = Brush("#0A111C"), Margin = new Thickness(0, 0, 4, 0) };
        var tabs = new TabControl { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0) };
        tabs.Items.Add(new TabItem { Header = "01  READING", Content = BuildReadingTab(), Foreground = Brush("#EAF2FC"), Background = Brush("#14243A") });
        tabs.Items.Add(new TabItem { Header = "02  LISTENING", Content = BuildListeningTab(), Foreground = Brush("#EAF2FC"), Background = Brush("#14243A") });
        tabs.Items.Add(new TabItem { Header = "03  WRITING", Content = BuildWritingTab(), Foreground = Brush("#EAF2FC"), Background = Brush("#14243A") });
        tabs.Items.Add(new TabItem { Header = "04  SPEAKING", Content = BuildSpeakingTab(), Foreground = Brush("#EAF2FC"), Background = Brush("#14243A") });
        root.Children.Add(tabs);
        Content = root;
    }

    private UIElement BuildReadingTab()
    {
        var layout = new Grid { Margin = new Thickness(5, 14, 5, 5) };
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.05, GridUnitType.Star) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(.95, GridUnitType.Star) });
        var passagePanel = PanelCard();
        var passageStack = new StackPanel();
        passageStack.Children.Add(Eyebrow("ACADEMIC READING · MINI PRACTICE"));
        passageStack.Children.Add(Heading("Green roofs in growing cities", 26));
        passageStack.Children.Add(Body("Original practice passage · 4 paragraphs · 5 questions", 11, "#8FA8C2"));
        passageStack.Children.Add(new Border { Height = 1, Background = Brush("#2B405A"), Margin = new Thickness(0, 14, 0, 14) });
        var passage = new TextBlock { Text = ReadingPassage, TextWrapping = TextWrapping.Wrap, FontSize = 14, LineHeight = 23, Foreground = Brush("#D8E4F2") };
        passageStack.Children.Add(passage);
        passagePanel.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = passageStack, Padding = new Thickness(20) };
        Grid.SetColumn(passagePanel, 0);
        layout.Children.Add(passagePanel);

        var questionPanel = PanelCard();
        var qStack = new StackPanel();
        qStack.Children.Add(Eyebrow("QUESTION SET · 5 ITEMS"));
        qStack.Children.Add(Heading("Check your understanding", 22));
        qStack.Children.Add(Body("Choose one answer for every question, then submit the set to see explanations and exact evidence.", 11, "#8FA8C2"));
        qStack.Children.Add(new Border { Height = 1, Background = Brush("#2B405A"), Margin = new Thickness(0, 12, 0, 12) });
        for (var i = 0; i < ReadingQuestions.Length; i++)
            qStack.Children.Add(BuildQuestion(i, ReadingQuestions[i], _readingControls));
        var readingActions = new WrapPanel { Margin = new Thickness(0, 14, 0, 8) };
        var submit = ActionButton("Submit Reading answers", "#347FC4");
        submit.Click += SubmitReading;
        var retry = ActionButton("Try again", "#253A53");
        retry.Click += (_, _) => ResetQuestionSet(_readingControls, _readingReview, _readingResult, "Reading");
        readingActions.Children.Add(submit);
        readingActions.Children.Add(retry);
        qStack.Children.Add(readingActions);
        _readingResult.Foreground = Brush("#9FD8C1");
        _readingResult.FontSize = 13;
        _readingResult.TextWrapping = TextWrapping.Wrap;
        _readingResult.Margin = new Thickness(0, 8, 0, 8);
        qStack.Children.Add(_readingResult);
        qStack.Children.Add(_readingReview);
        questionPanel.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = qStack, Padding = new Thickness(20) };
        Grid.SetColumn(questionPanel, 1);
        layout.Children.Add(questionPanel);
        return layout;
    }

    private UIElement BuildListeningTab()
    {
        var root = new StackPanel { Margin = new Thickness(14) };
        var hero = PanelCard();
        var heroStack = new StackPanel();
        heroStack.Children.Add(Eyebrow("LISTENING · SYNTHETIC AUDIO PRACTICE"));
        heroStack.Children.Add(Heading("Campus welcome tour", 27));
        heroStack.Children.Add(Body("This exercise uses your Windows English speech voice. It is useful for focused listening practice, but it is not an official IELTS recording.", 12, "#A9BCD1"));
        heroStack.Children.Add(_voicePicker);
        var actions = new WrapPanel { Margin = new Thickness(0, 12, 0, 8) };
        var play = ActionButton("Play audio", "#347FC4");
        play.Click += PlayListeningAudio;
        var submit = ActionButton("Submit answers", "#285E59");
        submit.Click += SubmitListening;
        var retry = ActionButton("Try again", "#253A53");
        retry.Click += (_, _) => ResetListeningSet();
        actions.Children.Add(play);
        actions.Children.Add(submit);
        actions.Children.Add(retry);
        heroStack.Children.Add(actions);
        _listeningStatus.Text = "You can play the audio up to two times. The transcript stays hidden until you submit.";
        _listeningStatus.Foreground = Brush("#A9BCD1");
        _listeningStatus.TextWrapping = TextWrapping.Wrap;
        heroStack.Children.Add(_listeningStatus);
        hero.Child = new Border { Padding = new Thickness(22), Child = heroStack };
        root.Children.Add(hero);

        var questions = PanelCard();
        var qStack = new StackPanel { Margin = new Thickness(22) };
        qStack.Children.Add(Eyebrow("FOUR QUESTIONS"));
        qStack.Children.Add(Heading("Listen for key details", 22));
        for (var i = 0; i < ListeningQuestions.Length; i++)
            qStack.Children.Add(BuildQuestion(i, ListeningQuestions[i], _listeningControls));
        qStack.Children.Add(_listeningResult);
        qStack.Children.Add(_listeningReview);
        questions.Child = qStack;
        root.Children.Add(questions);
        return new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = root };
    }

    private UIElement BuildWritingTab()
    {
        var root = new StackPanel { Margin = new Thickness(14) };
        var task = PanelCard();
        var taskStack = new StackPanel { Margin = new Thickness(22) };
        taskStack.Children.Add(Eyebrow("IELTS ACADEMIC · WRITING"));

        taskStack.Children.Add(Heading("Build a clear, organised response", 27));
        _writingTaskSelector.Items.Add("Task 1 · Academic report");
        _writingTaskSelector.Items.Add("Task 2 · Essay");
        _writingTaskSelector.SelectedIndex = 1;
        _writingTaskSelector.Foreground = Brush("#F0F5FC");
        _writingTaskSelector.Background = Brush("#0B1421");
        _writingTaskSelector.BorderBrush = Brush("#314862");
        _writingTaskSelector.Padding = new Thickness(10, 8, 10, 8);
        _writingTaskSelector.Margin = new Thickness(0, 3, 0, 12);
        taskStack.Children.Add(_writingTaskSelector);

        _writingPrompt.Text = "Some people believe that cities should invest more in public parks and green spaces than in new roads. To what extent do you agree or disagree?";
        _writingPrompt.Foreground = Brush("#E4EDF8");
        _writingPrompt.FontSize = 16;
        _writingPrompt.TextWrapping = TextWrapping.Wrap;
        _writingPrompt.Margin = new Thickness(0, 0, 0, 10);
        taskStack.Children.Add(_writingPrompt);

        _writingInstructions.Text = "Write at least 250 words. Present a clear position, develop relevant ideas and support them with examples.";
        _writingInstructions.Foreground = Brush("#9DB0C6");
        _writingInstructions.FontSize = 11;
        _writingInstructions.TextWrapping = TextWrapping.Wrap;
        _writingInstructions.Margin = new Thickness(0, 0, 0, 10);
        taskStack.Children.Add(_writingInstructions);

        _writingDataPanel.Background = Brush("#14243A");
        _writingDataPanel.BorderBrush = Brush("#314862");
        _writingDataPanel.BorderThickness = new Thickness(1);
        _writingDataPanel.CornerRadius = new CornerRadius(10);
        _writingDataPanel.Padding = new Thickness(12);
        _writingDataPanel.Margin = new Thickness(0, 0, 0, 10);
        _writingDataPanel.Child = BuildTaskOneDataTable();
        _writingDataPanel.Visibility = Visibility.Collapsed;
        taskStack.Children.Add(_writingDataPanel);

        var timerRow = new WrapPanel { Margin = new Thickness(0, 12, 0, 12) };
        _writingTimerText.FontSize = 16;
        _writingTimerText.Foreground = Brush("#A9CEFF");
        _writingTimerText.VerticalAlignment = VerticalAlignment.Center;
        timerRow.Children.Add(_writingTimerText);
        var start = ActionButton("Start / pause timer", "#315E5C");
        start.Margin = new Thickness(14, 0, 8, 0);
        start.Click += (_, _) => { if (_writingTimer.IsEnabled) _writingTimer.Stop(); else _writingTimer.Start(); };
        timerRow.Children.Add(start);
        var reset = ActionButton("Reset", "#253A53");
        reset.Click += (_, _) =>
        {
            _writingTimer.Stop();
            _writingRemaining = TimeSpan.FromMinutes(_writingTaskSelector.SelectedIndex == 0 ? 20 : 40);
            UpdateWritingTimerText();
        };
        timerRow.Children.Add(reset);
        taskStack.Children.Add(timerRow);

        _writingText.AcceptsReturn = true;
        _writingText.TextWrapping = TextWrapping.Wrap;
        _writingText.MinHeight = 320;
        _writingText.FontSize = 14;
        _writingText.Padding = new Thickness(14);
        _writingText.Background = Brush("#0B1421");
        _writingText.Foreground = Brush("#F0F5FC");
        _writingText.BorderBrush = Brush("#314862");
        _writingText.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        _writingText.TextChanged += (_, _) => UpdateWritingWordCount();
        taskStack.Children.Add(_writingText);

        var footer = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        _writingWordCount.Foreground = Brush("#9DB0C6");
        _writingWordCount.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(_writingWordCount, Dock.Left);
        footer.Children.Add(_writingWordCount);
        var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var save = ActionButton("Save draft", "#285E59");
        save.Click += SaveWritingDraft;
        var feedback = ActionButton("Request AI feedback", "#347FC4");
        feedback.Margin = new Thickness(8, 0, 0, 0);
        feedback.Click += (_, _) => RequestWritingFeedback();
        buttons.Children.Add(save);
        buttons.Children.Add(feedback);
        footer.Children.Add(buttons);
        taskStack.Children.Add(footer);
        _writingTaskSelector.SelectionChanged += WritingTaskSelector_Changed;
        task.Child = taskStack;
        root.Children.Add(task);
        root.Children.Add(Body("AI feedback is a learning aid, not an official IELTS score or examiner assessment.", 10, "#8298B2"));
        UpdateWritingWordCount();
        UpdateWritingTimerText();
        return new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = root };
    }

    private UIElement BuildTaskOneDataTable()
    {
        var values = new[,]
        {
            { "COUNTRY", "2005", "2010", "2015", "2020" },
            { "Country A", "35%", "48%", "67%", "86%" },
            { "Country B", "20%", "35%", "59%", "78%" },
            { "Country C", "10%", "22%", "44%", "65%" }
        };
        var grid = new Grid();
        for (var row = 0; row < values.GetLength(0); row++)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        for (var column = 1; column < values.GetLength(1); column++)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        for (var row = 0; row < values.GetLength(0); row++)
        for (var column = 0; column < values.GetLength(1); column++)
        {
            var cell = new Border
            {
                Background = Brush(row == 0 ? "#203B5A" : row % 2 == 0 ? "#14243A" : "#182D46"),
                BorderBrush = Brush("#314862"),
                BorderThickness = new Thickness(.5),
                Padding = new Thickness(9, 8, 9, 8)
            };
            cell.Child = new TextBlock
            {
                Text = values[row, column],
                Foreground = Brush(row == 0 ? "#BBD9FF" : "#E4EDF8"),
                FontWeight = row == 0 || column == 0 ? FontWeights.SemiBold : FontWeights.Normal,
                FontSize = 11,
                HorizontalAlignment = column == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Center
            };
            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, column);
            grid.Children.Add(cell);
        }

        return new StackPanel
        {
            Children =
            {
                Eyebrow("DATA · HOUSEHOLDS WITH INTERNET ACCESS"),
                Body("Percentage of households with internet access in three countries, 2005–2020.", 11, "#A9BCD1"),
                grid
            }
        };
    }

    private void WritingTaskSelector_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_writingText is null || _writingTaskSelector.SelectedIndex < 0) return;
        _store.Data.IeltsDrafts[_activeWritingDraftKey] = _writingText.Text;

        var isTaskOne = _writingTaskSelector.SelectedIndex == 0;
        _activeWritingDraftKey = isTaskOne ? "WritingTask1" : "WritingTask2";
        _writingWordTarget = isTaskOne ? 150 : 250;
        _writingPrompt.Text = isTaskOne
            ? "The table shows the percentage of households with internet access in three countries between 2005 and 2020. Summarise the information by selecting and reporting the main features, and make comparisons where relevant."
            : "Some people believe that cities should invest more in public parks and green spaces than in new roads. To what extent do you agree or disagree?";
        _writingInstructions.Text = isTaskOne
            ? "Write at least 150 words. Summarise the main trends and make relevant comparisons. Do not explain causes that are not shown in the data."
            : "Write at least 250 words. Present a clear position, develop relevant ideas and support them with examples.";
        _writingDataPanel.Visibility = isTaskOne ? Visibility.Visible : Visibility.Collapsed;
        _writingText.Text = _store.Data.IeltsDrafts.TryGetValue(_activeWritingDraftKey, out var draft) ? draft : "";
        _writingTimer.Stop();
        _writingRemaining = TimeSpan.FromMinutes(isTaskOne ? 20 : 40);
        UpdateWritingTimerText();
        UpdateWritingWordCount();
        _store.Save();
    }

    private UIElement BuildSpeakingTab()
    {
        var root = new StackPanel { Margin = new Thickness(14) };
        var card = PanelCard();
        var stack = new StackPanel { Margin = new Thickness(22) };
        stack.Children.Add(Eyebrow("IELTS SPEAKING · THREE PARTS"));
        stack.Children.Add(Heading("Practise a complete speaking response", 27));

        _speakingPartSelector.Items.Add("Part 1 · Interview");
        _speakingPartSelector.Items.Add("Part 2 · Long turn");
        _speakingPartSelector.Items.Add("Part 3 · Discussion");
        _speakingPartSelector.SelectedIndex = 1;
        _speakingPartSelector.Foreground = Brush("#F0F5FC");
        _speakingPartSelector.Background = Brush("#0B1421");
        _speakingPartSelector.BorderBrush = Brush("#314862");
        _speakingPartSelector.Padding = new Thickness(10, 8, 10, 8);
        _speakingPartSelector.Margin = new Thickness(0, 3, 0, 14);
        stack.Children.Add(_speakingPartSelector);

        _speakingPromptText.Foreground = Brush("#E4EDF8");
        _speakingPromptText.FontSize = 19;
        _speakingPromptText.TextWrapping = TextWrapping.Wrap;
        _speakingPromptText.Margin = new Thickness(0, 0, 0, 9);
        stack.Children.Add(_speakingPromptText);
        _speakingGuidanceText.Foreground = Brush("#A9BCD1");
        _speakingGuidanceText.FontSize = 13;
        _speakingGuidanceText.TextWrapping = TextWrapping.Wrap;
        _speakingGuidanceText.Margin = new Thickness(0, 0, 0, 12);
        stack.Children.Add(_speakingGuidanceText);

        var timerRow = new WrapPanel { Margin = new Thickness(0, 14, 0, 10) };
        _prepTimerText.Text = "Preparation time: 01:00";
        _prepTimerText.Foreground = Brush("#A9CEFF");
        _prepTimerText.VerticalAlignment = VerticalAlignment.Center;
        timerRow.Children.Add(_prepTimerText);
        _preparationButton.Content = "Start 1-minute preparation";
        _preparationButton.Background = Brush("#315E5C");
        _preparationButton.Foreground = Brushes.White;
        _preparationButton.Padding = new Thickness(13, 9, 13, 9);
        _preparationButton.Margin = new Thickness(12, 0, 8, 0);
        _preparationButton.Click += (_, _) =>
        {
            _prepSeconds = 60;
            _prepTimerText.Text = "Preparation time: 01:00";
            _prepTimer.Start();
        };
        timerRow.Children.Add(_preparationButton);
        _recordTimerText.Text = "Recording limit: 02:00";
        _recordTimerText.Foreground = Brush("#A9CEFF");
        _recordTimerText.VerticalAlignment = VerticalAlignment.Center;
        timerRow.Children.Add(_recordTimerText);
        stack.Children.Add(timerRow);

        var recordingActions = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        var record = ActionButton("Start recording", "#347FC4");
        record.Click += (_, _) => StartRecording();
        var stop = ActionButton("Stop recording", "#8B4F53");
        stop.Margin = new Thickness(8, 0, 0, 0);
        stop.Click += (_, _) => StopRecording();
        var play = ActionButton("Play last recording", "#253A53");
        play.Margin = new Thickness(8, 0, 0, 0);
        play.Click += (_, _) => PlayLastRecording();
        recordingActions.Children.Add(record);
        recordingActions.Children.Add(stop);
        recordingActions.Children.Add(play);
        stack.Children.Add(recordingActions);

        _speakingStatus.Foreground = Brush("#A9BCD1");
        _speakingStatus.TextWrapping = TextWrapping.Wrap;
        _speakingStatus.Text = "Your recording is saved locally on this computer. Microphone access starts only after you press Start recording.";
        stack.Children.Add(_speakingStatus);
        stack.Children.Add(Eyebrow("OPTIONAL SPEAKING NOTES"));
        _speakingNotes.AcceptsReturn = true;
        _speakingNotes.TextWrapping = TextWrapping.Wrap;
        _speakingNotes.MinHeight = 110;
        _speakingNotes.Margin = new Thickness(0, 8, 0, 8);
        _speakingNotes.Padding = new Thickness(12);
        _speakingNotes.Background = Brush("#0B1421");
        _speakingNotes.Foreground = Brush("#EFF5FC");
        _speakingNotes.BorderBrush = Brush("#314862");
        _speakingNotes.TextChanged += (_, _) => { _store.Data.IeltsDrafts["SpeakingNotes"] = _speakingNotes.Text; };
        stack.Children.Add(_speakingNotes);
        var save = ActionButton("Save speaking notes", "#285E59");
        save.Click += (_, _) => { _store.Data.IeltsDrafts["SpeakingNotes"] = _speakingNotes.Text; _store.Save(); _speakingStatus.Text = "Speaking notes saved locally."; };
        stack.Children.Add(save);

        stack.Children.Add(Eyebrow("SPEAKING TRANSCRIPT · EDITABLE"));
        _speakingTranscript.AcceptsReturn = true;
        _speakingTranscript.IsReadOnly = false;
        _speakingTranscript.TextChanged += (_, _) =>
        {
            _store.Data.IeltsDrafts["SpeakingTranscript"] = _speakingTranscript.Text;
            _transcriptAutosaveTimer.Stop();
            _transcriptAutosaveTimer.Start();
        };
        _speakingTranscript.TextWrapping = TextWrapping.Wrap;
        _speakingTranscript.MinHeight = 120;
        _speakingTranscript.Margin = new Thickness(0, 8, 0, 8);
        _speakingTranscript.Padding = new Thickness(12);
        _speakingTranscript.Background = Brush("#0B1421");
        _speakingTranscript.Foreground = Brush("#EFF5FC");
        _speakingTranscript.BorderBrush = Brush("#314862");
        stack.Children.Add(_speakingTranscript);

        var transcriptActions = new WrapPanel();
        var transcribe = ActionButton("Transcribe last recording", "#315E5C");
        transcribe.Click += async (_, _) => await TranscribeLastRecordingAsync();
        var feedback = ActionButton("Request AI speaking feedback", "#347FC4");
        feedback.Click += (_, _) => RequestSpeakingFeedback();
        transcriptActions.Children.Add(transcribe);
        transcriptActions.Children.Add(feedback);
        stack.Children.Add(transcriptActions);
        stack.Children.Add(Body("Speech recognition runs locally when an English Windows recognizer is installed. Its draft may contain errors: correct the text here or type a transcript yourself. Pronunciation cannot be judged from text alone.", 10, "#8298B2"));
        _speakingPartSelector.SelectionChanged += SpeakingPartSelector_Changed;
        UpdateSpeakingTaskUi();
        card.Child = stack;
        root.Children.Add(card);
        root.Children.Add(Body("Audio recordings remain on this device in the BEYOND THE GATE application data folder. You can play them back for self-review.", 10, "#8298B2"));
        return new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = root };
    }

    private void SpeakingPartSelector_Changed(object sender, SelectionChangedEventArgs e) => UpdateSpeakingTaskUi();

    private void UpdateSpeakingTaskUi()
    {
        if (_speakingPartSelector.SelectedIndex < 0) return;
        _prepTimer.Stop();
        var part = _speakingPartSelector.SelectedIndex;
        if (part == 0)
        {
            _speakingPromptText.Text = "Let's talk about your studies. What subject are you studying? Why did you choose it? What do you find most challenging?";
            _speakingGuidanceText.Text = "Answer each question naturally in a few sentences. Give a reason or a short example where possible.";
            _speakingRecordLimitSeconds = 90;
            _preparationButton.Visibility = Visibility.Collapsed;
            _prepTimerText.Text = "No preparation time · Interview";
        }
        else if (part == 1)
        {
            _speakingPromptText.Text = "Describe a place in your city where people can relax.";
            _speakingGuidanceText.Text = "You should say: where it is; what people can do there; when you first visited it; and explain why it is important to local residents. You have one minute to prepare and up to two minutes to speak.";
            _speakingRecordLimitSeconds = 120;
            _preparationButton.Visibility = Visibility.Visible;
            _prepTimerText.Text = "Preparation time: 01:00";
        }
        else
        {
            _speakingPromptText.Text = "Some people believe city governments should invest more in public parks than in roads. Do you agree? How can public spaces influence a community? Should cities limit private cars in city centres?";
            _speakingGuidanceText.Text = "Develop your opinions, explain the reasons behind them and support your ideas with relevant examples. Try to compare different perspectives.";
            _speakingRecordLimitSeconds = 180;
            _preparationButton.Visibility = Visibility.Collapsed;
            _prepTimerText.Text = "No preparation time · Discussion";
        }

        if (_waveIn is not null)
            StopRecording();
        _recordTimerText.Text = $"Recording limit: {_speakingRecordLimitSeconds / 60:00}:{_speakingRecordLimitSeconds % 60:00}";
    }

    private Border PanelCard() => new()
    {
        Background = Brush("#111D2D"),
        BorderBrush = Brush("#2A405B"),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(14),
        Margin = new Thickness(0, 0, 0, 12)
    };

    private static TextBlock Eyebrow(string text) => new()
    {
        Text = text.ToUpperInvariant(),
        Foreground = Brush("#8FC7FF"),
        FontSize = 10,
        FontWeight = FontWeights.Bold,
        Margin = new Thickness(0, 0, 0, 8)
    };

    private static TextBlock Heading(string text, double size) => new()
    {
        Text = text,
        Foreground = Brush("#F1F5FB"),
        FontSize = size,
        FontWeight = FontWeights.SemiBold,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 0, 0, 8)
    };

    private static TextBlock Body(string text, double size, string color) => new()
    {
        Text = text,
        Foreground = Brush(color),
        FontSize = size,
        TextWrapping = TextWrapping.Wrap,
        LineHeight = size * 1.55,
        Margin = new Thickness(0, 0, 0, 10)
    };

    private static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    private static Button ActionButton(string text, string color) => new()
    {
        Content = text,
        Background = Brush(color),
        Foreground = Brushes.White,
        BorderBrush = Brush("#435B78"),
        BorderThickness = new Thickness(1),
        Padding = new Thickness(15, 10, 15, 10),
        FontWeight = FontWeights.SemiBold,
        Margin = new Thickness(0, 0, 8, 0)
    };

    private UIElement BuildQuestion(int index, PracticeQuestion question, List<QuestionGroup> destination)
    {
        var group = new StackPanel { Margin = new Thickness(0, 12, 0, 13) };
        group.Children.Add(new TextBlock
        {
            Text = $"QUESTION {index + 1}",
            Foreground = Brush("#8FC7FF"),
            FontSize = 10,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 6)
        });
        group.Children.Add(new TextBlock
        {
            Text = question.Prompt,
            Foreground = Brush("#E3ECF7"),
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        });
        var choices = new RadioButton[question.Options.Length];
        for (var option = 0; option < question.Options.Length; option++)
        {
            var radio = new RadioButton
            {
                Content = question.Options[option],
                GroupName = $"btg_{Guid.NewGuid():N}_{index}",
                Foreground = Brush("#DCE7F4"),
                Background = Brushes.Transparent,
                FontSize = 12,
                Margin = new Thickness(2, 5, 2, 5),
                Padding = new Thickness(5, 2, 5, 2),
                Tag = option
            };
            radio.Checked += (_, _) =>
            {
                // Start Reading timing when the learner first interacts with an answer.
                // Listening timing starts with the first audio play, not when questions are opened.
                if (ReferenceEquals(destination, _readingControls))
                    _readingStartedAt ??= DateTime.UtcNow;
            };
            choices[option] = radio;
            group.Children.Add(radio);
        }
        destination.Add(new QuestionGroup(question, choices));
        return group;
    }

    private void SubmitReading(object sender, RoutedEventArgs e)
    {
        if (_readingSubmitted) return;
        var score = GradeQuestions(_readingControls);
        if (score < 0) { _readingResult.Text = "Please answer every question before submitting."; return; }
        _readingSubmitted = true;
        SetQuestionsEnabled(_readingControls, false);
        ShowReview(_readingControls, _readingReview);
        _readingResult.Text = $"Reading result: {score}/{_readingControls.Count}. Review the evidence under each question.";
        SaveAttempt("Reading", "Green roofs mini practice", score, _readingControls.Count,
            (int)(DateTime.UtcNow - (_readingStartedAt ?? DateTime.UtcNow)).TotalSeconds);
    }

    private void SubmitListening(object sender, RoutedEventArgs e)
    {
        if (_listeningSubmitted) return;
        if (_listeningPlays == 0) { _listeningResult.Text = "Play the audio before submitting your answers."; return; }
        var score = GradeQuestions(_listeningControls);
        if (score < 0) { _listeningResult.Text = "Please answer every question before submitting."; return; }
        _listeningSubmitted = true;
        SetQuestionsEnabled(_listeningControls, false);
        ShowReview(_listeningControls, _listeningReview);
        _listeningStatus.Text = "Transcript unlocked. Replay is disabled after two plays.";
        _listeningReview.Children.Insert(0, Body("TRANSCRIPT: " + ListeningScript, 11, "#9DB0C6"));
        _listeningResult.Text = $"Listening result: {score}/{_listeningControls.Count}. Review the transcript and explanations.";
        SaveAttempt("Listening", "Campus welcome tour", score, _listeningControls.Count,
            (int)(DateTime.UtcNow - (_listeningStartedAt ?? DateTime.UtcNow)).TotalSeconds);
    }

    private static void SetQuestionsEnabled(List<QuestionGroup> questions, bool enabled)
    {
        foreach (var group in questions)
            foreach (var choice in group.Choices)
                choice.IsEnabled = enabled;
    }

    private void ResetQuestionSet(List<QuestionGroup> questions, StackPanel review, TextBlock result, string skill)
    {
        SetQuestionsEnabled(questions, true);
        foreach (var group in questions)
            foreach (var choice in group.Choices)
                choice.IsChecked = false;
        review.Children.Clear();
        result.Text = "";
        if (skill.Equals("Reading", StringComparison.OrdinalIgnoreCase))
        {
            _readingSubmitted = false;
            _readingStartedAt = null;
        }
    }

    private void ResetListeningSet()
    {
        ResetQuestionSet(_listeningControls, _listeningReview, _listeningResult, "Listening");
        _listeningSubmitted = false;
        _listeningStartedAt = null;
        _listeningPlays = 0;
        _speech?.SpeakAsyncCancelAll();
        _listeningStatus.Text = "Listening practice reset. You can play the synthetic audio up to two times.";
    }

    private static int GradeQuestions(List<QuestionGroup> questions)
    {
        if (questions.Any(q => q.Choices.All(choice => !choice.IsChecked.GetValueOrDefault()))) return -1;
        return questions.Count(q =>
        {
            var selectedIndex = Array.FindIndex(q.Choices, choice => choice.IsChecked == true);
            return selectedIndex >= 0 && q.Choices[selectedIndex].Tag is int selected && selected == q.Question.Correct;
        });
    }

    private void ShowReview(List<QuestionGroup> questions, StackPanel target)
    {
        target.Children.Clear();
        for (var i = 0; i < questions.Count; i++)
        {
            var item = questions[i];
            var selected = Array.FindIndex(item.Choices, choice => choice.IsChecked == true);
            var correct = selected == item.Question.Correct;
            var panel = new Border
            {
                Background = Brush("#17273B"),
                BorderBrush = Brush(correct ? "#386B5C" : "#795055"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 6, 0, 6)
            };
            var stack = new StackPanel();
            stack.Children.Add(Body($"Question {i + 1}: {(correct ? "Correct" : "Review this answer")}", 12, correct ? "#9FD8C1" : "#F0B7A7"));
            stack.Children.Add(Body($"Correct answer: {item.Question.Options[item.Question.Correct]}", 12, "#E5EDF8"));
            stack.Children.Add(Body(item.Question.Explanation, 11, "#B8C8D9"));
            stack.Children.Add(Body(item.Question.Evidence, 11, "#9CC7F4"));
            panel.Child = stack;
            target.Children.Add(panel);
        }
    }

    private void SaveAttempt(string skill, string module, int correct, int total, int duration)
    {
        var progress = GetSkill(skill);
        progress.Attempts++;
        progress.CorrectAnswers += correct;
        progress.QuestionsAnswered += total;
        progress.TotalScore += correct;
        progress.BestScore = Math.Max(progress.BestScore, correct);
        progress.LastPractisedAt = DateTime.UtcNow;
        _store.Data.IeltsAttempts.Add(new IeltsAttempt
        {
            Skill = skill,
            Module = module,
            CompletedAt = DateTime.UtcNow,
            CorrectAnswers = correct,
            TotalQuestions = total,
            DurationSeconds = Math.Max(0, duration)
        });
        _store.Save();
    }

    private SkillProgressData GetSkill(string name)
    {
        if (!_store.Data.SkillProgress.TryGetValue(name, out var item))
            _store.Data.SkillProgress[name] = item = new SkillProgressData();
        return item;
    }

    private void InitializeSpeech()
    {
        try
        {
            _speech = new SpeechSynthesizer();
            var englishVoices = _speech.GetInstalledVoices()
                .Where(item => item.Enabled && item.VoiceInfo.Culture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                .ToList();
            foreach (var voice in englishVoices)
                _voicePicker.Items.Add($"{voice.VoiceInfo.Name} ({voice.VoiceInfo.Culture.Name})");
            if (englishVoices.Count > 0)
            {
                _voicePicker.SelectedIndex = 0;
                _speech.SelectVoice(englishVoices[0].VoiceInfo.Name);
            }
            else
            {
                _voicePicker.IsEnabled = false;
                _listeningStatus.Text = "No English Windows speech voice is installed. Synthetic Listening audio is unavailable on this device.";
            }
            _voicePicker.SelectionChanged += (_, _) =>
            {
                if (_speech is null || _voicePicker.SelectedIndex < 0) return;
                var voices = _speech.GetInstalledVoices()
                    .Where(item => item.Enabled && item.VoiceInfo.Culture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (_voicePicker.SelectedIndex < voices.Count)
                    _speech.SelectVoice(voices[_voicePicker.SelectedIndex].VoiceInfo.Name);
            };
            _voicePicker.Foreground = Brush("#E7F0FA");
            _voicePicker.Background = Brush("#0B1421");
            _voicePicker.BorderBrush = Brush("#314862");
            _voicePicker.Padding = new Thickness(8);
            _voicePicker.Margin = new Thickness(0, 10, 0, 0);
            _listeningStatus.Text = "Choose an installed voice, then play the synthetic audio.";
        }
        catch (Exception ex)
        {
            _listeningStatus.Text = "Windows speech synthesis is unavailable: " + ex.Message;
        }
    }

    private void PlayListeningAudio(object sender, RoutedEventArgs e)
    {
        if (_speech is null || _voicePicker.Items.Count == 0) { _listeningStatus.Text = "No Windows English speech voice is available on this computer."; return; }
        if (_listeningPlays >= 2) { _listeningStatus.Text = "The two audio plays have been used. Submit your answers to view the transcript."; return; }
        try
        {
            _listeningStartedAt ??= DateTime.UtcNow;
            _listeningPlays++;
            _listeningStatus.Text = $"Playing synthetic audio · play {_listeningPlays} of 2.";
            _speech.SpeakAsyncCancelAll();
            _speech.Rate = -1;
            _speech.SpeakAsync(ListeningScript);
        }
        catch (Exception ex) { _listeningStatus.Text = "Could not play audio: " + ex.Message; }
    }

    private void UpdateWritingWordCount()
    {
        var words = _writingText.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        _writingWordCount.Text = $"{words} words · target {_writingWordTarget}+";
    }

    private void UpdateWritingTimerText() =>
        _writingTimerText.Text = $"Time remaining: {(int)_writingRemaining.TotalMinutes:00}:{_writingRemaining.Seconds:00}";

    private void LoadDrafts()
    {
        if (_store.Data.IeltsDrafts.TryGetValue("WritingTask2", out var writing))
            _writingText.Text = writing;
        if (_store.Data.IeltsDrafts.TryGetValue("SpeakingNotes", out var speaking))
            _speakingNotes.Text = speaking;
        if (_store.Data.IeltsDrafts.TryGetValue("SpeakingTranscript", out var transcript))
            _speakingTranscript.Text = transcript;
    }

    private void SaveWritingDraft(object sender, RoutedEventArgs e)
    {
        _store.Data.IeltsDrafts[_activeWritingDraftKey] = _writingText.Text;
        _store.Save();
        _writingResult($"{_activeWritingDraftKey.Replace("Writing", "Writing ")} draft saved locally.");
    }

    private void _writingResult(string message)
    {
        _writingWordCount.Text = $"{_writingText.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length} words · {message}";
    }

    private void RequestWritingFeedback()
    {
        if (string.IsNullOrWhiteSpace(_writingText.Text))
        {
            _writingResult("Write your essay before requesting feedback.");
            return;
        }
        _store.Data.IeltsDrafts[_activeWritingDraftKey] = _writingText.Text;
        _store.Save();
        var isTaskOne = _activeWritingDraftKey == "WritingTask1";
        var taskName = isTaskOne ? "Task 1 report" : "Task 2 essay";
        var criterion = isTaskOne ? "Task Achievement" : "Task Response";
        var prompt = $"Review this IELTS Academic Writing {taskName}. Do not assign an official IELTS band score. Give a learning-focused review under these four assessment areas: {criterion}, Coherence and Cohesion, Lexical Resource, and Grammatical Range and Accuracy. Identify the three most important improvements, quote short phrases from my response, explain why they need work, and show improved examples without rewriting the entire response. End with one focused practice task.\n\nTask:\n{_writingPrompt.Text}\n\nMy response:\n" + _writingText.Text;
        AiFeedbackRequested?.Invoke(prompt);
    }

    private async Task TranscribeLastRecordingAsync()
    {
        var path = _lastRecordingPath;
        if (string.IsNullOrWhiteSpace(path) && _store.Data.IeltsDrafts.TryGetValue("LastSpeakingRecording", out var saved))
            path = saved;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            _speakingStatus.Text = "Record an answer before requesting transcription.";
            return;
        }

        _speakingStatus.Text = "Transcribing locally with Windows speech recognition…";
        try
        {
            var transcript = await Task.Run(() => TranscribeWaveFile(path));
            _speakingTranscript.Text = transcript;
            _store.Data.IeltsDrafts["SpeakingTranscript"] = transcript;
            _store.Save();
            _speakingStatus.Text = string.IsNullOrWhiteSpace(transcript)
                ? "No speech was recognised. Check that an English Windows recognizer is installed and the recording is audible."
                : "Local transcript saved. Review it before requesting AI feedback.";
        }
        catch (Exception ex)
        {
            _speakingStatus.Text = "Local transcription is unavailable: " + ex.Message;
        }
    }

    private static string TranscribeWaveFile(string path)
    {
        var englishRecognizer = SpeechRecognitionEngine.InstalledRecognizers()
            .Where(item => item.Culture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase))
            .OrderBy(item => item.Culture.Name.Equals("en-US", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .FirstOrDefault();
        if (englishRecognizer is null)
            throw new InvalidOperationException("No English speech recognition engine is installed for this Windows account.");

        using var engine = new SpeechRecognitionEngine(englishRecognizer);
        engine.LoadGrammar(new DictationGrammar());
        engine.SetInputToWaveFile(path);
        var result = engine.Recognize(TimeSpan.FromMinutes(3));
        return result?.Text?.Trim() ?? "";
    }

    private void RequestSpeakingFeedback()
    {
        var transcript = _speakingTranscript.Text.Trim();
        if (transcript.Length < 15)
        {
            _speakingStatus.Text = "Transcribe a recording or enter a longer transcript before requesting feedback.";
            return;
        }

        _store.Data.IeltsDrafts["SpeakingTranscript"] = transcript;
        _store.Save();
        var currentTask = _speakingPromptText.Text;
        var prompt = IeltsFeedbackPromptBuilder.BuildSpeakingPrompt(_speakingPartSelector.SelectedItem?.ToString(), currentTask, transcript);
        AiFeedbackRequested?.Invoke(prompt);
    }

    private void StartRecording()
    {
        if (_waveIn is not null) { _speakingStatus.Text = "A recording is already in progress."; return; }
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BeyondTheGate", "SpeakingRecordings");
            Directory.CreateDirectory(folder);
            var recordingPath = Path.Combine(folder, "Speaking-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N") + ".wav");
            var recordingPart = _speakingPartSelector.SelectedItem?.ToString() ?? "Speaking response";
            var recordingLimit = _speakingRecordLimitSeconds;
            var recordingStartedAt = DateTime.UtcNow;
            _lastRecordingPath = recordingPath;
            _waveIn = new WaveIn { DeviceNumber = 0, WaveFormat = new WaveFormat(44100, 1) };
            _waveWriter = new WaveFileWriter(_lastRecordingPath, _waveIn.WaveFormat);
            // Previous stop signals are left for GC: disposing one here can race with its device callback.
            var stoppedSignal = _recordingStoppedSignal = new ManualResetEventSlim(false);
            _waveIn.DataAvailable += (_, args) =>
            {
                lock (_recordingGate)
                    _waveWriter?.Write(args.Buffer, 0, args.BytesRecorded);
            };
            _waveIn.RecordingStopped += (_, args) =>
            {
                lock (_recordingGate)
                {
                    _waveWriter?.Dispose();
                    _waveWriter = null;
                }
                var recorder = Interlocked.Exchange(ref _waveIn, null);
                recorder?.Dispose();
                stoppedSignal.Set();

                var error = args.Exception;
                if (_isDisposed || Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
                try
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (_isDisposed) return;
                        _recordTimer.Stop();
                        _speakingStatus.Text = error is null
                            ? $"Recording saved locally: {Path.GetFileName(recordingPath)}"
                            : "Recording stopped: " + error.Message;
                        if (error is null)
                        {
                            var duration = (int)Math.Clamp((DateTime.UtcNow - recordingStartedAt).TotalSeconds, 0d, recordingLimit);
                            SaveAttempt("Speaking", recordingPart, 0, 0, duration);
                        }
                        else _store.Save();
                    }));
                }
                catch (InvalidOperationException) { }
            };
            _recordSeconds = _speakingRecordLimitSeconds;
            _recordTimerText.Text = $"Recording limit: {_recordSeconds / 60:00}:{_recordSeconds % 60:00}";
            _store.Data.IeltsDrafts["LastSpeakingRecording"] = _lastRecordingPath;
            _store.Save();
            _waveIn.StartRecording();
            _recordTimer.Start();
            _speakingStatus.Text = "Recording your answer. Speak naturally and stop when you finish.";
        }
        catch (Exception ex)
        {
            _waveWriter?.Dispose();
            _waveWriter = null;
            _waveIn?.Dispose();
            _waveIn = null;
            _speakingStatus.Text = "Could not start microphone recording: " + ex.Message;
        }
    }

    private void StopRecording()
    {
        _recordTimer.Stop();
        if (_waveIn is null) return;
        try { _waveIn.StopRecording(); }
        catch (Exception ex) { _speakingStatus.Text = "Could not stop recording cleanly: " + ex.Message; }
    }

    private void PlayLastRecording()
    {
        var path = _lastRecordingPath;
        if (string.IsNullOrWhiteSpace(path) && _store.Data.IeltsDrafts.TryGetValue("LastSpeakingRecording", out var saved))
            path = saved;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            _speakingStatus.Text = "No speaking recording is available yet.";
            return;
        }
        try
        {
            _playback.Stop();
            _playback.Open(new Uri(path));
            _playback.Play();
            _speakingStatus.Text = "Playing your last speaking recording.";
        }
        catch (Exception ex) { _speakingStatus.Text = "Could not play recording: " + ex.Message; }
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;
        _store.Data.IeltsDrafts[_activeWritingDraftKey] = _writingText.Text;
        _store.Data.IeltsDrafts["SpeakingNotes"] = _speakingNotes.Text;
        _store.Data.IeltsDrafts["SpeakingTranscript"] = _speakingTranscript.Text;
        try { _store.Save(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine("Could not save IELTS drafts during shutdown: " + ex);
        }

        _writingTimer.Stop();
        _prepTimer.Stop();
        _recordTimer.Stop();
        _transcriptAutosaveTimer.Stop();
        try { _speech?.SpeakAsyncCancelAll(); _speech?.Dispose(); } catch { }

        var recorder = _waveIn;
        var stoppedSignal = _recordingStoppedSignal;
        var safelyStopped = recorder is null;
        if (recorder is not null)
        {
            try
            {
                recorder.StopRecording();
                // RecordingStopped finalizes the WAV header and releases the device.
                // Its callback never blocks on the UI dispatcher, so waiting here is safe.
                safelyStopped = stoppedSignal?.Wait(TimeSpan.FromSeconds(3)) == true;
            }
            catch { }
        }
        _playback.Close();
        // Do not dispose the signal after a timeout: a late device callback still needs to Set it.
        if (safelyStopped) stoppedSignal?.Dispose();
        _recordingStoppedSignal = null;
    }
}
