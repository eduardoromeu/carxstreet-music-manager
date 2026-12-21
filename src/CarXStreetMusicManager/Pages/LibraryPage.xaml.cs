using System.ComponentModel;
using System.Diagnostics;
using CarXStreetMusicManager.Core.Models;
using CarXStreetMusicManager.Services;
using CarXStreetMusicManager.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace CarXStreetMusicManager.Pages;

public sealed partial class LibraryPage : Page
{
    public LibraryViewModel ViewModel { get; } = new();

    public LibraryPage()
    {
        InitializeComponent();
        AddLabel.Text = Loc.Get("AddTracks");
        VerifyLabel.Text = Loc.Get("Verify");
        EditMetadataLabel.Text = Loc.Get("EditMetadata");
        CoverLabel.Text = Loc.Get("ApplyCoverSelected");
        SummaryBar.Title = Loc.Get("NavLibrary");
        FilterHeading.Text = Loc.Get("MatchAnySituation");
        ClearFilterButton.Content = Loc.Get("ClearFilter");
        OpenGameLabel.Text = Loc.Get("OpenGame");
        OpenLibraryLabel.Text = Loc.Get("OpenLibrary");
        foreach (var situation in GameSituations.All)
        {
            var option = new CheckBox
            {
                Content = AppSession.SituationLabel(situation),
                Tag = situation,
                IsChecked = true,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            AutomationProperties.SetAutomationId(option, $"Filter_{situation}");
            option.Click += FilterOption_Click;
            FilterOptions.Children.Add(option);
        }
        UpdateFilterLabel(GameSituations.All.Count);
    }

    private void FilterOption_Click(object sender, RoutedEventArgs e)
    {
        var selected = FilterOptions.Children.OfType<CheckBox>()
            .Where(option => option.IsChecked == true)
            .Select(option => (string)option.Tag)
            .ToArray();
        ViewModel.SetFilter(selected);
        UpdateFilterLabel(selected.Length);
    }

    private void ClearFilter_Click(object sender, RoutedEventArgs e)
    {
        foreach (var option in FilterOptions.Children.OfType<CheckBox>())
        {
            option.IsChecked = true;
        }
        ViewModel.SetFilter(GameSituations.All);
        UpdateFilterLabel(GameSituations.All.Count);
    }

    private void UpdateFilterLabel(int count)
    {
        FilterLabel.Text = ViewModel.IsFilterActive ? $"{Loc.Get("Filter")} ({count})" : Loc.Get("Filter");
        AutomationProperties.SetName(FilterButton, FilterLabel.Text);
        ClearFilterButton.IsEnabled = ViewModel.IsFilterActive;
    }

    private async void AddButton_Click(object sender, RoutedEventArgs e) =>
        await ViewModel.AddTracksCommand.ExecuteAsync(null);

    private void VerifyButton_Click(object sender, RoutedEventArgs e) => ViewModel.VerifyCommand.Execute(null);

    private async void PlayTrack_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: TrackItemViewModel item })
        {
            return;
        }

        if (GetSourceError(item.SourcePath) is { } error)
        {
            await ShowMessageAsync(error);
            return;
        }

        try
        {
            using var player = Process.Start(new ProcessStartInfo(item.SourcePath) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            await ShowMessageAsync(Loc.Format("PlayFailed", item.FileName));
        }
    }

    private TrackRecord[] SelectedTracks() =>
        TrackList.SelectedItems.OfType<TrackItemViewModel>().Select(item => item.Track).ToArray();

    private async void EditButton_Click(object sender, RoutedEventArgs e) =>
        await EditMetadataAsync(SelectedTracks());

    private async void EditTrack_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: TrackItemViewModel item })
        {
            await EditMetadataAsync([item.Track]);
        }
    }

    private async Task EditMetadataAsync(TrackRecord[] tracks)
    {
        if (tracks.Length == 0)
        {
            await ShowMessageAsync(Loc.Get("SelectTrack"));
            return;
        }

        if (tracks.Length == 1 && GetSourceError(tracks[0].SourcePath) is { } error)
        {
            await ShowMessageAsync(error);
            return;
        }

        MetadataDialog dialog;
        try
        {
            dialog = new MetadataDialog(tracks) { XamlRoot = XamlRoot };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                   or TagLib.CorruptFileException or TagLib.UnsupportedFormatException)
        {
            await ShowMessageAsync(Loc.Format("MetadataReadFailed", tracks[0].FileName));
            return;
        }

        // Keep the dialog open until the files and the refreshed selection are ready.
        string? saveError = null;
        dialog.PrimaryButtonClick += async (_, args) =>
        {
            var deferral = args.GetDeferral();
            try
            {
                saveError = await ApplyMetadataAsync(tracks, dialog.Changes);
            }
            finally
            {
                deferral.Complete();
            }
        };
        await dialog.ShowAsync();
        if (saveError is not null)
        {
            await ShowMessageAsync(saveError);
        }
    }

    private static string? GetSourceError(string path)
    {
        if (!Path.IsPathFullyQualified(path) || !File.Exists(path))
        {
            return Loc.Get("HealthMissingSource");
        }

        return GameSituations.IsSupportedAudio(path) ? null : Loc.Get("HealthUnsupportedFormat");
    }

    private async void CoverButton_Click(object sender, RoutedEventArgs e)
    {
        var tracks = SelectedTracks();
        if (tracks.Length == 0)
        {
            await ShowMessageAsync(Loc.Get("SelectTrack"));
            return;
        }

        var image = await PickerService.PickImageAsync();
        if (image is null)
        {
            return;
        }

        var bytes = await File.ReadAllBytesAsync(image);
        var mime = Path.GetExtension(image).Equals(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";
        var error = await ApplyMetadataAsync(tracks, new MetadataChanges(CoverBytes: bytes, CoverMimeType: mime));
        if (error is not null)
        {
            await ShowMessageAsync(error);
        }
    }

    private async Task<string?> ApplyMetadataAsync(TrackRecord[] tracks, MetadataChanges changes)
    {
        var paths = tracks.Select(track => track.SourcePath).ToArray();
        var selectedIds = SelectedTracks().Select(track => track.Id).ToHashSet();
        var session = AppSession.Current;
        IReadOnlyList<string> failed;
        IsEnabled = false;
        try
        {
            failed = await Task.Run(() => session.Metadata.ApplyChanges(paths, changes));
            session.Verify();
            TrackList.SelectedItems.Clear();
            foreach (var item in ViewModel.Tracks.Where(item => selectedIds.Contains(item.Track.Id)))
            {
                TrackList.SelectedItems.Add(item);
            }
        }
        finally
        {
            IsEnabled = true;
        }

        if (failed.Count == 0)
        {
            return null;
        }

        var names = string.Join(Environment.NewLine, failed.Select(Path.GetFileName));
        return Loc.Format("MetadataWriteFailed", failed.Count, paths.Length, names);
    }

    private void OpenLibraryButton_Click(object sender, RoutedEventArgs e) =>
        OpenFolder(AppSession.Current.Settings.LibraryPath);

    private void OpenGameButton_Click(object sender, RoutedEventArgs e) =>
        OpenFolder(AppSession.Current.Settings.CustomMusicPath);

    private static void OpenFolder(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
        }
    }

    private void SituationBox_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox box && box.Tag is string situation)
        {
            box.Content = AppSession.SituationLabel(situation);
        }
    }

    private void Situation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox box || box.DataContext is not TrackItemViewModel item || box.Tag is not string situation)
        {
            return;
        }

        ViewModel.SetSituation(item, situation, box.IsChecked == true);
    }

    private async Task ShowMessageAsync(string message)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = Loc.Get("AppTitle"),
            Content = message,
            CloseButtonText = Loc.Get("Cancel")
        };
        await dialog.ShowAsync();
    }
}
