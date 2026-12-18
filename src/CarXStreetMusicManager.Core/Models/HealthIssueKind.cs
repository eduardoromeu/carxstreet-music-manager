namespace CarXStreetMusicManager.Core.Models;

public enum HealthIssueKind
{
    Ok,
    BrokenLink,
    MissingSource,
    MissingLink,
    UnexpectedRealFile,
    UnsupportedFormat,
    MissingTitle,
    MissingArtist,
    MissingCover,
    TitleMatchesFileName,
    SwappedTitleArtist
}
