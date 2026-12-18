using CarXStreetMusicManager.Pages;
using CarXStreetMusicManager.Services;
using Microsoft.UI.Xaml;

namespace CarXStreetMusicManager;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.SetIcon("Assets/AppIcon.ico");
        Title = Loc.Get("AppTitle");
        AppTitleBar.Title = Loc.Get("AppTitle");

        if (AppSession.Current.Settings.SetupCompleted)
        {
            NavigateToShell();
        }
        else
        {
            RootFrame.Navigate(typeof(SetupPage));
        }
    }

    public void NavigateToShell()
    {
        RootFrame.Navigate(typeof(ShellPage));
        AppSession.Current.Verify();
    }
}
