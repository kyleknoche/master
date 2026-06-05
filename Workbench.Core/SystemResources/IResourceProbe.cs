namespace Workbench.Core.SystemResources;

/// <summary>
/// Captures one resource area such as memory, CPU, disk, or process usage.
/// </summary>
public interface IResourceProbe
{
	/// <summary>
	/// Gets the display name for the probe.
	/// </summary>
	string Name { get; }

	/// <summary>
	/// Captures this probe's current state.
	/// </summary>
	/// <param name="cancellationToken">Token used to cancel the capture.</param>
	/// <returns>Probe capture result.</returns>
	ValueTask<ResourceProbeResult> CaptureAsync(CancellationToken cancellationToken = default);
}
