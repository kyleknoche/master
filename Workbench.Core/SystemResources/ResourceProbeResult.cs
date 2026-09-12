namespace Workbench.Core.SystemResources;

/// <summary>Represents the output from one resource probe.</summary>
/// <param name="ProbeName">Display name of the probe.</param>
/// <param name="Memory">Optional memory result.</param>
/// <param name="Warning">Optional warning when capture was incomplete.</param>
public sealed record ResourceProbeResult(
	string ProbeName,
	MemorySnapshot? Memory = null,
	string? Warning = null);
