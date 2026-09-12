namespace Workbench.Plugins;

/// <summary>Summarizes a plugin scan, load, validation, and mount operation.</summary>
/// <param name="SourceFolder">Folder or source label scanned.</param>
/// <param name="Slots">Resulting rack slots.</param>
/// <param name="Errors">Load and mount errors.</param>
public sealed record PluginLoadReport(
	string SourceFolder,
	IReadOnlyList<MountedPluginSlot> Slots,
	IReadOnlyList<PluginLoadError> Errors)
{
	/// <summary>Gets whether every slot mounted and no errors were reported.</summary>
	public bool Succeeded => Errors.Count == 0 && Slots.All(slot => slot.State == PluginMountState.Mounted);
}
