namespace Workbench.Core.Artifacts;

public enum CovenArtifactBuildStatus
{
	Unknown = 0,
	Planned = 1,
	Generated = 2,
	Building = 3,
	Built = 4,
	Failed = 5,
	Bypassed = 6,
}
