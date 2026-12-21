using Microsoft.Windows.ApplicationModel.Resources;

namespace CarXStreetMusicManager.Services;

public static class Loc
{
    // Use one language for the whole session, including pages opened after a settings change.
    private static readonly string? Language = AppSession.Current.Settings.Language;
    private static ResourceManager? _manager;
    private static ResourceContext? _context;

    public static string Get(string key)
    {
        try
        {
            _manager ??= new ResourceManager();
            if (_context is null)
            {
                var context = _manager.CreateResourceContext();
                if (!string.IsNullOrWhiteSpace(Language))
                {
                    context.QualifierValues["Language"] = Language;
                }
                _context = context;
            }

            var candidate = _manager.MainResourceMap.TryGetValue($"Resources/{key}", _context);
            if (candidate is not null)
            {
                return candidate.ValueAsString;
            }
        }
        catch
        {
            // Fall back to the embedded dictionaries when PRI lookup is unavailable.
        }

        var language = Language ?? System.Globalization.CultureInfo.CurrentUICulture.Name;
        var table = language.StartsWith("pt", StringComparison.OrdinalIgnoreCase) ? Portuguese : English;
        return table.TryGetValue(key, out var value) ? value : key;
    }

    public static string Format(string key, params object[] args) =>
        string.Format(Get(key), args);

    private static readonly Dictionary<string, string> English = new()
    {
        ["AppTitle"] = "CarX Street Music Manager",
        ["NavLibrary"] = "Library",
        ["Filter"] = "Filter",
        ["MatchAnySituation"] = "Match any selected situation",
        ["ClearFilter"] = "Clear filter",
        ["TrackCount"] = "Showing {0} of {1}",
        ["NoMatchingTracks"] = "No tracks match this filter.",
        ["NavVerify"] = "Verify",
        ["NavSettings"] = "Settings",
        ["SetupTitle"] = "First-time setup",
        ["SetupDetect"] = "Detect game",
        ["SetupGamePath"] = "Game or CustomMusic folder",
        ["Browse"] = "Browse",
        ["Continue"] = "Continue",
        ["Back"] = "Back",
        ["Finish"] = "Finish",
        ["ScanSummary"] = "Found {0} real files, {1} links and {2} broken links.",
        ["DuplicateTitle"] = "Duplicate files found",
        ["DuplicateHelp"] = "The same file name appears in more than one folder. Choose how to handle identical copies. Conflicting files with the same name need a source choice.",
        ["UnifyDuplicates"] = "Unify identical copies and keep one source file",
        ["KeepCopies"] = "Keep the copies as they are",
        ["ConflictChoice"] = "Choose the source file to keep",
        ["StorageTitle"] = "Where should the audio files stay?",
        ["MoveLibrary"] = "Move files to a separate library folder",
        ["KeepOriginal"] = "Keep files in their original folder and save that path",
        ["LibraryPath"] = "Library folder",
        ["LinkWarning"] = "If you move, rename or delete a source audio file, the symbolic links in the game folders will break. Moving only the game folder does not break absolute links.",
        ["SymlinkMissing"] = "Windows could not create a symbolic link. Enable Developer Mode and try again.",
        ["OpenDeveloperSettings"] = "Open Developer settings",
        ["AddTracks"] = "Add tracks",
        ["Verify"] = "Verify",
        ["RepairLinks"] = "Repair links",
        ["PlayTrack"] = "Play in default player",
        ["PlayFailed"] = "Could not open “{0}”. Check the default Windows app for this audio format.",
        ["EditMetadata"] = "Edit metadata",
        ["EditMetadataBatch"] = "Edit metadata for {0} tracks",
        ["KeepExisting"] = "Keep each track’s value",
        ["BatchMetadataNote"] = "Only fields you fill in and a new cover you choose will apply to all selected tracks. Titles will stay unchanged.",
        ["MetadataWriteFailed"] = "Could not save metadata for {0} of {1} tracks:\n{2}",
        ["MetadataReadFailed"] = "Could not read metadata for “{0}”.",
        ["Title"] = "Title",
        ["Artist"] = "Artist",
        ["Album"] = "Album",
        ["Cover"] = "Cover",
        ["Save"] = "Save",
        ["Cancel"] = "Cancel",
        ["FillTitleFromFile"] = "Fill title from file name",
        ["SwapTitleArtist"] = "Swap title and artist",
        ["ApplyCoverSelected"] = "Apply cover to selected tracks",
        ["ChooseCover"] = "Choose cover",
        ["Language"] = "Language",
        ["LanguageSystem"] = "System",
        ["RestartRequired"] = "Restart the app to apply the language.",
        ["GamePath"] = "Game path",
        ["CustomMusicPath"] = "CustomMusic path",
        ["RecheckSymlink"] = "Check symbolic link permission",
        ["OpenLibrary"] = "Open library folder",
        ["OpenGame"] = "Open game folder",
        ["SituationRace"] = "Races",
        ["SituationStreet"] = "Free roam",
        ["SituationStyling"] = "Styling",
        ["SituationTuning"] = "Tuning",
        ["SituationShowroom"] = "Showroom",
        ["HealthOk"] = "OK",
        ["HealthBrokenLink"] = "Broken link",
        ["HealthMissingSource"] = "Source file missing",
        ["HealthMissingLink"] = "Link missing",
        ["HealthUnexpectedRealFile"] = "Unexpected real file",
        ["HealthUnsupportedFormat"] = "Unsupported format",
        ["HealthMissingTitle"] = "Missing title",
        ["HealthMissingArtist"] = "Missing artist",
        ["HealthMissingCover"] = "Missing cover",
        ["HealthTitleMatchesFileName"] = "Title matches file name",
        ["HealthSwappedTitleArtist"] = "Title and artist look swapped",
        ["NoIssues"] = "No problems found.",
        ["IssuesFound"] = "{0} issue(s) found.",
        ["MetadataSaved"] = "Metadata saved. Restart the game if the HUD still shows the old name or cover.",
        ["WavMetadataNote"] = "WAV metadata is less reliable in the game HUD. MP3 is recommended.",
        ["ImportFailed"] = "Import failed",
        ["SelectTrack"] = "Select a track to edit metadata.",
        ["AssignedSituations"] = "Situations",
        ["Status"] = "Status",
        ["FileName"] = "File",
        ["Refresh"] = "Refresh"
    };

