namespace Workbench.Core.Artifacts;

/// <summary>Tracks the lifecycle state of a generated COVEN artifact.</summary>
public enum CovenArtifactBuildStatus
{
	/// <summary>No build state has been assigned.</summary>
	Unknown = 0,
	/// <summary>Build is planned.</summary>
	Planned = 1,
	/// <summary>Source has been generated.</summary>
	Generated = 2,
	/// <summary>Build is in progress.</summary>
	Building = 3,
	/// <summary>Build completed successfully.</summary>
	Built = 4,
	/// <summary>Build failed.</summary>
	Failed = 5,
	/// <summary>Build was intentionally bypassed.</summary>
	Bypassed = 6,
}
