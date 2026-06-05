namespace Workbench.Plugins;

public sealed class PluginDependencyResolver
{
	public PluginMountState Validate(LoadedPluginDevice device, out string? errorMessage)
	{
		if (string.IsNullOrWhiteSpace(device.Manifest.Id))
		{
			errorMessage = "Plugin manifest is missing an id.";
			return PluginMountState.Faulted;
		}

		if (string.IsNullOrWhiteSpace(device.Manifest.Version))
		{
			errorMessage = "Plugin manifest is missing a version.";
			return PluginMountState.VersionMismatch;
		}

		errorMessage = null;
		return PluginMountState.Mounted;
	}
}
