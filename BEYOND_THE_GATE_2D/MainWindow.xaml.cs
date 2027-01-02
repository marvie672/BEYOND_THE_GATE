using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Windows.Input;

namespace BeyondTheGate;

public partial class MainWindow : Window
{
    private readonly ProgressStore _store = new();
    private readonly VocabularyCatalog _vocabularyCatalog = new();
    private List<WordCard> _vocabularyCards = [];
    private List<WordCard> _visibleVocabularyCards = [];
    private int _cardIndex;
    private bool _answered;
    private const string WorldDataUrl = "https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/ne_50m_admin_0_countries.geojson";
    private readonly List<(string Name, string Code, Geometry Geometry)> _countries = [];
    private readonly List<Point> _mapTiles = [];
    private readonly Dictionary<string, (int Start, int Count)> _countryTileRanges = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _renderedCountries = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<System.Windows.Shapes.Path>> _countryPaths = new(StringComparer.OrdinalIgnoreCase);
    private string? _selectedCountryName;
    private ScaleTransform _mapScale = new(1, 1);
    private TranslateTransform _mapTranslate = new();
    private bool _isMapPanning;
    private Point _mapPanStart;
    private Point _mapPanOrigin;
    private GeometryGroup _landGeometry = new() { FillRule = FillRule.Nonzero };
    private bool _mapReady;
    private int _renderedTileCount;
    private AiTutorView? _aiTutorView;
    private IeltsPracticeView? _ieltsPracticeView;
    private readonly List<(string Id, string Title, string Description)> _topics =
    [
        ("present-simple","Present Simple","Habits, routines and general facts."),
        ("past-simple","Past Simple","Completed actions and past events."),
        ("articles","Articles: a / an / the","Choosing articles accurately."),
        ("subject-verb","Subject–verb agreement","Matching the subject and verb."),
        ("present-perfect","Present Perfect","Experiences and unfinished time."),
        ("passive","Passive Voice","Focusing on actions and results."),
        ("future-simple","Future forms","Predictions, arrangements and future time clauses."),
        ("relative-clauses","Relative clauses","Adding precise information about people, places and things."),
        ("complex-sentences","Complex sentences","Connecting ideas with reasons, contrast and conditions."),
        ("inversion","Inversion","Using advanced word order for emphasis."),
        ("singular-plural","Singular and plural nouns","Countable and uncountable nouns and subject–verb agreement."),
        ("collocations","Collocations","Choosing natural combinations of verbs, nouns and adjectives.")
    ];

    public MainWindow()
    {
        InitializeComponent();
        ContentRendered += (_, _) =>
        {
            MarkStartupHealthy();
            if (!string.IsNullOrWhiteSpace(_store.RecoveryNotice))
                MessageBox.Show(_store.RecoveryNotice, "BEYOND THE GATE · Progress recovery", MessageBoxButton.OK, MessageBoxImage.Warning);
        };
        var mapTransforms = new TransformGroup();
        mapTransforms.Children.Add(_mapScale);
        mapTransforms.Children.Add(_mapTranslate);
        WorldCanvas.RenderTransform = mapTransforms;
        WorldCanvas.RenderTransformOrigin = new Point(.5, .5);
        _store.Load();
        _vocabularyCards = _vocabularyCatalog.Load(_store.Data.Words).ToList();
        PopulateVocabularyFilters();
        _ieltsPracticeView = new IeltsPracticeView(_store);
        _ieltsPracticeView.AiFeedbackRequested += OpenAiTutorWithPrompt;
        IeltsPracticeHost.Content = _ieltsPracticeView;
        Closed += (_, _) => _ieltsPracticeView?.Dispose();
        GrammarList.ItemsSource = _topics.Select(t => new GrammarRow {
            Id=t.Id, Title=t.Title, Description=t.Description,
            ButtonText=_store.Data.CompletedGrammar.Contains(t.Id) ? "Review lesson / practise" : "Study lesson  →"
        }).ToList();
        Loaded += async (_, _) => await LoadWorldMapAsync();
        RefreshStats();
        ShowCard();
        ShowPage(MapPage, "Your world is waiting.", "Build your English. Reveal the planet, one learning moment at a time.");
    }

    private static void MarkStartupHealthy()
    {
        var markerPath = Environment.GetEnvironmentVariable("BTG_STARTUP_HEALTH_MARKER");
        if (string.IsNullOrWhiteSpace(markerPath)) return;

        try
        {
            if (!StartupHealthSignal.TryWriteMarker(markerPath))
                Debug.WriteLine("Updater startup health marker was rejected or could not be written.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Could not write updater startup health marker: " + ex);
        }
        finally
        {
            Environment.SetEnvironmentVariable("BTG_STARTUP_HEALTH_MARKER", null);
        }
    }

