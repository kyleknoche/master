namespace Workbench.Plugins;

/// <summary>Validates loaded devices, handles duplicate IDs, and assigns rack slots.</summary>
public sealed class PluginRackMounter
{
	private readonly PluginDependencyResolver dependencyResolver = new();

	/// <summary>Mounts devices into deterministic slot order while preserving load errors.</summary>
	/// <param name="sourceFolder">Folder or source label.</param>
	/// <param name="devices">Loaded devices.</param>
	/// <param name="loadErrors">Errors already found during loading.</param>
	/// <returns>Ordered mount report.</returns>
	public PluginLoadReport Mount(string sourceFolder, IReadOnlyList<LoadedPluginDevice> devices, IReadOnlyList<PluginLoadError> loadErrors)
	{
		var errors = loadErrors.ToList();
		var slots = new List<MountedPluginSlot>();
		var groupedById = devices.GroupBy(device => device.Manifest.Id, StringComparer.OrdinalIgnoreCase).ToList();

		foreach (var group in groupedById)
		{
			if (group.Count() > 1)
			{
				foreach (var duplicate in group)
				{
					var message = $"Duplicate plugin id '{duplicate.Manifest.Id}'.";
					errors.Add(new PluginLoadError(duplicate.SourceAssemblyPath, PluginMountState.DuplicateId, message));
					slots.Add(CreateSlot(0, duplicate, PluginMountState.DuplicateId, message));
				}

				continue;
			}

			var device = group.Single();
			var state = dependencyResolver.Validate(device, out var validationError);
			if (validationError is not null)
			{
				errors.Add(new PluginLoadError(device.SourceAssemblyPath, state, validationError));
			}

			slots.Add(CreateSlot(0, device, state, validationError));
		}

		var orderedSlots = slots
			.OrderBy(slot => slot.State == PluginMountState.Mounted ? 0 : 1)
			.ThenBy(slot => slot.Plugin?.Manifest.RackOrder ?? int.MaxValue)
			.ThenBy(slot => slot.DisplayName, StringComparer.OrdinalIgnoreCase)
			.Select((slot, index) => slot with { SlotNumber = index + 1 })
			.ToList();

		return new PluginLoadReport(sourceFolder, orderedSlots, errors);
	}

	private static MountedPluginSlot CreateSlot(int slotNumber, LoadedPluginDevice device, PluginMountState state, string? errorMessage)
	{
		return new MountedPluginSlot(
			slotNumber,
			device.Manifest.Id,
			device.Manifest.DisplayName,
			device.Manifest.Category,
			device.Manifest.RouteKey,
			device.Manifest.RouteKind,
			device.SourceAssemblyPath,
			state,
			state == PluginMountState.Mounted ? device.Plugin : null,
			errorMessage);
	}
}
