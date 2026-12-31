using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MacToPcCast.Core;
using Microsoft.Win32;

namespace MacToPcCast.App;

public partial class MainWindow : Window
{
    private const int MaxLogLines = 500;

    private static readonly Brush Grey = Frozen("#8A9099");
    private static readonly Brush Amber = Frozen("#B26A00");
    private static readonly Brush Green = Frozen("#1A7F37");
    private static readonly Brush Blue = Frozen("#0B57D0");
    private static readonly Brush Red = Frozen("#B42318");

    private readonly SettingsStore _store = new(SettingsStore.DefaultPath);
    private readonly EngineController _engine = new();
    private readonly Queue<string> _log = new();
    private readonly string? _bundledEngine = EngineLocator.FindBundled(AppContext.BaseDirectory);
    private bool _loaded;

    public MainWindow()
    {
        InitializeComponent();

        AppSettings settings = _store.Load();
        PcNameBox.Text = settings.PcName;
        // A saved path that no longer exists falls back to the built-in engine.
        EnginePathBox.Text = _bundledEngine is not null && !System.IO.File.Exists(settings.EnginePath)
            ? string.Empty
            : settings.EnginePath;
        EngineHint.Text = _bundledEngine is not null
            ? "This copy includes its own engine. Only choose a file to try a different one."
            : "This copy has no built-in engine. Choose a uxplay.exe on this PC.";
        _loaded = true;

        // Engine events arrive on background threads.
        _engine.Changed += snapshot => Dispatcher.BeginInvoke(() => Show(snapshot));
        _engine.OutputLine += line => Dispatcher.BeginInvoke(() => AppendLog(line));

        Show(_engine.Current);
    }

    private AppSettings CurrentSettings => new()
    {
        PcName = EngineArguments.NormalizeName(PcNameBox.Text),
        EnginePath = EnginePathBox.Text.Trim().Trim('"'),
    };

    private void OnStartStopClick(object sender, RoutedEventArgs e)
    {
        if (_engine.IsRunning)
        {
            _engine.Stop();
            return;
        }

        AppSettings settings = CurrentSettings;
        string enginePath = settings.EnginePath.Length > 0 ? settings.EnginePath : _bundledEngine ?? string.Empty;
        string? problem = EngineArguments.ValidateName(settings.PcName)
            ?? EngineController.ValidateEnginePath(enginePath);
        if (problem is not null)
        {
            ShowHint(problem);
            return;
        }

        ShowHint(null);
        TrySave(settings);
        _log.Clear();
        LogBox.Clear();
        _engine.Start(
            enginePath,
            EngineArguments.Build(settings),
            EngineLocator.BundleEnvironment(
                enginePath,
                System.IO.Path.GetDirectoryName(SettingsStore.DefaultPath)!,
                Environment.GetEnvironmentVariable("PATH")));
    }

    private void OnBrowseClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose uxplay.exe",
            Filter = "UxPlay engine (uxplay.exe)|uxplay.exe|Programs (*.exe)|*.exe",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(this) == true)
        {
            EnginePathBox.Text = dialog.FileName;
        }
    }

    private void OnSettingChanged(object sender, TextChangedEventArgs e)
    {
        if (_loaded)
        {
            ShowHint(null);
        }
    }

    private void OnCopyLogClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(LogBox.Text);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // Another program is holding the clipboard; the user can try again.
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        TrySave(CurrentSettings);
        // Never leave the engine running without a window to stop it.
        _engine.StopAndWait(TimeSpan.FromSeconds(3));
    }

    private void Show(EngineSnapshot snapshot)
    {
        StatusTitle.Text = StatusText.Title(snapshot);
        StatusDetail.Text = StatusText.Detail(snapshot, CurrentSettings.PcName);
        StatusDot.Fill = snapshot.State switch
        {
            EngineState.Starting => Amber,
            EngineState.Ready => Green,
            EngineState.Connected => Blue,
            EngineState.Error => Red,
            _ => Grey,
        };

        bool running = _engine.IsRunning;
        StartStopButton.Content = running ? "Stop" : "Start";
        StartStopButton.Background = running ? Red : Green;
        PcNameBox.IsEnabled = !running;
        EnginePathBox.IsEnabled = !running;
        BrowseButton.IsEnabled = !running;
        LockedHint.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowHint(string? text)
    {
        SettingsHint.Text = text ?? string.Empty;
        SettingsHint.Visibility = text is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void AppendLog(string line)
    {
        _log.Enqueue(line);
        while (_log.Count > MaxLogLines)
        {
            _log.Dequeue();
        }

        LogBox.Text = string.Join(Environment.NewLine, _log);
        LogBox.ScrollToEnd();
    }

    private void TrySave(AppSettings settings)
    {
        try
        {
            _store.Save(settings);
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            // Settings not saved this time; casting still works.
        }
    }

    private static Brush Frozen(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}
