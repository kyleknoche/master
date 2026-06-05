namespace Workbench.Core.Coven;

/// <summary>
/// Defines the three COVEN object model generations.
/// </summary>
public enum CovenGeneration
{
	/// <summary>
	/// Base observable identity and state.
	/// </summary>
	First = 1,

	/// <summary>
	/// Host-facing tree object for modules, views, and panels.
	/// </summary>
	Second = 2,

	/// <summary>
	/// Project-owned object for concrete plugins, devices, and hosted modules.
	/// </summary>
	Third = 3,
}
