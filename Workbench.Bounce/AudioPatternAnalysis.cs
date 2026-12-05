namespace Workbench.Bounce;

/// <summary>Stores measured waveform characteristics used to classify bounced audio.</summary>
/// <param name="Peak">Absolute peak amplitude, normalized to [0,1].</param>
/// <param name="Rms">Root-mean-square amplitude, normalized to [0,1].</param>
/// <param name="RmsDb">Root-mean-square level in decibels.</param>
/// <param name="SilencePercent">Percentage classified as silence.</param>
/// <param name="ZeroCrossingRate">Rate at which the waveform crosses zero.</param>
/// <param name="SpectralCentroidHz">
/// Magnitude-weighted average frequency (Hz) of a single representative window of the
/// waveform, computed via <see cref="Native.AudioAnalysisBackend.SpectralCentroidHz"/>.
/// This is a single-window measurement, not a whole-track framed/averaged analysis -
/// see Native/MbIpp/AUDIT.md for why that's a known, explicitly-flagged simplification.
/// </param>
/// <param name="LoudnessBand">Human-readable loudness classification.</param>
/// <param name="BrightnessBand">
/// Human-readable spectral brightness classification, derived from
/// <paramref name="SpectralCentroidHz"/>. Previously derived from
/// <paramref name="ZeroCrossingRate"/> instead; see Native/MbIpp/AUDIT.md.
/// </param>
/// <param name="DynamicsBand">Human-readable dynamics classification.</param>
/// <param name="ContentFingerprint">Stable descriptive fingerprint.</param>
public sealed record AudioPatternAnalysis(
	double Peak,
	double Rms,
	double RmsDb,
	double SilencePercent,
	double ZeroCrossingRate,
	double SpectralCentroidHz,
	string LoudnessBand,
	string BrightnessBand,
	string DynamicsBand,
	string ContentFingerprint);
