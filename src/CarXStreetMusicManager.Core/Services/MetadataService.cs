using System.Text.RegularExpressions;
using CarXStreetMusicManager.Core.Models;
using TagLib;

namespace CarXStreetMusicManager.Core.Services;

public sealed class MetadataService
{
    private static readonly Regex YoutubeIdSuffix = new(@"\s*\[[A-Za-z0-9_-]{6,}\]\s*$", RegexOptions.Compiled);

    public TrackMetadata Read(string path)
    {
        using var file = TagLib.File.Create(path);
        var picture = file.Tag.Pictures.FirstOrDefault();
        return new TrackMetadata
        {
            Path = path,
            Title = file.Tag.Title ?? string.Empty,
            Artist = file.Tag.FirstPerformer ?? file.Tag.FirstAlbumArtist ?? string.Empty,
            Album = file.Tag.Album ?? string.Empty,
            HasCover = picture is not null && picture.Data.Count > 0,
            CoverBytes = picture?.Data.Data,
            CoverMimeType = picture?.MimeType
        };
    }

    public void Write(TrackMetadata metadata) =>
        WriteChanges(metadata.Path, new MetadataChanges(metadata.Title, metadata.Artist, metadata.Album,
            metadata.CoverBytes, metadata.CoverMimeType));

    public IReadOnlyList<string> ApplyChanges(IReadOnlyList<string> paths, MetadataChanges changes)
    {
        if (paths.Count > 1)
        {
            changes = changes.ForBatch();
        }
        if (!changes.HasChanges)
        {
            return [];
        }

        var failed = new List<string>();
        foreach (var path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Path.IsPathFullyQualified(path) || !GameSituations.IsSupportedAudio(path) || !System.IO.File.Exists(path))
            {
                failed.Add(path);
                continue;
            }

            try
            {
                WriteChanges(path, changes);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or CorruptFileException or UnsupportedFormatException)
            {
                failed.Add(path);
            }
        }
        return failed;
    }

    private static void WriteChanges(string path, MetadataChanges changes)
    {
        using var file = TagLib.File.Create(path);
        if (changes.Title is not null)
        {
            file.Tag.Title = changes.Title;
        }
        if (changes.Artist is not null)
        {
            file.Tag.Performers = string.IsNullOrWhiteSpace(changes.Artist) ? [] : [changes.Artist];
        }
        if (changes.Album is not null)
        {
            file.Tag.Album = changes.Album;
        }
        if (changes.CoverBytes is { Length: > 0 })
        {
            file.Tag.Pictures =
            [
                new Picture
                {
                    Type = PictureType.FrontCover,
                    MimeType = changes.CoverMimeType ?? GuessMime(changes.CoverBytes),
                    Description = "Cover",
                    Data = changes.CoverBytes
                }
            ];
        }

        file.Save();
    }

    public void SetCover(string path, byte[] bytes, string? mimeType) =>
        WriteChanges(path, new MetadataChanges(CoverBytes: bytes, CoverMimeType: mimeType));

    public string TitleFromFileName(string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName);
        return YoutubeIdSuffix.Replace(name, string.Empty).Trim();
    }

    public IReadOnlyList<HealthIssueKind> Inspect(string path, string fileName)
    {
        var issues = new List<HealthIssueKind>();
        TrackMetadata metadata;
        try
        {
            metadata = Read(path);
        }
        catch
        {
            return issues;
        }

        if (string.IsNullOrWhiteSpace(metadata.Title))
        {
            issues.Add(HealthIssueKind.MissingTitle);
        }

        if (string.IsNullOrWhiteSpace(metadata.Artist))
        {
            issues.Add(HealthIssueKind.MissingArtist);
        }

        if (!metadata.HasCover)
        {
            issues.Add(HealthIssueKind.MissingCover);
        }

        var stem = Path.GetFileNameWithoutExtension(fileName);
        if (!string.IsNullOrWhiteSpace(metadata.Title) &&
            (metadata.Title.Equals(stem, StringComparison.OrdinalIgnoreCase) ||
             metadata.Title.Equals(fileName, StringComparison.OrdinalIgnoreCase) ||
             YoutubeIdSuffix.IsMatch(metadata.Title)))
        {
            issues.Add(HealthIssueKind.TitleMatchesFileName);
        }

        if (LooksSwapped(stem, metadata.Title, metadata.Artist))
        {
            issues.Add(HealthIssueKind.SwappedTitleArtist);
        }

        return issues;
    }

    private static bool LooksSwapped(string stem, string title, string artist)
    {
        var cleaned = YoutubeIdSuffix.Replace(stem, string.Empty);
        var parts = cleaned.Split(" - ", 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
        {
            return false;
        }

        return title.Equals(parts[0], StringComparison.OrdinalIgnoreCase) &&
               artist.Equals(parts[1], StringComparison.OrdinalIgnoreCase);
    }

    private static string GuessMime(byte[] bytes)
    {
        if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50)
        {
            return "image/png";
        }

        return "image/jpeg";
    }
}
