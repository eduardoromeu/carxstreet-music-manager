using CarXStreetMusicManager.Core.Models;

namespace CarXStreetMusicManager.Core.Services;

public sealed class HealthChecker
{
    private readonly CustomMusicScanner _scanner = new();
    private readonly MetadataService _metadata = new();

    public IReadOnlyList<HealthIssue> Check(AppSettings settings, CatalogDocument catalog)
    {
        var issues = new List<HealthIssue>();
        var customMusic = settings.CustomMusicPath ?? throw new InvalidOperationException("CustomMusic path is not configured.");
        var scan = _scanner.Scan(customMusic);

        foreach (var unsupported in scan.UnsupportedFiles)
        {
            issues.Add(new HealthIssue
            {
                Kind = HealthIssueKind.UnsupportedFormat,
                Path = unsupported,
                FileName = Path.GetFileName(unsupported),
                Detail = unsupported
            });
        }

        foreach (var entry in scan.Entries.Where(e => e.Kind == MusicEntryKind.BrokenLink))
        {
            issues.Add(new HealthIssue
            {
                Kind = HealthIssueKind.BrokenLink,
                Situation = entry.Situation,
                Path = entry.Path,
                FileName = entry.FileName,
                Detail = entry.ResolvedPath
            });
        }

        foreach (var track in catalog.Tracks)
        {
            if (!File.Exists(track.SourcePath))
            {
                issues.Add(new HealthIssue
                {
                    Kind = HealthIssueKind.MissingSource,
                    TrackId = track.Id,
                    FileName = track.FileName,
                    Path = track.SourcePath,
                    Detail = track.SourcePath
                });
                continue;
            }

            foreach (var situation in track.Situations)
            {
                var expected = Path.Combine(customMusic, situation, track.FileName);
                var info = new FileInfo(expected);
                var exists = info.Exists || info.LinkTarget is not null;
                if (!exists)
                {
                    issues.Add(new HealthIssue
                    {
                        Kind = HealthIssueKind.MissingLink,
                        TrackId = track.Id,
                        FileName = track.FileName,
                        Situation = situation,
                        Path = expected
                    });
                    continue;
                }

                if (settings.LibraryMode == LibraryMode.ExternalLibrary && string.IsNullOrWhiteSpace(info.LinkTarget))
                {
                    issues.Add(new HealthIssue
                    {
                        Kind = HealthIssueKind.UnexpectedRealFile,
                        TrackId = track.Id,
                        FileName = track.FileName,
                        Situation = situation,
                        Path = expected
                    });
                }
                else if (!string.IsNullOrWhiteSpace(info.LinkTarget))
                {
                    var resolved = LinkService.ResolveLink(info);
                    if (resolved is null || !File.Exists(resolved))
                    {
                        issues.Add(new HealthIssue
                        {
                            Kind = HealthIssueKind.BrokenLink,
                            TrackId = track.Id,
                            FileName = track.FileName,
                            Situation = situation,
                            Path = expected,
                            Detail = resolved
                        });
                    }
                }
            }

            foreach (var kind in _metadata.Inspect(track.SourcePath, track.FileName))
            {
                issues.Add(new HealthIssue
                {
                    Kind = kind,
                    TrackId = track.Id,
                    FileName = track.FileName,
                    Path = track.SourcePath
                });
            }
        }

        return issues;
    }
}
