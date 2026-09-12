namespace Workbench.Core.Artifacts;

/// <summary>Describes a generated COVEN artifact and the files that make it traceable.</summary>
public sealed record CovenArtifact
{
	/// <summary>Gets the stable artifact identifier.</summary>
	public required string Id { get; init; }

	/// <summary>Gets the human-readable artifact name.</summary>
	public required string DisplayName { get; init; }

	/// <summary>Gets the artifact version label.</summary>
	public string Version { get; init; } = "1.0.0";

	/// <summary>Gets the source prompt path used to request the artifact.</summary>
	public string SourcePromptPath { get; init; } = string.Empty;

	/// <summary>Gets the folder containing generated source files.</summary>
	public string GeneratedSourceFolder { get; init; } = string.Empty;

	/// <summary>Gets the compiled Dynamic-Link Library (DLL) path.</summary>
	public string CompiledDllPath { get; init; } = string.Empty;

	/// <summary>Gets the manifest path describing the artifact.</summary>
	public string ManifestPath { get; init; } = string.Empty;

	/// <summary>Gets the current build state.</summary>
	public CovenArtifactBuildStatus BuildStatus { get; init; } = CovenArtifactBuildStatus.Unknown;

	/// <summary>Gets the UTC creation time.</summary>
	public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

	/// <summary>Gets the UTC time at which the artifact record was last updated.</summary>
	public DateTimeOffset UpdatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
