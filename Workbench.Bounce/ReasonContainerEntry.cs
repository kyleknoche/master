namespace Workbench.Bounce;

/// <summary>Describes one entry stored in a Reason file's X15 block container.</summary>
/// <param name="Id">Entry id from the container directory.</param>
/// <param name="ByteLength">Entry length in bytes.</param>
/// <param name="BlockCount">Number of container blocks the entry occupies.</param>
/// <param name="Contiguous">Whether those blocks are consecutive in the file.</param>
/// <param name="Kind">Detected content kind: song-document, audio, or unknown.</param>
/// <param name="Note">Human-readable interpretation note.</param>
public sealed record ReasonContainerEntry(
	uint Id,
	long ByteLength,
	int BlockCount,
	bool Contiguous,
	string Kind,
	string Note);
