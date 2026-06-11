namespace Workbench.Core.ObjectModelLab;

public readonly record struct OmlSurfaceId(string Value)
{
	public static OmlSurfaceId New() => new($"surface-{Guid.NewGuid():N}");
}

public readonly record struct OmlNodeId(string Value);

public readonly record struct OmlPortId(string Value);

public readonly record struct OmlRouteId(string Value)
{
	public static OmlRouteId New() => new($"route-{Guid.NewGuid():N}");
}

public readonly record struct OmlVector2(double X, double Y);

public readonly record struct OmlVector3(double X, double Y, double Z);

public readonly record struct OmlSize3(double Width, double Height, double Depth);

public sealed record OmlSurfaceMetadata(string Name, string Purpose, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
	public static OmlSurfaceMetadata Default(string name) =>
		new(name, "Object Model Lab surface", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

	public OmlSurfaceMetadata Touch() => this with { UpdatedAt = DateTimeOffset.UtcNow };
}

public sealed record OmlSceneSpace(double Width, double Height, double GridSize, string Unit)
{
	public static OmlSceneSpace Default() => new(1600, 980, 16, "px");
}

public sealed record OmlCameraBookmark(string Name, OmlVector3 Position, double Zoom);

public sealed record OmlTransform(OmlVector3 Position, OmlVector3 Rotation)
{
	public static OmlTransform At(double x, double y, double z = 0) => new(new OmlVector3(x, y, z), new OmlVector3(0, 0, 0));

	public OmlTransform MoveTo(OmlVector3 position) => this with { Position = position };
}

public enum OmlNodeKind
{
	Object,
	PluginDevice,
	DataStore,
	Service,
	Boundary
}

public enum OmlNodeStatus
{
	Healthy,
	Warning,
	Error,
	Muted,
	Draft
}

public enum OmlNodeFace
{
	Left,
	Right,
	Top,
	Bottom,
	Front,
	Back
}

public enum OmlPortDirection
{
	Input,
	Output,
	Bidirectional
}

public enum OmlRouteKind
{
	ObjectReference,
	DataFlow,
	PluginSignal,
	DiagnosticLink,
	LooseDraft
}

public enum OmlRouteStatus
{
	Healthy,
	Warning,
	Error,
	Muted,
	Draft
}

public enum OmlInspectionTargetKind
{
	Surface,
	Node,
	Port,
	Route
}

public enum OmlDiagnosticSeverity
{
	Info,
	Warning,
	Error
}

public sealed record OmlNodeGeometry(OmlTransform Transform, OmlSize3 Size)
{
	public OmlNodeGeometry MoveTo(OmlVector3 position) => this with { Transform = Transform.MoveTo(position) };
}

public sealed record OmlPortCompatibility(string Channel, bool AllowsLooseDraft = false)
{
	public bool IsCompatibleWith(OmlPortCompatibility other) =>
		AllowsLooseDraft || other.AllowsLooseDraft || string.Equals(Channel, other.Channel, StringComparison.OrdinalIgnoreCase);
}

public sealed record OmlPortAnchor(OmlNodeFace Face, OmlVector2 Offset);

public sealed record OmlCableStyle(string SignalColorKey, string ThicknessKey, bool IsDashed, bool IsEmphasized);

public sealed record OmlRouteBend(OmlVector2 Position);

public sealed record OmlDiagnostic(OmlDiagnosticSeverity Severity, string Code, string Message);

public sealed record OmlInspectionTarget(OmlInspectionTargetKind Kind, string Id, string Label);

public sealed record OmlSurfaceCommandResult(bool Succeeded, IReadOnlyList<OmlDiagnostic> Diagnostics)
{
	public static OmlSurfaceCommandResult Success() => new(true, Array.Empty<OmlDiagnostic>());

	public static OmlSurfaceCommandResult Failed(params OmlDiagnostic[] diagnostics) => new(false, diagnostics);
}

public sealed record OmlSurfaceCommand(string Name, IReadOnlyDictionary<string, string> Arguments);

public sealed class OmlPort
{
	public OmlPort(OmlPortId id, string label, OmlPortDirection direction, OmlPortCompatibility compatibility, OmlPortAnchor anchor)
	{
		Id = id;
		Label = label;
		Direction = direction;
		Compatibility = compatibility;
		Anchor = anchor;
	}

	public OmlPortId Id { get; }

	public string Label { get; }

	public OmlPortDirection Direction { get; }

	public OmlPortCompatibility Compatibility { get; }

	public OmlPortAnchor Anchor { get; }
}

public sealed class OmlNode
{
	private readonly List<OmlPort> _ports = new();

	public OmlNode(OmlNodeId id, string label, OmlNodeKind kind, OmlNodeGeometry geometry, OmlNodeStatus status = OmlNodeStatus.Healthy)
	{
		Id = id;
		Label = label;
		Kind = kind;
		Geometry = geometry;
		Status = status;
	}

	public OmlNodeId Id { get; }

	public string Label { get; }

	public OmlNodeKind Kind { get; }

	public OmlNodeStatus Status { get; private set; }

	public OmlNodeGeometry Geometry { get; private set; }

	public IReadOnlyList<OmlPort> Ports => _ports;

	public OmlSurfaceCommandResult AddPort(OmlPort port)
	{
		if (_ports.Any(item => item.Id == port.Id))
		{
			return OmlSurfaceCommandResult.Failed(new OmlDiagnostic(OmlDiagnosticSeverity.Error, "duplicate-port", $"Node '{Id.Value}' already has port '{port.Id.Value}'."));
		}

		_ports.Add(port);
		return OmlSurfaceCommandResult.Success();
	}

	public void MoveTo(OmlVector3 position) => Geometry = Geometry.MoveTo(position);

	public void SetStatus(OmlNodeStatus status) => Status = status;

	public OmlPort? FindPort(OmlPortId portId) => _ports.FirstOrDefault(item => item.Id == portId);
}

public sealed class OmlRoute
{
	public OmlRoute(
		OmlRouteId id,
		OmlNodeId sourceNodeId,
		OmlPortId sourcePortId,
		OmlNodeId targetNodeId,
		OmlPortId targetPortId,
		OmlRouteKind kind,
		OmlRouteStatus status,
		OmlCableStyle style,
		IReadOnlyList<OmlRouteBend>? bends = null)
	{
		Id = id;
		SourceNodeId = sourceNodeId;
		SourcePortId = sourcePortId;
		TargetNodeId = targetNodeId;
		TargetPortId = targetPortId;
		Kind = kind;
		Status = status;
		Style = style;
		Bends = bends ?? Array.Empty<OmlRouteBend>();
	}

	public OmlRouteId Id { get; }

	public OmlNodeId SourceNodeId { get; }

	public OmlPortId SourcePortId { get; }

	public OmlNodeId TargetNodeId { get; }

	public OmlPortId TargetPortId { get; }

	public OmlRouteKind Kind { get; }

	public OmlRouteStatus Status { get; private set; }

	public OmlCableStyle Style { get; }

	public IReadOnlyList<OmlRouteBend> Bends { get; }

	public void SetStatus(OmlRouteStatus status) => Status = status;
}

public sealed class OmlSelectionState
{
	private readonly HashSet<string> _selectedIds = new(StringComparer.OrdinalIgnoreCase);

	public IReadOnlyCollection<string> SelectedIds => _selectedIds;

	public void SelectSingle(string id)
	{
		_selectedIds.Clear();
		_selectedIds.Add(id);
	}

	public void Toggle(string id)
	{
		if (!_selectedIds.Add(id))
		{
			_selectedIds.Remove(id);
		}
	}

	public void Clear() => _selectedIds.Clear();

	public bool Contains(string id) => _selectedIds.Contains(id);
}

public sealed class OmlRouteAuthoringSession
{
	public OmlRouteAuthoringSession(OmlNodeId sourceNodeId, OmlPortId sourcePortId, OmlVector2 previewTarget)
	{
		SourceNodeId = sourceNodeId;
		SourcePortId = sourcePortId;
		PreviewTarget = previewTarget;
	}

	public OmlNodeId SourceNodeId { get; }

	public OmlPortId SourcePortId { get; }

	public OmlVector2 PreviewTarget { get; private set; }

	public void PreviewTo(OmlVector2 target) => PreviewTarget = target;
}

public sealed class OmlSurface
{
	private readonly List<OmlNode> _nodes = new();
	private readonly List<OmlRoute> _routes = new();
	private readonly List<OmlCameraBookmark> _cameraBookmarks = new();

	private OmlSurface(OmlSurfaceId id, OmlSurfaceMetadata metadata, OmlSceneSpace sceneSpace)
	{
		Id = id;
		Metadata = metadata;
		SceneSpace = sceneSpace;
	}

	public OmlSurfaceId Id { get; }

	public OmlSurfaceMetadata Metadata { get; private set; }

	public OmlSceneSpace SceneSpace { get; }

	public IReadOnlyList<OmlNode> Nodes => _nodes;

	public IReadOnlyList<OmlRoute> Routes => _routes;

	public IReadOnlyList<OmlCameraBookmark> CameraBookmarks => _cameraBookmarks;

	public OmlSelectionState Selection { get; } = new();

	public OmlRouteAuthoringSession? RouteAuthoringSession { get; private set; }

	public static OmlSurface CreateNew(string name) => new(OmlSurfaceId.New(), OmlSurfaceMetadata.Default(name), OmlSceneSpace.Default());

	public OmlSurfaceCommandResult AddNode(OmlNode node)
	{
		if (_nodes.Any(item => item.Id == node.Id))
		{
			return OmlSurfaceCommandResult.Failed(new OmlDiagnostic(OmlDiagnosticSeverity.Error, "duplicate-node", $"Surface already has node '{node.Id.Value}'."));
		}

		_nodes.Add(node);
		Touch();
		return OmlSurfaceCommandResult.Success();
	}

	public OmlSurfaceCommandResult MoveNode(OmlNodeId nodeId, OmlVector3 position)
	{
		var node = FindNode(nodeId);
		if (node is null)
		{
			return MissingNode(nodeId);
		}

		node.MoveTo(position);
		Touch();
		return OmlSurfaceCommandResult.Success();
	}

	public OmlSurfaceCommandResult AddPort(OmlNodeId nodeId, OmlPort port)
	{
		var node = FindNode(nodeId);
		if (node is null)
		{
			return MissingNode(nodeId);
		}

		var result = node.AddPort(port);
		if (result.Succeeded)
		{
			Touch();
		}

		return result;
	}

	public OmlSurfaceCommandResult BeginRoute(OmlNodeId sourceNodeId, OmlPortId sourcePortId, OmlVector2 previewTarget)
	{
		var diagnostic = ValidatePortEndpoint(sourceNodeId, sourcePortId, true);
		if (diagnostic is not null)
		{
			return OmlSurfaceCommandResult.Failed(diagnostic);
		}

		RouteAuthoringSession = new OmlRouteAuthoringSession(sourceNodeId, sourcePortId, previewTarget);
		Touch();
		return OmlSurfaceCommandResult.Success();
	}

	public OmlSurfaceCommandResult PreviewRoute(OmlVector2 previewTarget)
	{
		if (RouteAuthoringSession is null)
		{
			return OmlSurfaceCommandResult.Failed(new OmlDiagnostic(OmlDiagnosticSeverity.Warning, "missing-route-session", "No route authoring session is active."));
		}

		RouteAuthoringSession.PreviewTo(previewTarget);
		return OmlSurfaceCommandResult.Success();
	}

	public OmlSurfaceCommandResult CompleteRoute(OmlNodeId targetNodeId, OmlPortId targetPortId, OmlRouteKind kind)
	{
		if (RouteAuthoringSession is null)
		{
			return OmlSurfaceCommandResult.Failed(new OmlDiagnostic(OmlDiagnosticSeverity.Warning, "missing-route-session", "No route authoring session is active."));
		}

		var result = AddRoute(RouteAuthoringSession.SourceNodeId, RouteAuthoringSession.SourcePortId, targetNodeId, targetPortId, kind);
		if (result.Succeeded)
		{
			RouteAuthoringSession = null;
		}

		return result;
	}

	public OmlSurfaceCommandResult CancelRoute()
	{
		RouteAuthoringSession = null;
		Touch();
		return OmlSurfaceCommandResult.Success();
	}

	public OmlSurfaceCommandResult AddRoute(OmlNodeId sourceNodeId, OmlPortId sourcePortId, OmlNodeId targetNodeId, OmlPortId targetPortId, OmlRouteKind kind)
	{
		var diagnostics = ValidateRoute(sourceNodeId, sourcePortId, targetNodeId, targetPortId);
		if (diagnostics.Count > 0)
		{
			return new OmlSurfaceCommandResult(false, diagnostics);
		}

		var route = new OmlRoute(
			OmlRouteId.New(),
			sourceNodeId,
			sourcePortId,
			targetNodeId,
			targetPortId,
			kind,
			OmlRouteStatus.Healthy,
			new OmlCableStyle(kind.ToString(), "Normal", false, false));
		_routes.Add(route);
		Touch();
		return OmlSurfaceCommandResult.Success();
	}

	public OmlSurfaceCommandResult DeleteRoute(OmlRouteId routeId)
	{
		var route = _routes.FirstOrDefault(item => item.Id == routeId);
		if (route is null)
		{
			return OmlSurfaceCommandResult.Failed(new OmlDiagnostic(OmlDiagnosticSeverity.Warning, "missing-route", $"Route '{routeId.Value}' does not exist."));
		}

		_routes.Remove(route);
		Touch();
		return OmlSurfaceCommandResult.Success();
	}

	public OmlSurfaceCommandResult DeleteNode(OmlNodeId nodeId)
	{
		var node = FindNode(nodeId);
		if (node is null)
		{
			return MissingNode(nodeId);
		}

		_nodes.Remove(node);
		_routes.RemoveAll(item => item.SourceNodeId == nodeId || item.TargetNodeId == nodeId);
		Selection.Clear();
		Touch();
		return OmlSurfaceCommandResult.Success();
	}

	public OmlSurfaceCommandResult Select(string id, bool toggle = false)
	{
		if (toggle)
		{
			Selection.Toggle(id);
		}
		else
		{
			Selection.SelectSingle(id);
		}

		return OmlSurfaceCommandResult.Success();
	}

	public OmlSurfaceCommandResult ClearSelection()
	{
		Selection.Clear();
		return OmlSurfaceCommandResult.Success();
	}

	public OmlInspectionTarget Inspect(string? id = null)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return new OmlInspectionTarget(OmlInspectionTargetKind.Surface, Id.Value, Metadata.Name);
		}

		var node = _nodes.FirstOrDefault(item => string.Equals(item.Id.Value, id, StringComparison.OrdinalIgnoreCase));
		if (node is not null)
		{
			return new OmlInspectionTarget(OmlInspectionTargetKind.Node, node.Id.Value, node.Label);
		}

		foreach (var candidateNode in _nodes)
		{
			var port = candidateNode.Ports.FirstOrDefault(item => string.Equals(item.Id.Value, id, StringComparison.OrdinalIgnoreCase));
			if (port is not null)
			{
				return new OmlInspectionTarget(OmlInspectionTargetKind.Port, port.Id.Value, $"{candidateNode.Label} / {port.Label}");
			}
		}

		var route = _routes.FirstOrDefault(item => string.Equals(item.Id.Value, id, StringComparison.OrdinalIgnoreCase));
		return route is null
			? new OmlInspectionTarget(OmlInspectionTargetKind.Surface, Id.Value, Metadata.Name)
			: new OmlInspectionTarget(OmlInspectionTargetKind.Route, route.Id.Value, $"{route.SourceNodeId.Value} -> {route.TargetNodeId.Value}");
	}

	public OmlNode? FindNode(OmlNodeId id) => _nodes.FirstOrDefault(item => item.Id == id);

	public OmlPort? FindPort(OmlNodeId nodeId, OmlPortId portId) => FindNode(nodeId)?.FindPort(portId);

	private List<OmlDiagnostic> ValidateRoute(OmlNodeId sourceNodeId, OmlPortId sourcePortId, OmlNodeId targetNodeId, OmlPortId targetPortId)
	{
		var diagnostics = new List<OmlDiagnostic>();
		var sourceNode = FindNode(sourceNodeId);
		var targetNode = FindNode(targetNodeId);
		var sourcePort = sourceNode?.FindPort(sourcePortId);
		var targetPort = targetNode?.FindPort(targetPortId);

		if (sourceNode is null)
		{
			diagnostics.Add(new OmlDiagnostic(OmlDiagnosticSeverity.Error, "missing-source-node", $"Source node '{sourceNodeId.Value}' does not exist."));
		}

		if (targetNode is null)
		{
			diagnostics.Add(new OmlDiagnostic(OmlDiagnosticSeverity.Error, "missing-target-node", $"Target node '{targetNodeId.Value}' does not exist."));
		}

		if (sourceNode is not null && sourcePort is null)
		{
			diagnostics.Add(new OmlDiagnostic(OmlDiagnosticSeverity.Error, "missing-source-port", $"Source port '{sourcePortId.Value}' does not exist."));
		}

		if (targetNode is not null && targetPort is null)
		{
			diagnostics.Add(new OmlDiagnostic(OmlDiagnosticSeverity.Error, "missing-target-port", $"Target port '{targetPortId.Value}' does not exist."));
		}

		if (sourceNodeId == targetNodeId)
		{
			diagnostics.Add(new OmlDiagnostic(OmlDiagnosticSeverity.Error, "self-route", "Routes must connect two different nodes."));
		}

		if (_routes.Any(item =>
			item.SourceNodeId == sourceNodeId &&
			item.SourcePortId == sourcePortId &&
			item.TargetNodeId == targetNodeId &&
			item.TargetPortId == targetPortId))
		{
			diagnostics.Add(new OmlDiagnostic(OmlDiagnosticSeverity.Warning, "duplicate-route", "That route already exists on the surface."));
		}

		if (sourcePort is not null && sourcePort.Direction == OmlPortDirection.Input)
		{
			diagnostics.Add(new OmlDiagnostic(OmlDiagnosticSeverity.Error, "invalid-source-direction", $"Port '{sourcePort.Label}' cannot be used as a route source."));
		}

		if (targetPort is not null && targetPort.Direction == OmlPortDirection.Output)
		{
			diagnostics.Add(new OmlDiagnostic(OmlDiagnosticSeverity.Error, "invalid-target-direction", $"Port '{targetPort.Label}' cannot be used as a route target."));
		}

		if (sourcePort is not null && targetPort is not null && !sourcePort.Compatibility.IsCompatibleWith(targetPort.Compatibility))
		{
			diagnostics.Add(new OmlDiagnostic(OmlDiagnosticSeverity.Error, "incompatible-ports", $"'{sourcePort.Compatibility.Channel}' cannot connect to '{targetPort.Compatibility.Channel}'."));
		}

		return diagnostics;
	}

	private OmlDiagnostic? ValidatePortEndpoint(OmlNodeId nodeId, OmlPortId portId, bool isSource)
	{
		var node = FindNode(nodeId);
		if (node is null)
		{
			return new OmlDiagnostic(OmlDiagnosticSeverity.Error, "missing-node", $"Node '{nodeId.Value}' does not exist.");
		}

		var port = node.FindPort(portId);
		if (port is null)
		{
			return new OmlDiagnostic(OmlDiagnosticSeverity.Error, "missing-port", $"Port '{portId.Value}' does not exist.");
		}

		if (isSource && port.Direction == OmlPortDirection.Input)
		{
			return new OmlDiagnostic(OmlDiagnosticSeverity.Error, "invalid-source-direction", $"Port '{port.Label}' cannot start a route.");
		}

		return null;
	}

	private static OmlSurfaceCommandResult MissingNode(OmlNodeId nodeId) =>
		OmlSurfaceCommandResult.Failed(new OmlDiagnostic(OmlDiagnosticSeverity.Error, "missing-node", $"Node '{nodeId.Value}' does not exist."));

	private void Touch() => Metadata = Metadata.Touch();
}

