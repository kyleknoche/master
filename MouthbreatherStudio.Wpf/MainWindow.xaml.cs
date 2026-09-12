using System.Windows;
using MouthbreatherStudio.Wpf.Workspaces.Catalog;
using MouthbreatherStudio.Wpf.Workspaces.MusicMatchmaking;
using MouthbreatherStudio.Wpf.Workspaces.ObjectModelLab;

namespace MouthbreatherStudio.Wpf;

/// <summary>Main application window that switches among the active workspace controls.</summary>
public partial class MainWindow : Window
{
    private MusicMatchmakingControl? _matchmakingControl;
    private CatalogWorkspaceControl? _catalogControl;
    private AcceptedMusicMatch? _acceptedMatch;

    /// <summary>Initializes the window and opens the music matchmaking workspace.</summary>
    public MainWindow()
    {
        InitializeComponent();
        ShowMusicMatchmaking();
    }

    private void ShowMusicMatchmaking()
    {
        _matchmakingControl ??= CreateMatchmakingControl();
        WorkspaceHost.Content = _matchmakingControl;
        WorkspaceTitleText.Text = "  /  MUSIC MATCHMAKING";
        WorkspaceModeText.Text = "MATCH";
        WorkspaceContextText.Text = "  NIGHT DRIVE / VERSE 2";
        MatchmakingNavButton.BorderBrush = (System.Windows.Media.Brush)FindResource("OmlCyanBrush");
        OmlNavButton.BorderBrush = (System.Windows.Media.Brush)FindResource("OmlRailMarkDimBrush");
        CatalogNavButton.BorderBrush = (System.Windows.Media.Brush)FindResource("OmlRailMarkDimBrush");
        NavigationStateText.Text = _acceptedMatch is null
            ? "Awaiting accepted match. Catalog available."
            : $"{_acceptedMatch.RelationshipType} accepted. OML unlocked.";
    }

    private void ShowOmlRelationship(AcceptedMusicMatch match)
    {
        var oml = new OmlGridFrameControl();
        WorkspaceHost.Content = oml;
        WorkspaceTitleText.Text = "  /  OBJECT MODEL LAB";
        WorkspaceModeText.Text = "RELATIONSHIP";
        WorkspaceContextText.Text = $"  {match.RelationshipType.ToUpperInvariant()}";
        MatchmakingNavButton.BorderBrush = (System.Windows.Media.Brush)FindResource("OmlRailMarkDimBrush");
        OmlNavButton.BorderBrush = (System.Windows.Media.Brush)FindResource("OmlCyanBrush");
        CatalogNavButton.BorderBrush = (System.Windows.Media.Brush)FindResource("OmlRailMarkDimBrush");
        oml.Loaded += (_, _) => oml.LoadMusicRelationship(match.SourceObject, match.MatchedObject, match.RelationshipType, match.CompatibilityScore);
    }

    private void ShowCatalog()
    {
        _catalogControl ??= new CatalogWorkspaceControl();
        WorkspaceHost.Content = _catalogControl;
        WorkspaceTitleText.Text = "  /  NIGHT DRIVE / CATALOG";
        WorkspaceModeText.Text = "CATALOG";
        WorkspaceContextText.Text = "  STRUCTURED PROJECT INVENTORY";
        MatchmakingNavButton.BorderBrush = (System.Windows.Media.Brush)FindResource("OmlRailMarkDimBrush");
        OmlNavButton.BorderBrush = (System.Windows.Media.Brush)FindResource("OmlRailMarkDimBrush");
        CatalogNavButton.BorderBrush = (System.Windows.Media.Brush)FindResource("OmlCyanBrush");
        NavigationStateText.Text = "Project: Night Drive. Catalog loaded. OML available. 12 objects validated.";
    }

    private MusicMatchmakingControl CreateMatchmakingControl()
    {
        var matchmaking = new MusicMatchmakingControl();
        matchmaking.MatchAccepted += (_, match) =>
        {
            _acceptedMatch = match;
            OmlNavButton.IsEnabled = true;
            OmlNavButton.Content = "OPEN OML";
            NavigationStateText.Text = $"{match.RelationshipType} accepted. OML unlocked.";
        };
        matchmaking.OpenInOmlRequested += (_, match) =>
        {
            _acceptedMatch = match;
            OmlNavButton.IsEnabled = true;
            OmlNavButton.Content = "OPEN OML";
            NavigationStateText.Text = $"{match.RelationshipType} accepted. OML unlocked.";
            ShowOmlRelationship(match);
        };
        return matchmaking;
    }

    private void MatchmakingNavButton_Click(object sender, RoutedEventArgs e)
    {
        ShowMusicMatchmaking();
    }

    private void OmlNavButton_Click(object sender, RoutedEventArgs e)
    {
        if (_acceptedMatch is not null)
        {
            ShowOmlRelationship(_acceptedMatch);
        }
    }

    private void CatalogNavButton_Click(object sender, RoutedEventArgs e)
    {
        ShowCatalog();
    }
}
