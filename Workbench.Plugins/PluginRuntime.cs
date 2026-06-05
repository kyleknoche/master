namespace Workbench.Plugins;

public sealed class PluginRuntime
{
	private readonly PluginScanner scanner = new();
	private readonly PluginAssemblyLoader loader = new();
	private readonly PluginRackMounter mounter = new();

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
