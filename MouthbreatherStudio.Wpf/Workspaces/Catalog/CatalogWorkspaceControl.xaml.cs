using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MouthbreatherStudio.Wpf.Workspaces.Catalog;

public partial class CatalogWorkspaceControl : UserControl
{
    /// <summary>Initializes the catalog workspace and its view model.</summary>
    public CatalogWorkspaceControl()
    {
        InitializeComponent();
        DataContext = new CatalogWorkspaceViewModel();
    }

    private CatalogWorkspaceViewModel? ViewModel => DataContext as CatalogWorkspaceViewModel;

    private void ChevronButton_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is CatalogTreeRowViewModel row)
        {
            ViewModel?.ToggleRow(row);
        }
    }

    private void CatalogGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (CatalogGrid.SelectedItem is CatalogTreeRowViewModel row)
        {
            ViewModel?.ToggleRow(row);
        }
    }

    private void ActivityTab_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is not null)
        {
            ViewModel.SelectedBottomTab = CatalogBottomTab.Activity;
        }
    }

    private void ValidationTab_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is not null)
        {
            ViewModel.SelectedBottomTab = CatalogBottomTab.Validation;
        }
    }

    private void RunLogTab_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is not null)
        {
            ViewModel.SelectedBottomTab = CatalogBottomTab.RunLog;
        }
    }
}
