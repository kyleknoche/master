namespace Workbench.Core;

/// <summary>
/// Represents a module that can be hosted inside the workbench shell.
/// </summary>
public interface IWorkbenchModule
{
	/// <summary>
	/// Gets static information that identifies this module.
	/// </summary>
	WorkbenchModuleInfo ModuleInfo { get; }

	/// <summary>
	/// Builds placeholder content for the host shell.
	/// </summary>
	/// <returns>A short content string for the module surface.</returns>
	string BuildPlaceholderContent();
}

/// <summary>
/// Describes basic module identity and purpose.
/// </summary>
public sealed class WorkbenchModuleInfo
{
	/// <summary>
	/// Initializes a new instance of the <see cref="WorkbenchModuleInfo"/> class.
	/// </summary>
	/// <param name="id">Stable module identifier.</param>
	/// <param name="displayName">Display name shown in the UI.</param>
	/// <param name="description">Short module description.</param>
	public WorkbenchModuleInfo(string id, string displayName, string description)
	{
		Id = id;
		DisplayName = displayName;
		Description = description;
	}

	/// <summary>
	/// Gets the stable module identifier.
	/// </summary>
	public string Id { get; }

	/// <summary>
	/// Gets the display name shown in host surfaces.
	/// </summary>
	public string DisplayName { get; }

	/// <summary>
	/// Gets a short description for the module.
	/// </summary>
	public string Description { get; }
}

/// <summary>
/// Represents one event entry in the workbench console log.
/// </summary>
public sealed class WorkbenchEventLogEntry
{
	/// <summary>
	/// Initializes a new instance of the <see cref="WorkbenchEventLogEntry"/> class.
	/// </summary>
	/// <param name="timestampUtc">UTC timestamp of the event.</param>
	/// <param name="level">Human readable event level.</param>
	/// <param name="message">Event message.</param>
	public WorkbenchEventLogEntry(DateTime timestampUtc, string level, string message)
	{
		TimestampUtc = timestampUtc;
		Level = level;
		Message = message;
	}

	/// <summary>
	/// Gets the UTC timestamp when the event was emitted.
	/// </summary>
	public DateTime TimestampUtc { get; }

	/// <summary>
	/// Gets the log level associated with the entry.
	/// </summary>
	public string Level { get; }

	/// <summary>
	/// Gets the event message text.
	/// </summary>
	public string Message { get; }

	/// <summary>
	/// Creates an informational event log entry.
	/// </summary>
	/// <param name="message">Message text.</param>
	/// <returns>A new informational log entry.</returns>
	public static WorkbenchEventLogEntry Info(string message)
	{
		return new WorkbenchEventLogEntry(DateTime.UtcNow, "Info", message);
	}

	/// <summary>
	/// Creates a warning event log entry.
	/// </summary>
	/// <param name="message">Message text.</param>
	/// <returns>A new warning log entry.</returns>
	public static WorkbenchEventLogEntry Warning(string message)
	{
		return new WorkbenchEventLogEntry(DateTime.UtcNow, "Warn", message);
	}

	/// <summary>
	/// Creates an error event log entry.
	/// </summary>
	/// <param name="message">Message text.</param>
	/// <returns>A new error log entry.</returns>
	public static WorkbenchEventLogEntry Error(string message)
	{
		return new WorkbenchEventLogEntry(DateTime.UtcNow, "Error", message);
	}
}

/// <summary>
/// Represents the selected route details for module hosting.
/// </summary>
public sealed class WorkbenchRouteSelection
{
	/// <summary>
	/// Initializes a new instance of the <see cref="WorkbenchRouteSelection"/> class.
	/// </summary>
	/// <param name="navigationItemId">Navigation item identifier.</param>
	/// <param name="targetKey">Host target key for module loading.</param>
	/// <param name="targetKind">Host target kind for route resolution.</param>
	public WorkbenchRouteSelection(string navigationItemId, string targetKey, string targetKind)
	{
		NavigationItemId = navigationItemId;
		TargetKey = targetKey;
		TargetKind = targetKind;
	}

	/// <summary>
	/// Gets the navigation item id that produced this route selection.
	/// </summary>
	public string NavigationItemId { get; }

	/// <summary>
	/// Gets the host target key.
	/// </summary>
	public string TargetKey { get; }

	/// <summary>
	/// Gets the host target kind.
	/// </summary>
	public string TargetKind { get; }
}