    private async Task LoadWorldMapAsync()
    {
        try
        {
            MapStatus.Text = "LOADING GEOGRAPHIC DATA…";
            var dataDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BeyondTheGate", "MapData");
            Directory.CreateDirectory(dataDir);
            var geoPath = System.IO.Path.Combine(dataDir, "countries-50m-ne.geojson");
            if (!File.Exists(geoPath) || new FileInfo(geoPath).Length < 1_000_000)
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.UserAgent.ParseAdd("BeyondTheGate/1.0");
                var bytes = await http.GetByteArrayAsync(WorldDataUrl);
                await File.WriteAllBytesAsync(geoPath, bytes);
            }
            var geoJson = await File.ReadAllTextAsync(geoPath);
            // GeoJSON parsing and geometry construction can be expensive. Keep it off
            // the WPF dispatcher so Windows does not mark the window as unresponsive.
            await Task.Run(() => ParseWorldData(geoJson));
            DrawMap();
            _mapReady = true;
            MapStatus.Text = $"{_countries.Count} COUNTRIES & TERRITORIES · SELECT A COUNTRY";
        }
        catch (Exception ex)
        {
            MapStatus.Text = "MAP DATA UNAVAILABLE · CHECK INTERNET CONNECTION";
            DrawFallbackMap();
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    private static string ReadGeoProperty(JsonElement properties, string fallback, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (properties.TryGetProperty(key, out var value) &&
                value.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(value.GetString()))
                return value.GetString()!;
        }

        return fallback;
    }

    private void ParseWorldData(string json)
    {
        _countries.Clear();
        _landGeometry = new GeometryGroup { FillRule = FillRule.Nonzero };
        using var doc = JsonDocument.Parse(json);
        foreach (var feature in doc.RootElement.GetProperty("features").EnumerateArray())
        {
            var props = feature.GetProperty("properties");
            var name = ReadGeoProperty(props, "Unknown", "NAME", "ADMIN", "name");
            var code = ReadGeoProperty(props, "", "ADM0_A3", "ISO_A3_EH", "ISO_A3", "ISO3166-1-Alpha-3");
            var geom = feature.GetProperty("geometry");
            var type = geom.GetProperty("type").GetString();
            var coords = geom.GetProperty("coordinates");
            var group = new GeometryGroup { FillRule = FillRule.EvenOdd };
            if (type == "Polygon") AddPolygonRings(group, coords);
            else if (type == "MultiPolygon") foreach (var polygon in coords.EnumerateArray()) AddPolygonRings(group, polygon);
            if (group.Children.Count > 0)
            {
                group.Freeze();
                _countries.Add((name, code, group));
                _landGeometry.Children.Add(group);
            }
        }
        _landGeometry.Freeze();
        BuildMapTiles();
    }

    private static void AddPolygonRings(GeometryGroup group, JsonElement rings)
    {
        foreach (var ring in rings.EnumerateArray())
        {
            var points = ring.EnumerateArray().Select(c => Project(c[0].GetDouble(), c[1].GetDouble())).ToList();
            if (points.Count < 4) continue;
            var figure = new PathFigure { StartPoint = points[0], IsClosed = true, IsFilled = true };
            for (int i = 1; i < points.Count; i++) figure.Segments.Add(new LineSegment(points[i], true));
            group.Children.Add(new PathGeometry([figure]));
        }
    }

    private static Point Project(double lon, double lat)
    {
        const double width = 900, height = 440;
        lat = Math.Clamp(lat, -58, 85);
        var x = (lon + 180.0) / 360.0 * width;
        var rad = lat * Math.PI / 180.0;
        var mercator = Math.Log(Math.Tan(Math.PI / 4.0 + rad / 2.0));
        var max = Math.Log(Math.Tan(Math.PI / 4.0 + 85.0 * Math.PI / 360.0));
        var min = Math.Log(Math.Tan(Math.PI / 4.0 - 58.0 * Math.PI / 360.0));
        var y = (max - mercator) / (max - min) * height;
        return new Point(x, y);
    }


