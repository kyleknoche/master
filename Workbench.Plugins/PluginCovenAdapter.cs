using Workbench.Core.Coven;

namespace Workbench.Plugins;

/// <summary>Adapts plugin mount slots into COVEN host rack devices.</summary>
public sealed class PluginCovenAdapter
{
	/// <summary>Creates one host device for every slot in a mount report.</summary>
	/// <param name="report">Plugin mount report.</param>
	/// <returns>Host-facing rack devices.</returns>
	public IReadOnlyList<PluginCovenRackDevice> CreateRackDevices(PluginLoadReport report)
	{
		return report.Slots.Select(CreateRackDevice).ToList();
	}

	private static PluginCovenRackDevice CreateRackDevice(MountedPluginSlot slot)
	{
		var description = slot.Plugin?.Manifest.Description ?? slot.ErrorMessage ?? "Plugin did not mount.";
		var device = new PluginCovenRackDevice(slot.DeviceId, slot.DisplayName, description, slot.RouteKey)
		{
			SlotNumber = slot.SlotNumber,
			Category = slot.Category,
			RouteKey = slot.RouteKey,
			RouteKind = slot.RouteKind,
			SourceAssemblyPath = slot.SourceAssemblyPath,
			ErrorText = slot.ErrorMessage ?? string.Empty,
			SortOrder = slot.Plugin?.Manifest.RackOrder ?? int.MaxValue,
		};

		device.State = slot.State switch
		{
			PluginMountState.Mounted => CovenObjectState.Ready,
			PluginMountState.Bypassed => CovenObjectState.Bypassed,
			PluginMountState.MissingDependency => CovenObjectState.Warning,
			_ => CovenObjectState.Faulted,
		};
		device.Metadata["MountState"] = slot.State.ToString();
		device.Metadata["SourceAssembly"] = slot.SourceAssemblyPath;
		return device;
	}
}
