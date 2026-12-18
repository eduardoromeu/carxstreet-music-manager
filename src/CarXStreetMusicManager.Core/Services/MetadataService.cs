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

    public void Write(TrackMetadata metadata)
    {
        using var file = TagLib.File.Create(metadata.Path);
        file.Tag.Title = metadata.Title;
        file.Tag.Performers = string.IsNullOrWhiteSpace(metadata.Artist) ? [] : [metadata.Artist];
        file.Tag.Album = metadata.Album;
        if (metadata.CoverBytes is { Length: > 0 })
        {
            file.Tag.Pictures =
            [
                new Picture
                {
                    Type = PictureType.FrontCover,
                    MimeType = metadata.CoverMimeType ?? GuessMime(metadata.CoverBytes),
                    Description = "Cover",
                    Data = metadata.CoverBytes
                }
            ];
        }

        file.Save();
    }

    public void SetCover(string path, byte[] bytes, string? mimeType)
    {
        var metadata = Read(path);
        metadata.CoverBytes = bytes;
        metadata.CoverMimeType = mimeType ?? GuessMime(bytes);
        metadata.HasCover = true;
        Write(metadata);
    }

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
