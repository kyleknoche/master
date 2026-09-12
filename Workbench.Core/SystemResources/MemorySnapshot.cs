namespace Workbench.Core.SystemResources;

/// <summary>Represents physical memory usage at one point in time.</summary>
/// <param name="TotalBytes">Total physical memory in bytes.</param>
/// <param name="AvailableBytes">Available physical memory in bytes.</param>
/// <param name="UsedBytes">Used physical memory in bytes.</param>
/// <param name="UsedPercent">Used memory as a percentage.</param>
public sealed record MemorySnapshot(
	ulong TotalBytes,
	ulong AvailableBytes,
	ulong UsedBytes,
	double UsedPercent)
{
	/// <summary>
	/// Gets an empty memory snapshot for unavailable data.
	/// </summary>
	public static MemorySnapshot Empty { get; } = new(0, 0, 0, 0);
}
