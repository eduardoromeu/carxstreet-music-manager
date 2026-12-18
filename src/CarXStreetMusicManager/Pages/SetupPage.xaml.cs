using System.Diagnostics;
using CarXStreetMusicManager.Core.Models;
using CarXStreetMusicManager.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CarXStreetMusicManager.Pages;

public sealed partial class SetupPage : Page
{
    private int _step;
    private ScanResult? _scan;
    private IReadOnlyList<DuplicateGroup> _duplicates = [];
    private readonly Dictionary<string, ComboBox> _conflictBoxes = new(StringComparer.OrdinalIgnoreCase);

    public SetupPage()
    {
        InitializeComponent();
        TitleText.Text = Loc.Get("SetupTitle");
        GameLabel.Text = Loc.Get("SetupGamePath");
        DetectButton.Content = Loc.Get("SetupDetect");
        BrowseGameButton.Content = Loc.Get("Browse");
        DeveloperButton.Content = Loc.Get("OpenDeveloperSettings");
        DuplicateTitle.Text = Loc.Get("DuplicateTitle");
        DuplicateHelp.Text = Loc.Get("DuplicateHelp");
        UnifyOption.Content = Loc.Get("UnifyDuplicates");
        KeepCopiesOption.Content = Loc.Get("KeepCopies");
        StorageTitle.Text = Loc.Get("StorageTitle");
        MoveOption.Content = Loc.Get("MoveLibrary");
        KeepOption.Content = Loc.Get("KeepOriginal");
        LibraryBox.PlaceholderText = Loc.Get("LibraryPath");
        BrowseLibraryButton.Content = Loc.Get("Browse");
        WarningBar.Message = Loc.Get("LinkWarning");
        BackButton.Content = Loc.Get("Back");
        NextButton.Content = Loc.Get("Continue");
        UpdateSymlinkBar();

        var detected = AppSession.Current.GameLocator.TryFindGamePath();
        if (detected is not null)
        {
            GameBox.Text = detected;
        }
    }

    private void UpdateSymlinkBar()
    {
        var status = AppSession.Current.Symlinks.Check();
        SymlinkBar.Severity = status.CanCreateSymlink ? InfoBarSeverity.Success : InfoBarSeverity.Warning;
        SymlinkBar.Title = Loc.Get("RecheckSymlink");
        SymlinkBar.Message = status.CanCreateSymlink ? Loc.Get("HealthOk") : Loc.Get("SymlinkMissing");
        DeveloperButton.Visibility = status.CanCreateSymlink ? Visibility.Collapsed : Visibility.Visible;
    }

