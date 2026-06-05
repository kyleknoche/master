namespace Workbench.Core.Artifacts;

public sealed record CovenArtifactTopologyResult(
	bool IsValid,
	IReadOnlyList<CovenArtifact> SortedArtifacts,
	IReadOnlyList<string> DuplicateArtifactIds,
	IReadOnlyList<CovenArtifactDependency> MissingNodeDependencies,
	IReadOnlyList<IReadOnlyList<string>> Cycles,
	IReadOnlyList<CovenArtifact> OrphanArtifacts,
	IReadOnlyList<string> Errors);
