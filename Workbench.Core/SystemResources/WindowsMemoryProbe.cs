using System.Runtime.InteropServices;

namespace Workbench.Core.SystemResources;

/// <summary>
/// Captures Windows physical memory counters.
/// </summary>
public sealed class WindowsMemoryProbe : IResourceProbe
{
	/// <inheritdoc />
	public string Name => "Windows Memory";

	/// <inheritdoc />
	public ValueTask<ResourceProbeResult> CaptureAsync(CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var status = new MemoryStatusEx
		{
			Length = (uint)Marshal.SizeOf<MemoryStatusEx>(),
		};

		if (!GlobalMemoryStatusEx(ref status))
		{
			var error = Marshal.GetLastWin32Error();
			return ValueTask.FromResult(new ResourceProbeResult(Name, Warning: $"GlobalMemoryStatusEx failed with Win32 error {error}."));
		}

		var total = status.TotalPhys;
		var available = status.AvailPhys;
		var used = total > available ? total - available : 0;
		var usedPercent = total == 0 ? 0 : used / (double)total * 100;

		return ValueTask.FromResult(new ResourceProbeResult(
			Name,
			Memory: new MemorySnapshot(total, available, used, usedPercent)));
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

	[StructLayout(LayoutKind.Sequential)]
	private struct MemoryStatusEx
	{
		public uint Length;
		public uint MemoryLoad;
		public ulong TotalPhys;
		public ulong AvailPhys;
		public ulong TotalPageFile;
		public ulong AvailPageFile;
		public ulong TotalVirtual;
		public ulong AvailVirtual;
		public ulong AvailExtendedVirtual;
	}
}
