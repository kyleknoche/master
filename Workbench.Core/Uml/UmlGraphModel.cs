using System.Text.Json;
using System.Text.RegularExpressions;

namespace Workbench.Core.Uml;

/// <summary>
/// Severity for UML parser and validation diagnostics.
/// </summary>
public enum UmlDiagnosticSeverity
{
	/// <summary>Informational message.</summary>
	Info,
	/// <summary>Non-fatal warning.</summary>
	Warning,
	/// <summary>Error that makes the parsed draft invalid.</summary>
	Error,
}

/// <summary>
/// Line-level parser or validation diagnostic.
/// </summary>
public sealed class UmlDiagnostic
{
	/// <summary>Initializes a parser diagnostic.</summary>
	/// <param name="lineNumber">One-based line number, or zero for graph-wide diagnostics.</param>
	/// <param name="severity">Diagnostic severity.</param>
	/// <param name="reason">Human-readable reason.</param>
	public UmlDiagnostic(int lineNumber, UmlDiagnosticSeverity severity, string reason)
	{
		LineNumber = lineNumber;
		Severity = severity;
		Reason = reason;
	}

	/// <summary>Gets the source line number.</summary>
	public int LineNumber { get; }

	/// <summary>Gets the severity.</summary>
	public UmlDiagnosticSeverity Severity { get; }

	/// <summary>Gets the reason text.</summary>
	public string Reason { get; }

	/// <summary>Gets a formatted display string.</summary>
	public string DisplayText => LineNumber > 0
		? $"Line {LineNumber}: {Severity} - {Reason}"
		: $"{Severity} - {Reason}";
}

/// <summary>
/// A declared or relationship-inferred UML class node.
/// </summary>
public sealed class UmlClassNode
{
	/// <summary>Initializes a class node.</summary>
	/// <param name="name">Class name.</param>
	/// <param name="lineNumber">Source or inferred line number.</param>
	/// <param name="isDeclared">Whether the class was explicitly declared.</param>
	public UmlClassNode(string name, int lineNumber, bool isDeclared)
	{
		Name = name;
		LineNumber = lineNumber;
		IsDeclared = isDeclared;
	}

	/// <summary>Gets the class name.</summary>
	public string Name { get; }

	/// <summary>Gets the source line.</summary>
	public int LineNumber { get; }

	/// <summary>Gets whether the node came from an explicit declaration.</summary>
	public bool IsDeclared { get; }
}

/// <summary>
/// A directed UML relationship edge.
/// </summary>
public sealed class UmlRelationshipEdge
{
	/// <summary>Initializes a directed relationship edge.</summary>
	/// <param name="from">Source class.</param>
	/// <param name="to">Target class.</param>
	/// <param name="label">Relationship label.</param>
	/// <param name="lineNumber">Source line.</param>
	public UmlRelationshipEdge(string from, string to, string label, int lineNumber)
	{
		From = from;
		To = to;
		Label = label;
		LineNumber = lineNumber;
	}

	/// <summary>Gets the source class.</summary>
	public string From { get; }

	/// <summary>Gets the target class.</summary>
	public string To { get; }

	/// <summary>Gets the relationship label.</summary>
	public string Label { get; }

	/// <summary>Gets the source line.</summary>
	public int LineNumber { get; }
}

/// <summary>
/// Deterministic in-memory UML graph and validation metadata.
/// </summary>
public sealed class UmlGraph
{
	/// <summary>Initializes a graph and records whether it contains a cycle.</summary>
	/// <param name="classes">Class nodes.</param>
	/// <param name="relationships">Directed relationships.</param>
	/// <param name="hasCycle">Whether a directed cycle was found.</param>
	public UmlGraph(IReadOnlyList<UmlClassNode> classes, IReadOnlyList<UmlRelationshipEdge> relationships, bool hasCycle)
	{
		Classes = classes;
		Relationships = relationships;
		HasCycle = hasCycle;
	}

