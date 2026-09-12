namespace Workbench.Build;

/// <summary>Contains all resolved folders and files for one artifact build.</summary>
/// <param name="Request">Original build request.</param>
/// <param name="ArtifactFolder">Artifact root folder.</param>
/// <param name="SourceFolder">Generated project source folder.</param>
/// <param name="BinFolder">Build binary folder.</param>
/// <param name="ObjFolder">Build intermediate folder.</param>
/// <param name="DirectoryBuildPropsPath">Generated MSBuild properties path.</param>
/// <param name="ProjectFilePath">Generated project path.</param>
/// <param name="PluginSourceFilePath">Generated plugin source path.</param>
/// <param name="ManifestPath">Manifest JSON path.</param>
/// <param name="BuildLogPath">Build log path.</param>
/// <param name="PromptPath">Preserved prompt path.</param>
/// <param name="GraphPath">Artifact graph JSON path.</param>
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
