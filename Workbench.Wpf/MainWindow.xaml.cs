using System.Collections.Specialized;
using System.Windows;
using System.Windows.Input;
using System.Windows.Navigation;
using Workbench.Bounce;
using Workbench.Navigation;

namespace Workbench.Wpf;

/// <summary>
/// Interaction logic for MainWindow.xaml.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainWindowViewModel(new StaticWorkbenchNavigationProvider());
        DataContext = _viewModel;
    }

    private void NavigationTreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is WorkbenchNavigationItem item)
        {
            _viewModel.SelectedNavigationItem = item;
        }
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.AppendInfo("Settings clicked. Settings module is planned for a future phase.");
    }

    private void SaveStateButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.AppendInfo("Save State clicked. Persistence wiring is reserved for a future phase.");
    }

    private void HelpButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.AppendInfo("Help clicked. Documentation and contextual help are planned for future modules.");
    }

    private async void SendPromptButton_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.SendPromptAsync();
    }

    private void ClearPromptButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.ClearPromptLab();
    }

    private void RefreshObjectModelLabSourceButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.RefreshObjectModelLabInput();
    }

    private async void InferObjectModelGen4Button_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.InferObjectModelGen4Async();
    }

    private void OpenObjectModelerButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.AnalyzeUmlDraft();
        var window = new ObjectModelerWindow(_viewModel)
        {
            Owner = this,
        };
        window.ShowDialog();
    }

    private void AnalyzeUmlDraftButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.AnalyzeUmlDraft();
    }

    private void ResetUmlDraftButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.ResetUmlDraftTemplate();
    }

    private void NormalizeUmlDraftButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.NormalizeUmlDraft();
    }

    private async void ExportUmlJsonButton_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.ExportUmlGraphJsonAsync();
    }

    private async void ImportUmlJsonButton_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.ImportUmlGraphJsonAsync();
    }

    private async void SaveObjectModelLabStateButton_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.SaveObjectModelLabStateAsync();
    }

    private async void LoadObjectModelLabStateButton_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.LoadObjectModelLabStateAsync();
    }

    private async void RefreshResourceInvestigatorButton_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.RefreshResourceInvestigatorAsync();
    }

    private async void RefreshBounceManagerButton_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.RefreshBounceManagerAsync();
    }

    private void ScanPluginRackButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.ScanPluginRack();
    }

    private async void FeedBounceTracksToNewDllMenuItem_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.FeedBounceTracksToNewDllAsync(GetSelectedBounceTracks());
    }

    private async void FeedBounceTracksToExistingDllMenuItem_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.FeedBounceTracksToExistingDllAsync(GetSelectedBounceTracks());
    }

    private void BounceTracksDataGrid_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var tracks = GetSelectedBounceTracks();
        if (tracks.Count == 0)
        {
            return;
        }

        var fileDropList = new StringCollection();
        foreach (var track in tracks)
        {
            fileDropList.Add(track.FullPath);
        }

        var data = new DataObject();
        data.SetData("MBPERS.BounceTracks", tracks.Select(track => track.FullPath).ToList());
        data.SetFileDropList(fileDropList);
        DragDrop.DoDragDrop(BounceTracksDataGrid, data, DragDropEffects.Copy);
    }

    private IReadOnlyList<BounceAudioFile> GetSelectedBounceTracks()
    {
        return BounceTracksDataGrid.SelectedItems
            .OfType<BounceAudioFile>()
            .ToList();
    }
}
