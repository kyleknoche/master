using System.Reflection;
using System.Runtime.Loader;

namespace Workbench.Core.Plugins;

/// <summary>
/// Loads Mouthbreather Studio++ plugin devices into a host rack.
/// </summary>
public sealed class MBSPluginLoader
{
	/// <summary>
	/// Loads all plugins from a folder.
	/// </summary>
	/// <param name="pluginFolder">Folder containing plugin DLLs.</param>
	/// <returns>Loaded plugins and any non-fatal scan errors.</returns>
	public MBSPluginLoadResult LoadFromFolder(string pluginFolder)
	{
		return MBSPluginLoadResult.FromRack(LoadRackFromFolder(pluginFolder));
	}

	/// <summary>
	/// Loads all plugin devices from a folder and mounts them into rack slots.
	/// </summary>
	/// <param name="pluginFolder">Folder containing plugin DLLs.</param>
	/// <returns>Mounted plugin rack and any non-fatal scan errors.</returns>
	public MBSPluginRack LoadRackFromFolder(string pluginFolder)
	{
		if (!Directory.Exists(pluginFolder))
		{
			return new MBSPluginRack(pluginFolder, [], [$"Plugin folder does not exist: {pluginFolder}"]);
		}

		var slots = new List<MBSPluginRackSlot>();
		var errors = new List<string>();

		foreach (var dllPath in Directory.EnumerateFiles(pluginFolder, "*.dll", SearchOption.AllDirectories).OrderBy(path => path))
		{
			MountAssemblyDevices(dllPath, slots, errors);
		}

		var orderedSlots = slots
			.OrderBy(slot => slot.Plugin?.Manifest.RackOrder ?? int.MaxValue)
			.ThenBy(slot => slot.Category)
			.ThenBy(slot => slot.DisplayName)
			.Select((slot, index) => slot with { SlotNumber = index + 1 })
			.ToList();

		return new MBSPluginRack(pluginFolder, orderedSlots, errors);
	}

	private static void MountAssemblyDevices(string dllPath, List<MBSPluginRackSlot> slots, List<string> errors)
	{
		try
		{
			var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(dllPath));
			var pluginTypes = assembly
				.GetTypes()
				.Where(type => typeof(IMBSPlugin).IsAssignableFrom(type) && type is { IsAbstract: false, IsInterface: false });

			foreach (var pluginType in pluginTypes)
			{
				if (Activator.CreateInstance(pluginType) is IMBSPlugin plugin)
				{
					slots.Add(CreateMountedSlot(dllPath, plugin));
				}
			}
		}
		catch (Exception ex) when (ex is BadImageFormatException or FileLoadException or ReflectionTypeLoadException or TypeLoadException or MissingMethodException)
		{
			errors.Add($"{Path.GetFileName(dllPath)}: {ex.Message}");
			slots.Add(CreateFaultedSlot(dllPath, ex.Message));
		}
	}

	private static MBSPluginRackSlot CreateMountedSlot(string dllPath, IMBSPlugin plugin)
	{
		return new MBSPluginRackSlot(
			0,
			plugin.Manifest.Id,
			plugin.Manifest.DisplayName,
			plugin.Manifest.Category,
			Path.GetFullPath(dllPath),
			plugin,
			null);
	}

	private static MBSPluginRackSlot CreateFaultedSlot(string dllPath, string error)
	{
		var deviceId = Path.GetFileNameWithoutExtension(dllPath);
		return new MBSPluginRackSlot(
			0,
			deviceId,
			deviceId,
			"Faulted",
			Path.GetFullPath(dllPath),
			null,
			error);
	}
}
