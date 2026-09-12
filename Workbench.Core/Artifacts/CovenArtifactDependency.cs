namespace Workbench.Core.Artifacts;

/// <summary>Describes a directed dependency between two generated artifacts.</summary>
/// <param name="FromArtifactId">Artifact that has the dependency.</param>
/// <param name="ToArtifactId">Artifact required by the source artifact.</param>
/// <param name="DependencyKind">Human-readable dependency category.</param>
public sealed record CovenArtifactDependency(
	string FromArtifactId,
	string ToArtifactId,
	string DependencyKind);
