namespace Workbench.Plugins;

/// <summary>Coordinates explicit plugin discovery, loading, validation, and mounting.</summary>
public sealed class PluginRuntime
{
	private readonly PluginScanner scanner = new();
	private readonly PluginAssemblyLoader loader = new();
	private readonly PluginRackMounter mounter = new();

	/// <summary>Scans a folder recursively and mounts all loadable plugin DLLs.</summary>
	/// <param name="pluginFolder">Plugin folder.</param>
	/// <returns>Mount report including partial failures.</returns>
	public PluginLoadReport ScanAndMount(string pluginFolder)
	{
		if (!Directory.Exists(pluginFolder))
		{
			var error = new PluginLoadError(Path.GetFullPath(pluginFolder), PluginMountState.Faulted, $"Plugin folder does not exist: {pluginFolder}");
			return new PluginLoadReport(pluginFolder, [], [error]);
		}

		var errors = new List<PluginLoadError>();
		var devices = new List<LoadedPluginDevice>();

		foreach (var dllPath in scanner.FindPluginDlls(pluginFolder))
		{
			devices.AddRange(loader.LoadDevices(dllPath, errors));
		}

		return mounter.Mount(pluginFolder, devices, errors);
	}

	/// <summary>Loads and mounts an explicit list of plugin DLL paths.</summary>
	/// <param name="sourceName">Source label stored in the report.</param>
	/// <param name="dllPaths">DLL paths to load.</param>
	/// <returns>Mount report including missing files and load failures.</returns>
	public PluginLoadReport ScanAndMountFiles(string sourceName, IReadOnlyList<string> dllPaths)
	{
		var errors = new List<PluginLoadError>();
		var devices = new List<LoadedPluginDevice>();

		foreach (var dllPath in dllPaths.OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
		{
			if (!File.Exists(dllPath))
			{
				errors.Add(new PluginLoadError(Path.GetFullPath(dllPath), PluginMountState.Faulted, $"Plugin DLL does not exist: {dllPath}"));
				continue;
			}

			devices.AddRange(loader.LoadDevices(dllPath, errors));
		}

		return mounter.Mount(sourceName, devices, errors);
	}
}
