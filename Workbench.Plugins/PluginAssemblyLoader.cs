using System.Reflection;
using System.Runtime.Loader;
using Workbench.Core.Plugins;

namespace Workbench.Plugins;

public sealed class PluginAssemblyLoader
{
	public IReadOnlyList<LoadedPluginDevice> LoadDevices(string dllPath, List<PluginLoadError> errors)
	{
		try
		{
			var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(dllPath));
			var pluginTypes = assembly
				.GetTypes()
				.Where(type => typeof(IMBSPlugin).IsAssignableFrom(type))
				.Where(type => type is { IsAbstract: false, IsInterface: false })
				.OrderBy(type => type.FullName, StringComparer.OrdinalIgnoreCase)
				.ToList();

			var devices = new List<LoadedPluginDevice>();
			foreach (var pluginType in pluginTypes)
			{
				if (Activator.CreateInstance(pluginType) is not IMBSPlugin plugin)
				{
					continue;
				}

				devices.Add(new LoadedPluginDevice(plugin, plugin.Manifest, Path.GetFullPath(dllPath)));
			}

			return devices;
		}
		catch (Exception ex) when (ex is BadImageFormatException or FileLoadException or ReflectionTypeLoadException or TypeLoadException or MissingMethodException)
		{
			errors.Add(new PluginLoadError(Path.GetFullPath(dllPath), PluginMountState.Faulted, ex.Message));
			return [];
		}
	}
}
