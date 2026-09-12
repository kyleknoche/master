namespace Workbench.Build;

/// <summary>Describes the requested generated COVEN plugin artifact.</summary>
public sealed record CovenBuildRequest
{
	/// <summary>Gets the stable artifact identifier.</summary>
	public required string ArtifactId { get; init; }

	/// <summary>Gets the display name written into the manifest.</summary>
	public required string DisplayName { get; init; }

	/// <summary>Gets the artifact description.</summary>
	public string Description { get; init; } = "Generated Mouthbreather Studio++ plugin.";

	/// <summary>Gets the artifact version.</summary>
	public string Version { get; init; } = "1.0.0";

	/// <summary>Gets the host route key.</summary>
	public string RouteKey { get; init; } = "generated.plugin";

	/// <summary>Gets the host route kind.</summary>
	public string RouteKind { get; init; } = "Module";

	/// <summary>Gets the catalog category.</summary>
	public string Category { get; init; } = "Generated";

	/// <summary>Gets the rack ordering value.</summary>
	public int RackOrder { get; init; } = 500;

	/// <summary>Gets the prompt text preserved with the artifact.</summary>
	public string PromptText { get; init; } = string.Empty;

	/// <summary>Gets the root folder under which the artifact is created.</summary>
	public required string ArtifactsRoot { get; init; }
}
