using CarXStreetMusicManager.Core.Models;
using CarXStreetMusicManager.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Streams;

namespace CarXStreetMusicManager.Pages;

public sealed partial class MetadataDialog : ContentDialog
{
    private readonly TrackMetadata? _original;
    private readonly string _fileName;
    private byte[]? _coverBytes;
    private string? _coverMime;

    public MetadataDialog(IReadOnlyList<TrackRecord> tracks)
    {
        var multiple = tracks.Count > 1;
        _fileName = multiple ? string.Empty : tracks[0].FileName;
        InitializeComponent();
        Title = multiple ? Loc.Format("EditMetadataBatch", tracks.Count) : Loc.Get("EditMetadata");
        PrimaryButtonText = Loc.Get("Save");
        CloseButtonText = Loc.Get("Cancel");
        TitleBox.Header = Loc.Get("Title");
        ArtistBox.Header = Loc.Get("Artist");
        AlbumBox.Header = Loc.Get("Album");
        FillTitleButton.Content = Loc.Get("FillTitleFromFile");
        SwapButton.Content = Loc.Get("SwapTitleArtist");
        CoverButton.Content = Loc.Get("ChooseCover");
        if (multiple)
        {
            TitleBox.IsEnabled = false;
            FillTitleButton.Visibility = SwapButton.Visibility = Visibility.Collapsed;
            TitleBox.PlaceholderText = ArtistBox.PlaceholderText = AlbumBox.PlaceholderText = Loc.Get("KeepExisting");
            CoverImage.Visibility = Visibility.Collapsed;
            NoteBar.Message = Loc.Get("BatchMetadataNote");
        }
        else
        {
            _original = AppSession.Current.Metadata.Read(tracks[0].SourcePath);
            TitleBox.Text = _original.Title;
            ArtistBox.Text = _original.Artist;
            AlbumBox.Text = _original.Album;
            _ = LoadCoverAsync(_original.CoverBytes);
            NoteBar.IsOpen = Path.GetExtension(_fileName).Equals(".wav", StringComparison.OrdinalIgnoreCase);
            NoteBar.Message = Loc.Get("WavMetadataNote");
        }

        IsPrimaryButtonEnabled = false;
        TitleBox.TextChanged += OnTextChanged;
        ArtistBox.TextChanged += OnTextChanged;
        AlbumBox.TextChanged += OnTextChanged;
    }

    public MetadataChanges Changes
    {
        get
        {
            var changes = new MetadataChanges(
                TitleBox.Text == _original?.Title ? null : TitleBox.Text,
                ArtistBox.Text == _original?.Artist ? null : ArtistBox.Text,
                AlbumBox.Text == _original?.Album ? null : AlbumBox.Text,
                _coverBytes, _coverMime);
            return _original is null ? changes.ForBatch() : changes;
        }
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e) =>
        IsPrimaryButtonEnabled = Changes.HasChanges;

    private void FillTitleButton_Click(object sender, RoutedEventArgs e) =>
        TitleBox.Text = AppSession.Current.Metadata.TitleFromFileName(_fileName);

    private void SwapButton_Click(object sender, RoutedEventArgs e) =>
        (TitleBox.Text, ArtistBox.Text) = (ArtistBox.Text, TitleBox.Text);

    private async void CoverButton_Click(object sender, RoutedEventArgs e)
    {
        var path = await PickerService.PickImageAsync();
        if (path is null)
        {
            return;
        }

        var bytes = await File.ReadAllBytesAsync(path);
        await LoadCoverAsync(bytes);
        _coverBytes = bytes;
        _coverMime = Path.GetExtension(path).Equals(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";
        IsPrimaryButtonEnabled = Changes.HasChanges;
    }

    private async Task LoadCoverAsync(byte[]? bytes)
    {
        if (bytes is not { Length: > 0 })
        {
            CoverImage.Source = null;
            return;
        }

        using var stream = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(stream))
        {
            writer.WriteBytes(bytes);
            await writer.StoreAsync();
            writer.DetachStream();
        }

        stream.Seek(0);
        var image = new BitmapImage();
        await image.SetSourceAsync(stream);
        CoverImage.Source = image;
        CoverImage.Visibility = Visibility.Visible;
    }
}
