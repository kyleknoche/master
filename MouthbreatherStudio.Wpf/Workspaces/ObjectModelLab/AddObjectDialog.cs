using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace MouthbreatherStudio.Wpf.Workspaces.ObjectModelLab;

/// <summary>Identifies the source kind for an object added to OML.</summary>
public enum AddObjectKind
{
	/// <summary>Existing Dynamic-Link Library (DLL).</summary>
	ExistingDll,
	/// <summary>Script-defined object.</summary>
	ScriptObject
}

/// <summary>Captures the user's object-addition choice.</summary>
/// <param name="Kind">Selected object kind.</param>
/// <param name="DisplayName">Object display name.</param>
/// <param name="DllPath">Selected DLL path, when applicable.</param>
/// <param name="ScriptText">Script body, when applicable.</param>
public sealed record AddObjectDialogResult(AddObjectKind Kind, string DisplayName, string? DllPath, string? ScriptText);

/// <summary>Dialog for adding an existing DLL object or script object to OML.</summary>
public sealed class AddObjectDialog : Window
{
	private readonly RadioButton _existingDllOption;
	private readonly RadioButton _scriptObjectOption;
	private readonly TextBox _nameTextBox;
	private readonly TextBox _dllPathTextBox;
	private readonly TextBox _scriptTextBox;
	private readonly TextBlock _validationText;

	/// <summary>Gets the accepted dialog result, or null before acceptance.</summary>
	public AddObjectDialogResult? Result { get; private set; }