	/// <summary>Gets class nodes.</summary>
	public IReadOnlyList<UmlClassNode> Classes { get; }

	/// <summary>Gets relationship edges.</summary>
	public IReadOnlyList<UmlRelationshipEdge> Relationships { get; }

	/// <summary>Gets whether the graph contains a directed cycle.</summary>
	public bool HasCycle { get; }
}

/// <summary>
/// Result of parsing UML draft text.
/// </summary>
public sealed class UmlParseResult
{
	/// <summary>Initializes a parse result.</summary>
	/// <param name="graph">Parsed graph.</param>
	/// <param name="diagnostics">Parser diagnostics.</param>
	public UmlParseResult(UmlGraph graph, IReadOnlyList<UmlDiagnostic> diagnostics)
	{
		Graph = graph;
		Diagnostics = diagnostics;
	}

	/// <summary>Gets the parsed graph.</summary>
	public UmlGraph Graph { get; }

	/// <summary>Gets diagnostics in source order.</summary>
	public IReadOnlyList<UmlDiagnostic> Diagnostics { get; }

	/// <summary>Gets the number of errors.</summary>
	public int ErrorCount => Diagnostics.Count(diagnostic => diagnostic.Severity == UmlDiagnosticSeverity.Error);

	/// <summary>Gets the number of warnings.</summary>
	public int WarningCount => Diagnostics.Count(diagnostic => diagnostic.Severity == UmlDiagnosticSeverity.Warning);

	/// <summary>Gets whether the graph has no errors.</summary>
	public bool IsValid => ErrorCount == 0;
}

/// <summary>
/// Text-first UML parser for Object Model Lab drafts.
/// </summary>
public static partial class UmlGraphParser
{
	private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

