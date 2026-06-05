namespace Workbench.Core.SystemResources;

/// <summary>
/// Captures a point-in-time resource snapshot for the local computer.
/// </summary>
public interface IResourceInvestigator
{
	/// <summary>
	/// Captures the current local resource state.
	/// </summary>
	/// <param name="cancellationToken">Token used to cancel the capture.</param>
	/// <returns>A point-in-time resource snapshot.</returns>
	ValueTask<ResourceSnapshot> CaptureAsync(CancellationToken cancellationToken = default);
}
