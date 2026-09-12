namespace Workbench.Core.Artifacts;

/// <summary>Contains the results of artifact dependency topology analysis.</summary>
/// <param name="IsValid">Whether no structural errors were found.</param>
/// <param name="SortedArtifacts">Artifacts in dependency-safe order.</param>
/// <param name="DuplicateArtifactIds">Identifiers appearing more than once.</param>
/// <param name="MissingNodeDependencies">Dependencies referencing unknown artifacts.</param>
/// <param name="Cycles">Dependency cycles detected in the graph.</param>
/// <param name="OrphanArtifacts">Artifacts not connected by any dependency edge.</param>
/// <param name="Errors">Human-readable structural errors.</param>
public sealed record CovenArtifactTopologyResult(
	bool IsValid,
	IReadOnlyList<CovenArtifact> SortedArtifacts,
	IReadOnlyList<string> DuplicateArtifactIds,
	IReadOnlyList<CovenArtifactDependency> MissingNodeDependencies,
	IReadOnlyList<IReadOnlyList<string>> Cycles,
	IReadOnlyList<CovenArtifact> OrphanArtifacts,
	IReadOnlyList<string> Errors);
