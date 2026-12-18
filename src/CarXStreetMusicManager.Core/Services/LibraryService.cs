using CarXStreetMusicManager.Core.Models;

namespace CarXStreetMusicManager.Core.Services;

public sealed class LibraryService
{
    private readonly LinkService _links = new();
    private readonly CustomMusicScanner _scanner = new();

    public TrackRecord AddTrack(CatalogDocument catalog, AppSettings settings, string sourceFile)
    {
        if (!GameSituations.IsSupportedAudio(sourceFile))
        {
            throw new InvalidOperationException("Only .mp3 and .wav files are supported.");
        }

        var libraryPath = settings.LibraryPath ?? throw new InvalidOperationException("Library path is not configured.");
        Directory.CreateDirectory(libraryPath);

        var fileName = Path.GetFileName(sourceFile);
        var destination = Path.Combine(libraryPath, fileName);
        if (!PathUtil.EqualsPath(sourceFile, destination))
        {
            if (File.Exists(destination))
            {
                throw new IOException($"A file named '{fileName}' already exists in the library.");
            }

            if (settings.LibraryMode == LibraryMode.ExternalLibrary)
            {
                File.Copy(sourceFile, destination);
            }
            else if (!PathUtil.IsUnder(sourceFile, libraryPath) && !PathUtil.EqualsPath(Path.GetDirectoryName(sourceFile)!, libraryPath))
            {
                File.Copy(sourceFile, destination);
            }
            else
            {
                destination = Path.GetFullPath(sourceFile);
            }
        }

        var existing = catalog.Tracks.FirstOrDefault(t => PathUtil.EqualsPath(t.SourcePath, destination));
        if (existing is not null)
        {
            return existing;
        }

        var track = new TrackRecord
        {
            FileName = Path.GetFileName(destination),
            SourcePath = Path.GetFullPath(destination),
            Situations = []
        };
        catalog.Tracks.Add(track);
        return track;
    }

    public void SetSituation(CatalogDocument catalog, AppSettings settings, TrackRecord track, string situation, bool enabled)
    {
        var customMusic = settings.CustomMusicPath ?? throw new InvalidOperationException("CustomMusic path is not configured.");
        var destination = Path.Combine(customMusic, situation, track.FileName);

        if (enabled)
        {
            if (!track.Situations.Contains(situation, StringComparer.OrdinalIgnoreCase))
            {
                track.Situations.Add(situation);
            }

            if (PathUtil.EqualsPath(destination, track.SourcePath))
            {
                return;
            }

            if ((File.Exists(destination) || new FileInfo(destination).LinkTarget is not null) &&
                string.IsNullOrWhiteSpace(new FileInfo(destination).LinkTarget) &&
                settings.LibraryMode == LibraryMode.KeepOriginal)
            {
                return;
            }

            _links.CreateAbsoluteFileLink(destination, track.SourcePath);
        }
        else
        {
            track.Situations.RemoveAll(s => s.Equals(situation, StringComparison.OrdinalIgnoreCase));
            if (PathUtil.EqualsPath(destination, track.SourcePath))
            {
                return;
            }

            if (File.Exists(destination) || new FileInfo(destination).LinkTarget is not null)
            {
                var info = new FileInfo(destination);
                if (!string.IsNullOrWhiteSpace(info.LinkTarget))
                {
                    _links.DeleteLink(destination);
                }
            }
        }
    }

    public void RepairMissingLinks(CatalogDocument catalog, AppSettings settings)
    {
        foreach (var track in catalog.Tracks)
        {
            if (!File.Exists(track.SourcePath))
            {
                continue;
            }

            foreach (var situation in track.Situations.ToList())
            {
                SetSituation(catalog, settings, track, situation, enabled: true);
            }
        }
    }

    public ScanResult Scan(AppSettings settings) =>
        _scanner.Scan(settings.CustomMusicPath ?? throw new InvalidOperationException("CustomMusic path is not configured."));
}