	/// <summary>Parses class declarations and relationships from draft text.</summary>
	/// <param name="draftText">Draft text; null is treated as empty.</param>
	/// <returns>Graph and diagnostics.</returns>
	public static UmlParseResult Parse(string? draftText)
	{
		var diagnostics = new List<UmlDiagnostic>();
		var classMap = new Dictionary<string, MutableClass>(StringComparer.OrdinalIgnoreCase);
		var relationshipKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var relationships = new List<UmlRelationshipEdge>();

		var lines = (draftText ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
		for (var index = 0; index < lines.Length; index++)
		{
			var lineNumber = index + 1;
			var line = StripInlineComment(lines[index]).Trim();
			if (line.Length == 0)
			{
				continue;
			}

			var classMatch = ClassDeclarationRegex().Match(line);
			if (classMatch.Success)
			{
				var className = classMatch.Groups["name"].Value.Trim();
				if (!IsValidIdentifier(className))
				{
					diagnostics.Add(new UmlDiagnostic(lineNumber, UmlDiagnosticSeverity.Error, $"Invalid class name '{className}'."));
					continue;
				}

				if (classMap.TryGetValue(className, out var existing))
				{
					if (existing.IsDeclared)
					{
						diagnostics.Add(new UmlDiagnostic(lineNumber, UmlDiagnosticSeverity.Warning, $"Duplicate class declaration '{className}'."));
					}
					else
					{
						existing.LineNumber = lineNumber;
						existing.IsDeclared = true;
					}
				}
				else
				{
					classMap[className] = new MutableClass(className, lineNumber, true);
				}

				continue;
			}

			var relationshipMatch = RelationshipRegex().Match(line);
			if (relationshipMatch.Success)
			{
				var from = relationshipMatch.Groups["from"].Value.Trim();
				var to = relationshipMatch.Groups["to"].Value.Trim();
				var label = relationshipMatch.Groups["label"].Success ? relationshipMatch.Groups["label"].Value.Trim() : string.Empty;

				if (!IsValidIdentifier(from) || !IsValidIdentifier(to))
				{
					diagnostics.Add(new UmlDiagnostic(lineNumber, UmlDiagnosticSeverity.Error, "Relationship endpoints must be valid class names."));
					continue;
				}

				if (!classMap.ContainsKey(from))
				{
					classMap[from] = new MutableClass(from, lineNumber, false);
					diagnostics.Add(new UmlDiagnostic(lineNumber, UmlDiagnosticSeverity.Warning, $"Class '{from}' was inferred from a relationship."));
				}

				if (!classMap.ContainsKey(to))
				{
					classMap[to] = new MutableClass(to, lineNumber, false);
					diagnostics.Add(new UmlDiagnostic(lineNumber, UmlDiagnosticSeverity.Warning, $"Class '{to}' was inferred from a relationship."));
				}

				var key = $"{from}\u001f{to}\u001f{label}";
				if (!relationshipKeys.Add(key))
				{
					diagnostics.Add(new UmlDiagnostic(lineNumber, UmlDiagnosticSeverity.Warning, $"Duplicate relationship '{from} -> {to}'."));
					continue;
				}

				relationships.Add(new UmlRelationshipEdge(from, to, label, lineNumber));
				continue;
			}

			diagnostics.Add(new UmlDiagnostic(lineNumber, UmlDiagnosticSeverity.Error, "Unsupported UML syntax. Use 'class Name' or 'A -> B : label'."));
		}

		var classes = classMap.Values
			.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
			.Select(item => new UmlClassNode(item.Name, item.LineNumber, item.IsDeclared))
			.ToList();
		var sortedRelationships = relationships
			.OrderBy(edge => edge.From, StringComparer.OrdinalIgnoreCase)
			.ThenBy(edge => edge.To, StringComparer.OrdinalIgnoreCase)
			.ThenBy(edge => edge.Label, StringComparer.OrdinalIgnoreCase)
			.ToList();

		var hasCycle = HasDirectedCycle(classes.Select(item => item.Name), sortedRelationships);
		if (hasCycle)
		{
			diagnostics.Add(new UmlDiagnostic(0, UmlDiagnosticSeverity.Warning, "Directed relationship cycle detected."));
		}

		return new UmlParseResult(new UmlGraph(classes, sortedRelationships, hasCycle), diagnostics);
	}

	/// <summary>Formats a graph into deterministic draft text.</summary>
	/// <param name="graph">Graph to format.</param>
	/// <returns>Canonical draft text.</returns>
	public static string Normalize(UmlGraph graph)
	{
		var lines = new List<string>();
		lines.AddRange(graph.Classes.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).Select(item => $"class {item.Name}"));
		lines.AddRange(graph.Relationships
			.OrderBy(edge => edge.From, StringComparer.OrdinalIgnoreCase)
			.ThenBy(edge => edge.To, StringComparer.OrdinalIgnoreCase)
			.ThenBy(edge => edge.Label, StringComparer.OrdinalIgnoreCase)
			.Select(edge => string.IsNullOrWhiteSpace(edge.Label)
				? $"{edge.From} -> {edge.To}"
				: $"{edge.From} -> {edge.To} : {edge.Label}"));
		return string.Join(Environment.NewLine, lines);
	}

	/// <summary>Serializes a graph as indented JSON.</summary>
	/// <param name="graph">Graph to serialize.</param>
	/// <returns>JSON text.</returns>
	public static string ToJson(UmlGraph graph)
	{
		return JsonSerializer.Serialize(graph, JsonOptions);
	}

