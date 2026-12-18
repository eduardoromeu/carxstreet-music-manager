using CarXStreetMusicManager.Services;
using Microsoft.UI.Xaml.Controls;

namespace CarXStreetMusicManager.Pages;

public sealed partial class ShellPage : Page
{
    public ShellPage()
    {
        InitializeComponent();
        LibraryItem.Content = Loc.Get("NavLibrary");
        SituationsItem.Content = Loc.Get("NavSituations");
        VerifyItem.Content = Loc.Get("NavVerify");
        SettingsItem.Content = Loc.Get("NavSettings");
        NavView.SelectedItem = LibraryItem;
        ContentFrame.Navigate(typeof(LibraryPage));
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item)
        {
            return;
        }

        var page = item.Tag switch
        {
            "situations" => typeof(SituationsPage),
            "verify" => typeof(VerifyPage),
            "settings" => typeof(SettingsPage),
            _ => typeof(LibraryPage)
        };
        ContentFrame.Navigate(page);
    }
}
