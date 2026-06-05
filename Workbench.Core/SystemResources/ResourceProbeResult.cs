namespace Workbench.Core.SystemResources;

/// <summary>
/// Represents the output from one resource probe.
/// </summary>
public sealed record ResourceProbeResult(
	string ProbeName,
	MemorySnapshot? Memory = null,
	string? Warning = null);
