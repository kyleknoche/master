namespace Workbench.Bounce;

/// <summary>Stores measured waveform characteristics used to classify bounced audio.</summary>
/// <param name="Peak">Absolute peak amplitude.</param>
/// <param name="Rms">Root-mean-square amplitude.</param>
/// <param name="RmsDb">Root-mean-square level in decibels.</param>
/// <param name="SilencePercent">Percentage classified as silence.</param>
/// <param name="ZeroCrossingRate">Rate at which the waveform crosses zero.</param>
/// <param name="LoudnessBand">Human-readable loudness classification.</param>
/// <param name="BrightnessBand">Human-readable spectral brightness classification.</param>
/// <param name="DynamicsBand">Human-readable dynamics classification.</param>
/// <param name="ContentFingerprint">Stable descriptive fingerprint.</param>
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
