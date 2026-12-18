namespace CarXStreetMusicManager.Core.Models;

public static class GameSituations
{
    public const string RaceMusic = "race_music";
    public const string RadioStreetBeat = "radio_streetbeat";
    public const string RadioStyling = "radio_styling";
    public const string RadioTuning = "radio_tuning";
    public const string RadioShowroom = "radio_showroom";

    public static readonly IReadOnlyList<string> All =
    [
        RaceMusic,
        RadioStreetBeat,
        RadioStyling,
        RadioTuning,
        RadioShowroom
    ];

    public static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3",
        ".wav"
    };

    public static bool IsSupportedAudio(string path) =>
        AudioExtensions.Contains(Path.GetExtension(path));
}
