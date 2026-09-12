namespace Workbench.Build;

/// <summary>Command-line smoke-test entry point for Workbench.Build.</summary>
public static class Program
{
	/// <summary>Runs the build forge smoke test or reports usage.</summary>
	/// <param name="args">Command-line arguments.</param>
	/// <returns>Process exit code.</returns>
	public static async Task<int> Main(string[] args)
	{
		if (args.Length == 0 || args[0].Equals("smoke", StringComparison.OrdinalIgnoreCase))
		{
			return await RunSmokeAsync(args.Skip(1).ToArray());
		}

		Console.Error.WriteLine("Usage: dotnet Workbench.Build.dll smoke [artifacts-root]");
		return 2;
	}

	private static async Task<int> RunSmokeAsync(IReadOnlyList<string> args)
	{
		var artifactsRoot = args.Count > 0
			? Path.GetFullPath(args[0])
			: Path.Combine(Path.GetTempPath(), "MouthbreatherStudio.BuildSmoke", "Artifacts");

		var request = new CovenBuildRequest
		{
			ArtifactId = "smoke.generated.plugin",
			DisplayName = "Smoke Generated Plugin",
			Description = "A tiny generated IMBSPlugin used by the command-line smoke test.",
			RouteKey = "smoke.generated.plugin",
			PromptText = "Generate a tiny command-line smoke plugin.",
			ArtifactsRoot = artifactsRoot,
		};

		var result = await new CovenDllForge().BuildPluginAsync(request);
		foreach (var diagnostic in result.Diagnostics)
		{
			Console.WriteLine(diagnostic);
		}

		if (!result.Succeeded)
		{
			Console.Error.WriteLine($"Workbench.Build smoke failed. Exit code: {result.ExitCode}");
			Console.Error.WriteLine($"Build log: {result.Plan.BuildLogPath}");
			return 1;
		}

		Console.WriteLine("Workbench.Build smoke passed.");
		Console.WriteLine($"DLL: {result.CompiledDllPath}");
		Console.WriteLine($"Artifact folder: {result.Plan.ArtifactFolder}");
		return 0;
	}
}
