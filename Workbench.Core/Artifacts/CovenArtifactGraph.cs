namespace Workbench.Core.Artifacts;

public sealed record CovenArtifactGraph(
	IReadOnlyList<CovenArtifact> Artifacts,
	IReadOnlyList<CovenArtifactDependency> Dependencies)
{
	public static CovenArtifactGraph Empty { get; } = new([], []);
}
