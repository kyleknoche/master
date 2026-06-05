namespace Workbench.Plugins;

public sealed record PluginLoadReport(
	string SourceFolder,
	IReadOnlyList<MountedPluginSlot> Slots,
	IReadOnlyList<PluginLoadError> Errors)
{
	public bool Succeeded => Errors.Count == 0 && Slots.All(slot => slot.State == PluginMountState.Mounted);
}
