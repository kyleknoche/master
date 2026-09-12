using Workbench.Core.Uml;

namespace Workbench.Core.ObjectModeling;

/// <summary>
/// Host-agnostic Object Modeler service contract.
/// </summary>
public interface IObjectModelerEngine
{
	/// <summary>Analyzes draft text and returns its graph, diagnostics, normalization, and layout.</summary>
	/// <param name="draftText">Draft text to analyze.</param>
	/// <returns>An analysis snapshot.</returns>
	ObjectModelerSnapshot Analyze(string? draftText);

	/// <summary>Analyzes draft text and re-analyzes its canonical form when valid.</summary>
	/// <param name="draftText">Draft text to normalize.</param>
	/// <returns>A normalized analysis snapshot.</returns>
	ObjectModelerSnapshot Normalize(string? draftText);

	/// <summary>Serializes a UML graph to JSON.</summary>
	/// <param name="graph">Graph to serialize.</param>
	/// <returns>JSON representation of the graph.</returns>
	string SerializeGraph(UmlGraph graph);

	/// <summary>Attempts to read and validate a graph from JSON.</summary>
	/// <param name="json">JSON graph text.</param>
	/// <param name="graph">Parsed graph on success.</param>
	/// <param name="error">Failure description.</param>
	/// <returns><see langword="true" /> when parsing and validation succeed.</returns>
	bool TryDeserializeGraph(string json, out UmlGraph? graph, out string error);
}

/// <summary>
/// Complete Object Modeler analysis snapshot.
/// </summary>
public sealed class ObjectModelerSnapshot
{
	/// <summary>Initializes a complete object-model analysis snapshot.</summary>
	/// <param name="graph">Parsed graph.</param>
	/// <param name="diagnostics">Parser and validation diagnostics.</param>
	/// <param name="normalizedText">Canonical text representation.</param>
	/// <param name="graphJson">Serialized graph JSON.</param>
	/// <param name="layout">UI-neutral layout.</param>
	public ObjectModelerSnapshot(
		UmlGraph graph,
		IReadOnlyList<UmlDiagnostic> diagnostics,
		string normalizedText,
		string graphJson,
		ObjectModelerGraphLayout layout)
	{
		Graph = graph;
		Diagnostics = diagnostics;
		NormalizedText = normalizedText;
		GraphJson = graphJson;
		Layout = layout;
	}

	/// <summary>Gets the parsed graph.</summary>
	public UmlGraph Graph { get; }

	/// <summary>Gets diagnostics produced during analysis.</summary>
	public IReadOnlyList<UmlDiagnostic> Diagnostics { get; }

	/// <summary>Gets canonical normalized text.</summary>
	public string NormalizedText { get; }

	/// <summary>Gets the serialized graph JSON.</summary>
	public string GraphJson { get; }

	/// <summary>Gets the UI-neutral layout.</summary>
	public ObjectModelerGraphLayout Layout { get; }

	/// <summary>Gets the number of error diagnostics.</summary>
	public int ErrorCount => Diagnostics.Count(diagnostic => diagnostic.Severity == UmlDiagnosticSeverity.Error);

	/// <summary>Gets the number of warning diagnostics.</summary>
	public int WarningCount => Diagnostics.Count(diagnostic => diagnostic.Severity == UmlDiagnosticSeverity.Warning);

	/// <summary>Gets whether the snapshot contains no errors.</summary>
	public bool IsValid => ErrorCount == 0;
}

/// <summary>
/// UI-agnostic normalized graph layout.
/// </summary>
public sealed class ObjectModelerGraphLayout
{
	/// <summary>Initializes a layout.</summary>
	/// <param name="nodes">Node positions.</param>
	/// <param name="edges">Edge geometry.</param>
	public ObjectModelerGraphLayout(IReadOnlyList<ObjectModelerNodeLayout> nodes, IReadOnlyList<ObjectModelerEdgeLayout> edges)
	{
		Nodes = nodes;
		Edges = edges;
	}

	/// <summary>Gets node positions.</summary>
	public IReadOnlyList<ObjectModelerNodeLayout> Nodes { get; }

	/// <summary>Gets edge geometry.</summary>
	public IReadOnlyList<ObjectModelerEdgeLayout> Edges { get; }
}

/// <summary>UI-neutral position and label for one object-model node.</summary>
public sealed class ObjectModelerNodeLayout
{
	/// <summary>Initializes a node layout.</summary>
	/// <param name="id">Node identifier.</param>
	/// <param name="label">Display label.</param>
	/// <param name="x">Normalized horizontal position.</param>
	/// <param name="y">Normalized vertical position.</param>
	public ObjectModelerNodeLayout(string id, string label, double x, double y)
	{
		Id = id;
		Label = label;
		X = x;
		Y = y;
	}

	/// <summary>Gets the node identifier.</summary>
	public string Id { get; }

	/// <summary>Gets the display label.</summary>
	public string Label { get; }

	/// <summary>Gets the normalized horizontal position.</summary>
	public double X { get; }

	/// <summary>Gets the normalized vertical position.</summary>
	public double Y { get; }
}

