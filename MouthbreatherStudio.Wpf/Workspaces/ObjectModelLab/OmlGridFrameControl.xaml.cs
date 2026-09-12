using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Workbench.Core.ObjectModelLab;

namespace MouthbreatherStudio.Wpf.Workspaces.ObjectModelLab;

public partial class OmlGridFrameControl : UserControl
{
	private readonly OmlSurface _surface;
	private readonly Dictionary<string, FrameworkElement> _nodeElements = new(StringComparer.OrdinalIgnoreCase);
	private int _objectCount;
	private int _rackCount;
	private OmlNode? _dragNode;
	private Point _dragOrigin;
	private OmlVector3 _dragNodeOrigin;

	/// <summary>Initializes an empty OML grid frame.</summary>
	public OmlGridFrameControl()
	{
		InitializeComponent();
		_surface = OmlSurface.CreateNew("OML_GRID_A");
		Loaded += (_, _) => RenderSurface();
	}

	/// <summary>Replaces the surface with a visual relationship between two music objects.</summary>
	/// <param name="sourceObject">Source object label.</param>
	/// <param name="matchedObject">Matched object label.</param>
	/// <param name="relationshipType">Relationship label.</param>
	/// <param name="confidence">Relationship confidence from zero to one.</param>
	public void LoadMusicRelationship(string sourceObject, string matchedObject, string relationshipType, double confidence)
	{
		ClearSurface();
		var source = new OmlNode(
			new OmlNodeId("music-source"),
			sourceObject,
			OmlNodeKind.Object,
			new OmlNodeGeometry(OmlTransform.At(260, 240, 18), new OmlSize3(320, 126, 32)),
			OmlNodeStatus.Healthy);
		var target = new OmlNode(
			new OmlNodeId("music-match"),
			matchedObject,
			OmlNodeKind.PluginDevice,
			new OmlNodeGeometry(OmlTransform.At(840, 240, 22), new OmlSize3(320, 132, 38)),
			OmlNodeStatus.Healthy);

		_surface.AddNode(source);
		_surface.AddNode(target);
		_surface.AddPort(source.Id, new OmlPort(new OmlPortId("music-source:bridge"), relationshipType, OmlPortDirection.Output, new OmlPortCompatibility("music-relationship"), new OmlPortAnchor(OmlNodeFace.Right, new OmlVector2(1, 0.5))));
		_surface.AddPort(target.Id, new OmlPort(new OmlPortId("music-match:target"), "MATCH", OmlPortDirection.Input, new OmlPortCompatibility("music-relationship"), new OmlPortAnchor(OmlNodeFace.Left, new OmlVector2(0, 0.5))));
		_surface.AddRoute(source.Id, new OmlPortId("music-source:bridge"), target.Id, new OmlPortId("music-match:target"), OmlRouteKind.ObjectReference);
		_surface.Select("music-source");
		CommandHintText.Text = $"relationship {relationshipType} loaded / confidence {confidence:P0}";
		RenderSurface();
	}

	private void SurfaceCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => RenderSurface();

