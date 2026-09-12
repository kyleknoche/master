namespace Workbench.Build;

/// <summary>Coordinates project generation, restore, and DLL compilation for one plugin request.</summary>
public sealed class CovenDllForge
{
	private readonly ArtifactOutputManager outputManager = new();
	private readonly GeneratedProjectWriter projectWriter = new();
	private readonly DotnetBuildRunner buildRunner = new();

	/// <summary>Creates and builds a generated plugin project.</summary>
	/// <param name="request">Artifact build request.</param>
	/// <param name="cancellationToken">Token used to cancel generation or processes.</param>
	/// <returns>Build result with artifact paths and diagnostics.</returns>
	public async Task<CovenBuildResult> BuildPluginAsync(CovenBuildRequest request, CancellationToken cancellationToken = default)
	{
		var plan = outputManager.CreatePlan(request);
		outputManager.PrepareFolders(plan);
		await projectWriter.WriteAsync(plan, cancellationToken);

		var restoreResult = await RestoreAsync(plan, cancellationToken);
		if (restoreResult.ExitCode != 0)
		{
			return restoreResult;
		}

		return await buildRunner.BuildAsync(plan, cancellationToken);
	}

	private static async Task<CovenBuildResult> RestoreAsync(CovenBuildPlan plan, CancellationToken cancellationToken)
	{
		var startInfo = new System.Diagnostics.ProcessStartInfo
		{
			FileName = "dotnet",
			Arguments = $"restore \"{plan.ProjectFilePath}\"",
			WorkingDirectory = plan.SourceFolder,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true,
		};

		using var process = System.Diagnostics.Process.Start(startInfo);
		if (process is null)
		{
			return new CovenBuildResult(false, -1, plan, null, ["Could not start dotnet restore."]);
		}

		var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
		var error = await process.StandardError.ReadToEndAsync(cancellationToken);
		await process.WaitForExitAsync(cancellationToken);
		await File.WriteAllTextAsync(plan.BuildLogPath, output + Environment.NewLine + error, cancellationToken);

		return new CovenBuildResult(process.ExitCode == 0, process.ExitCode, plan, null, BuildLogParser.Parse(output + error));
	}
}