    private void DeveloperButton_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("ms-settings:developers") { UseShellExecute = true });

    private void DetectButton_Click(object sender, RoutedEventArgs e)
    {
        var detected = AppSession.Current.GameLocator.TryFindGamePath();
        if (detected is not null)
        {
            GameBox.Text = detected;
        }
    }

    private async void BrowseGameButton_Click(object sender, RoutedEventArgs e)
    {
        var path = await PickerService.PickFolderAsync();
        if (path is not null)
        {
            GameBox.Text = path;
        }
    }

    private async void BrowseLibraryButton_Click(object sender, RoutedEventArgs e)
    {
        var path = await PickerService.PickFolderAsync();
        if (path is not null)
        {
            LibraryBox.Text = path;
        }
    }

    private void StorageChoice_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        LibraryRow.Visibility = MoveOption.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (_step == 0)
        {
            return;
        }

        _step--;
        ShowStep();
    }

    private async void NextButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_step == 0)
            {
                if (!TryScan())
                {
                    return;
                }

                _step = _duplicates.Count > 0 ? 1 : 2;
                ShowStep();
                return;
            }

            if (_step == 1)
            {
                if (!ConflictsResolved())
                {
                    await ShowErrorAsync(Loc.Get("ConflictChoice"));
                    return;
                }

                _step = 2;
                ShowStep();
                return;
            }

            await FinishAsync();
        }
        catch (Exception ex)
        {
            await ShowErrorAsync(ex.Message);
        }
    }

    private bool TryScan()
    {
        var locator = AppSession.Current.GameLocator;
        var input = GameBox.Text.Trim();
        if (!locator.IsValidGamePath(input) && !locator.IsValidCustomMusicPath(input))
        {
            ScanBar.IsOpen = true;
            ScanBar.Severity = InfoBarSeverity.Error;
            ScanBar.Message = Loc.Get("SetupGamePath");
            return false;
        }

        var custom = locator.ResolveCustomMusicPath(input);
        _scan = AppSession.Current.Scanner.Scan(custom);
        _duplicates = AppSession.Current.Duplicates.FindDuplicates(_scan);
        ScanBar.IsOpen = true;
        ScanBar.Severity = InfoBarSeverity.Informational;
        ScanBar.Message = Loc.Format("ScanSummary", _scan.RealFileCount, _scan.LinkCount, _scan.BrokenLinkCount);
        BuildConflictUi();
        return true;
    }

    private void BuildConflictUi()
    {
        ConflictPanel.Children.Clear();
        _conflictBoxes.Clear();
        foreach (var group in _duplicates.Where(g => !g.SameContent))
        {
            var box = new ComboBox { Header = $"{Loc.Get("ConflictChoice")}: {group.FileName}", Width = 520 };
            foreach (var file in group.Files)
            {
                box.Items.Add(new ComboBoxItem { Content = file.Path, Tag = file.Path });
            }

            box.SelectedIndex = 0;
            _conflictBoxes[group.FileName] = box;
            ConflictPanel.Children.Add(box);
        }
    }

    private bool ConflictsResolved() =>
        _conflictBoxes.Values.All(box => box.SelectedItem is ComboBoxItem);

    private void ShowStep()
    {
        GameStep.Visibility = _step == 0 ? Visibility.Visible : Visibility.Collapsed;
        DuplicateStep.Visibility = _step == 1 ? Visibility.Visible : Visibility.Collapsed;
        StorageStep.Visibility = _step == 2 ? Visibility.Visible : Visibility.Collapsed;
        NextButton.Content = _step == 2 ? Loc.Get("Finish") : Loc.Get("Continue");
        BackButton.IsEnabled = _step > 0;
    }

    private async Task FinishAsync()
    {
        if (_scan is null)
        {
            return;
        }

        var move = MoveOption.IsChecked == true;
        if (move && string.IsNullOrWhiteSpace(LibraryBox.Text))
        {
            await ShowErrorAsync(Loc.Get("LibraryPath"));
            return;
        }

        var request = new ImportRequest
        {
            CustomMusicPath = _scan.CustomMusicPath,
            DuplicateDecision = KeepCopiesOption.IsChecked == true ? DuplicateDecision.KeepCopies : DuplicateDecision.UnifyIdentical,
            LibraryMode = move ? LibraryMode.ExternalLibrary : LibraryMode.KeepOriginal,
            LibraryPath = move ? LibraryBox.Text.Trim() : _scan.CustomMusicPath,
            ConflictChoices = _conflictBoxes.ToDictionary(
                pair => pair.Key,
                pair => ((ComboBoxItem)pair.Value.SelectedItem!).Tag!.ToString()!,
                StringComparer.OrdinalIgnoreCase)
        };

        var result = AppSession.Current.Importer.Apply(request);
        var settings = AppSession.Current.Settings;
        settings.CustomMusicPath = _scan.CustomMusicPath;
        settings.GamePath = AppSession.Current.GameLocator.ResolveGamePath(_scan.CustomMusicPath) ?? Path.GetDirectoryName(_scan.CustomMusicPath);
        settings.LibraryPath = result.LibraryPath;
        settings.LibraryMode = result.LibraryMode;
        settings.SetupCompleted = true;
        AppSession.Current.ReplaceCatalog(result.Catalog);
        AppSession.Current.Verify();

        if (App.Window is MainWindow window)
        {
            window.NavigateToShell();
        }
    }

    private async Task ShowErrorAsync(string message)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = Loc.Get("ImportFailed"),
            Content = message,
            CloseButtonText = Loc.Get("Cancel")
        };
        await dialog.ShowAsync();
    }
}
