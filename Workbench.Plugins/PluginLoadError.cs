namespace Workbench.Plugins;

public sealed record PluginLoadError(
	string SourceAssemblyPath,
	PluginMountState State,
	string Message);
