using System.Windows;

namespace Workbench.Wpf;

/// <summary>
/// Modal Object Modeler workspace.
/// </summary>
public partial class ObjectModelerWindow : Window
{
	private readonly MainWindowViewModel _viewModel;

	public ObjectModelerWindow(MainWindowViewModel viewModel)
	{
		InitializeComponent();
		_viewModel = viewModel;
		DataContext = _viewModel;
	}

	private void ParseButton_Click(object sender, RoutedEventArgs e)
	{
		_viewModel.AnalyzeUmlDraft();
	}

	private void NormalizeButton_Click(object sender, RoutedEventArgs e)
	{
		_viewModel.NormalizeUmlDraft();
	}

	private void ResetButton_Click(object sender, RoutedEventArgs e)
	{
		_viewModel.ResetUmlDraftTemplate();
	}

	private async void SaveButton_Click(object sender, RoutedEventArgs e)
	{
		await _viewModel.SaveObjectModelLabStateAsync();
	}

	private async void LoadButton_Click(object sender, RoutedEventArgs e)
	{
		await _viewModel.LoadObjectModelLabStateAsync();
	}

	private async void ExportButton_Click(object sender, RoutedEventArgs e)
	{
		await _viewModel.ExportUmlGraphJsonAsync();
	}

	private async void ImportButton_Click(object sender, RoutedEventArgs e)
	{
		await _viewModel.ImportUmlGraphJsonAsync();
	}

	private void CloseButton_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}
}
