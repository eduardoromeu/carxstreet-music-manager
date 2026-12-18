using CarXStreetMusicManager.Core.Models;
using CarXStreetMusicManager.Services;
using Microsoft.UI.Xaml.Controls;

namespace CarXStreetMusicManager.Pages;

public sealed partial class SituationsPage : Page
{
    public SituationsPage()
    {
        InitializeComponent();
        foreach (var situation in GameSituations.All)
        {
            SituationBox.Items.Add(new ComboBoxItem
            {
                Content = AppSession.SituationLabel(situation),
                Tag = situation
            });
        }

        SituationBox.SelectedIndex = 0;
    }

    private void SituationBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SituationBox.SelectedItem is not ComboBoxItem item || item.Tag is not string situation)
        {
            return;
        }

        TrackList.Items.Clear();
        foreach (var track in AppSession.Current.Catalog.Tracks
                     .Where(t => t.Situations.Contains(situation, StringComparer.OrdinalIgnoreCase))
                     .OrderBy(t => t.FileName, StringComparer.OrdinalIgnoreCase))
        {
            var issues = AppSession.Current.LastIssues
                .Where(i => i.TrackId == track.Id && i.IsProblem)
                .Select(i => AppSession.HealthLabel(i.Kind));
            var status = issues.Any() ? string.Join(", ", issues) : Loc.Get("HealthOk");
            TrackList.Items.Add($"{track.FileName}  —  {status}");
        }
    }
}
