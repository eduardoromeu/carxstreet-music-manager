using CarXStreetMusicManager.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CarXStreetMusicManager.Pages;

public sealed partial class VerifyPage : Page
{
    public VerifyPage()
    {
        InitializeComponent();
        VerifyButton.Content = Loc.Get("Verify");
        RepairButton.Content = Loc.Get("RepairLinks");
        Refresh();
    }

    private void VerifyButton_Click(object sender, RoutedEventArgs e)
    {
        AppSession.Current.Verify();
        Refresh();
    }

    private void RepairButton_Click(object sender, RoutedEventArgs e)
    {
        AppSession.Current.Library.RepairMissingLinks(AppSession.Current.Catalog, AppSession.Current.Settings);
        AppSession.Current.Save();
        AppSession.Current.Verify();
        Refresh();
    }

    private void Refresh()
    {
        var issues = AppSession.Current.LastIssues.Where(i => i.IsProblem).ToList();
        SummaryBar.Severity = issues.Count == 0 ? InfoBarSeverity.Success : InfoBarSeverity.Warning;
        SummaryBar.Title = Loc.Get("NavVerify");
        SummaryBar.Message = issues.Count == 0 ? Loc.Get("NoIssues") : Loc.Format("IssuesFound", issues.Count);
        IssueList.Items.Clear();
        foreach (var issue in issues)
        {
            var situation = string.IsNullOrWhiteSpace(issue.Situation) ? string.Empty : $" [{AppSession.SituationLabel(issue.Situation)}]";
            IssueList.Items.Add($"{issue.FileName}{situation}: {AppSession.HealthLabel(issue.Kind)}");
        }
    }
}
