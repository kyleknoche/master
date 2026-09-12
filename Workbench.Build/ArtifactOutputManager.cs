namespace Workbench.Build;

/// <summary>Resolves and prepares the filesystem layout for generated artifacts.</summary>
public sealed class ArtifactOutputManager
{
	/// <summary>Creates a deterministic artifact build plan.</summary>
	/// <param name="request">Build request.</param>
	/// <returns>Resolved build plan.</returns>
	public CovenBuildPlan CreatePlan(CovenBuildRequest request)
	{
		var artifactFolder = Path.Combine(request.ArtifactsRoot, "coven", request.ArtifactId);
		var sourceFolder = Path.Combine(artifactFolder, "src");

		return new CovenBuildPlan(
			request,
			artifactFolder,
			sourceFolder,
			Path.Combine(artifactFolder, "bin"),
			Path.Combine(artifactFolder, "obj"),
			Path.Combine(sourceFolder, "Directory.Build.props"),
			Path.Combine(sourceFolder, $"{request.ArtifactId}.csproj"),
			Path.Combine(sourceFolder, "GeneratedPlugin.cs"),
			Path.Combine(artifactFolder, "manifest.json"),
			Path.Combine(artifactFolder, "build.log"),
			Path.Combine(artifactFolder, "prompt.txt"),
			Path.Combine(artifactFolder, "graph.json"));
	}

	/// <summary>Creates the artifact, source, binary, and intermediate folders.</summary>
	/// <param name="plan">Plan whose folders should be prepared.</param>
	public void PrepareFolders(CovenBuildPlan plan)
	{
		Directory.CreateDirectory(plan.ArtifactFolder);
		Directory.CreateDirectory(plan.SourceFolder);
		Directory.CreateDirectory(plan.BinFolder);
		Directory.CreateDirectory(plan.ObjFolder);
	}
}
