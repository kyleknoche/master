namespace Workbench.Plugins;

public enum PluginMountState
{
	Mounted = 0,
	Faulted = 1,
	MissingDependency = 2,
	DuplicateId = 3,
	VersionMismatch = 4,
	Bypassed = 5,
}