public static class OmlSurfaceSampleFactory
{
	public static OmlSurface CreatePatchBaySurface()
	{
		var surface = OmlSurface.CreateNew("OML_GRID_A");
		var domain = AddNode(surface, "domain-model", "Domain Model", OmlNodeKind.Object, 180, 170, OmlNodeStatus.Healthy);
		var compiler = AddNode(surface, "uml-compiler", "UML Compiler", OmlNodeKind.Service, 650, 250, OmlNodeStatus.Healthy);
		var pluginRack = AddNode(surface, "plugin-rack", "Plugin Rack", OmlNodeKind.PluginDevice, 1080, 160, OmlNodeStatus.Warning);

		AddPorts(surface, domain, "object-model", OmlPortDirection.Output, OmlNodeFace.Right);
		AddPorts(surface, compiler, "object-model", OmlPortDirection.Input, OmlNodeFace.Left);
		AddPorts(surface, compiler, "plugin-signal", OmlPortDirection.Output, OmlNodeFace.Right);
		AddPorts(surface, pluginRack, "plugin-signal", OmlPortDirection.Input, OmlNodeFace.Left);

		surface.AddRoute(domain.Id, new OmlPortId($"{domain.Id.Value}:out"), compiler.Id, new OmlPortId($"{compiler.Id.Value}:in"), OmlRouteKind.ObjectReference);
		surface.AddRoute(compiler.Id, new OmlPortId($"{compiler.Id.Value}:out"), pluginRack.Id, new OmlPortId($"{pluginRack.Id.Value}:in"), OmlRouteKind.PluginSignal);
		surface.Select(domain.Id.Value);
		return surface;
	}

