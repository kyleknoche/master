namespace Workbench.Bounce;

/// <summary>Records one tagged chunk discovered in a Reason project file.</summary>
/// <param name="Offset">Chunk start offset in bytes.</param>
/// <param name="Tag">Chunk tag.</param>
/// <param name="DeclaredSize">Size declared by the chunk.</param>
/// <param name="EndOffset">Calculated exclusive end offset.</param>
/// <param name="Note">Human-readable interpretation note.</param>
public sealed record ReasonChunkRecord(
	long Offset,
	string Tag,
	long DeclaredSize,
	long EndOffset,
	string Note);
