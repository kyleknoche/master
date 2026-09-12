namespace Workbench.Plugins;

/// <summary>Describes one non-successful plugin load or mount condition.</summary>
/// <param name="SourceAssemblyPath">Assembly path associated with the error.</param>
/// <param name="State">Mount state describing the failure.</param>
/// <param name="Message">Human-readable error message.</param>
public sealed record PluginLoadError(
	string SourceAssemblyPath,
	PluginMountState State,
	string Message);
