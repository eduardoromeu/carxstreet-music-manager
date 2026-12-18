using System.Diagnostics;
using CarXStreetMusicManager.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CarXStreetMusicManager.Pages;

public sealed partial class SettingsPage : Page
{
    private bool _ready;

    public SettingsPage()
    {
        InitializeComponent();
        GameLabel.Text = Loc.Get("CustomMusicPath");
        LibraryLabel.Text = Loc.Get("LibraryPath");
        GameBox.Text = AppSession.Current.Settings.CustomMusicPath;
        LibraryBox.Text = AppSession.Current.Settings.LibraryPath;
        LanguageBox.Header = Loc.Get("Language");
        LanguageBox.Items.Add(new ComboBoxItem { Content = Loc.Get("LanguageSystem"), Tag = "" });
        LanguageBox.Items.Add(new ComboBoxItem { Content = "English", Tag = "en-US" });
        LanguageBox.Items.Add(new ComboBoxItem { Content = "Português (Brasil)", Tag = "pt-BR" });
        LanguageBox.SelectedIndex = AppSession.Current.Settings.Language switch
        {
            "en-US" => 1,
            "pt-BR" => 2,
            _ => 0
        };
        CheckButton.Content = Loc.Get("RecheckSymlink");
        DeveloperButton.Content = Loc.Get("OpenDeveloperSettings");
        OpenLibraryButton.Content = Loc.Get("OpenLibrary");
        OpenGameButton.Content = Loc.Get("OpenGame");
        WarningBar.Message = Loc.Get("LinkWarning");
        UpdateSymlinkBar();
        _ready = true;
    }

    private void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || LanguageBox.SelectedItem is not ComboBoxItem item)
        {
            return;
        }

        var language = item.Tag as string;
        AppSession.Current.Settings.Language = string.IsNullOrWhiteSpace(language) ? null : language;
        AppSession.Current.Save();
        AppSession.Current.ApplyLanguage();
        SymlinkBar.Message = Loc.Get("RestartRequired");
    }

    private void CheckButton_Click(object sender, RoutedEventArgs e) => UpdateSymlinkBar();

    private void DeveloperButton_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("ms-settings:developers") { UseShellExecute = true });

    private void OpenLibraryButton_Click(object sender, RoutedEventArgs e) =>
        OpenFolder(AppSession.Current.Settings.LibraryPath);

    private void OpenGameButton_Click(object sender, RoutedEventArgs e) =>
        OpenFolder(AppSession.Current.Settings.CustomMusicPath);

    private void UpdateSymlinkBar()
    {
        var status = AppSession.Current.Symlinks.Check();
        SymlinkBar.Severity = status.CanCreateSymlink ? InfoBarSeverity.Success : InfoBarSeverity.Error;
        SymlinkBar.Title = Loc.Get("RecheckSymlink");
        SymlinkBar.Message = status.CanCreateSymlink ? Loc.Get("HealthOk") : Loc.Get("SymlinkMissing");
    }

    private static void OpenFolder(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
        }
    }
}
