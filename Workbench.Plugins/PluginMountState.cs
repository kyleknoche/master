namespace Workbench.Plugins;

/// <summary>Describes the outcome of plugin validation and rack mounting.</summary>
public enum PluginMountState
{
	/// <summary>Plugin mounted successfully.</summary>
	Mounted = 0,
	/// <summary>Plugin could not be loaded or mounted.</summary>
	Faulted = 1,
	/// <summary>A required dependency was absent.</summary>
	MissingDependency = 2,
	/// <summary>Another plugin already used the identifier.</summary>
	DuplicateId = 3,
	/// <summary>Manifest version did not satisfy requirements.</summary>
	VersionMismatch = 4,
	/// <summary>Plugin was intentionally bypassed.</summary>
	Bypassed = 5,
}
