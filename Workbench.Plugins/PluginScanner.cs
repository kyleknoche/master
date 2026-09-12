namespace Workbench.Plugins;

/// <summary>Finds candidate Dynamic-Link Library (DLL) plugin files.</summary>
public sealed class PluginScanner
{
	/// <summary>Recursively finds DLL files in deterministic path order.</summary>
	/// <param name="pluginFolder">Folder to scan.</param>
	/// <returns>Sorted DLL paths, or an empty list when the folder is absent.</returns>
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
