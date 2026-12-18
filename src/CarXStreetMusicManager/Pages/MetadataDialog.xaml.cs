using CarXStreetMusicManager.Core.Models;
using CarXStreetMusicManager.Services;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Streams;

namespace CarXStreetMusicManager.Pages;

public sealed partial class MetadataDialog : ContentDialog
{
    private readonly TrackRecord _track;
    private TrackMetadata _metadata;
    private byte[]? _coverBytes;
    private string? _coverMime;

    public MetadataDialog(TrackRecord track)
    {
        _track = track;
        InitializeComponent();
        Title = Loc.Get("EditMetadata");
        PrimaryButtonText = Loc.Get("Save");
        CloseButtonText = Loc.Get("Cancel");
        TitleBox.Header = Loc.Get("Title");
        ArtistBox.Header = Loc.Get("Artist");
        AlbumBox.Header = Loc.Get("Album");
        FillTitleButton.Content = Loc.Get("FillTitleFromFile");
        SwapButton.Content = Loc.Get("SwapTitleArtist");
        CoverButton.Content = Loc.Get("ChooseCover");
        NoteBar.Message = Path.GetExtension(track.FileName).Equals(".wav", StringComparison.OrdinalIgnoreCase)
            ? Loc.Get("WavMetadataNote")
            : Loc.Get("MetadataSaved");

        _metadata = File.Exists(track.SourcePath)
            ? AppSession.Current.Metadata.Read(track.SourcePath)
            : new TrackMetadata { Path = track.SourcePath };

        TitleBox.Text = _metadata.Title;
        ArtistBox.Text = _metadata.Artist;
        AlbumBox.Text = _metadata.Album;
        _coverBytes = _metadata.CoverBytes;
        _coverMime = _metadata.CoverMimeType;
        _ = LoadCoverAsync();
        PrimaryButtonClick += MetadataDialog_PrimaryButtonClick;
    }

    private void FillTitleButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e) =>
        TitleBox.Text = AppSession.Current.Metadata.TitleFromFileName(_track.FileName);

    private void SwapButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e) =>
        (TitleBox.Text, ArtistBox.Text) = (ArtistBox.Text, TitleBox.Text);

    private async void CoverButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var path = await PickerService.PickImageAsync();
        if (path is null)
        {
            return;
        }

        _coverBytes = await File.ReadAllBytesAsync(path);
        _coverMime = Path.GetExtension(path).Equals(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";
        await LoadCoverAsync();
    }

    private void MetadataDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        _metadata.Title = TitleBox.Text;
        _metadata.Artist = ArtistBox.Text;
        _metadata.Album = AlbumBox.Text;
        _metadata.CoverBytes = _coverBytes;
        _metadata.CoverMimeType = _coverMime;
        _metadata.HasCover = _coverBytes is { Length: > 0 };
        AppSession.Current.Metadata.Write(_metadata);
    }

    private async Task LoadCoverAsync()
    {
        if (_coverBytes is not { Length: > 0 })
        {
            CoverImage.Source = null;
            return;
        }

        using var stream = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(stream))
        {
            writer.WriteBytes(_coverBytes);
            await writer.StoreAsync();
            writer.DetachStream();
        }

        stream.Seek(0);
        var image = new BitmapImage();
        await image.SetSourceAsync(stream);
        CoverImage.Source = image;
    }
}
