namespace Workbench.Plugins;

public sealed class PluginScanner
{
	public IReadOnlyList<string> FindPluginDlls(string pluginFolder)
	{
		if (!Directory.Exists(pluginFolder))
		{
			return [];
		}

		return Directory.EnumerateFiles(pluginFolder, "*.dll", SearchOption.AllDirectories)
			.OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}
}
