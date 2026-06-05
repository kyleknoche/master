namespace Workbench.Core.Plugins;

/// <summary>
/// Describes a Mouthbreather Studio++ plugin.
/// </summary>
public sealed record MBSPluginManifest(
	string Id,
	string DisplayName,
	string Description,
	string Version,
	string RouteKey,
	string RouteKind,
	string Category = "Utility",
	int RackOrder = 1000);