    private void BuildMapTiles()
    {
        _mapTiles.Clear();
        _countryTileRanges.Clear();
        var cellsByCountry = new Dictionary<string, List<Point>>(StringComparer.OrdinalIgnoreCase);
        for (int y = 8; y < 435; y += 12)
        for (int x = 3; x < 898; x += 12)
        {
            var sample = new Point(x + 2, y + 2);
            // The higher-detail 1:50m data contains more polygon vertices. Test
            // bounding boxes first so point-in-polygon checks only run on nearby countries.
            var owner = _countries.FirstOrDefault(country =>
                country.Geometry.Bounds.Contains(sample) &&
                country.Geometry.FillContains(sample));
            if (owner.Name is null) continue;
            if (!cellsByCountry.TryGetValue(owner.Name, out var cells))
                cellsByCountry[owner.Name] = cells = [];
            cells.Add(new Point(x, y));
        }

        // Reveal larger regions first; completion paints the exact country polygon.
        foreach (var group in cellsByCountry.OrderByDescending(pair => pair.Value.Count).ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
        {
            var start = _mapTiles.Count;
            _mapTiles.AddRange(group.Value);
            _countryTileRanges[group.Key] = (start, group.Value.Count);
        }
    }

    private void DrawMap()
    {
        WorldCanvas.Children.Clear();
        _renderedTileCount = 0;
        _renderedCountries.Clear();
        _countryPaths.Clear();
        _selectedCountryName = null;
        WorldCanvas.SnapsToDevicePixels = true;
        RenderOptions.SetEdgeMode(WorldCanvas, EdgeMode.Unspecified);

        // Keep all land fills below a dedicated boundary layer. This prevents
        // neighbouring country fills from painting over the border of an earlier path.
        WorldCanvas.Clip = _landGeometry;
        Color[] landPalette =
        [
            Color.FromRgb(36, 61, 78),
            Color.FromRgb(39, 68, 80),
            Color.FromRgb(37, 65, 87),
            Color.FromRgb(42, 70, 87),
            Color.FromRgb(34, 65, 72),
            Color.FromRgb(43, 62, 82)
        ];

        foreach (var country in _countries)
        {
            var paletteKey = string.IsNullOrWhiteSpace(country.Code) ? country.Name : country.Code;
            var paletteIndex = paletteKey.Sum(character => (int)character) % landPalette.Length;
            var shape = new System.Windows.Shapes.Path
            {
                Data = country.Geometry,
                Fill = new SolidColorBrush(landPalette[paletteIndex]),
                Stroke = new SolidColorBrush(Color.FromRgb(13, 27, 42)),
                StrokeThickness = .35,
                SnapsToDevicePixels = true,
                Tag = country.Name,
                ToolTip = $"{country.Name} · {country.Code}"
            };
            shape.MouseLeftButtonDown += Country_Click;
            shape.MouseEnter += Country_MouseEnter;
            shape.MouseLeave += Country_MouseLeave;
            WorldCanvas.Children.Add(shape);
        }

        foreach (var country in _countries)
        {
            var boundary = new System.Windows.Shapes.Path
            {
                Data = country.Geometry,
                Fill = Brushes.Transparent,
                Stroke = new SolidColorBrush(Color.FromRgb(143, 171, 194)),
                StrokeThickness = .9,
                SnapsToDevicePixels = true,
                IsHitTestVisible = false,
                Tag = country.Name
            };
            RegisterCountryShape(country.Name, boundary);
            WorldCanvas.Children.Add(boundary);
        }

        RefreshMapProgress();
    }

    private List<Point> GetRevealedMapPoints()
    {
        int count = Math.Min(_store.Data.Tiles, _mapTiles.Count);
        if (count <= 0) return [];
        return _mapTiles.Take(count).ToList();
    }

    private void RefreshMapProgress()
    {
        if (!_mapReady && _countries.Count == 0) return;
        var target = Math.Min(_store.Data.Tiles, _mapTiles.Count);
        for (var i = _renderedTileCount; i < target; i++)
            DrawDiscoveryPatch(_mapTiles[i]);
        _renderedTileCount = target;

        var discoveredChanged = false;
        foreach (var (name, range) in _countryTileRanges)
        {
            if (_renderedCountries.Contains(name) || target < range.Start + range.Count) continue;
            var country = _countries.FirstOrDefault(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (country.Geometry is null) continue;
            var reveal = new System.Windows.Shapes.Path
            {
                Data = country.Geometry,
                Fill = new SolidColorBrush(Color.FromArgb(225, 54, 112, 220)),
                Stroke = new SolidColorBrush(Color.FromRgb(164, 204, 255)),
                StrokeThickness = 1.1,
                Tag = country.Name,
                ToolTip = $"{country.Name} · discovered"
            };
            reveal.MouseLeftButtonDown += Country_Click;
            reveal.MouseEnter += Country_MouseEnter;
            reveal.MouseLeave += Country_MouseLeave;
            RegisterCountryShape(name, reveal);
            WorldCanvas.Children.Add(reveal);
            _renderedCountries.Add(name);
            if (_store.Data.DiscoveredCountries.Add(name)) discoveredChanged = true;
        }
        if (discoveredChanged) _store.Save();
        MapPercent.Text = $"{(_mapTiles.Count == 0 ? 0 : 100.0 * target / _mapTiles.Count):0.00}%";
    }

    private void DrawDiscoveryPatch(Point pt)
    {
        // Progress square is clipped to the actual land polygons.
        var patch = new Rectangle
        {
            Width = 11, Height = 11,
            Fill = new SolidColorBrush(Color.FromArgb(230, 91, 157, 255)),
            Stroke = new SolidColorBrush(Color.FromArgb(210, 190, 218, 255)),
            StrokeThickness = .45,
            IsHitTestVisible = false
        };
        Canvas.SetLeft(patch, pt.X);
        Canvas.SetTop(patch, pt.Y);
        WorldCanvas.Children.Add(patch);
    }

    private void RegisterCountryShape(string name, System.Windows.Shapes.Path path)
    {
        if (!_countryPaths.TryGetValue(name, out var shapes))
            _countryPaths[name] = shapes = [];
        shapes.Add(path);
    }

    private void ApplyCountryStroke(string name, Brush brush, double thickness)
    {
        if (!_countryPaths.TryGetValue(name, out var shapes)) return;
        foreach (var shape in shapes)
        {
            shape.Stroke = brush;
            shape.StrokeThickness = thickness;
        }
    }

    private void Country_MouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is not System.Windows.Shapes.Path path || path.Tag is not string name) return;
        if (!string.Equals(_selectedCountryName, name, StringComparison.OrdinalIgnoreCase))
            ApplyCountryStroke(name, new SolidColorBrush(Color.FromRgb(220, 239, 255)), 1.55);
    }

