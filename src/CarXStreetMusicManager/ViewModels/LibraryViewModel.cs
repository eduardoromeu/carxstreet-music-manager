using System.Collections.ObjectModel;
using CarXStreetMusicManager.Core.Models;
using CarXStreetMusicManager.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CarXStreetMusicManager.ViewModels;

public partial class LibraryViewModel : ObservableObject
{
    private readonly HashSet<string> _situationFilter = new(GameSituations.All, StringComparer.OrdinalIgnoreCase);
    private List<TrackItemViewModel> _allTracks = [];

    public ObservableCollection<TrackItemViewModel> Tracks { get; } = [];
    public bool IsFilterActive => _situationFilter.Count != GameSituations.All.Count;

    [ObservableProperty] public partial TrackItemViewModel? SelectedTrack { get; set; }
    [ObservableProperty] public partial string Summary { get; set; } = string.Empty;
    [ObservableProperty] public partial string TrackCountLabel { get; set; } = string.Empty;

    public LibraryViewModel()
    {
        Reload();
        AppSession.Current.Changed += (_, _) => Reload();
    }

    private void Reload()
    {
        var selectedId = SelectedTrack?.Track.Id;
        _allTracks = AppSession.Current.Catalog.Tracks
            .OrderBy(t => t.FileName, StringComparer.OrdinalIgnoreCase)
            .Select(t => new TrackItemViewModel(t))
            .ToList();
        Tracks.Clear();
        ApplyFilter();
        SelectedTrack = Tracks.FirstOrDefault(t => t.Track.Id == selectedId) ?? Tracks.FirstOrDefault();
    }

    public void SetFilter(IEnumerable<string> situations)
    {
        _situationFilter.Clear();
        _situationFilter.UnionWith(situations);
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        // Keep matching rows in place so filtering preserves their multi-selection.
        var index = 0;
        foreach (var item in _allTracks)
        {
            var visible = index < Tracks.Count && Tracks[index] == item;
            if (!IsFilterActive || _situationFilter.Overlaps(item.Track.Situations))
            {
                if (!visible)
                {
                    Tracks.Insert(index, item);
                }
                index++;
            }
            else if (visible)
            {
                Tracks.RemoveAt(index);
            }
        }

        TrackCountLabel = Loc.Format("TrackCount", Tracks.Count, _allTracks.Count);
        if (IsFilterActive && Tracks.Count == 0)
        {
            Summary = Loc.Get("NoMatchingTracks");
            return;
        }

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