	private void SurfaceCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		if (e.Source == SurfaceCanvas)
		{
			_surface.ClearSelection();
			UpdateStatus(_surface.Inspect());
			RenderSurface();
		}
	}

	private void SurfaceCanvas_MouseMove(object sender, MouseEventArgs e)
	{
		if (_dragNode is null || e.LeftButton != MouseButtonState.Pressed)
		{
			return;
		}

		var current = e.GetPosition(SurfaceCanvas);
		var delta = current - _dragOrigin;
		var sceneDelta = ToScene(delta);
		_surface.MoveNode(
			_dragNode.Id,
			new OmlVector3(_dragNodeOrigin.X + sceneDelta.X, _dragNodeOrigin.Y + sceneDelta.Y, _dragNodeOrigin.Z));
		RenderSurface();
	}

	private void SurfaceCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		if (_dragNode is null)
		{
			return;
		}

		_dragNode = null;
		SurfaceCanvas.ReleaseMouseCapture();
	}

	private void RenderSurface()
	{
		if (SurfaceCanvas.ActualWidth <= 0 || SurfaceCanvas.ActualHeight <= 0)
		{
			return;
		}

		SurfaceCanvas.Children.Clear();
		_nodeElements.Clear();
		DrawGrid();
		DrawRoutes();
		DrawNodes();
		UpdateStatus(_surface.Inspect(_surface.Selection.SelectedIds.FirstOrDefault()));
	}

	private void DrawGrid()
	{
		var gridBrush = new SolidColorBrush(Color.FromArgb(70, 151, 160, 166));
		var sceneStep = _surface.SceneSpace.GridSize * ScaleX;

		for (var x = sceneStep; x < SurfaceCanvas.ActualWidth; x += sceneStep)
		{
			SurfaceCanvas.Children.Add(new Line
			{
				X1 = x,
				Y1 = 0,
				X2 = x,
				Y2 = SurfaceCanvas.ActualHeight,
				Stroke = gridBrush,
				StrokeThickness = 0.5,
				IsHitTestVisible = false
			});
		}

		for (var y = sceneStep; y < SurfaceCanvas.ActualHeight; y += sceneStep)
		{
			SurfaceCanvas.Children.Add(new Line
			{
				X1 = 0,
				Y1 = y,
				X2 = SurfaceCanvas.ActualWidth,
				Y2 = y,
				Stroke = gridBrush,
				StrokeThickness = 0.5,
				IsHitTestVisible = false
			});
		}
	}

	private void DrawRoutes()
	{
		foreach (var route in _surface.Routes)
		{
			var source = ResolvePortPoint(route.SourceNodeId, route.SourcePortId);
			var target = ResolvePortPoint(route.TargetNodeId, route.TargetPortId);
			if (source is null || target is null)
			{
				continue;
			}

			var cable = new Line
			{
				X1 = source.Value.X,
				Y1 = source.Value.Y,
				X2 = target.Value.X,
				Y2 = target.Value.Y,
				Stroke = RouteBrush(route),
				StrokeThickness = route.Kind == OmlRouteKind.PluginSignal ? 3 : 2.4,
				StrokeStartLineCap = PenLineCap.Round,
				StrokeEndLineCap = PenLineCap.Round,
				IsHitTestVisible = false
			};

			if (route.Style.IsDashed)
			{
				cable.StrokeDashArray = new DoubleCollection { 4, 3 };
			}

			SurfaceCanvas.Children.Add(cable);

			var label = new TextBlock
			{
				Text = route.Kind.ToString(),
				Foreground = Brushes.Black,
				Background = new SolidColorBrush(Color.FromArgb(210, 230, 232, 231)),
				FontFamily = new FontFamily("Consolas"),
				FontSize = 10,
				Padding = new Thickness(4, 1, 4, 1),
				IsHitTestVisible = false
			};
			Canvas.SetLeft(label, (source.Value.X + target.Value.X) / 2 - 42);
			Canvas.SetTop(label, (source.Value.Y + target.Value.Y) / 2 - 18);
			SurfaceCanvas.Children.Add(label);
		}
	}

	private void DrawNodes()
	{
		foreach (var node in _surface.Nodes)
		{
			var nodeElement = CreateNodeElement(node);
			var position = ToCanvas(node.Geometry.Transform.Position);
			Canvas.SetLeft(nodeElement, position.X);
			Canvas.SetTop(nodeElement, position.Y);
			SurfaceCanvas.Children.Add(nodeElement);
			_nodeElements[node.Id.Value] = nodeElement;
		}
	}

	private FrameworkElement CreateNodeElement(OmlNode node)
	{
		var isSelected = _surface.Selection.Contains(node.Id.Value);
		var accent = NodeAccentBrush(node);
		var border = new Border
		{
			Width = ScaleWidth(node.Geometry.Size.Width),
			Height = ScaleHeight(node.Geometry.Size.Height),
			Background = new LinearGradientBrush(Color.FromRgb(31, 38, 43), Color.FromRgb(13, 17, 20), 90),
			BorderBrush = isSelected ? accent : FindBrush("OmlOuterRailBrush"),
			BorderThickness = new Thickness(isSelected ? 2 : 1),
			CornerRadius = new CornerRadius(3),
			Effect = new System.Windows.Media.Effects.DropShadowEffect
			{
				Color = Colors.Black,
				BlurRadius = 15,
				ShadowDepth = 4,
				Opacity = 0.28
			},
			Tag = node,
			ToolTip = $"Live node: {node.Label}. Drag to move. Ports and cables redraw from the OML surface model."
		};

		var shell = new Grid();
		shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(node.Kind == OmlNodeKind.PluginDevice ? 18 : 12) });
		shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });

		var leftRail = new Border
		{
			Background = new LinearGradientBrush(Color.FromArgb(205, 10, 13, 16), Color.FromArgb(205, 38, 45, 51), 90),
			BorderBrush = accent,
			BorderThickness = new Thickness(0, 0, 1, 0)
		};
		leftRail.Child = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			Children =
			{
				CreateBolt(accent),
				CreateRailSlot(),
				CreateRailSlot(),
				CreateBolt(accent)
			}
		};
		shell.Children.Add(leftRail);

		var face = new Grid { Margin = new Thickness(10, 8, 8, 8) };
		Grid.SetColumn(face, 1);
		face.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		face.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		face.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		shell.Children.Add(face);

		var heading = new Grid();
		heading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		heading.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		heading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		heading.Children.Add(new Ellipse
		{
			Width = 9,
			Height = 9,
			Fill = StatusBrush(node.Status),
			Stroke = FindBrush("OmlCanvasPlateBrush"),
			StrokeThickness = 0.8,
			Margin = new Thickness(0, 1, 8, 0),
			VerticalAlignment = VerticalAlignment.Center
		});

		var title = new TextBlock
		{
			Text = node.Label,
			Foreground = FindBrush("OmlHeaderTextBrush"),
			FontWeight = FontWeights.SemiBold,
			FontSize = node.Kind == OmlNodeKind.PluginDevice ? 14 : 13,
			TextTrimming = TextTrimming.CharacterEllipsis
		};
		Grid.SetColumn(title, 1);
		heading.Children.Add(title);

		var code = new TextBlock
		{
			Text = NodeModuleCode(node),
			Foreground = accent,
			FontFamily = new FontFamily("Consolas"),
			FontSize = 10,
			FontWeight = FontWeights.Bold,
			Margin = new Thickness(9, 1, 0, 0)
		};
		Grid.SetColumn(code, 2);
		heading.Children.Add(code);
		face.Children.Add(heading);

		var center = new Grid { Margin = new Thickness(0, 9, 0, 5) };
		center.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		center.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		center.Children.Add(CreateVentStack(accent));
		var kind = new TextBlock
		{
			Text = $"{node.Kind}".ToUpperInvariant(),
			Foreground = FindBrush("OmlMutedTextBrush"),
			FontFamily = new FontFamily("Consolas"),
			FontSize = 10,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(10, 0, 0, 0)
		};
		Grid.SetColumn(kind, 1);
		center.Children.Add(kind);
		Grid.SetRow(center, 1);
		face.Children.Add(center);

		var ports = new DockPanel { LastChildFill = false };
		foreach (var port in node.Ports)
		{
			var portDot = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Margin = new Thickness(0, 0, 12, 0),
				ToolTip = $"{port.Label} / {port.Direction} / {port.Compatibility.Channel}"
			};
			portDot.Children.Add(new Ellipse
			{
				Width = 11,
				Height = 11,
				Stroke = FindBrush("OmlCanvasPlateBrush"),
				StrokeThickness = 1,
				Fill = port.Direction == OmlPortDirection.Input ? FindBrush("OmlAmberBrush") : FindBrush("OmlCyanBrush"),
				Margin = new Thickness(0, 0, 4, 0)
			});
			portDot.Children.Add(new TextBlock
			{
				Text = port.Label,
				Foreground = FindBrush("OmlMutedTextBrush"),
				FontFamily = new FontFamily("Consolas"),
				FontSize = 10
			});
			ports.Children.Add(portDot);
		}

		Grid.SetRow(ports, 2);
		face.Children.Add(ports);

		var rightHeatSink = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Stretch,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0, 8, 4, 8)
		};
		for (var index = 0; index < 5; index++)
		{
			rightHeatSink.Children.Add(new Rectangle
			{
				Width = 2,
				Height = 10,
				Fill = index == 2 ? accent : FindBrush("OmlRailMarkDimBrush"),
				Margin = new Thickness(0, 0, 0, 4)
			});
		}

		Grid.SetColumn(rightHeatSink, 2);
		shell.Children.Add(rightHeatSink);

		border.Child = shell;
		border.MouseLeftButtonDown += Node_MouseLeftButtonDown;
		return border;
	}

	private FrameworkElement CreateBolt(Brush accent) =>
		new Ellipse
		{
			Width = 5,
			Height = 5,
			Fill = accent,
			Opacity = 0.9,
			Margin = new Thickness(0, 6, 0, 6),
			HorizontalAlignment = HorizontalAlignment.Center
		};

	private FrameworkElement CreateRailSlot() =>
		new Rectangle
		{
			Width = 3,
			Height = 16,
			Fill = FindBrush("OmlRailMarkDimBrush"),
			Margin = new Thickness(0, 2, 0, 2),
			HorizontalAlignment = HorizontalAlignment.Center
		};

	private FrameworkElement CreateVentStack(Brush accent)
	{
		var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
		for (var index = 0; index < 4; index++)
		{
			stack.Children.Add(new Border
			{
				Height = 3,
				Width = 72 - (index * 8),
				Background = index == 0 ? accent : FindBrush("OmlRailMarkDimBrush"),
				Opacity = index == 0 ? 0.82 : 0.72,
				CornerRadius = new CornerRadius(1),
				Margin = new Thickness(0, 0, 0, 5)
			});
		}

		return stack;
	}

	private string NodeModuleCode(OmlNode node) =>
		node.Kind switch
		{
			OmlNodeKind.PluginDevice => "RACK-ZEUS",
			OmlNodeKind.Service => "CORE-MOD",
			OmlNodeKind.Object => "OBJ-ZEUS",
			_ => "MOD-ZEUS"
		};

	private void AddObject_Click(object sender, RoutedEventArgs e)
	{
		ShowAddObjectDialog();
		RenderSurface();
	}

	private void AddRack_Click(object sender, RoutedEventArgs e)
	{
		AddRackModule();
		RenderSurface();
	}

	private void SeedDemo_Click(object sender, RoutedEventArgs e)
	{
		LoadDemoSurface();
		RenderSurface();
	}

	private void ClearSurface_Click(object sender, RoutedEventArgs e)
	{
		ClearSurface();
		RenderSurface();
	}

	private void CommandLineTextBox_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key != Key.Enter)
		{
			return;
		}

		RunCommand(CommandLineTextBox.Text);
		CommandLineTextBox.Clear();
		e.Handled = true;
	}

	private void RunCommand(string? commandText)
	{
		var command = (commandText ?? string.Empty).Trim().ToLowerInvariant();
		switch (command)
		{
			case "add object":
			case "object":
			case "ao":
				ShowAddObjectDialog();
				break;
			case "add rack":
			case "rack":
			case "ar":
				AddRackModule();
				CommandHintText.Text = "added rack module";
				break;
			case "seed demo":
			case "demo":
				LoadDemoSurface();
				CommandHintText.Text = "demo fixture loaded";
				break;
			case "clear":
			case "cls":
				ClearSurface();
				CommandHintText.Text = "surface cleared";
				break;
			default:
				CommandHintText.Text = "unknown command: add object | add rack | seed demo | clear";
				break;
		}

		RenderSurface();
	}

	private void ShowAddObjectDialog()
	{
		var dialog = new AddObjectDialog
		{
			Owner = Window.GetWindow(this)
		};

		if (dialog.ShowDialog() != true || dialog.Result is null)
		{
			CommandHintText.Text = "add object canceled";
			return;
		}

		if (dialog.Result.Kind == AddObjectKind.ExistingDll)
		{
			AddDllObjectModule(dialog.Result);
			CommandHintText.Text = $"added dll object: {dialog.Result.DisplayName}";
		}
		else
		{
			AddScriptObjectModule(dialog.Result);
			CommandHintText.Text = $"added script object: {dialog.Result.DisplayName}";
		}
	}

	private void AddDllObjectModule(AddObjectDialogResult result)
	{
		_objectCount++;
		var displayName = string.IsNullOrWhiteSpace(result.DisplayName) ? $"DLL Object {_objectCount}" : result.DisplayName;
		var node = new OmlNode(
			new OmlNodeId($"dll-object-{_objectCount}"),
			displayName,
			OmlNodeKind.PluginDevice,
			new OmlNodeGeometry(OmlTransform.At(160 + ((_objectCount - 1) * 70), 160 + ((_objectCount - 1) * 38), 18), new OmlSize3(240, 126, 32)),
			OmlNodeStatus.Healthy);
		_surface.AddNode(node);
		_surface.AddPort(node.Id, new OmlPort(new OmlPortId($"{node.Id.Value}:dll"), "DLL", OmlPortDirection.Input, new OmlPortCompatibility("assembly"), new OmlPortAnchor(OmlNodeFace.Left, new OmlVector2(0, 0.5))));
		_surface.AddPort(node.Id, new OmlPort(new OmlPortId($"{node.Id.Value}:out"), "OUT", OmlPortDirection.Output, new OmlPortCompatibility("object-model"), new OmlPortAnchor(OmlNodeFace.Right, new OmlVector2(1, 0.5))));
		_surface.Select(node.Id.Value);
	}

	private void AddScriptObjectModule(AddObjectDialogResult result)
	{
		_objectCount++;
		var displayName = string.IsNullOrWhiteSpace(result.DisplayName) ? $"Script Object {_objectCount}" : result.DisplayName;
		var node = new OmlNode(
			new OmlNodeId($"script-object-{_objectCount}"),
			displayName,
			OmlNodeKind.Object,
			new OmlNodeGeometry(OmlTransform.At(160 + ((_objectCount - 1) * 70), 160 + ((_objectCount - 1) * 38), 18), new OmlSize3(250, 126, 32)),
			OmlNodeStatus.Draft);
		_surface.AddNode(node);
		_surface.AddPort(node.Id, new OmlPort(new OmlPortId($"{node.Id.Value}:script"), "SCRIPT", OmlPortDirection.Bidirectional, new OmlPortCompatibility("script-object"), new OmlPortAnchor(OmlNodeFace.Left, new OmlVector2(0, 0.5))));
		_surface.AddPort(node.Id, new OmlPort(new OmlPortId($"{node.Id.Value}:out"), "OUT", OmlPortDirection.Output, new OmlPortCompatibility("object-model"), new OmlPortAnchor(OmlNodeFace.Right, new OmlVector2(1, 0.5))));
		_surface.Select(node.Id.Value);
	}

	private void AddRackModule()
	{
		_rackCount++;
		var node = new OmlNode(
			new OmlNodeId($"rack-module-{_rackCount}"),
			$"Rack Module {_rackCount}",
			OmlNodeKind.PluginDevice,
			new OmlNodeGeometry(OmlTransform.At(720 + ((_rackCount - 1) * 56), 190 + ((_rackCount - 1) * 46), 22), new OmlSize3(270, 132, 38)),
			OmlNodeStatus.Warning);
		_surface.AddNode(node);
		_surface.AddPort(node.Id, new OmlPort(new OmlPortId($"{node.Id.Value}:in"), "IN", OmlPortDirection.Input, new OmlPortCompatibility("plugin-signal"), new OmlPortAnchor(OmlNodeFace.Left, new OmlVector2(0, 0.5))));
		_surface.Select(node.Id.Value);
	}

	private void LoadDemoSurface()
	{
		ClearSurface();
		var demo = OmlSurfaceSampleFactory.CreatePatchBaySurface();
		foreach (var node in demo.Nodes)
		{
			var clone = new OmlNode(node.Id, node.Label, node.Kind, node.Geometry, node.Status);
			_surface.AddNode(clone);
			foreach (var port in node.Ports)
			{
				_surface.AddPort(clone.Id, port);
			}
		}

		foreach (var route in demo.Routes)
		{
			_surface.AddRoute(route.SourceNodeId, route.SourcePortId, route.TargetNodeId, route.TargetPortId, route.Kind);
		}
	}

	private void ClearSurface()
	{
		foreach (var node in _surface.Nodes.ToArray())
		{
			_surface.DeleteNode(node.Id);
		}

		_surface.CancelRoute();
		_surface.ClearSelection();
		_objectCount = 0;
		_rackCount = 0;
	}

	private void Node_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		if (sender is not Border { Tag: OmlNode node })
		{
			return;
		}

		_surface.Select(node.Id.Value, (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control);
		_dragNode = node;
		_dragOrigin = e.GetPosition(SurfaceCanvas);
		_dragNodeOrigin = node.Geometry.Transform.Position;
		SurfaceCanvas.CaptureMouse();
		UpdateStatus(_surface.Inspect(node.Id.Value));
		RenderSurface();
		e.Handled = true;
	}

	private Point? ResolvePortPoint(OmlNodeId nodeId, OmlPortId portId)
	{
		var node = _surface.FindNode(nodeId);
		var port = _surface.FindPort(nodeId, portId);
		if (node is null || port is null)
		{
			return null;
		}

		var topLeft = ToCanvas(node.Geometry.Transform.Position);
		var width = ScaleWidth(node.Geometry.Size.Width);
		var height = ScaleHeight(node.Geometry.Size.Height);

		return port.Anchor.Face switch
		{
			OmlNodeFace.Left => new Point(topLeft.X, topLeft.Y + (height * port.Anchor.Offset.Y)),
			OmlNodeFace.Right => new Point(topLeft.X + width, topLeft.Y + (height * port.Anchor.Offset.Y)),
			OmlNodeFace.Top => new Point(topLeft.X + (width * port.Anchor.Offset.X), topLeft.Y),
			OmlNodeFace.Bottom => new Point(topLeft.X + (width * port.Anchor.Offset.X), topLeft.Y + height),
			_ => new Point(topLeft.X + (width * port.Anchor.Offset.X), topLeft.Y + (height * port.Anchor.Offset.Y))
		};
	}

	private void UpdateStatus(OmlInspectionTarget target)
	{
		SurfaceStatusText.Text = $"{_surface.Nodes.Count} NODES / {_surface.Routes.Count} ROUTES";
		RouteStatusText.Text = _surface.RouteAuthoringSession is null ? "ROUTE IDLE" : "ROUTE ARMED";
		InspectionText.Text = $"{target.Kind}: {target.Label}";
	}

	private Point ToCanvas(OmlVector3 position) => new(position.X * ScaleX, position.Y * ScaleY);

	private OmlVector2 ToScene(Vector delta) => new(delta.X / ScaleX, delta.Y / ScaleY);

	private double ScaleWidth(double width) => width * ScaleX;

	private double ScaleHeight(double height) => height * ScaleY;

	private double ScaleX => SurfaceCanvas.ActualWidth / _surface.SceneSpace.Width;

	private double ScaleY => SurfaceCanvas.ActualHeight / _surface.SceneSpace.Height;

	private Brush FindBrush(string key) => (Brush)FindResource(key);

	private Brush StatusBrush(OmlNodeStatus status) =>
		status switch
		{
			OmlNodeStatus.Warning => FindBrush("OmlAmberBrush"),
			OmlNodeStatus.Error => FindBrush("OmlRedBrush"),
			OmlNodeStatus.Muted => FindBrush("OmlRailMarkBrush"),
			_ => FindBrush("OmlCyanBrush")
		};

	private Brush NodeAccentBrush(OmlNode node) =>
		node.Kind switch
		{
			OmlNodeKind.PluginDevice => FindBrush("OmlAmberBrush"),
			OmlNodeKind.Boundary => FindBrush("OmlRedBrush"),
			_ => FindBrush("OmlCyanBrush")
		};

	private Brush RouteBrush(OmlRoute route) =>
		route.Kind switch
		{
			OmlRouteKind.PluginSignal => FindBrush("OmlAmberBrush"),
			OmlRouteKind.DiagnosticLink => FindBrush("OmlRedBrush"),
			_ => FindBrush("OmlCyanBrush")
		};
}
