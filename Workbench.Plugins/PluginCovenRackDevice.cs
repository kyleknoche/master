using Workbench.Core.Coven;

namespace Workbench.Plugins;

public sealed class PluginCovenRackDevice : CovenHostObject
{
	public PluginCovenRackDevice(string id, string displayName, string description, string regionKey)
		: base(id, displayName, description, regionKey, CovenGeneration.Third)
	{
	}

	public int SlotNumber { get; init; }

	public string Category { get; init; } = string.Empty;

	public string RouteKey { get; init; } = string.Empty;

	public string RouteKind { get; init; } = string.Empty;

	public string SourceAssemblyPath { get; init; } = string.Empty;

	public string ErrorText { get; init; } = string.Empty;
}
