namespace Workbench.Core.Artifacts;

public sealed record CovenArtifactDependency(
	string FromArtifactId,
	string ToArtifactId,
	string DependencyKind);
