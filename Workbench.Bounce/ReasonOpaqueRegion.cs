namespace Workbench.Bounce;

public sealed record ReasonOpaqueRegion(
	long StartOffset,
	long EndOffset,
	long Length,
	double Entropy,
	double PrintableRatio,
	string Interpretation);
