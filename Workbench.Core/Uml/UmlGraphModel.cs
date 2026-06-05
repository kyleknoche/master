using System.Text.Json;
using System.Text.RegularExpressions;

namespace Workbench.Core.Uml;

/// <summary>
/// Severity for UML parser and validation diagnostics.
/// </summary>
public enum UmlDiagnosticSeverity
{
	Info,
	Warning,
	Error,
}

/// <summary>
/// Line-level parser or validation diagnostic.
/// </summary>
public sealed class UmlDiagnostic
{
	public UmlDiagnostic(int lineNumber, UmlDiagnosticSeverity severity, string reason)
	{
		LineNumber = lineNumber;
		Severity = severity;
		Reason = reason;
	}

	public int LineNumber { get; }

	public UmlDiagnosticSeverity Severity { get; }

	public string Reason { get; }

	public string DisplayText => LineNumber > 0
		? $"Line {LineNumber}: {Severity} - {Reason}"
		: $"{Severity} - {Reason}";
}

/// <summary>
/// A declared or relationship-inferred UML class node.
/// </summary>
public sealed class UmlClassNode
{
	public UmlClassNode(string name, int lineNumber, bool isDeclared)
	{
		Name = name;
		LineNumber = lineNumber;
		IsDeclared = isDeclared;
	}

	public string Name { get; }

	public int LineNumber { get; }

	public bool IsDeclared { get; }
}

/// <summary>
/// A directed UML relationship edge.
/// </summary>
public sealed class UmlRelationshipEdge
{
	public UmlRelationshipEdge(string from, string to, string label, int lineNumber)
	{
		From = from;
		To = to;
		Label = label;
		LineNumber = lineNumber;
	}

	public string From { get; }

	public string To { get; }

	public string Label { get; }

	public int LineNumber { get; }
}

/// <summary>
/// Deterministic in-memory UML graph and validation metadata.
/// </summary>
public sealed class UmlGraph
{
	public UmlGraph(IReadOnlyList<UmlClassNode> classes, IReadOnlyList<UmlRelationshipEdge> relationships, bool hasCycle)
	{
		Classes = classes;
		Relationships = relationships;
		HasCycle = hasCycle;
	}

	public IReadOnlyList<UmlClassNode> Classes { get; }

	public IReadOnlyList<UmlRelationshipEdge> Relationships { get; }

	public bool HasCycle { get; }
}

/// <summary>
/// Result of parsing UML draft text.
/// </summary>
public sealed class UmlParseResult
{
	public UmlParseResult(UmlGraph graph, IReadOnlyList<UmlDiagnostic> diagnostics)
	{
		Graph = graph;
		Diagnostics = diagnostics;
	}

	public UmlGraph Graph { get; }

	public IReadOnlyList<UmlDiagnostic> Diagnostics { get; }

	public int ErrorCount => Diagnostics.Count(diagnostic => diagnostic.Severity == UmlDiagnosticSeverity.Error);

	public int WarningCount => Diagnostics.Count(diagnostic => diagnostic.Severity == UmlDiagnosticSeverity.Warning);

	public bool IsValid => ErrorCount == 0;
}

/// <summary>
/// Text-first UML parser for Object Model Lab drafts.
/// </summary>
public static partial class UmlGraphParser
{
	private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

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

	public static string ToJson(UmlGraph graph)
	{
		return JsonSerializer.Serialize(graph, JsonOptions);
	}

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
