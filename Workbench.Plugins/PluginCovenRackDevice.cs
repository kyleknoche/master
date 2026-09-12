using Workbench.Core.Coven;

namespace Workbench.Plugins;

/// <summary>COVEN host-object representation of a mounted or failed plugin slot.</summary>
public sealed class PluginCovenRackDevice : CovenHostObject
{
	/// <summary>Initializes a rack device.</summary>
	/// <param name="id">Device identifier.</param>
	/// <param name="displayName">Display name.</param>
	/// <param name="description">Description.</param>
	/// <param name="regionKey">Host region key.</param>
	public PluginCovenRackDevice(string id, string displayName, string description, string regionKey)
		: base(id, displayName, description, regionKey, CovenGeneration.Third)
	{
	}

	/// <summary>Gets the assigned rack slot.</summary>
	public int SlotNumber { get; init; }

	/// <summary>Gets the plugin category.</summary>
	public string Category { get; init; } = string.Empty;

	/// <summary>Gets the host route key.</summary>
	public string RouteKey { get; init; } = string.Empty;

	/// <summary>Gets the host route kind.</summary>
	public string RouteKind { get; init; } = string.Empty;

	/// <summary>Gets the source assembly path.</summary>
	public string SourceAssemblyPath { get; init; } = string.Empty;

	/// <summary>Gets the mount error text, if any.</summary>
	public string ErrorText { get; init; } = string.Empty;
}
