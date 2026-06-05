using Workbench.Core.Plugins;

namespace Workbench.Core.SystemResources;

/// <summary>
/// Built-in plugin descriptor for the local resource investigation module.
/// </summary>
public sealed class ResourceInvestigatorPlugin : IMBSPlugin
{
	/// <inheritdoc />
	public MBSPluginManifest Manifest { get; } = new(
		"resource-investigator",
		"Resource Investigator",
		"Inspect local computer resources such as RAM, pressure, and future CPU or disk probes.",
		"0.1.0",
		"system.resource.investigator",
		"Module",
		"System",
		100);
}
