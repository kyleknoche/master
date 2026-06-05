namespace Workbench.Core.Plugins;

/// <summary>
/// Represents one mounted position in the plugin rack.
/// </summary>
public sealed record MBSPluginRackSlot(
	int SlotNumber,
	string DeviceId,
	string DisplayName,
	string Category,
	string SourceAssemblyPath,
	IMBSPlugin? Plugin,
	string? Error)
{
	/// <summary>
	/// Gets a value indicating whether a plugin device is mounted in this slot.
	/// </summary>
	public bool IsMounted => Plugin is not null && Error is null;
}
