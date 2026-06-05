namespace Workbench.Build;

public static class BuildLogParser
{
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
