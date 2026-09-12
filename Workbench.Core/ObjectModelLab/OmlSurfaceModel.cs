namespace Workbench.Core.ObjectModelLab;

/// <summary>Stable identifier for an Object Model Lab (OML) surface.</summary>
/// <param name="Value">Identifier text.</param>
public readonly record struct OmlSurfaceId(string Value)
{
	/// <summary>Creates a new globally unique surface identifier.</summary>
	/// <returns>A generated surface identifier.</returns>
	public static OmlSurfaceId New() => new($"surface-{Guid.NewGuid():N}");
}

/// <summary>Stable identifier for an OML node.</summary>
/// <param name="Value">Identifier text.</param>
public readonly record struct OmlNodeId(string Value);

/// <summary>Stable identifier for an OML port.</summary>
/// <param name="Value">Identifier text.</param>
public readonly record struct OmlPortId(string Value);

/// <summary>Stable identifier for an OML route.</summary>
/// <param name="Value">Identifier text.</param>
public readonly record struct OmlRouteId(string Value)
{
	/// <summary>Creates a new globally unique route identifier.</summary>
	public static OmlRouteId New() => new($"route-{Guid.NewGuid():N}");
}

/// <summary>Two-dimensional position in OML scene space.</summary>
/// <param name="X">Horizontal coordinate.</param>
/// <param name="Y">Vertical coordinate.</param>
public readonly record struct OmlVector2(double X, double Y);

/// <summary>Three-dimensional position or rotation in OML scene space.</summary>
/// <param name="X">First coordinate.</param>
/// <param name="Y">Second coordinate.</param>
/// <param name="Z">Third coordinate.</param>
public readonly record struct OmlVector3(double X, double Y, double Z);

/// <summary>Three-dimensional size for an OML object.</summary>
/// <param name="Width">Width of the object.</param>
/// <param name="Height">Height of the object.</param>
/// <param name="Depth">Depth of the object.</param>
public readonly record struct OmlSize3(double Width, double Height, double Depth);

