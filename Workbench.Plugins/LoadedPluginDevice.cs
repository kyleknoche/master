using Workbench.Core.Plugins;

namespace Workbench.Plugins;

/// <summary>Represents a plugin contract and manifest loaded from one assembly.</summary>
/// <param name="Plugin">Loaded plugin instance.</param>
/// <param name="Manifest">Plugin manifest.</param>
/// <param name="SourceAssemblyPath">Source assembly path.</param>
public sealed record LoadedPluginDevice(
	IMBSPlugin Plugin,
	MBSPluginManifest Manifest,
	string SourceAssemblyPath);
