using Workbench.Core.Plugins;

namespace Workbench.Plugins;

public sealed record LoadedPluginDevice(
	IMBSPlugin Plugin,
	MBSPluginManifest Manifest,
	string SourceAssemblyPath);