    private void Country_MouseLeave(object sender, MouseEventArgs e)
    {
        if (sender is not System.Windows.Shapes.Path path || path.Tag is not string name) return;
        if (!string.Equals(_selectedCountryName, name, StringComparison.OrdinalIgnoreCase))
            ApplyCountryStroke(name, new SolidColorBrush(Color.FromRgb(143, 171, 194)), .9);
    }

    private void Country_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not System.Windows.Shapes.Path path || path.Tag is not string name) return;
        if (!string.IsNullOrWhiteSpace(_selectedCountryName))
            ApplyCountryStroke(_selectedCountryName, new SolidColorBrush(Color.FromRgb(143, 171, 194)), .9);

        _selectedCountryName = name;
        ApplyCountryStroke(name, new SolidColorBrush(Color.FromRgb(187, 225, 255)), 2.25);
        if (_countryTileRanges.TryGetValue(name, out var range))
        {
            var revealed = Math.Clamp(_store.Data.Tiles - range.Start, 0, range.Count);
            var percent = range.Count == 0 ? 0 : 100.0 * revealed / range.Count;
            var state = revealed >= range.Count ? "DISCOVERED" : revealed == 0 ? "UNDISCOVERED" : "IN PROGRESS";
            MapStatus.Text = $"{name.ToUpperInvariant()} · {state} · {revealed:N0} / {range.Count:N0} CELLS · {percent:0}%";
        }
        else MapStatus.Text = $"{name.ToUpperInvariant()} · GEOGRAPHIC REGION";
        e.Handled = true;
    }

    private void DrawFallbackMap()
    {
        WorldCanvas.Children.Clear();
        WorldCanvas.Clip = null;
        WorldCanvas.Children.Add(new Rectangle { Width=900, Height=440, Fill=new SolidColorBrush(Color.FromRgb(10,20,32)) });
        MapPercent.Text = "—";
    }

    private void MapReset_Click(object sender, RoutedEventArgs e)
    {
        _mapScale.ScaleX = 1;
        _mapScale.ScaleY = 1;
        _mapTranslate.X = 0;
        _mapTranslate.Y = 0;
    }

    private void WorldMap_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        var factor = e.Delta > 0 ? 1.12 : 1 / 1.12;
        var next = Math.Clamp(_mapScale.ScaleX * factor, 0.8, 4.0);
        _mapScale.ScaleX = next;
        _mapScale.ScaleY = next;
        e.Handled = true;
    }

    private void WorldMap_RightButtonDown(object sender, MouseButtonEventArgs e)
    {
        _isMapPanning = true;
        _mapPanStart = e.GetPosition(WorldViewport);
        _mapPanOrigin = new Point(_mapTranslate.X, _mapTranslate.Y);
        WorldViewport.CaptureMouse();
        e.Handled = true;
    }

    private void WorldMap_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isMapPanning) return;
        var current = e.GetPosition(WorldViewport);
        _mapTranslate.X = _mapPanOrigin.X + current.X - _mapPanStart.X;
        _mapTranslate.Y = _mapPanOrigin.Y + current.Y - _mapPanStart.Y;
    }

    private void WorldMap_RightButtonUp(object sender, MouseButtonEventArgs e)
    {
        _isMapPanning = false;
        WorldViewport.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void RefreshStats()
    {
        var d=_store.Data;
        XpText.Text=$"{d.Xp} XP"; LevelText.Text=$"LEVEL {1+d.Xp/100}";
        XpBar.Value=d.Xp%100;
        WordsStat.Text=_vocabularyCards.Count.ToString(); TilesStat.Text=d.Tiles.ToString();
        GrammarStat.Text=d.CompletedGrammar.Count.ToString();
        StreakText.Text=$"{_vocabularyCards.Count} WORDS · {d.Tiles} TILES";
        NextGoal.Text=$"{10-(d.Tiles%10)} more learning actions to your next map milestone.";
        var readingAttempts = d.SkillProgress.TryGetValue("Reading", out var reading) ? reading.Attempts : 0;
        var listeningAttempts = d.SkillProgress.TryGetValue("Listening", out var listening) ? listening.Attempts : 0;
        var writingDrafts = new[] { "WritingTask1", "WritingTask2" }.Count(key => d.IeltsDrafts.TryGetValue(key, out var draft) && !string.IsNullOrWhiteSpace(draft));
        var speakingAttempts = d.SkillProgress.TryGetValue("Speaking", out var speaking) ? speaking.Attempts : 0;
        AchievementText.Text = $"Words in library: {_vocabularyCards.Count}\nMap tiles opened: {d.Tiles}\nGrammar topics completed: {d.CompletedGrammar.Count}\nIELTS Reading sets: {readingAttempts}\nIELTS Listening sets: {listeningAttempts}\nWriting drafts saved: {writingDrafts}\nSpeaking practice attempts: {speakingAttempts}\nExperience: {d.Xp} XP";
        if (_mapReady) RefreshMapProgress();
    }

    private void ShowPage(UIElement page,string title,string subtitle)
    {
        foreach(var p in new UIElement[]{MapPage,StudyPage,GrammarPage,PracticePage,AchievementsPage,AiTutorPage}) p.Visibility=Visibility.Collapsed;
        page.Visibility=Visibility.Visible; HeaderTitle.Text=title; HeaderSubtitle.Text=subtitle;
        var navButtons = new[] { MapNav, VocabularyNav, GrammarNav, PracticeNav, AchievementsNav, AiTutorNav };
        foreach (var button in navButtons)
        {
            button.Background = Brushes.Transparent;
            button.Foreground = new SolidColorBrush(Color.FromRgb(154,171,192));
            button.BorderBrush = Brushes.Transparent;
        }
        Button? active = page == MapPage ? MapNav :
            page == StudyPage ? VocabularyNav :
            page == GrammarPage ? GrammarNav :
            page == PracticePage ? PracticeNav :
            page == AchievementsPage ? AchievementsNav :
            page == AiTutorPage ? AiTutorNav : null;
        if (active is not null)
        {
            active.Background = new SolidColorBrush(Color.FromRgb(25,45,66));
            active.Foreground = new SolidColorBrush(Color.FromRgb(225,239,255));
            active.BorderBrush = new SolidColorBrush(Color.FromRgb(48,83,119));
        }
    }
    private void Map_Click(object s,RoutedEventArgs e)=>ShowPage(MapPage,"Your world of English","Every word learned opens a little more of the world.");
    private void Vocabulary_Click(object s,RoutedEventArgs e)=>ShowPage(StudyPage,"Vocabulary","Learn, recall and revisit useful IELTS vocabulary.");
    private void Grammar_Click(object s,RoutedEventArgs e)=>ShowPage(GrammarPage,"Grammar path","Complete focused topics and expand your map.");
    private void Practice_Click(object s,RoutedEventArgs e)=>ShowPage(PracticePage,"IELTS practice","Build all four skills step by step.");
    private void Achievements_Click(object s,RoutedEventArgs e)=>ShowPage(AchievementsPage,"Achievements","Your learning milestones, measured over time.");


    private void AiTutor_Click(object sender, RoutedEventArgs e)
    {
        _aiTutorView ??= new AiTutorView();
        AiTutorHost.Content = _aiTutorView;
        ShowPage(AiTutorPage, "AI Learning Coach", "A tutor embedded in your learning workspace.");
    }

    private void OpenAiTutorWithPrompt(string prompt)
    {
        _aiTutorView ??= new AiTutorView();
        AiTutorHost.Content = _aiTutorView;
        ShowPage(AiTutorPage, "AI Learning Coach", "Contextual guidance for your current learning task.");
        _aiTutorView.SubmitPrompt(prompt);
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            return;
        }
        try { DragMove(); } catch (InvalidOperationException) { }
    }

    private void WindowMinimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void WindowMaximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void WindowClose_Click(object sender, RoutedEventArgs e) => Close();

    private async void CheckUpdates_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            HeaderSubtitle.Text = "Checking GitHub for updates…";
            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("BeyondTheGate-Updater/1.0");
            var json = await http.GetStringAsync("https://github.com/marvie672/BEYOND_THE_GATE/releases/latest/download/latest.json");
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var tag = root.GetProperty("tag_name").GetString() ?? "v0.0.0";
            var current = Assembly.GetExecutingAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString()
                ?? "0.0.0";
            if (!ReleaseVersionPolicy.IsNewerRelease(tag, current))
            {
                HeaderSubtitle.Text = "You are using the latest version.";
                MessageBox.Show($"BEYOND THE GATE is up to date.\\nInstalled: {current}", "Updates", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            string? packageUrl = null, hashUrl = null, updaterUrl = null, updaterHashUrl = null;
            foreach (var asset in root.GetProperty("assets").EnumerateArray())
            {
                var name = asset.GetProperty("name").GetString() ?? "";
                if (name.Equals("BeyondTheGate-win-x64.zip", StringComparison.OrdinalIgnoreCase)) packageUrl = asset.GetProperty("browser_download_url").GetString();
                if (name.Equals("BeyondTheGate-win-x64.sha256", StringComparison.OrdinalIgnoreCase)) hashUrl = asset.GetProperty("browser_download_url").GetString();
                if (name.Equals("BeyondTheGate.Updater.exe", StringComparison.OrdinalIgnoreCase)) updaterUrl = asset.GetProperty("browser_download_url").GetString();
                if (name.Equals("BeyondTheGate.Updater.exe.sha256", StringComparison.OrdinalIgnoreCase)) updaterHashUrl = asset.GetProperty("browser_download_url").GetString();
            }
            if (packageUrl is null || hashUrl is null || updaterUrl is null || updaterHashUrl is null)
                throw new InvalidDataException("The release is missing the Windows package, package checksum, updater executable, or updater checksum.");

            packageUrl = ReleaseAssetUrlValidator.Validate(packageUrl, tag, "BeyondTheGate-win-x64.zip").AbsoluteUri;
            hashUrl = ReleaseAssetUrlValidator.Validate(hashUrl, tag, "BeyondTheGate-win-x64.sha256").AbsoluteUri;
            updaterUrl = ReleaseAssetUrlValidator.Validate(updaterUrl, tag, "BeyondTheGate.Updater.exe").AbsoluteUri;
            updaterHashUrl = ReleaseAssetUrlValidator.Validate(updaterHashUrl, tag, "BeyondTheGate.Updater.exe.sha256").AbsoluteUri;

            var notes = root.TryGetProperty("body", out var body) ? body.GetString() : "";
            if (MessageBox.Show($"New version available: {tag}\\nInstalled version: {current}\\n\\n{notes}\\n\\nInstall the update now?", "BEYOND THE GATE update", MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes) return;

            // Bootstrap outside the installation folder, but verify the executable itself
            // before replacing or launching it. The hash file is published beside the binary.
            var updaterDir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BeyondTheGate", "Updater");
            Directory.CreateDirectory(updaterDir);
            var updater = System.IO.Path.Combine(updaterDir, "BeyondTheGate.Updater.exe");
            var updaterDownload = updater + ".download";
            try
            {
                var expectedUpdaterHash = await http.GetStringAsync(updaterHashUrl);
                using (var updaterResponse = await http.GetAsync(updaterUrl, HttpCompletionOption.ResponseHeadersRead))
                {
                    updaterResponse.EnsureSuccessStatusCode();
                    const long maximumUpdaterBytes = 256L * 1024 * 1024;
                    if (updaterResponse.Content.Headers.ContentLength is long updaterLength && updaterLength > maximumUpdaterBytes)
                        throw new InvalidDataException("Updater executable exceeds the 256 MB download limit.");

                    await using var updaterStream = await updaterResponse.Content.ReadAsStreamAsync();
                    await using var updaterFile = new FileStream(updaterDownload, FileMode.Create, FileAccess.Write, FileShare.None);
                    var buffer = new byte[64 * 1024];
                    long downloaded = 0;
                    while (true)
                    {
                        var bytesRead = await updaterStream.ReadAsync(buffer.AsMemory());
                        if (bytesRead == 0) break;
                        downloaded += bytesRead;
                        if (downloaded > maximumUpdaterBytes)
                            throw new InvalidDataException("Updater executable exceeded the 256 MB download limit.");
                        await updaterFile.WriteAsync(buffer.AsMemory(0, bytesRead));
                    }
                }

                await using (var updaterFile = File.OpenRead(updaterDownload))
                {
                    var actualHash = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(updaterFile));
                    if (!UpdaterBootstrapIntegrity.MatchesSha256(expectedUpdaterHash, actualHash))
                        throw new InvalidDataException("Updater executable SHA-256 mismatch. The existing updater was not replaced.");
                }

                System.IO.File.Move(updaterDownload, updater, overwrite: true);
            }
            finally
            {
                if (File.Exists(updaterDownload)) File.Delete(updaterDownload);
            }
            var psi = new ProcessStartInfo(updater) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = updaterDir };
            psi.ArgumentList.Add("--install-dir"); psi.ArgumentList.Add(AppContext.BaseDirectory.TrimEnd(System.IO.Path.DirectorySeparatorChar));
            psi.ArgumentList.Add("--package-url"); psi.ArgumentList.Add(packageUrl);
            psi.ArgumentList.Add("--hash-url"); psi.ArgumentList.Add(hashUrl);
            psi.ArgumentList.Add("--process-id"); psi.ArgumentList.Add(Environment.ProcessId.ToString());
            Process.Start(psi);
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            HeaderSubtitle.Text = "Update check failed.";
            MessageBox.Show("Could not check or install updates.\\n\\n" + ex.Message, "Update error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void PopulateVocabularyFilters()
    {
        var categories = VocabularyCatalog.GetCategories(_vocabularyCards);
        VocabularyCategoryFilter.ItemsSource = new[] { "All topics" }.Concat(categories).ToList();
        VocabularyCategoryFilter.SelectedIndex = 0;
        ApplyVocabularyFilters();
    }

    private void VocabularyFilter_Changed(object sender, SelectionChangedEventArgs e) => ApplyVocabularyFilters();
    private void VocabularySearch_Changed(object sender, TextChangedEventArgs e) => ApplyVocabularyFilters();

    private void ApplyVocabularyFilters()
    {
        if (VocabularyCategoryFilter is null || VocabularySearchBox is null) return;
        var category = VocabularyCategoryFilter.SelectedItem as string ?? "All topics";
        var query = VocabularySearchBox.Text.Trim();
        IEnumerable<WordCard> filtered = _vocabularyCards;
        if (!category.Equals("All topics", StringComparison.OrdinalIgnoreCase))
            filtered = filtered.Where(card => card.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
        if (query.Length > 0)
        {
            filtered = filtered.Where(card =>
                card.Word.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                card.Meaning.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                card.Example.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                card.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                card.Synonyms.Any(value => value.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                card.Collocations.Any(value => value.Contains(query, StringComparison.OrdinalIgnoreCase)));
        }
        _visibleVocabularyCards = filtered.ToList();
        VocabularyCountText.Text = $"{_visibleVocabularyCards.Count:N0} / {_vocabularyCards.Count:N0} WORDS";
        _cardIndex = 0;
        ShowCard();
    }

    private DateTime? GetNextReviewAt(WordCard card)
    {
        var key = VocabularyCatalog.Key(card.Word);
        return _store.Data.WordProgress.TryGetValue(key, out var progress)
            ? progress.NextReviewAt
            : card.NextReviewAt;
    }

    private WordProgressData GetWordProgress(WordCard card)
    {
        var key = VocabularyCatalog.Key(card.Word);
        if (_store.Data.WordProgress.TryGetValue(key, out var progress)) return progress;
        progress = new WordProgressData
        {
            CorrectReviews = card.CorrectReviews,
            IncorrectReviews = card.IncorrectReviews,
            LastReviewed = card.LastReviewed,
            NextReviewAt = card.NextReviewAt,
            ReviewIntervalDays = card.ReviewIntervalDays
        };
        _store.Data.WordProgress[key] = progress;
        return progress;
    }

    private void ShowCard()
    {
        var words = _visibleVocabularyCards;
        if (words.Count == 0)
        {
            StudyWord.Text = "No matching words";
            StudyExample.Text = "";
            StudyExtra.Text = "";
            StudyPrompt.Text = "Choose another topic or clear the search.";
            StudyFeedback.Text = "";
            StudyAnswer.Clear();
            _answered = false;
            return;
        }

        // A single linear pass avoids sorting a large content pack on every card transition.
        var now = DateTime.UtcNow;
        var dueIndex = -1;
        var nextIndex = 0;
        var oldestDue = DateTime.MaxValue;
        var nearestFuture = DateTime.MaxValue;
        for (var i = 0; i < words.Count; i++)
        {
            var reviewAt = GetNextReviewAt(words[i]);
            if (reviewAt is null || reviewAt.Value <= now)
            {
                var dueAt = reviewAt ?? DateTime.MinValue;
                if (dueIndex < 0 || dueAt < oldestDue) { dueIndex = i; oldestDue = dueAt; }
            }
            else if (reviewAt.Value < nearestFuture)
            {
                nearestFuture = reviewAt.Value;
                nextIndex = i;
            }
        }

        _cardIndex = dueIndex >= 0 ? dueIndex : nextIndex;
        var card = words[_cardIndex];
        var nextReview = GetNextReviewAt(card);
        StudyWord.Text = card.Word;
        StudyExample.Text = card.Example;
        var extra = new List<string>();
        if (card.Synonyms.Count > 0) extra.Add("SYNONYMS: " + string.Join(" · ", card.Synonyms));
        if (card.Collocations.Count > 0) extra.Add("COLLOCATIONS: " + string.Join(" · ", card.Collocations));
        StudyExtra.Text = string.Join("\n", extra);
        StudyPrompt.Text = nextReview is null || nextReview <= now
            ? $"{card.Category.ToUpperInvariant()} · {card.Level} · DUE FOR REVIEW"
            : $"{card.Category.ToUpperInvariant()} · {card.Level} · NEXT REVIEW {nextReview.Value.ToLocalTime():dd MMM yyyy}";
        StudyAnswer.Text = "";
        StudyFeedback.Text = "";
        _answered = false;
    }

    private static string NormalizeVocabularyAnswer(string value)
    {
        var cleaned = string.Join(" ", value.Trim().ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return cleaned.Trim(' ', '.', ',', ';', ':', '!', '?', '—', '-', '(', ')', '[', ']', '"');
    }
    private void VocabularyAi_Click(object sender, RoutedEventArgs e)
    {
        if (_visibleVocabularyCards.Count == 0 || _cardIndex < 0 || _cardIndex >= _visibleVocabularyCards.Count)
        {
            StudyFeedback.Text = "Choose a vocabulary word first.";
            return;
        }

        var card = _visibleVocabularyCards[_cardIndex];
        var prompt = $"""
        Act as an IELTS-focused English vocabulary tutor for a learner around B1-B2 level.
        Teach the word "{card.Word}" (level: {card.Level}, topic: {card.Category}).
        Meaning supplied by the app: {card.Meaning}
        Example supplied by the app: {card.Example}
        Synonyms: {string.Join(", ", card.Synonyms)}
        Collocations: {string.Join(", ", card.Collocations)}

        Explain the meaning in clear, natural English and briefly in Russian.
        Explain the difference between this word and its closest synonym when useful.
        Give two original IELTS-relevant example sentences and point out one common usage mistake.
        Finish with one short contextual question so the learner can actively use the word.
        Do not invent meanings that conflict with the supplied definition.
        """;
        OpenAiTutorWithPrompt(prompt);
    }

    private void CheckAnswer_Click(object s,RoutedEventArgs e)
    {
        if(_answered) { StudyFeedback.Text="Already checked. Move to the next card."; return; }
        var c=_visibleVocabularyCards[_cardIndex];
        var answer=StudyAnswer.Text.Trim();
        if(answer.Length==0) { StudyFeedback.Text="Write the meaning first."; return; }
        var progress = GetWordProgress(c);
        // Accept complete translation variants, not loose substrings that can reward accidental matches.
        var normalizedAnswer = NormalizeVocabularyAnswer(answer);
        var accepted = c.Meaning.Split([';', ',', '/'], StringSplitOptions.RemoveEmptyEntries)
            .Concat(c.AcceptedAnswers)
            .Select(NormalizeVocabularyAnswer)
            .Where(value => value.Length > 0);
        bool correct = accepted.Contains(normalizedAnswer, StringComparer.OrdinalIgnoreCase);
        if(correct)
        {
            progress.CorrectReviews++;
            progress.LastReviewed = DateTime.UtcNow;
            progress.ReviewIntervalDays = progress.ReviewIntervalDays switch { 0 => 1, 1 => 3, 3 => 7, 7 => 14, _ => Math.Min(30, progress.ReviewIntervalDays * 2) };
            progress.NextReviewAt = DateTime.UtcNow.AddDays(progress.ReviewIntervalDays);
            SyncLegacyWordProgress(c, progress);
            _store.Data.Xp+=5; _store.Data.Tiles+=1;
            StudyFeedback.Text=$"Correct! +5 XP · +1 map tile\nNext review in {progress.ReviewIntervalDays} day(s).\n{c.Word} — {c.Meaning}";
        }
        else
        {
            progress.IncorrectReviews++;
            progress.ReviewIntervalDays = 0;
            progress.NextReviewAt = DateTime.UtcNow.AddDays(1);
            SyncLegacyWordProgress(c, progress);
            StudyFeedback.Text=$"Not quite. Meaning: {c.Meaning}\nThis word returns to review tomorrow.\nExample: {c.Example}";
        }
        _answered=true; _store.Save(); RefreshStats();
    }
    private void SyncLegacyWordProgress(WordCard card, WordProgressData progress)
    {
        // Keep v0.9.2 custom/seed cards compatible while curated packs store only compact progress.
        var legacy = _store.Data.Words.FirstOrDefault(word => ReferenceEquals(word, card));
        if (legacy is null) return;
        legacy.CorrectReviews = progress.CorrectReviews;
        legacy.IncorrectReviews = progress.IncorrectReviews;
        legacy.LastReviewed = progress.LastReviewed;
        legacy.NextReviewAt = progress.NextReviewAt;
        legacy.ReviewIntervalDays = progress.ReviewIntervalDays;
    }

    private void NextCard_Click(object s,RoutedEventArgs e)
    {
        if(_visibleVocabularyCards.Count==0)return;
        _cardIndex=(_cardIndex+1)%_visibleVocabularyCards.Count; ShowCard();
    }
    private void AddWord_Click(object s,RoutedEventArgs e)
    {
        string w=NewWord.Text.Trim(), m=NewMeaning.Text.Trim(), ex=NewExample.Text.Trim();
        if(w.Length<2||m.Length<2) { MessageBox.Show("Enter an English word and its meaning."); return; }
        if(_vocabularyCards.Any(x=>x.Word.Equals(w,StringComparison.OrdinalIgnoreCase))) { MessageBox.Show("This word is already in your library."); return; }
        var card = new WordCard { Word=w, Meaning=m, Example=ex, Category="Personal Collection", Level="B1" };
        _store.Data.Words.Add(card);
        _vocabularyCards.Add(card);
        NewWord.Clear();NewMeaning.Clear();NewExample.Clear();
        PopulateVocabularyFilters();
        VocabularyCategoryFilter.SelectedItem = "Personal Collection";
        ApplyVocabularyFilters();
        _store.Save();RefreshStats();
        MessageBox.Show("Word added to your personal library.");
    }
    private void GrammarComplete_Click(object s,RoutedEventArgs e)
    {
        if (s is not Button b || b.Tag is not string id) return;

        var topic = _topics.First(t => t.Id == id);
        var quiz = new GrammarQuizView(topic.Id, topic.Title);
        quiz.Completed += passed =>
        {
            GrammarQuizHost.Visibility = Visibility.Collapsed;
            GrammarQuizHost.Content = null;
            GrammarList.Visibility = Visibility.Visible;
            if (!passed) return;

            bool firstCompletion = _store.Data.CompletedGrammar.Add(id);
            if (firstCompletion)
            {
                _store.Data.Xp += 20;
                _store.Data.Tiles += 5;
            }
            _store.Save();
            GrammarList.ItemsSource = _topics.Select(t => new GrammarRow
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                ButtonText = _store.Data.CompletedGrammar.Contains(t.Id) ? "Review lesson / practise" : "Study lesson  →"
            }).ToList();
            RefreshStats();
            if (!firstCompletion)
                MapStatus.Text = "Review complete · no extra XP awarded for repeating a topic.";
        };
        GrammarList.Visibility = Visibility.Collapsed;
        GrammarQuizHost.Content = quiz;
        GrammarQuizHost.Visibility = Visibility.Visible;
    }
}
public sealed class GrammarRow
{
    public string Id {get;set;}="";
    public string Title {get;set;}="";
    public string Description {get;set;}="";
    public string ButtonText {get;set;}="";
}