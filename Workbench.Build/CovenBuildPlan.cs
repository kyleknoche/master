namespace Workbench.Build;

public sealed record CovenBuildPlan(
	CovenBuildRequest Request,
	string ArtifactFolder,
	string SourceFolder,
	string BinFolder,
	string ObjFolder,
	string DirectoryBuildPropsPath,
	string ProjectFilePath,
	string PluginSourceFilePath,
	string ManifestPath,
	string BuildLogPath,
	string PromptPath,
	string GraphPath);
