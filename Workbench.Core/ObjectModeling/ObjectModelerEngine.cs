using Workbench.Core.Uml;

namespace Workbench.Core.ObjectModeling;

/// <summary>
/// Host-agnostic Object Modeler service contract.
/// </summary>
public interface IObjectModelerEngine
{
	ObjectModelerSnapshot Analyze(string? draftText);

	ObjectModelerSnapshot Normalize(string? draftText);

	string SerializeGraph(UmlGraph graph);

	bool TryDeserializeGraph(string json, out UmlGraph? graph, out string error);
}

/// <summary>
/// Complete Object Modeler analysis snapshot.
/// </summary>
public sealed class ObjectModelerSnapshot
{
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

	public UmlGraph Graph { get; }

	public IReadOnlyList<UmlDiagnostic> Diagnostics { get; }

	public string NormalizedText { get; }

	public string GraphJson { get; }

	public ObjectModelerGraphLayout Layout { get; }

	public int ErrorCount => Diagnostics.Count(diagnostic => diagnostic.Severity == UmlDiagnosticSeverity.Error);

	public int WarningCount => Diagnostics.Count(diagnostic => diagnostic.Severity == UmlDiagnosticSeverity.Warning);

	public bool IsValid => ErrorCount == 0;
}

/// <summary>
/// UI-agnostic normalized graph layout.
/// </summary>
public sealed class ObjectModelerGraphLayout
{
	public ObjectModelerGraphLayout(IReadOnlyList<ObjectModelerNodeLayout> nodes, IReadOnlyList<ObjectModelerEdgeLayout> edges)
	{
		Nodes = nodes;
		Edges = edges;
	}

	public IReadOnlyList<ObjectModelerNodeLayout> Nodes { get; }

	public IReadOnlyList<ObjectModelerEdgeLayout> Edges { get; }
}

public sealed class ObjectModelerNodeLayout
{
	public ObjectModelerNodeLayout(string id, string label, double x, double y)
	{
		Id = id;
		Label = label;
		X = x;
		Y = y;
	}

	public string Id { get; }

	public string Label { get; }

	public double X { get; }

	public double Y { get; }
}

public sealed class ObjectModelerEdgeLayout
{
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

	public string From { get; }

	public string To { get; }

	public string Label { get; }

	public double X1 { get; }

	public double Y1 { get; }

	public double X2 { get; }

	public double Y2 { get; }

	public double LabelX { get; }

	public double LabelY { get; }
}

/// <summary>
/// Default UML-backed Object Modeler implementation.
/// </summary>
public sealed class DefaultObjectModelerEngine : IObjectModelerEngine
{
	public ObjectModelerSnapshot Analyze(string? draftText)
	{
		var result = UmlGraphParser.Parse(draftText);
		var graphJson = result.IsValid ? UmlGraphParser.ToJson(result.Graph) : string.Empty;
		var normalized = result.IsValid ? UmlGraphParser.Normalize(result.Graph) : draftText ?? string.Empty;
		return new ObjectModelerSnapshot(result.Graph, result.Diagnostics, normalized, graphJson, CreateLayout(result.Graph));
	}

	public ObjectModelerSnapshot Normalize(string? draftText)
	{
		var snapshot = Analyze(draftText);
		return snapshot.IsValid ? Analyze(snapshot.NormalizedText) : snapshot;
	}

	public string SerializeGraph(UmlGraph graph)
	{
		return UmlGraphParser.ToJson(graph);
	}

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