	/// <summary>Attempts to deserialize and validate graph JSON.</summary>
	/// <param name="json">JSON text.</param>
	/// <param name="graph">Graph on success.</param>
	/// <param name="error">Failure text.</param>
	/// <returns><see langword="true" /> on success.</returns>
	public static bool TryFromJson(string json, out UmlGraph? graph, out string error)
	{
		graph = null;
		error = string.Empty;

		try
		{
			var imported = JsonSerializer.Deserialize<UmlGraphDto>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
			if (imported?.Classes is null || imported.Relationships is null)
			{
				error = "JSON must include classes and relationships arrays.";
				return false;
			}

			var draftText = string.Join(Environment.NewLine, imported.Classes.Select(item => $"class {item.Name}")) + Environment.NewLine +
				string.Join(Environment.NewLine, imported.Relationships.Select(item => string.IsNullOrWhiteSpace(item.Label)
					? $"{item.From} -> {item.To}"
					: $"{item.From} -> {item.To} : {item.Label}"));
			var result = Parse(draftText);
			if (!result.IsValid)
			{
				error = string.Join(" ", result.Diagnostics.Where(item => item.Severity == UmlDiagnosticSeverity.Error).Select(item => item.DisplayText));
				return false;
			}

			graph = result.Graph;
			return true;
		}
		catch (JsonException ex)
		{
			error = ex.Message;
			return false;
		}
	}

	private static bool HasDirectedCycle(IEnumerable<string> classNames, IReadOnlyList<UmlRelationshipEdge> relationships)
	{
		var graph = classNames.ToDictionary(name => name, _ => new List<string>(), StringComparer.OrdinalIgnoreCase);
		foreach (var edge in relationships)
		{
			if (!graph.TryGetValue(edge.From, out var targets))
			{
				targets = [];
				graph[edge.From] = targets;
			}

			targets.Add(edge.To);
		}

		var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var node in graph.Keys)
		{
			if (Visit(node))
			{
				return true;
			}
		}

		return false;

		bool Visit(string node)
		{
			if (visited.Contains(node))
			{
				return false;
			}

			if (!visiting.Add(node))
			{
				return true;
			}

			if (graph.TryGetValue(node, out var targets))
			{
				foreach (var target in targets)
				{
					if (Visit(target))
					{
						return true;
					}
				}
			}

			visiting.Remove(node);
			visited.Add(node);
			return false;
		}
	}

	private static string StripInlineComment(string line)
	{
		var slashIndex = line.IndexOf("//", StringComparison.Ordinal);
		var hashIndex = line.IndexOf('#');
		var cutIndex = slashIndex >= 0 && hashIndex >= 0 ? Math.Min(slashIndex, hashIndex) : Math.Max(slashIndex, hashIndex);
		return cutIndex >= 0 ? line[..cutIndex] : line;
	}

	private static bool IsValidIdentifier(string value)
	{
		return IdentifierRegex().IsMatch(value);
	}

	[GeneratedRegex(@"^class\s+(?<name>[A-Za-z_][A-Za-z0-9_.]*)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex ClassDeclarationRegex();

	[GeneratedRegex(@"^(?<from>[A-Za-z_][A-Za-z0-9_.]*)\s*->\s*(?<to>[A-Za-z_][A-Za-z0-9_.]*)(?:\s*:\s*(?<label>[^#\/]+?))?$", RegexOptions.CultureInvariant)]
	private static partial Regex RelationshipRegex();

	[GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_.]*$", RegexOptions.CultureInvariant)]
	private static partial Regex IdentifierRegex();

	private sealed class MutableClass
	{
		public MutableClass(string name, int lineNumber, bool isDeclared)
		{
			Name = name;
			LineNumber = lineNumber;
			IsDeclared = isDeclared;
		}

		public string Name { get; }

		public int LineNumber { get; set; }

		public bool IsDeclared { get; set; }
	}

	private sealed class UmlGraphDto
	{
		public List<UmlClassDto>? Classes { get; set; }

		public List<UmlRelationshipDto>? Relationships { get; set; }
	}

	private sealed class UmlClassDto
	{
		public string Name { get; set; } = string.Empty;
	}

	private sealed class UmlRelationshipDto
	{
		public string From { get; set; } = string.Empty;

		public string To { get; set; } = string.Empty;

		public string Label { get; set; } = string.Empty;
	}
}
