namespace Workbench.Build;

/// <summary>Extracts compiler errors and warnings from a dotnet build log.</summary>
public static class BuildLogParser
{
	/// <summary>Returns trimmed lines containing error or warning markers.</summary>
	/// <param name="logText">Combined build output.</param>
	/// <returns>Diagnostic lines in log order.</returns>
	public static IReadOnlyList<string> Parse(string logText)
	{
		var diagnostics = new List<string>();
		using var reader = new StringReader(logText);

		while (reader.ReadLine() is { } line)
		{
			if (line.Contains(": error ", StringComparison.OrdinalIgnoreCase) ||
			    line.Contains(": warning ", StringComparison.OrdinalIgnoreCase))
			{
				diagnostics.Add(line.Trim());
			}
		}

		return diagnostics;
	}
}
