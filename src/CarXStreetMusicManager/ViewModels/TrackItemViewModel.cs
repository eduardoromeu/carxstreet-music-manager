using CarXStreetMusicManager.Core.Models;
using CarXStreetMusicManager.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CarXStreetMusicManager.ViewModels;

public partial class TrackItemViewModel : ObservableObject
{
    public TrackItemViewModel(TrackRecord track)
    {
        Track = track;
        FileName = track.FileName;
        SourcePath = track.SourcePath;
        Race = track.Situations.Contains(GameSituations.RaceMusic, StringComparer.OrdinalIgnoreCase);
        Street = track.Situations.Contains(GameSituations.RadioStreetBeat, StringComparer.OrdinalIgnoreCase);
        Styling = track.Situations.Contains(GameSituations.RadioStyling, StringComparer.OrdinalIgnoreCase);
        Tuning = track.Situations.Contains(GameSituations.RadioTuning, StringComparer.OrdinalIgnoreCase);
        Showroom = track.Situations.Contains(GameSituations.RadioShowroom, StringComparer.OrdinalIgnoreCase);
        RefreshStatus();
    }

    public TrackRecord Track { get; }
    public string FileName { get; }
    public string SourcePath { get; }
    public string PlayLabel => $"{Loc.Get("PlayTrack")}: {FileName}";
    public string EditLabel => $"{Loc.Get("EditMetadata")}: {FileName}";

    [ObservableProperty] public partial bool Race { get; set; }
    [ObservableProperty] public partial bool Street { get; set; }
    [ObservableProperty] public partial bool Styling { get; set; }
    [ObservableProperty] public partial bool Tuning { get; set; }
    [ObservableProperty] public partial bool Showroom { get; set; }
    [ObservableProperty] public partial string Status { get; set; } = Loc.Get("HealthOk");
    [ObservableProperty] public partial bool HasProblem { get; set; }

    public void RefreshStatus()
    {
        var issues = AppSession.Current.LastIssues
            .Where(i => i.TrackId is null
                ? string.Equals(i.FileName, Track.FileName, StringComparison.OrdinalIgnoreCase)
                : i.TrackId == Track.Id)
            .Where(i => i.IsProblem)
            .Select(i => AppSession.HealthLabel(i.Kind))
            .Distinct()
            .ToList();

        HasProblem = issues.Count > 0;
        Status = HasProblem ? string.Join(Environment.NewLine, issues) : Loc.Get("HealthOk");
    }
}
