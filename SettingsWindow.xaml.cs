using System.Collections.ObjectModel;
using System.Windows;
using StreemDask.Models;
using StreemDask.Services;

namespace StreemDask;

public partial class SettingsWindow : Window
{
    public ObservableCollection<AppEntry> EditedApps { get; } = [];

    public SettingsWindow(IEnumerable<AppEntry> apps)
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowTheme.ApplyDarkTitleBar(this);
        foreach (var app in apps) EditedApps.Add(app.Copy());
        foreach (var app in EditedApps) _ = SvgIconLoader.LoadIntoAsync(app);
        AppsList.ItemsSource = EditedApps;
        if (EditedApps.Count > 0) AppsList.SelectedIndex = 0;
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (EditedApps.Count >= LauncherStore.MaximumApps)
        {
            MessageBox.Show(this, $"The launcher supports up to {LauncherStore.MaximumApps} apps. Remove an app before adding another.",
                "Launcher is full", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var app = new AppEntry
        {
            Name = "New app",
            Subtitle = "Application",
            Shortcut = "APP",
            Icon = "https://www.google.com/s2/favicons?domain=example.com&sz=128",
            Target = "https://"
        };
        EditedApps.Add(app);
        AppsList.SelectedItem = app;
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (AppsList.SelectedItem is not AppEntry app) return;
        var index = AppsList.SelectedIndex;
        EditedApps.Remove(app);
        if (EditedApps.Count > 0) AppsList.SelectedIndex = Math.Min(index, EditedApps.Count - 1);
    }

    private void RestoreDefaults_Click(object sender, RoutedEventArgs e)
    {
        EditedApps.Clear();
        foreach (var app in LauncherStore.CreateDefaults()) EditedApps.Add(app);
        AppsList.SelectedIndex = 0;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (EditedApps.Count > LauncherStore.MaximumApps)
        {
            MessageBox.Show(this, $"Keep the launcher to {LauncherStore.MaximumApps} apps or fewer.",
                "Too many apps", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    private void AppsList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e) { }
}
