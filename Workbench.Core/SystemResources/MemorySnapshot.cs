namespace Workbench.Core.SystemResources;

/// <summary>
/// Represents physical memory usage at one point in time.
/// </summary>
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
