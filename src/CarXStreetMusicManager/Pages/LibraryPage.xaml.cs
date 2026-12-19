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
        AddButton.Content = Loc.Get("AddTracks");
        VerifyButton.Content = Loc.Get("Verify");
        EditButton.Content = Loc.Get("EditMetadata");
        CoverButton.Content = Loc.Get("ApplyCoverSelected");
        SummaryBar.Title = Loc.Get("NavLibrary");
        FilterHeading.Text = Loc.Get("MatchAnySituation");
        ClearFilterButton.Content = Loc.Get("ClearFilter");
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

    private async void EditButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedTrack is null)
        {
            await ShowMessageAsync(Loc.Get("SelectTrack"));
            return;
        }

        var dialog = new MetadataDialog(ViewModel.SelectedTrack.Track)
        {
            XamlRoot = XamlRoot
        };
        await dialog.ShowAsync();
        AppSession.Current.Verify();
    }

    private async void CoverButton_Click(object sender, RoutedEventArgs e)
    {
        var image = await PickerService.PickImageAsync();
        if (image is null)
        {
            return;
        }

        var bytes = await File.ReadAllBytesAsync(image);
        var mime = Path.GetExtension(image).Equals(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";
        foreach (var item in TrackList.SelectedItems.OfType<TrackItemViewModel>())
        {
            if (File.Exists(item.Track.SourcePath))
            {
                AppSession.Current.Metadata.SetCover(item.Track.SourcePath, bytes, mime);
            }
        }

        AppSession.Current.Verify();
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
