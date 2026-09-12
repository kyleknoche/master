namespace Workbench.Core.Artifacts;

/// <summary>Contains artifacts and directed dependency edges between them.</summary>
/// <param name="Artifacts">Artifacts participating in the graph.</param>
/// <param name="Dependencies">Edges describing which artifact depends on another.</param>
public sealed record CovenArtifactGraph(
	IReadOnlyList<CovenArtifact> Artifacts,
	IReadOnlyList<CovenArtifactDependency> Dependencies)
{
	/// <summary>Gets an empty graph with no artifacts or dependencies.</summary>
	public static CovenArtifactGraph Empty { get; } = new([], []);
}
