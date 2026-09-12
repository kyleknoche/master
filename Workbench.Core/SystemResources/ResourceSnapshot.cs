namespace Workbench.Core.SystemResources;

/// <summary>Represents a full resource investigation capture.</summary>
/// <param name="CapturedAt">Time at which the capture was taken.</param>
/// <param name="Memory">Memory snapshot.</param>
/// <param name="ProbeResults">Results from individual resource probes.</param>
public sealed record ResourceSnapshot(
	DateTimeOffset CapturedAt,
	MemorySnapshot Memory,
	IReadOnlyList<ResourceProbeResult> ProbeResults);
