namespace Workbench.Build;

public sealed record CovenBuildRequest
{
	public required string ArtifactId { get; init; }

	public required string DisplayName { get; init; }

	public string Description { get; init; } = "Generated Mouthbreather Studio++ plugin.";

	public string Version { get; init; } = "1.0.0";

	public string RouteKey { get; init; } = "generated.plugin";

	public string RouteKind { get; init; } = "Module";

	public string Category { get; init; } = "Generated";

	public int RackOrder { get; init; } = 500;

	public string PromptText { get; init; } = string.Empty;

	public required string ArtifactsRoot { get; init; }
}
