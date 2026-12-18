using CarXStreetMusicManager.Core.Models;
using CarXStreetMusicManager.Core.Services;

namespace CarXStreetMusicManager.Services;

public sealed class AppSession
{
    public static AppSession Current { get; } = new();

    public GameLocator GameLocator { get; } = new();
    public CustomMusicScanner Scanner { get; } = new();
    public DuplicateAnalyzer Duplicates { get; } = new();
    public ImportService Importer { get; } = new();
    public LibraryService Library { get; } = new();
    public HealthChecker Health { get; } = new();
    public MetadataService Metadata { get; } = new();
    public SymlinkSupport Symlinks { get; } = new();

    public JsonStore<AppSettings> SettingsStore { get; } = new(AppDataPaths.SettingsFile);
    public JsonStore<CatalogDocument> CatalogStore { get; } = new(AppDataPaths.CatalogFile);

    public AppSettings Settings { get; private set; } = new();
    public CatalogDocument Catalog { get; private set; } = new();
    public IReadOnlyList<HealthIssue> LastIssues { get; private set; } = [];

    public event EventHandler? Changed;

    public void Load()
    {
        Settings = SettingsStore.Load();
        Catalog = CatalogStore.Load();
        ApplyLanguage();
    }

    public void Save()
    {
        SettingsStore.Save(Settings);
        CatalogStore.Save(Catalog);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void ReplaceCatalog(CatalogDocument catalog)
    {
        Catalog = catalog;
        Save();
    }

    public IReadOnlyList<HealthIssue> Verify()
    {
        if (string.IsNullOrWhiteSpace(Settings.CustomMusicPath))
        {
            LastIssues = [];
            return LastIssues;
        }

        LastIssues = Health.Check(Settings, Catalog);
        Changed?.Invoke(this, EventArgs.Empty);
        return LastIssues;
    }

    public void ApplyLanguage()
    {
        if (!string.IsNullOrWhiteSpace(Settings.Language))
        {
            Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = Settings.Language;
        }
    }

    public static string SituationLabel(string situation) => situation switch
    {
        GameSituations.RaceMusic => Loc.Get("SituationRace"),
        GameSituations.RadioStreetBeat => Loc.Get("SituationStreet"),
        GameSituations.RadioStyling => Loc.Get("SituationStyling"),
        GameSituations.RadioTuning => Loc.Get("SituationTuning"),
        GameSituations.RadioShowroom => Loc.Get("SituationShowroom"),
        _ => situation
    };

    public static string HealthLabel(HealthIssueKind kind) => kind switch
    {
        HealthIssueKind.Ok => Loc.Get("HealthOk"),
        HealthIssueKind.BrokenLink => Loc.Get("HealthBrokenLink"),
        HealthIssueKind.MissingSource => Loc.Get("HealthMissingSource"),
        HealthIssueKind.MissingLink => Loc.Get("HealthMissingLink"),
        HealthIssueKind.UnexpectedRealFile => Loc.Get("HealthUnexpectedRealFile"),
        HealthIssueKind.UnsupportedFormat => Loc.Get("HealthUnsupportedFormat"),
        HealthIssueKind.MissingTitle => Loc.Get("HealthMissingTitle"),
        HealthIssueKind.MissingArtist => Loc.Get("HealthMissingArtist"),
        HealthIssueKind.MissingCover => Loc.Get("HealthMissingCover"),
        HealthIssueKind.TitleMatchesFileName => Loc.Get("HealthTitleMatchesFileName"),
        HealthIssueKind.SwappedTitleArtist => Loc.Get("HealthSwappedTitleArtist"),
        _ => kind.ToString()
    };
}
