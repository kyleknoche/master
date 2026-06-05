namespace Workbench.Build;

public sealed class ArtifactOutputManager
{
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

	public void PrepareFolders(CovenBuildPlan plan)
	{
		Directory.CreateDirectory(plan.ArtifactFolder);
		Directory.CreateDirectory(plan.SourceFolder);
		Directory.CreateDirectory(plan.BinFolder);
		Directory.CreateDirectory(plan.ObjFolder);
	}
}
