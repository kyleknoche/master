namespace Workbench.Bounce;

public sealed record ReasonChunkRecord(
	long Offset,
	string Tag,
	long DeclaredSize,
	long EndOffset,
	string Note);
