namespace Workbench.Core.Plugins;

/// <summary>
/// Result from scanning plugin assemblies.
/// </summary>
public sealed record MBSPluginLoadResult(
	IReadOnlyList<IMBSPlugin> Plugins,
	IReadOnlyList<string> Errors)
{
	/// <summary>
	/// Creates a load result from a mounted plugin rack.
	/// </summary>
	/// <param name="rack">Plugin rack.</param>
	/// <returns>Legacy plugin load result.</returns>
	public static MBSPluginLoadResult FromRack(MBSPluginRack rack)
	{
		return new MBSPluginLoadResult(rack.Plugins, rack.Errors);
	}
}
