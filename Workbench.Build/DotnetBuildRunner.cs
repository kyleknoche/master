using System.Diagnostics;

namespace Workbench.Build;

/// <summary>Runs dotnet build for a generated project and captures its output.</summary>
public sealed class DotnetBuildRunner
{
	/// <summary>Builds the planned project, writes its log, and locates the resulting DLL.</summary>
	/// <param name="plan">Build plan.</param>
	/// <param name="cancellationToken">Token used to cancel the process and I/O.</param>
	/// <returns>Build result and diagnostics.</returns>
	public async Task<CovenBuildResult> BuildAsync(CovenBuildPlan plan, CancellationToken cancellationToken = default)
	{
		var startInfo = new ProcessStartInfo
		{
			FileName = "dotnet",
			Arguments = $"build \"{plan.ProjectFilePath}\" --no-restore",
			WorkingDirectory = plan.SourceFolder,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true,
		};

		using var process = Process.Start(startInfo);
		if (process is null)
		{
			return new CovenBuildResult(false, -1, plan, null, ["Could not start dotnet build."]);
		}

		var standardOutput = await process.StandardOutput.ReadToEndAsync(cancellationToken);
		var standardError = await process.StandardError.ReadToEndAsync(cancellationToken);
		await process.WaitForExitAsync(cancellationToken);

		var logText = standardOutput + Environment.NewLine + standardError;
		await File.WriteAllTextAsync(plan.BuildLogPath, logText, cancellationToken);

		var diagnostics = BuildLogParser.Parse(logText);
		var dllPath = FindCompiledDll(plan);
		var succeeded = process.ExitCode == 0 && dllPath is not null;

		return new CovenBuildResult(succeeded, process.ExitCode, plan, dllPath, diagnostics);
	}

	private static string? FindCompiledDll(CovenBuildPlan plan)
	{
		var dllName = $"{plan.Request.ArtifactId}.dll";
		return Directory.EnumerateFiles(plan.BinFolder, dllName, SearchOption.AllDirectories)
			.OrderByDescending(File.GetLastWriteTimeUtc)
			.FirstOrDefault();
	}
}
