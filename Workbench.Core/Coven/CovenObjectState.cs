namespace Workbench.Core.Coven;

/// <summary>
/// Describes runtime state for a COVEN object.
/// </summary>
public enum CovenObjectState
{
	/// <summary>
	/// Object exists but has not been activated.
	/// </summary>
	Dormant,

	/// <summary>
	/// Object is ready for interaction.
	/// </summary>
	Ready,

	/// <summary>
	/// Object is actively doing work.
	/// </summary>
	Working,

	/// <summary>
	/// Object is disabled by the host or user.
	/// </summary>
	Bypassed,

	/// <summary>
	/// Object encountered a recoverable warning.
	/// </summary>
	Warning,

	/// <summary>
	/// Object failed to mount or run.
	/// </summary>
	Faulted,
}
