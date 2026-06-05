namespace Workbench.Core.Plugins;

/// <summary>
/// Represents the mounted plugin rack for the host.
/// </summary>
public sealed record MBSPluginRack(
	string SourceFolder,
	IReadOnlyList<MBSPluginRackSlot> Slots,
	IReadOnlyList<string> Errors)
{
	/// <summary>
	/// Gets the mounted plugin instances in rack order.
	/// </summary>
	public IReadOnlyList<IMBSPlugin> Plugins => Slots
		.Where(slot => slot.Plugin is not null)
		.Select(slot => slot.Plugin!)
		.ToList();
}
