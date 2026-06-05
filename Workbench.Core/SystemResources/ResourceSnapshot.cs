namespace Workbench.Core.SystemResources;

/// <summary>
/// Represents a full resource investigation capture.
/// </summary>
public sealed record ResourceSnapshot(
	DateTimeOffset CapturedAt,
	MemorySnapshot Memory,
	IReadOnlyList<ResourceProbeResult> ProbeResults);
