using Workbench.Core.Artifacts;

namespace Workbench.Core;

/// <summary>Command-line smoke-test entry point for the Workbench.Core assembly.</summary>
public static class Program
{
	/// <summary>Runs the artifact topology smoke test.</summary>
	/// <param name="args">Optional command-line arguments.</param>
	/// <returns>Zero on success, one on smoke-test failure, or two for invalid usage.</returns>
	public static int Main(string[] args)
	{
		if (args.Length == 0 || args[0].Equals("smoke", StringComparison.OrdinalIgnoreCase))
		{
			return RunSmoke();
		}

		Console.Error.WriteLine("Usage: dotnet Workbench.Core.dll smoke");
		return 2;
	}

	private static int RunSmoke()
	{
		var graph = new CovenArtifactGraph(
			[
				new CovenArtifact { Id = "core", DisplayName = "Core Artifact" },
				new CovenArtifact { Id = "plugin", DisplayName = "Plugin Artifact" },
			],
			[
				new CovenArtifactDependency("core", "plugin", "build-reference"),
			]);

		var result = new CovenArtifactTopology().Analyze(graph);
		if (!result.IsValid || result.SortedArtifacts.Count != 2 || result.SortedArtifacts[0].Id != "core")
		{
			Console.Error.WriteLine("Workbench.Core smoke failed.");
			foreach (var error in result.Errors)
			{
				Console.Error.WriteLine(error);
			}

			return 1;
		}

		Console.WriteLine("Workbench.Core smoke passed.");
		Console.WriteLine($"Sorted artifacts: {string.Join(", ", result.SortedArtifacts.Select(artifact => artifact.Id))}");
		return 0;
	}
}