/// <summary>Descriptive and temporal metadata for an OML surface.</summary>
/// <param name="Name">Surface display name.</param>
/// <param name="Purpose">Human-readable purpose.</param>
/// <param name="CreatedAt">Creation timestamp.</param>
/// <param name="UpdatedAt">Last modification timestamp.</param>
public sealed record OmlSurfaceMetadata(string Name, string Purpose, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
	/// <summary>Creates default metadata for a named OML surface.</summary>
	/// <param name="name">Surface display name.</param>
	public static OmlSurfaceMetadata Default(string name) =>
		new(name, "Object Model Lab surface", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

	/// <summary>Returns metadata with its update timestamp set to the current UTC time.</summary>
	public OmlSurfaceMetadata Touch() => this with { UpdatedAt = DateTimeOffset.UtcNow };
}

/// <summary>Defines the dimensions, grid, and unit of an OML scene.</summary>
/// <param name="Width">Scene width.</param>
/// <param name="Height">Scene height.</param>
/// <param name="GridSize">Grid spacing.</param>
/// <param name="Unit">Unit label used for coordinates and dimensions.</param>
public sealed record OmlSceneSpace(double Width, double Height, double GridSize, string Unit)
{
	/// <summary>Creates the default editor scene size and pixel grid.</summary>
	public static OmlSceneSpace Default() => new(1600, 980, 16, "px");
}

/// <summary>Stores a named camera position and zoom level.</summary>
/// <param name="Name">Bookmark name.</param>
/// <param name="Position">Camera position.</param>
/// <param name="Zoom">Camera zoom factor.</param>
public sealed record OmlCameraBookmark(string Name, OmlVector3 Position, double Zoom);

/// <summary>Stores an OML position and rotation.</summary>
/// <param name="Position">Object position.</param>
/// <param name="Rotation">Object rotation.</param>
public sealed record OmlTransform(OmlVector3 Position, OmlVector3 Rotation)
{
	/// <summary>Creates a transform at the supplied coordinates with no rotation.</summary>
	/// <param name="x">Horizontal coordinate.</param>
	/// <param name="y">Vertical coordinate.</param>
	/// <param name="z">Depth coordinate.</param>
	public static OmlTransform At(double x, double y, double z = 0) => new(new OmlVector3(x, y, z), new OmlVector3(0, 0, 0));

	/// <summary>Returns a copy with a new position.</summary>
	/// <param name="position">New position.</param>
	public OmlTransform MoveTo(OmlVector3 position) => this with { Position = position };
}

/// <summary>Classifies the domain role of an OML node.</summary>
public enum OmlNodeKind
{
	/// <summary>General object node.</summary>
	Object,
	/// <summary>Plugin-backed device node.</summary>
	PluginDevice,
	/// <summary>Data storage node.</summary>
	DataStore,
	/// <summary>Service or processing node.</summary>
	Service,
	/// <summary>Boundary or external-system node.</summary>
	Boundary
}

/// <summary>Reports the current operational state of an OML node.</summary>
public enum OmlNodeStatus
{
	/// <summary>Node is operating normally.</summary>
	Healthy,
	/// <summary>Node has a non-fatal concern.</summary>
	Warning,
	/// <summary>Node has an error.</summary>
	Error,
	/// <summary>Node is muted or inactive.</summary>
	Muted,
	/// <summary>Node is incomplete and still being authored.</summary>
	Draft
}

/// <summary>Identifies the face on which a node port is anchored.</summary>
public enum OmlNodeFace
{
	/// <summary>Left face.</summary>
	Left,
	/// <summary>Right face.</summary>
	Right,
	/// <summary>Top face.</summary>
	Top,
	/// <summary>Bottom face.</summary>
	Bottom,
	/// <summary>Front face.</summary>
	Front,
	/// <summary>Back face.</summary>
	Back
}

/// <summary>Describes the direction of data or signals on a port.</summary>
public enum OmlPortDirection
{
	/// <summary>Port receives data.</summary>
	Input,
	/// <summary>Port produces data.</summary>
	Output,
	/// <summary>Port can both receive and produce data.</summary>
	Bidirectional
}

/// <summary>Classifies the relationship represented by a route.</summary>
public enum OmlRouteKind
{
	/// <summary>Reference from one object to another.</summary>
	ObjectReference,
	/// <summary>Flow of data between nodes.</summary>
	DataFlow,
	/// <summary>Signal produced by a plugin device.</summary>
	PluginSignal,
	/// <summary>Link used to show diagnostic context.</summary>
	DiagnosticLink,
	/// <summary>Incomplete route being authored.</summary>
	LooseDraft
}

/// <summary>Reports the current state of an OML route.</summary>
public enum OmlRouteStatus
{
	/// <summary>Route is valid.</summary>
	Healthy,
	/// <summary>Route has a non-fatal concern.</summary>
	Warning,
	/// <summary>Route has an error.</summary>
	Error,
	/// <summary>Route is muted or inactive.</summary>
	Muted,
	/// <summary>Route is incomplete.</summary>
	Draft
}

/// <summary>Identifies the kind of object returned by OML inspection.</summary>
public enum OmlInspectionTargetKind
{
	/// <summary>Whole surface.</summary>
	Surface,
	/// <summary>Node.</summary>
	Node,
	/// <summary>Port.</summary>
	Port,
	/// <summary>Route.</summary>
	Route
}

/// <summary>Severity of an OML command diagnostic.</summary>
public enum OmlDiagnosticSeverity
{
	/// <summary>Informational message.</summary>
	Info,
	/// <summary>Warning that does not necessarily prevent the operation.</summary>
	Warning,
	/// <summary>Error that prevented or invalidated an operation.</summary>
	Error
}

/// <summary>Combines an OML node transform and visible size.</summary>
/// <param name="Transform">Node position and rotation.</param>
/// <param name="Size">Node dimensions.</param>
public sealed record OmlNodeGeometry(OmlTransform Transform, OmlSize3 Size)
{
	/// <summary>Returns geometry with its transform moved to a new position.</summary>
	/// <param name="position">New node position.</param>
	public OmlNodeGeometry MoveTo(OmlVector3 position) => this with { Transform = Transform.MoveTo(position) };
}

/// <summary>Describes the channel compatibility rules for a port.</summary>
/// <param name="Channel">Case-insensitive channel key.</param>
/// <param name="AllowsLooseDraft">Whether an otherwise mismatched connection is allowed as a draft.</param>
public sealed record OmlPortCompatibility(string Channel, bool AllowsLooseDraft = false)
{
	/// <summary>Determines whether this compatibility accepts another compatibility.</summary>
	/// <param name="other">Compatibility to compare.</param>
	/// <returns><see langword="true" /> when channels match or either side allows a loose draft.</returns>
	public bool IsCompatibleWith(OmlPortCompatibility other) =>
		AllowsLooseDraft || other.AllowsLooseDraft || string.Equals(Channel, other.Channel, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Specifies a port's node face and local offset.</summary>
/// <param name="Face">Node face holding the port.</param>
/// <param name="Offset">Offset on that face.</param>
public sealed record OmlPortAnchor(OmlNodeFace Face, OmlVector2 Offset);

/// <summary>Defines the visual treatment of a route cable.</summary>
/// <param name="SignalColorKey">Color resource key.</param>
/// <param name="ThicknessKey">Thickness resource key.</param>
/// <param name="IsDashed">Whether the cable is dashed.</param>
/// <param name="IsEmphasized">Whether the cable receives emphasis styling.</param>
public sealed record OmlCableStyle(string SignalColorKey, string ThicknessKey, bool IsDashed, bool IsEmphasized);

/// <summary>Stores one bend point in a route.</summary>
/// <param name="Position">Bend position in scene space.</param>
public sealed record OmlRouteBend(OmlVector2 Position);

/// <summary>Explains one validation or authoring diagnostic.</summary>
/// <param name="Severity">Diagnostic severity.</param>
/// <param name="Code">Stable machine-readable code.</param>
/// <param name="Message">Human-readable explanation.</param>
public sealed record OmlDiagnostic(OmlDiagnosticSeverity Severity, string Code, string Message);

/// <summary>Identifies an object selected for inspection.</summary>
/// <param name="Kind">Inspected object kind.</param>
/// <param name="Id">Object identifier.</param>
/// <param name="Label">Display label.</param>
public sealed record OmlInspectionTarget(OmlInspectionTargetKind Kind, string Id, string Label);

/// <summary>Reports whether an OML surface command succeeded and why it failed when it did not.</summary>
/// <param name="Succeeded">Whether the command completed successfully.</param>
/// <param name="Diagnostics">Diagnostics produced by the command.</param>
public sealed record OmlSurfaceCommandResult(bool Succeeded, IReadOnlyList<OmlDiagnostic> Diagnostics)
{
	/// <summary>Creates a successful result with no diagnostics.</summary>
	public static OmlSurfaceCommandResult Success() => new(true, Array.Empty<OmlDiagnostic>());

	/// <summary>Creates a failed result containing the supplied diagnostics.</summary>
	/// <param name="diagnostics">Failure diagnostics.</param>
	public static OmlSurfaceCommandResult Failed(params OmlDiagnostic[] diagnostics) => new(false, diagnostics);
}

/// <summary>Names a serializable surface command and its string arguments.</summary>
/// <param name="Name">Command name.</param>
/// <param name="Arguments">Command arguments keyed by name.</param>
public sealed record OmlSurfaceCommand(string Name, IReadOnlyDictionary<string, string> Arguments);

/// <summary>Represents a node port and the rules used to connect it.</summary>
public sealed class OmlPort
{
	/// <summary>Initializes a port.</summary>
	/// <param name="id">Stable port identifier.</param>
	/// <param name="label">Display label.</param>
	/// <param name="direction">Port direction.</param>
	/// <param name="compatibility">Connection compatibility rules.</param>
	/// <param name="anchor">Visual anchor location.</param>
	public OmlPort(OmlPortId id, string label, OmlPortDirection direction, OmlPortCompatibility compatibility, OmlPortAnchor anchor)
	{
		Id = id;
		Label = label;
		Direction = direction;
		Compatibility = compatibility;
		Anchor = anchor;
	}

	/// <summary>Gets the stable identifier.</summary>
	public OmlPortId Id { get; }

	/// <summary>Gets the display label.</summary>
	public string Label { get; }

	/// <summary>Gets the direction of the port.</summary>
	public OmlPortDirection Direction { get; }

	/// <summary>Gets the compatibility rules.</summary>
	public OmlPortCompatibility Compatibility { get; }

	/// <summary>Gets the visual anchor.</summary>
	public OmlPortAnchor Anchor { get; }
}

/// <summary>Represents an OML node with geometry, status, and ports.</summary>
public sealed class OmlNode
{
	private readonly List<OmlPort> _ports = new();

	/// <summary>Initializes a node.</summary>
	/// <param name="id">Stable node identifier.</param>
	/// <param name="label">Display label.</param>
	/// <param name="kind">Domain kind.</param>
	/// <param name="geometry">Initial geometry.</param>
	/// <param name="status">Initial status.</param>
	public OmlNode(OmlNodeId id, string label, OmlNodeKind kind, OmlNodeGeometry geometry, OmlNodeStatus status = OmlNodeStatus.Healthy)
	{
		Id = id;
		Label = label;
		Kind = kind;
		Geometry = geometry;
		Status = status;
	}

	/// <summary>Gets the stable identifier.</summary>
	public OmlNodeId Id { get; }

	/// <summary>Gets the display label.</summary>
	public string Label { get; }

	/// <summary>Gets the domain kind.</summary>
	public OmlNodeKind Kind { get; }

	/// <summary>Gets or privately changes the operational status.</summary>
	public OmlNodeStatus Status { get; private set; }

	/// <summary>Gets or privately changes the node geometry.</summary>
	public OmlNodeGeometry Geometry { get; private set; }

	/// <summary>Gets the node ports in insertion order.</summary>
	public IReadOnlyList<OmlPort> Ports => _ports;

	/// <summary>Adds a port unless its identifier is already present.</summary>
	/// <param name="port">Port to add.</param>
	/// <returns>Success, or a duplicate-port diagnostic.</returns>
	public OmlSurfaceCommandResult AddPort(OmlPort port)
	{
		if (_ports.Any(item => item.Id == port.Id))
		{
			return OmlSurfaceCommandResult.Failed(new OmlDiagnostic(OmlDiagnosticSeverity.Error, "duplicate-port", $"Node '{Id.Value}' already has port '{port.Id.Value}'."));
		}

		_ports.Add(port);
		return OmlSurfaceCommandResult.Success();
	}

	/// <summary>Moves the node to a new position.</summary>
	/// <param name="position">New position.</param>
	public void MoveTo(OmlVector3 position) => Geometry = Geometry.MoveTo(position);

	/// <summary>Changes the node status.</summary>
	/// <param name="status">New status.</param>
	public void SetStatus(OmlNodeStatus status) => Status = status;

	/// <summary>Finds a port by identifier.</summary>
	/// <param name="portId">Port identifier.</param>
	/// <returns>The port, or <see langword="null" /> when not found.</returns>
	public OmlPort? FindPort(OmlPortId portId) => _ports.FirstOrDefault(item => item.Id == portId);
}

/// <summary>Connects one node port to another node port.</summary>
public sealed class OmlRoute
{
	/// <summary>Initializes a route.</summary>
	/// <param name="id">Stable route identifier.</param>
	/// <param name="sourceNodeId">Source node identifier.</param>
	/// <param name="sourcePortId">Source port identifier.</param>
	/// <param name="targetNodeId">Target node identifier.</param>
	/// <param name="targetPortId">Target port identifier.</param>
	/// <param name="kind">Route kind.</param>
	/// <param name="status">Initial status.</param>
	/// <param name="style">Visual style.</param>
	/// <param name="bends">Optional bend points.</param>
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

	/// <summary>Gets the route identifier.</summary>
	public OmlRouteId Id { get; }

	/// <summary>Gets the source node identifier.</summary>
	public OmlNodeId SourceNodeId { get; }

	/// <summary>Gets the source port identifier.</summary>
	public OmlPortId SourcePortId { get; }

	/// <summary>Gets the target node identifier.</summary>
	public OmlNodeId TargetNodeId { get; }

	/// <summary>Gets the target port identifier.</summary>
	public OmlPortId TargetPortId { get; }

	/// <summary>Gets the route kind.</summary>
	public OmlRouteKind Kind { get; }

	/// <summary>Gets or privately changes route status.</summary>
	public OmlRouteStatus Status { get; private set; }

	/// <summary>Gets the visual cable style.</summary>
	public OmlCableStyle Style { get; }

	/// <summary>Gets route bend points in order.</summary>
	public IReadOnlyList<OmlRouteBend> Bends { get; }

	/// <summary>Changes the route status.</summary>
	/// <param name="status">New status.</param>
	public void SetStatus(OmlRouteStatus status) => Status = status;
}

/// <summary>Tracks the identifiers selected in an OML editor.</summary>
public sealed class OmlSelectionState
{
	private readonly HashSet<string> _selectedIds = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Gets selected identifiers with case-insensitive membership.</summary>
	public IReadOnlyCollection<string> SelectedIds => _selectedIds;

	/// <summary>Replaces the selection with one identifier.</summary>
	/// <param name="id">Identifier to select.</param>
	public void SelectSingle(string id)
	{
		_selectedIds.Clear();
		_selectedIds.Add(id);
	}

	/// <summary>Toggles one identifier in the selection.</summary>
	/// <param name="id">Identifier to toggle.</param>
	public void Toggle(string id)
	{
		if (!_selectedIds.Add(id))
		{
			_selectedIds.Remove(id);
		}
	}

	/// <summary>Clears all selected identifiers.</summary>
	public void Clear() => _selectedIds.Clear();

	/// <summary>Determines whether an identifier is selected.</summary>
	/// <param name="id">Identifier to check.</param>
	/// <returns><see langword="true" /> when selected.</returns>
	public bool Contains(string id) => _selectedIds.Contains(id);
}

/// <summary>Stores transient state while a route is being authored.</summary>
public sealed class OmlRouteAuthoringSession
{
	/// <summary>Initializes a route authoring session.</summary>
	/// <param name="sourceNodeId">Source node identifier.</param>
	/// <param name="sourcePortId">Source port identifier.</param>
	/// <param name="previewTarget">Initial cursor preview position.</param>
	public OmlRouteAuthoringSession(OmlNodeId sourceNodeId, OmlPortId sourcePortId, OmlVector2 previewTarget)
	{
		SourceNodeId = sourceNodeId;
		SourcePortId = sourcePortId;
		PreviewTarget = previewTarget;
	}

	/// <summary>Gets the source node.</summary>
	public OmlNodeId SourceNodeId { get; }

	/// <summary>Gets the source port.</summary>
	public OmlPortId SourcePortId { get; }

	/// <summary>Gets or privately changes the preview endpoint.</summary>
	public OmlVector2 PreviewTarget { get; private set; }

	/// <summary>Moves the preview endpoint.</summary>
	/// <param name="target">New preview endpoint.</param>
	public void PreviewTo(OmlVector2 target) => PreviewTarget = target;
}

/// <summary>Mutable OML document containing nodes, routes, selection, and editor state.</summary>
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

	/// <summary>Gets the stable surface identifier.</summary>
	public OmlSurfaceId Id { get; }

	/// <summary>Gets or privately updates surface metadata.</summary>
	public OmlSurfaceMetadata Metadata { get; private set; }

	/// <summary>Gets the coordinate space used by the surface.</summary>
	public OmlSceneSpace SceneSpace { get; }

	/// <summary>Gets nodes in insertion order.</summary>
	public IReadOnlyList<OmlNode> Nodes => _nodes;

	/// <summary>Gets routes in insertion order.</summary>
	public IReadOnlyList<OmlRoute> Routes => _routes;

	/// <summary>Gets camera bookmarks in insertion order.</summary>
	public IReadOnlyList<OmlCameraBookmark> CameraBookmarks => _cameraBookmarks;

	/// <summary>Gets the current selection state.</summary>
	public OmlSelectionState Selection { get; } = new();

	/// <summary>Gets the active route-authoring session, if any.</summary>
	public OmlRouteAuthoringSession? RouteAuthoringSession { get; private set; }

	/// <summary>Creates a new surface with default scene dimensions and metadata.</summary>
	/// <param name="name">Surface display name.</param>
	/// <returns>A new empty surface.</returns>
	public static OmlSurface CreateNew(string name) => new(OmlSurfaceId.New(), OmlSurfaceMetadata.Default(name), OmlSceneSpace.Default());

	/// <summary>Adds a node when its identifier is not already present.</summary>
	/// <param name="node">Node to add.</param>
	/// <returns>Success or a duplicate-node diagnostic.</returns>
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

	/// <summary>Moves an existing node and updates surface metadata.</summary>
	/// <param name="nodeId">Node identifier.</param>
	/// <param name="position">New position.</param>
	/// <returns>Success or a missing-node diagnostic.</returns>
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

	/// <summary>Adds a port to an existing node.</summary>
	/// <param name="nodeId">Owning node identifier.</param>
	/// <param name="port">Port to add.</param>
	/// <returns>The node's add-port result.</returns>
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

	/// <summary>Starts an interactive route from a source port.</summary>
	/// <param name="sourceNodeId">Source node identifier.</param>
	/// <param name="sourcePortId">Source port identifier.</param>
	/// <param name="previewTarget">Initial preview endpoint.</param>
	/// <returns>Success or an endpoint diagnostic.</returns>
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

	/// <summary>Updates the endpoint preview of the active route authoring session.</summary>
	/// <param name="previewTarget">New preview endpoint.</param>
	/// <returns>Success or a missing-route-session warning.</returns>
	public OmlSurfaceCommandResult PreviewRoute(OmlVector2 previewTarget)
	{
		if (RouteAuthoringSession is null)
		{
			return OmlSurfaceCommandResult.Failed(new OmlDiagnostic(OmlDiagnosticSeverity.Warning, "missing-route-session", "No route authoring session is active."));
		}

		RouteAuthoringSession.PreviewTo(previewTarget);
		return OmlSurfaceCommandResult.Success();
	}

	/// <summary>Completes the active route against a target port.</summary>
	/// <param name="targetNodeId">Target node identifier.</param>
	/// <param name="targetPortId">Target port identifier.</param>
	/// <param name="kind">Kind of route to create.</param>
	/// <returns>Success or route validation diagnostics.</returns>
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

	/// <summary>Cancels the active route authoring session.</summary>
	/// <returns>A successful result.</returns>
	public OmlSurfaceCommandResult CancelRoute()
	{
		RouteAuthoringSession = null;
		Touch();
		return OmlSurfaceCommandResult.Success();
	}

	/// <summary>Creates a route after validating both endpoints and compatibility.</summary>
	/// <param name="sourceNodeId">Source node identifier.</param>
	/// <param name="sourcePortId">Source port identifier.</param>
	/// <param name="targetNodeId">Target node identifier.</param>
	/// <param name="targetPortId">Target port identifier.</param>
	/// <param name="kind">Kind of route to create.</param>
	/// <returns>Success or one or more validation diagnostics.</returns>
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

	/// <summary>Deletes a route by identifier.</summary>
	/// <param name="routeId">Route identifier.</param>
	/// <returns>Success or a missing-route warning.</returns>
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

	/// <summary>Deletes a node and every route attached to it.</summary>
	/// <param name="nodeId">Node identifier.</param>
	/// <returns>Success or a missing-node diagnostic.</returns>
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

	/// <summary>Selects an identifier or toggles it into the current selection.</summary>
	/// <param name="id">Identifier to select.</param>
	/// <param name="toggle">Whether to toggle instead of replacing the selection.</param>
	/// <returns>A successful result.</returns>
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

	/// <summary>Clears the current selection.</summary>
	/// <returns>A successful result.</returns>
	public OmlSurfaceCommandResult ClearSelection()
	{
		Selection.Clear();
		return OmlSurfaceCommandResult.Success();
	}

	/// <summary>Resolves an optional identifier to a surface, node, port, or route inspection target.</summary>
	/// <param name="id">Identifier to inspect, or <see langword="null" /> for the surface itself.</param>
	/// <returns>The best matching inspection target; unknown identifiers resolve to the surface.</returns>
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

	/// <summary>Finds a node by identifier.</summary>
	/// <param name="id">Node identifier.</param>
	/// <returns>The node, or <see langword="null" /> when absent.</returns>
	public OmlNode? FindNode(OmlNodeId id) => _nodes.FirstOrDefault(item => item.Id == id);

	/// <summary>Finds a port on a node.</summary>
	/// <param name="nodeId">Node identifier.</param>
	/// <param name="portId">Port identifier.</param>
	/// <returns>The port, or <see langword="null" /> when either object is absent.</returns>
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

/// <summary>Creates deterministic sample OML surfaces for demonstrations and UI tests.</summary>
public static class OmlSurfaceSampleFactory
{
	/// <summary>Creates a patch-bay surface containing domain, compiler, and plugin nodes.</summary>
	/// <returns>A populated sample surface.</returns>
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
