namespace Workbench.Bounce;

/// <summary>Describes a region of a Reason project that could not be semantically decoded.</summary>
/// <param name="StartOffset">Region start offset.</param>
/// <param name="EndOffset">Exclusive end offset.</param>
/// <param name="Length">Region length in bytes.</param>
/// <param name="Entropy">Measured byte entropy.</param>
/// <param name="PrintableRatio">Ratio of printable bytes.</param>
/// <param name="Interpretation">Human-readable interpretation.</param>
/// <param name="EntryId">Container entry the offsets are relative to, or null when they are file offsets.</param>
public sealed record ReasonOpaqueRegion(
	long StartOffset,
	long EndOffset,
	long Length,
	double Entropy,
	double PrintableRatio,
	string Interpretation,
	uint? EntryId = null);
