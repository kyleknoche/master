namespace Workbench.Bounce;

public sealed record ReasonStringEvidence(
	string Source,
	long Offset,
	string Text);