	/// <summary>Initializes the add-object dialog.</summary>
	public AddObjectDialog()
	{
		Title = "Add OML Object";
		Width = 560;
		Height = 520;
		MinWidth = 520;
		MinHeight = 460;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		Background = new SolidColorBrush(Color.FromRgb(17, 20, 23));
		Foreground = new SolidColorBrush(Color.FromRgb(215, 222, 227));

		var root = new Grid { Margin = new Thickness(18) };
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		Content = root;

		root.Children.Add(new TextBlock
		{
			Text = "ADD OBJECT",
			Foreground = new SolidColorBrush(Color.FromRgb(55, 215, 232)),
			FontFamily = new FontFamily("Consolas"),
			FontSize = 13,
			FontWeight = FontWeights.Bold,
			Margin = new Thickness(0, 0, 0, 12)
		});

		var options = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 30, 0, 14) };
		_existingDllOption = new RadioButton
		{
			Content = "Existing DLL",
			IsChecked = true,
			Foreground = Foreground,
			Margin = new Thickness(0, 0, 18, 0)
		};
		_scriptObjectOption = new RadioButton
		{
			Content = "Script Object",
			Foreground = Foreground
		};
		options.Children.Add(_existingDllOption);
		options.Children.Add(_scriptObjectOption);
		Grid.SetRow(options, 1);
		root.Children.Add(options);

		var body = new Grid();
		body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		Grid.SetRow(body, 2);
		root.Children.Add(body);

		body.Children.Add(CreateLabel("Display name"));
		_nameTextBox = CreateTextBox("Object Module");
		_nameTextBox.Margin = new Thickness(0, 22, 0, 12);
		body.Children.Add(_nameTextBox);

		var dllRow = new Grid { Margin = new Thickness(0, 62, 0, 12) };
		dllRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		dllRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_dllPathTextBox = CreateTextBox("");
		_dllPathTextBox.ToolTip = "Path to an existing .dll to represent as an OML object.";
		dllRow.Children.Add(_dllPathTextBox);
		var browseButton = CreateButton("BROWSE");
		browseButton.Margin = new Thickness(8, 0, 0, 0);
		browseButton.Click += BrowseButton_Click;
		Grid.SetColumn(browseButton, 1);
		dllRow.Children.Add(browseButton);
		body.Children.Add(dllRow);

		body.Children.Add(CreateLabel("Script body", 0, 112));
		_scriptTextBox = CreateTextBox("// script object entry point");
		_scriptTextBox.AcceptsReturn = true;
		_scriptTextBox.TextWrapping = TextWrapping.NoWrap;
		_scriptTextBox.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		_scriptTextBox.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
		_scriptTextBox.FontFamily = new FontFamily("Consolas");
		_scriptTextBox.Margin = new Thickness(0, 134, 0, 0);
		body.Children.Add(_scriptTextBox);

		var footer = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = false };
		_validationText = new TextBlock
		{
			Foreground = new SolidColorBrush(Color.FromRgb(214, 154, 45)),
			VerticalAlignment = VerticalAlignment.Center,
			Text = "Choose a DLL or create a script object."
		};
		DockPanel.SetDock(_validationText, Dock.Left);
		footer.Children.Add(_validationText);

		var cancelButton = CreateButton("CANCEL");
		cancelButton.Click += (_, _) => DialogResult = false;
		DockPanel.SetDock(cancelButton, Dock.Right);
		footer.Children.Add(cancelButton);

		var addButton = CreateButton("ADD OBJECT");
		addButton.Margin = new Thickness(0, 0, 8, 0);
		addButton.Click += AddButton_Click;
		DockPanel.SetDock(addButton, Dock.Right);
		footer.Children.Add(addButton);
		Grid.SetRow(footer, 3);
		root.Children.Add(footer);
	}

	private void BrowseButton_Click(object sender, RoutedEventArgs e)
	{
		var dialog = new OpenFileDialog
		{
			Title = "Select Object DLL",
			Filter = "DLL files (*.dll)|*.dll|All files (*.*)|*.*",
			CheckFileExists = true
		};

		if (dialog.ShowDialog(this) == true)
		{
			_dllPathTextBox.Text = dialog.FileName;
			if (string.IsNullOrWhiteSpace(_nameTextBox.Text))
			{
				_nameTextBox.Text = Path.GetFileNameWithoutExtension(dialog.FileName);
			}
		}
	}

	private void AddButton_Click(object sender, RoutedEventArgs e)
	{
		var name = string.IsNullOrWhiteSpace(_nameTextBox.Text) ? "Object Module" : _nameTextBox.Text.Trim();
		if (_existingDllOption.IsChecked == true)
		{
			if (string.IsNullOrWhiteSpace(_dllPathTextBox.Text) || !File.Exists(_dllPathTextBox.Text))
			{
				_validationText.Text = "Select an existing DLL first.";
				return;
			}

			Result = new AddObjectDialogResult(AddObjectKind.ExistingDll, name, _dllPathTextBox.Text.Trim(), null);
		}
		else
		{
			var scriptText = string.IsNullOrWhiteSpace(_scriptTextBox.Text) ? "// script object entry point" : _scriptTextBox.Text;
			Result = new AddObjectDialogResult(AddObjectKind.ScriptObject, name, null, scriptText);
		}

		DialogResult = true;
	}

	private TextBlock CreateLabel(string text, double left = 0, double top = 0) =>
		new()
		{
			Text = text.ToUpperInvariant(),
			Foreground = new SolidColorBrush(Color.FromRgb(139, 150, 158)),
			FontFamily = new FontFamily("Consolas"),
			FontSize = 10,
			Margin = new Thickness(left, top, 0, 0)
		};

	private TextBox CreateTextBox(string text) =>
		new()
		{
			Text = text,
			Background = new SolidColorBrush(Color.FromRgb(23, 27, 31)),
			Foreground = Foreground,
			BorderBrush = new SolidColorBrush(Color.FromRgb(60, 68, 76)),
			CaretBrush = new SolidColorBrush(Color.FromRgb(55, 215, 232)),
			Padding = new Thickness(8, 5, 8, 5)
		};

	private Button CreateButton(string text) =>
		new()
		{
			Content = text,
			Background = new SolidColorBrush(Color.FromRgb(32, 38, 43)),
			Foreground = Foreground,
			BorderBrush = new SolidColorBrush(Color.FromRgb(102, 113, 123)),
			Padding = new Thickness(10, 5, 10, 5),
			MinWidth = 84
		};
}
