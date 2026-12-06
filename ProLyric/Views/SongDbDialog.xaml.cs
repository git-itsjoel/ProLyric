using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using ProLyric.Models;
using ProLyric.Services;

namespace ProLyric.Views;

public partial class SongDbDialog : Window
{
    public sealed record SongDbListItem(SongDbSongSummary Summary, bool IsInLibrary)
    {
        public string DisplayTitle => Summary.DisplayTitle;
    }

    private readonly SettingsService _settingsService;
    private readonly SongLibraryDbService? _libraryDb;
    private readonly HashSet<string> _libraryTitleIndex;
    private readonly LyricParserService _parser = new();
    private SongDbService? _dbService;
    private bool _isInitialized;

    public string ResultTitle { get; private set; } = string.Empty;
    public string ResultSongNumber { get; private set; } = string.Empty;
    public string ResultManglishTitle { get; private set; } = string.Empty;
    public IReadOnlyList<LyricSlide> ResultSlides { get; private set; } = [];
    public LanguageMode ResultMode { get; private set; } = LanguageMode.Dual;

    public SongDbDialog(SettingsService settingsService, SongLibraryDbService? libraryDb = null)
    {
        InitializeComponent();
        WindowThemeHelper.Attach(this);
        _settingsService = settingsService;
        _libraryDb = libraryDb;
        _libraryTitleIndex = _libraryDb?.BuildNormalizedTitleIndex() ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        LoadImportPreferences();
        CmbLanguage.SelectionChanged += OnImportOptionChanged;
        RbParagraph.Checked += OnImportOptionChanged;
        RbLineCount.Checked += OnImportOptionChanged;
        _isInitialized = true;

        Loaded += OnLoaded;
        Closed += (_, _) => _dbService?.Dispose();
    }

    private void LoadImportPreferences()
    {
        CmbLanguage.SelectedIndex = _settingsService.Current.SongDbLanguageChoice switch
        {
            SongDbLanguageChoice.PrimaryOnly => 1,
            SongDbLanguageChoice.SecondaryOnly => 2,
            _ => 0
        };

        var savedMode = _settingsService.Current.SongDbSplitMode;
        int savedLines = _settingsService.Current.SongDbLinesPerSlide > 0
            ? _settingsService.Current.SongDbLinesPerSlide
            : 4;

        RbLineCount.IsChecked = savedMode == SplitMode.ByLineCount;
        RbParagraph.IsChecked = savedMode != SplitMode.ByLineCount;
        TxtLinesPerSlide.Text = savedLines.ToString();
    }

    private void OnImportOptionChanged(object sender, RoutedEventArgs e)
    {
        if (!_isInitialized)
            return;

        SaveImportPreferences();
    }

    private void SaveImportPreferences()
    {
        var langChoice = GetSelectedLanguageChoice();
        var splitMode = RbLineCount.IsChecked == true ? SplitMode.ByLineCount : SplitMode.ByParagraph;
        int linesPerSlide = int.TryParse(TxtLinesPerSlide.Text, out int lps) && lps > 0
            ? lps
            : (_settingsService.Current.SongDbLinesPerSlide > 0 ? _settingsService.Current.SongDbLinesPerSlide : 4);

        _settingsService.Update(s =>
        {
            s.SongDbLanguageChoice = langChoice;
            s.SongDbSplitMode = splitMode;
            s.SongDbLinesPerSlide = linesPerSlide;
        });
    }

    private SongDbLanguageChoice GetSelectedLanguageChoice() => CmbLanguage.SelectedIndex switch
    {
        1 => SongDbLanguageChoice.PrimaryOnly,
        2 => SongDbLanguageChoice.SecondaryOnly,
        _ => SongDbLanguageChoice.Both
    };

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        string path = _settingsService.Current.SongDbPath;
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
        {
            LoadDb(path);
        }
        else
        {
            TxtDbPath.Text = "No database connected";
            BtnChangeDb.Content = "+ Add SongDB...";
            if (BrdNoDbNotice is not null) BrdNoDbNotice.Visibility = Visibility.Visible;
            PromptSelectDb();
        }

