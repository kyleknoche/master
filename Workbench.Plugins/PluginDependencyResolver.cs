namespace Workbench.Plugins;

/// <summary>Validates the manifest fields required before mounting a plugin.</summary>
public sealed class PluginDependencyResolver
{
	/// <summary>Validates identifier and version presence.</summary>
	/// <param name="device">Loaded plugin device.</param>
	/// <param name="errorMessage">Failure text, or null on success.</param>
	/// <returns>Mount state.</returns>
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