/// <summary>UI-neutral geometry and label for one object-model edge.</summary>
public sealed class ObjectModelerEdgeLayout
{
	/// <summary>Initializes an edge layout.</summary>
	/// <param name="from">Source node identifier.</param>
	/// <param name="to">Target node identifier.</param>
	/// <param name="label">Edge label.</param>
	/// <param name="x1">Source horizontal position.</param>
	/// <param name="y1">Source vertical position.</param>
	/// <param name="x2">Target horizontal position.</param>
	/// <param name="y2">Target vertical position.</param>
	/// <param name="labelX">Label horizontal position.</param>
	/// <param name="labelY">Label vertical position.</param>
	public ObjectModelerEdgeLayout(string from, string to, string label, double x1, double y1, double x2, double y2, double labelX, double labelY)
	{
		From = from;
		To = to;
		Label = label;
		X1 = x1;
		Y1 = y1;
		X2 = x2;
		Y2 = y2;
		LabelX = labelX;
		LabelY = labelY;
	}

	/// <summary>Gets the source node identifier.</summary>
	public string From { get; }

	/// <summary>Gets the target node identifier.</summary>
	public string To { get; }

	/// <summary>Gets the edge label.</summary>
	public string Label { get; }

	/// <summary>Gets the source horizontal position.</summary>
	public double X1 { get; }

	/// <summary>Gets the source vertical position.</summary>
	public double Y1 { get; }

	/// <summary>Gets the target horizontal position.</summary>
	public double X2 { get; }

	/// <summary>Gets the target vertical position.</summary>
	public double Y2 { get; }

	/// <summary>Gets the label horizontal position.</summary>
	public double LabelX { get; }

	/// <summary>Gets the label vertical position.</summary>
	public double LabelY { get; }
}

/// <summary>
/// Default UML-backed Object Modeler implementation.
/// </summary>
public sealed class DefaultObjectModelerEngine : IObjectModelerEngine
{
	/// <summary>Analyzes draft text with the UML parser and calculates a layout.</summary>
	/// <param name="draftText">Draft text.</param>
	/// <returns>Analysis snapshot.</returns>
	public ObjectModelerSnapshot Analyze(string? draftText)
	{
		var result = UmlGraphParser.Parse(draftText);
		var graphJson = result.IsValid ? UmlGraphParser.ToJson(result.Graph) : string.Empty;
		var normalized = result.IsValid ? UmlGraphParser.Normalize(result.Graph) : draftText ?? string.Empty;
		return new ObjectModelerSnapshot(result.Graph, result.Diagnostics, normalized, graphJson, CreateLayout(result.Graph));
	}

	/// <summary>Normalizes valid draft text through a second canonical analysis.</summary>
	/// <param name="draftText">Draft text.</param>
	/// <returns>Normalized snapshot.</returns>
	public ObjectModelerSnapshot Normalize(string? draftText)
	{
		var snapshot = Analyze(draftText);
		return snapshot.IsValid ? Analyze(snapshot.NormalizedText) : snapshot;
	}

	/// <summary>Serializes a UML graph to JSON.</summary>
	/// <param name="graph">Graph to serialize.</param>
	/// <returns>Graph JSON.</returns>
	public string SerializeGraph(UmlGraph graph)
	{
		return UmlGraphParser.ToJson(graph);
	}

	/// <summary>Attempts to deserialize a graph from JSON.</summary>
	/// <param name="json">Graph JSON.</param>
	/// <param name="graph">Graph on success.</param>
	/// <param name="error">Failure description.</param>
	/// <returns><see langword="true" /> on success.</returns>
	public bool TryDeserializeGraph(string json, out UmlGraph? graph, out string error)
	{
		return UmlGraphParser.TryFromJson(json, out graph, out error);
	}

	private static ObjectModelerGraphLayout CreateLayout(UmlGraph graph)
	{
		const double centerX = 0.5;
		const double centerY = 0.5;
		const double radiusX = 0.34;
		const double radiusY = 0.31;

		var nodes = new List<ObjectModelerNodeLayout>();
		var edges = new List<ObjectModelerEdgeLayout>();
		var positions = new Dictionary<string, (double X, double Y)>(StringComparer.OrdinalIgnoreCase);
		var orderedClasses = graph.Classes.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList();

		for (var index = 0; index < orderedClasses.Count; index++)
		{
			var angle = orderedClasses.Count == 1
				? -Math.PI / 2
				: (-Math.PI / 2) + (2 * Math.PI * index / orderedClasses.Count);
			var x = orderedClasses.Count == 1 ? centerX : centerX + (Math.Cos(angle) * radiusX);
			var y = orderedClasses.Count == 1 ? centerY : centerY + (Math.Sin(angle) * radiusY);

			positions[orderedClasses[index].Name] = (x, y);
			nodes.Add(new ObjectModelerNodeLayout(orderedClasses[index].Name, orderedClasses[index].Name, x, y));
		}

		foreach (var edge in graph.Relationships)
		{
			if (!positions.TryGetValue(edge.From, out var from) || !positions.TryGetValue(edge.To, out var to))
			{
				continue;
			}

			edges.Add(new ObjectModelerEdgeLayout(
				edge.From,
				edge.To,
				edge.Label,
				from.X,
				from.Y,
				to.X,
				to.Y,
				(from.X + to.X) / 2,
				(from.Y + to.Y) / 2));
		}

		return new ObjectModelerGraphLayout(nodes, edges);
	}
}
