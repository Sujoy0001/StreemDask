using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using StreemDask.Models;
using StreemDask.Services;

namespace StreemDask;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly LauncherStore _store = new();
    private double _tileWidth = 120;
    private double _tileHeight = 120;

    public ObservableCollection<AppEntry> Apps { get; } = [];
    public ObservableCollection<AppEntry> DeckApps { get; } = [];
    public ICollectionView AppsView { get; }

    public double TileWidth => _tileWidth;
    public double TileHeight => _tileHeight;
    public double LogoSize => Math.Clamp(Math.Min(TileWidth, TileHeight) * 0.24, 20, 56);
    public double LabelSize => Math.Clamp(Math.Min(TileWidth, TileHeight) * 0.10, 9, 14);

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowTheme.ApplyDarkTitleBar(this);
        foreach (var entry in _store.Load()) Apps.Add(entry);
        RebuildDeckApps();
        AppsView = CollectionViewSource.GetDefaultView(DeckApps);
        DataContext = this;
        UpdateDeckLayout(DeckItems.ActualWidth, DeckItems.ActualHeight);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private async void AppTile_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not AppEntry entry) return;
        if (string.Equals(entry.Target, "action:settings", StringComparison.OrdinalIgnoreCase))
        {
            OpenSettings();
            return;
        }

        if (entry.Target.StartsWith("action:", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                SystemActionService.Execute(entry.Target);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Couldn't run {entry.Name}.\n\n{ex.Message}",
                    "Couldn't run action", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            return;
        }

        try
        {
            await AppLauncher.OpenAsync(entry.Target, entry.Arguments);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                $"Couldn't open {entry.Name}.\n\nCheck that the app is installed and its launch target is correct.\n\n{ex.Message}",
                "Couldn't open app", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void DeckItems_SizeChanged(object sender, SizeChangedEventArgs e) =>
        UpdateDeckLayout(e.NewSize.Width, e.NewSize.Height);

    private void UpdateDeckLayout(double width, double height)
    {
        var tileGrid = FindVisualChild<WrapPanel>(DeckItems);
        if (tileGrid is null || width <= 0 || height <= 0) return;

        var itemCount = Math.Max(1, AppsView.Cast<object>().Count());
        const int columns = 8;
        var rows = Math.Max(4, (int)Math.Ceiling((double)itemCount / columns));
        var cellWidth = width / columns;
        var cellHeight = height / rows;
        var tileWidth = Math.Max(72, cellWidth - 4);
        var tileHeight = Math.Max(72, cellHeight - 4);
        tileGrid.ItemWidth = cellWidth;
        tileGrid.ItemHeight = cellHeight;
        tileGrid.Width = width;
        tileGrid.Height = height;
        if (Math.Abs(_tileWidth - tileWidth) < 0.5 && Math.Abs(_tileHeight - tileHeight) < 0.5) return;

        _tileWidth = tileWidth;
        _tileHeight = tileHeight;
        OnPropertyChanged(nameof(TileWidth));
        OnPropertyChanged(nameof(TileHeight));
        OnPropertyChanged(nameof(LogoSize));
        OnPropertyChanged(nameof(LabelSize));
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match) return match;
            var descendant = FindVisualChild<T>(child);
            if (descendant is not null) return descendant;
        }

        return null;
    }

    private void RebuildDeckApps()
    {
        DeckApps.Clear();
        foreach (var app in Apps) DeckApps.Add(app);

        if (!DeckApps.Any(app => app.Target.Equals("ms-screenclip:", StringComparison.OrdinalIgnoreCase)))
        {
            DeckApps.Add(new AppEntry
            {
                Name = "Screenshot",
                Subtitle = "Screen capture",
                Shortcut = "SYSTEM",
                Icon = Path.Combine(AppContext.BaseDirectory, "Assets", "Icons", "screenshot.svg"),
                Target = "ms-screenclip:"
            });
        }

        if (!DeckApps.Any(app => app.Target.Equals("action:settings", StringComparison.OrdinalIgnoreCase)))
        {
            DeckApps.Add(new AppEntry
            {
                Name = "Settings",
                Subtitle = "Launcher settings",
                Shortcut = "SYSTEM",
                Icon = Path.Combine(AppContext.BaseDirectory, "Assets", "Icons", "settings.svg"),
                Target = "action:settings"
            });
        }

        AddSystemAction("Mute", "mute.svg", "action:mute");
        AddSystemAction("Video", "video.svg", "action:camera");
        AddSystemAction("Sound-", "sound-down.svg", "action:sound-down");
        AddSystemAction("Sound+", "sound-up.svg", "action:sound-up");
        AddSystemAction("Bright-", "brightness-down.svg", "action:brightness-down");
        AddSystemAction("Bright+", "brightness-up.svg", "action:brightness-up");
        AddSystemAction("Win Lock", "lock.svg", "action:lock");
        AddSystemAction("Sleep", "sleep.svg", "action:sleep");

        foreach (var app in DeckApps)
        {
            ApplyTileAppearance(app);
            _ = SvgIconLoader.LoadIntoAsync(app);
        }
    }

    private void AddSystemAction(string name, string iconFile, string target) => DeckApps.Add(new AppEntry
    {
        Name = name,
        Subtitle = name,
        Shortcut = "SYSTEM",
        Icon = Path.Combine(AppContext.BaseDirectory, "Assets", "Icons", iconFile),
        Target = target
    });

    private static void ApplyTileAppearance(AppEntry app)
    {
        var (tileColor, labelColor) = app.Name switch
        {
            "VS Code" => ("#1557D4", "#F3F5F7"),
            "PyCharm" => ("#4C2DA8", "#F3F5F7"),
            "IntelliJ IDEA" => ("#4B2AA6", "#F3F5F7"),
            "GitHub" => ("#1557D4", "#F3F5F7"),
            "Terminal" => ("#181B20", "#F3F5F7"),
            "PowerShell" => ("#1557D4", "#F3F5F7"),
            "Docker" => ("#244E6D", "#F3F5F7"),
            "Postman" => ("#171A1E", "#F3F5F7"),
            "pgAdmin" => ("#315A76", "#F3F5F7"),
            "MongoDB" => ("#0F684B", "#F3F5F7"),
            "Vercel" => ("#15181C", "#F3F5F7"),
            "Render" => ("#512EAC", "#F3F5F7"),
            "Chrome" => ("#E6E8EB", "#121519"),
            "Brave" => ("#171A1E", "#F3F5F7"),
            "ChatGPT" => ("#106549", "#F3F5F7"),
            "Claude" => ("#202327", "#F3F5F7"),
            "YouTube" or "YT Music" => ("#AD293A", "#F3F5F7"),
            "LeetCode" => ("#171A1E", "#F3F5F7"),
            "WhatsApp" => ("#0B6347", "#F3F5F7"),
            "Telegram" => ("#1557D4", "#F3F5F7"),
            "File Mgr" => ("#2B536F", "#F3F5F7"),
            "Win Lock" => ("#28516C", "#F3F5F7"),
            "Sleep" => ("#B98218", "#211A0E"),
            _ => ("#171A1E", "#F3F5F7")
        };

        var baseColor = (Color)ColorConverter.ConvertFromString(tileColor);
        var topColor = Blend(baseColor, Colors.White, 0.18);
        var bottomColor = Blend(baseColor, Colors.Black, 0.24);
        var brush = new LinearGradientBrush(topColor, bottomColor, new Point(0, 0), new Point(0, 1));
        brush.Freeze();
        app.TileBrush = brush;
        app.LabelColor = labelColor;
    }

    private static Color Blend(Color source, Color destination, double amount) => Color.FromRgb(
        (byte)Math.Clamp(source.R + (destination.R - source.R) * amount, 0, 255),
        (byte)Math.Clamp(source.G + (destination.G - source.G) * amount, 0, 255),
        (byte)Math.Clamp(source.B + (destination.B - source.B) * amount, 0, 255));

    private void OpenSettings()
    {
        var dialog = new SettingsWindow(Apps) { Owner = this };
        if (dialog.ShowDialog() != true) return;

        Apps.Clear();
        foreach (var entry in dialog.EditedApps) Apps.Add(entry);
        RebuildDeckApps();
        UpdateDeckLayout(DeckItems.ActualWidth, DeckItems.ActualHeight);

        try
        {
            _store.Save(Apps);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"The launcher changed, but settings couldn't be saved.\n\n{ex.Message}",
                "Settings not saved", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == System.Windows.Input.Key.S &&
            (System.Windows.Input.Keyboard.Modifiers & (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Alt)) ==
            (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Alt))
        {
            OpenSettings();
            e.Handled = true;
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
