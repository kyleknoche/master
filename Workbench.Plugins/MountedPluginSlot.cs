using Workbench.Core.Plugins;

namespace Workbench.Plugins;

public sealed record MountedPluginSlot(
	int SlotNumber,
	string DeviceId,
	string DisplayName,
	string Category,
	string RouteKey,
	string RouteKind,
	string SourceAssemblyPath,
	PluginMountState State,
	IMBSPlugin? Plugin,
	string? ErrorMessage);
