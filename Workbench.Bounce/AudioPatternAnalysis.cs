namespace Workbench.Bounce;

public sealed record AudioPatternAnalysis(
	double Peak,
	double Rms,
	double RmsDb,
	double SilencePercent,
	double ZeroCrossingRate,
	string LoudnessBand,
	string BrightnessBand,
	string DynamicsBand,
	string ContentFingerprint);
