namespace Workbench.Bounce;

/// <summary>Records text evidence found while interrogating a Reason project.</summary>
/// <param name="Source">Evidence source or region.</param>
/// <param name="Offset">Byte offset where the text was found.</param>
/// <param name="Text">Extracted text.</param>
public sealed record ReasonStringEvidence(
	string Source,
	long Offset,
	string Text);