    private static readonly Dictionary<string, string> Portuguese = new()
    {
        ["AppTitle"] = "CarX Street Music Manager",
        ["NavLibrary"] = "Biblioteca",
        ["Filter"] = "Filtro",
        ["MatchAnySituation"] = "Qualquer situação selecionada",
        ["ClearFilter"] = "Limpar filtro",
        ["TrackCount"] = "Exibindo {0} de {1}",
        ["NoMatchingTracks"] = "Nenhuma música corresponde ao filtro.",
        ["NavVerify"] = "Verificar",
        ["NavSettings"] = "Configurações",
        ["SetupTitle"] = "Configuração inicial",
        ["SetupDetect"] = "Detectar jogo",
        ["SetupGamePath"] = "Pasta do jogo ou CustomMusic",
        ["Browse"] = "Procurar",
        ["Continue"] = "Continuar",
        ["Back"] = "Voltar",
        ["Finish"] = "Concluir",
        ["ScanSummary"] = "Encontrados {0} arquivos reais, {1} links e {2} links quebrados.",
        ["DuplicateTitle"] = "Arquivos duplicados encontrados",
        ["DuplicateHelp"] = "O mesmo nome de arquivo aparece em mais de uma pasta. Escolha o que fazer com as cópias idênticas. Arquivos conflitantes com o mesmo nome precisam de uma escolha de origem.",
        ["UnifyDuplicates"] = "Unificar cópias idênticas e manter um arquivo de origem",
        ["KeepCopies"] = "Manter as cópias como estão",
        ["ConflictChoice"] = "Escolher o arquivo de origem",
        ["StorageTitle"] = "Onde os arquivos de áudio devem ficar?",
        ["MoveLibrary"] = "Mover os arquivos para uma pasta de biblioteca separada",
        ["KeepOriginal"] = "Manter os arquivos na pasta original e salvar esse caminho",
        ["LibraryPath"] = "Pasta da biblioteca",
        ["LinkWarning"] = "Se você mover, renomear ou apagar um arquivo de áudio de origem, os links simbólicos nas pastas do jogo vão quebrar. Mover só a pasta do jogo não quebra links absolutos.",
        ["SymlinkMissing"] = "O Windows não conseguiu criar um link simbólico. Ative o Modo de Desenvolvedor e tente de novo.",
        ["OpenDeveloperSettings"] = "Abrir configurações de desenvolvedor",
        ["AddTracks"] = "Adicionar músicas",
        ["Verify"] = "Verificar",
        ["RepairLinks"] = "Reparar links",
        ["PlayTrack"] = "Reproduzir no player padrão",
        ["PlayFailed"] = "Não foi possível abrir “{0}”. Verifique o aplicativo padrão para esse tipo de áudio no Windows.",
        ["EditMetadata"] = "Editar metadados",
        ["EditMetadataBatch"] = "Editar metadados de {0} faixas",
        ["KeepExisting"] = "Manter o valor de cada faixa",
        ["BatchMetadataNote"] = "Somente os campos preenchidos e a nova capa serão aplicados a todas as faixas selecionadas. Os títulos serão mantidos.",
        ["MetadataWriteFailed"] = "Não foi possível salvar os metadados de {0} de {1} faixas:\n{2}",
        ["MetadataReadFailed"] = "Não foi possível ler os metadados de “{0}”.",
        ["Title"] = "Título",
        ["Artist"] = "Artista",
        ["Album"] = "Álbum",
        ["Cover"] = "Capa",
        ["Save"] = "Salvar",
        ["Cancel"] = "Cancelar",
        ["FillTitleFromFile"] = "Preencher título a partir do nome do arquivo",
        ["SwapTitleArtist"] = "Trocar título e artista",
        ["ApplyCoverSelected"] = "Aplicar capa às faixas selecionadas",
        ["ChooseCover"] = "Escolher capa",
        ["Language"] = "Idioma",
        ["LanguageSystem"] = "Sistema",
        ["RestartRequired"] = "Reinicie o app para aplicar o idioma.",
        ["GamePath"] = "Pasta do jogo",
        ["CustomMusicPath"] = "Pasta CustomMusic",
        ["RecheckSymlink"] = "Verificar permissão de link simbólico",
        ["OpenLibrary"] = "Abrir pasta da biblioteca",
        ["OpenGame"] = "Abrir pasta do jogo",
        ["SituationRace"] = "Corridas",
        ["SituationStreet"] = "Free roam",
        ["SituationStyling"] = "Estética",
        ["SituationTuning"] = "Tuning",
        ["SituationShowroom"] = "Loja",
        ["HealthOk"] = "OK",
        ["HealthBrokenLink"] = "Link quebrado",
        ["HealthMissingSource"] = "Arquivo de origem ausente",
        ["HealthMissingLink"] = "Link ausente",
        ["HealthUnexpectedRealFile"] = "Arquivo real inesperado",
        ["HealthUnsupportedFormat"] = "Formato não suportado",
        ["HealthMissingTitle"] = "Título ausente",
        ["HealthMissingArtist"] = "Artista ausente",
        ["HealthMissingCover"] = "Capa ausente",
        ["HealthTitleMatchesFileName"] = "Título igual ao nome do arquivo",
        ["HealthSwappedTitleArtist"] = "Título e artista parecem trocados",
        ["NoIssues"] = "Nenhum problema encontrado.",
        ["IssuesFound"] = "{0} problema(s) encontrado(s).",
        ["MetadataSaved"] = "Metadados salvos. Reabra o jogo se o HUD ainda mostrar o nome ou a capa antigos.",
        ["WavMetadataNote"] = "Metadados de WAV são menos confiáveis no HUD do jogo. MP3 é o recomendado.",
        ["ImportFailed"] = "Falha na importação",
        ["SelectTrack"] = "Selecione uma faixa para editar os metadados.",
        ["AssignedSituations"] = "Situações",
        ["Status"] = "Estado",
        ["FileName"] = "Arquivo",
        ["Refresh"] = "Atualizar"
    };
}