	private static OmlNode AddNode(OmlSurface surface, string id, string label, OmlNodeKind kind, double x, double y, OmlNodeStatus status)
	{
		var node = new OmlNode(
			new OmlNodeId(id),
			label,
			kind,
			new OmlNodeGeometry(OmlTransform.At(x, y, 18), new OmlSize3(210, 116, 28)),
			status);
		surface.AddNode(node);
		return node;
	}

	private static void AddPorts(OmlSurface surface, OmlNode node, string channel, OmlPortDirection direction, OmlNodeFace primaryFace)
	{
		var inputFace = direction == OmlPortDirection.Output ? OmlNodeFace.Left : primaryFace;
		var outputFace = direction == OmlPortDirection.Input ? OmlNodeFace.Right : primaryFace;

		if (direction is OmlPortDirection.Input or OmlPortDirection.Bidirectional)
		{
			surface.AddPort(node.Id, new OmlPort(new OmlPortId($"{node.Id.Value}:in"), "IN", OmlPortDirection.Input, new OmlPortCompatibility(channel), new OmlPortAnchor(inputFace, new OmlVector2(0, 0.5))));
		}

		if (direction is OmlPortDirection.Output or OmlPortDirection.Bidirectional)
		{
			surface.AddPort(node.Id, new OmlPort(new OmlPortId($"{node.Id.Value}:out"), "OUT", OmlPortDirection.Output, new OmlPortCompatibility(channel), new OmlPortAnchor(outputFace, new OmlVector2(1, 0.5))));
		}
	}
}
