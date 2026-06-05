namespace Workbench.Core.Artifacts;

public sealed record CovenArtifact
{
	public required string Id { get; init; }

	public required string DisplayName { get; init; }

	public string Version { get; init; } = "1.0.0";

	public string SourcePromptPath { get; init; } = string.Empty;

	public string GeneratedSourceFolder { get; init; } = string.Empty;

	public string CompiledDllPath { get; init; } = string.Empty;

	public string ManifestPath { get; init; } = string.Empty;

	public CovenArtifactBuildStatus BuildStatus { get; init; } = CovenArtifactBuildStatus.Unknown;

	public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

	public DateTimeOffset UpdatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
