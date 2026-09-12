using Workbench.Core.Plugins;

namespace Workbench.Plugins;

/// <summary>Describes one plugin's assigned rack slot and mount outcome.</summary>
/// <param name="SlotNumber">Assigned slot number.</param>
/// <param name="DeviceId">Manifest device identifier.</param>
/// <param name="DisplayName">Display name.</param>
/// <param name="Category">Plugin category.</param>
/// <param name="RouteKey">Host route key.</param>
/// <param name="RouteKind">Host route kind.</param>
/// <param name="SourceAssemblyPath">Source assembly path.</param>
/// <param name="State">Mount state.</param>
/// <param name="Plugin">Loaded plugin instance, when mounted.</param>
/// <param name="ErrorMessage">Failure message, when applicable.</param>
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
