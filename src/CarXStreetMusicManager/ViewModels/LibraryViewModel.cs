using System.Collections.ObjectModel;
using CarXStreetMusicManager.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CarXStreetMusicManager.ViewModels;

public partial class LibraryViewModel : ObservableObject
{
    public ObservableCollection<TrackItemViewModel> Tracks { get; } = [];

    [ObservableProperty] public partial TrackItemViewModel? SelectedTrack { get; set; }
    [ObservableProperty] public partial string Summary { get; set; } = string.Empty;

    public LibraryViewModel()
    {
        Reload();
        AppSession.Current.Changed += (_, _) => Reload();
    }

    public void Reload()
    {
        var selectedId = SelectedTrack?.Track.Id;
        Tracks.Clear();
        foreach (var track in AppSession.Current.Catalog.Tracks.OrderBy(t => t.FileName, StringComparer.OrdinalIgnoreCase))
        {
            Tracks.Add(new TrackItemViewModel(track));
        }

        SelectedTrack = Tracks.FirstOrDefault(t => t.Track.Id == selectedId) ?? Tracks.FirstOrDefault();
        var problems = Tracks.Count(t => t.HasProblem);
        Summary = problems == 0 ? Loc.Get("NoIssues") : Loc.Format("IssuesFound", problems);
    }

    public void SetSituation(TrackItemViewModel item, string situation, bool enabled)
    {
        AppSession.Current.Library.SetSituation(AppSession.Current.Catalog, AppSession.Current.Settings, item.Track, situation, enabled);
        AppSession.Current.Save();
        AppSession.Current.Verify();
    }

    [RelayCommand]
    private async Task AddTracksAsync()
    {
        var files = await PickerService.PickAudioFilesAsync();
        foreach (var file in files)
        {
            AppSession.Current.Library.AddTrack(AppSession.Current.Catalog, AppSession.Current.Settings, file);
        }

        AppSession.Current.Save();
        AppSession.Current.Verify();
    }

    [RelayCommand]
    private void Verify() => AppSession.Current.Verify();
}