        FocusSearchBox();
    }

    private void FocusSearchBox()
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            TxtSearch.Focus();
            Keyboard.Focus(TxtSearch);
            TxtSearch.CaretIndex = TxtSearch.Text.Length;
        });
    }

    private void PromptSelectDb()
    {
        var dlg = new OpenFileDialog
        {
            Title = "Select SongDB Database File",
            Filter = "Song Database Files (*.db;*.sqlite;*.xml)|*.db;*.sqlite;*.xml|All Files (*.*)|*.*"
        };

        if (dlg.ShowDialog() == true)
        {
            _settingsService.Update(s => s.SongDbPath = dlg.FileName);
            LoadDb(dlg.FileName);
        }
        else if (string.IsNullOrEmpty(_settingsService.Current.SongDbPath) || !File.Exists(_settingsService.Current.SongDbPath))
        {
            TxtDbPath.Text = "No database connected";
            BtnChangeDb.Content = "+ Add SongDB...";
            if (BrdNoDbNotice is not null) BrdNoDbNotice.Visibility = Visibility.Visible;
        }
    }

    private void LoadDb(string path)
    {
        try
        {
            _dbService?.Dispose();
            _dbService = new SongDbService(path);
            _dbService.Open();

            TxtDbPath.Text = Path.GetFileName(path);
            TxtDbPath.ToolTip = path;
            BtnChangeDb.Content = "Change DB...";
            if (BrdNoDbNotice is not null) BrdNoDbNotice.Visibility = Visibility.Collapsed;

            PerformSearch("");
            FocusSearchBox();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not open SongDB database:\n{ex.Message}", "SongDB Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnChangeDbClick(object sender, RoutedEventArgs e)
    {
        PromptSelectDb();
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        PerformSearch(TxtSearch.Text.Trim());
    }

    private void OnSearchClick(object sender, RoutedEventArgs e)
    {
        PerformSearch(TxtSearch.Text.Trim());
    }

    private void PerformSearch(string query)
    {
        if (_dbService is null) return;
        try
        {
            var songs = _dbService.SearchSongs(query);
            var items = songs
                .Select(s => new SongDbListItem(s, SongLibraryDbService.IsSongInLibrary(s, _libraryTitleIndex)))
                .ToList();

            LstSongs.ItemsSource = items;
            if (items.Count > 0)
            {
                LstSongs.SelectedIndex = 0;
                LstSongs.ScrollIntoView(items[0]);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Search error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnSongSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LstSongs.SelectedItem is not SongDbListItem item || _dbService is null)
        {
            TxtPreviewTitle.Text = "Select a song to preview";
            TxtPreviewPrimary.Text = "";
            TxtPreviewSecondary.Text = "";
            BrdPreviewInLibrary.Visibility = Visibility.Collapsed;
            return;
        }

        var summary = item.Summary;
        BrdPreviewInLibrary.Visibility = item.IsInLibrary ? Visibility.Visible : Visibility.Collapsed;

        try
        {
            var content = _dbService.LoadSong(summary.Id, SongDbLanguageChoice.Both);
            if (content is not null)
            {
                TxtPreviewTitle.Text = summary.DisplayTitle;
                TxtPreviewPrimary.Text = content.PrimaryLyrics;
                TxtPreviewSecondary.Text = content.SecondaryLyrics;
                TxtPreviewPrimary.ScrollToHome();
                TxtPreviewSecondary.ScrollToHome();
            }
        }
        catch { }
    }

    private void OnLoadSongClick(object sender, RoutedEventArgs e)
    {
        if (LstSongs.SelectedItem is not SongDbListItem item || _dbService is null)
        {
            MessageBox.Show("Please select a song first.", "No Song Selected", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var summary = item.Summary;

        var langChoice = GetSelectedLanguageChoice();

        var content = _dbService.LoadSong(summary.Id, langChoice);
        if (content is null)
        {
            MessageBox.Show("Could not load song content.", "Load Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        bool byLineCount = RbLineCount.IsChecked == true;
        int linesPerSlide = int.TryParse(TxtLinesPerSlide.Text, out int lps) && lps > 0 ? lps : 4;
        SaveImportPreferences();

        ResultTitle = !string.IsNullOrWhiteSpace(content.Title) ? content.Title : summary.Title;
        ResultSongNumber = summary.SongNumber?.Trim() ?? string.Empty;

        if (langChoice == SongDbLanguageChoice.PrimaryOnly)
        {
            ResultMode = LanguageMode.Single;
            ResultSlides = byLineCount
                ? _parser.ParseByLineCount(content.PrimaryLyrics, linesPerSlide)
                : _parser.ParseByParagraph(content.PrimaryLyrics);
        }
        else if (langChoice == SongDbLanguageChoice.SecondaryOnly)
        {
            ResultMode = LanguageMode.Single;
            ResultSlides = byLineCount
                ? _parser.ParseByLineCount(content.SecondaryLyrics, linesPerSlide)
                : _parser.ParseByParagraph(content.SecondaryLyrics);
        }
        else // Both
        {
            ResultMode = LanguageMode.Dual;
            var s1 = byLineCount
                ? _parser.ParseByLineCount(content.PrimaryLyrics, linesPerSlide)
                : _parser.ParseByParagraph(content.PrimaryLyrics);

            var s2 = byLineCount
                ? _parser.ParseByLineCount(content.SecondaryLyrics, linesPerSlide)
                : _parser.ParseByParagraph(content.SecondaryLyrics);

            int count = Math.Max(s1.Count, s2.Count);
            var merged = new List<LyricSlide>(count);
            for (int i = 0; i < count; i++)
            {
                var slide1 = i < s1.Count ? s1[i] : null;
                var slide2 = i < s2.Count ? s2[i] : null;

                merged.Add(new LyricSlide
                {
                    SortOrder = i,
                    GroupName = slide1?.GroupName ?? slide2?.GroupName ?? string.Empty,
                    Lang1Text = slide1?.Lang1Text ?? string.Empty,
                    Lang2Text = slide2?.Lang1Text ?? string.Empty
                });
            }
            ResultSlides = merged;
        }

        ResultManglishTitle = ResolveManglishTitle(summary, langChoice, ResultSlides);

        DialogResult = true;
        Close();
    }

    private static string ResolveManglishTitle(
        SongDbSongSummary summary,
        SongDbLanguageChoice langChoice,
        IReadOnlyList<LyricSlide> slides)
    {
        if (!string.IsNullOrWhiteSpace(summary.SecondaryTitle))
        {
            if (!MalayalamTransliteratorService.ContainsMalayalam(summary.SecondaryTitle))
                return summary.SecondaryTitle.Trim();

            if (!string.IsNullOrWhiteSpace(summary.Title) &&
                !MalayalamTransliteratorService.ContainsMalayalam(summary.Title))
                return summary.Title.Trim();
        }

        if (langChoice != SongDbLanguageChoice.PrimaryOnly)
        {
            foreach (var slide in slides)
            {
                string candidateText = langChoice == SongDbLanguageChoice.SecondaryOnly
                    ? slide.Lang1Text
                    : slide.Lang2Text;

                if (string.IsNullOrWhiteSpace(candidateText)) continue;

                string firstLine = candidateText
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .FirstOrDefault(l => !string.IsNullOrWhiteSpace(l))
                    ?.Trim() ?? string.Empty;

                if (!string.IsNullOrWhiteSpace(firstLine) &&
                    !MalayalamTransliteratorService.ContainsMalayalam(firstLine))
                {
                    return firstLine;
                }
            }
        }

        return string.Empty;
    }
}
