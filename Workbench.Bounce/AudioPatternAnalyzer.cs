using System.Security.Cryptography;
using Workbench.Bounce.Native;

namespace Workbench.Bounce;

/// <summary>Analyzes 16-bit PCM waveform samples and classifies their audible characteristics.</summary>
public sealed class AudioPatternAnalyzer
{
	/// <summary>Reads sample data and calculates amplitude, silence, crossing, spectral, and fingerprint values.</summary>
	/// <param name="filePath">WAV file path.</param>
	/// <param name="metadata">Previously read WAV metadata.</param>
	/// <returns>Measured analysis, or an unsupported result for non-PCM/non-16-bit input.</returns>
	public AudioPatternAnalysis Analyze(string filePath, WaveMetadata metadata)
	{
		if (metadata.FormatTag != 1 || metadata.BitsPerSample != 16)
		{
			return new AudioPatternAnalysis(0, 0, double.NegativeInfinity, 0, 0, 0, "Unsupported", "Unknown", "Unknown", "unsupported");
		}

		const int bufferSize = 1024 * 1024;
		var buffer = new byte[bufferSize];
		var bytesRemaining = metadata.DataBytes;

		// Pre-sized from the declared data length so this single streaming pass can both hash the
		// raw bytes (as before, unchanged) and fill an array for AudioAnalysisBackend, instead of
		// re-reading the file a second time for the seam. Assumes a practical, int-addressable
		// sample count - the same ceiling this reader already had (it addresses buffer bytes with
		// int indices throughout); a file with more than ~2^31 samples would overflow here.
		var samples = new short[metadata.DataBytes / 2];
		long sampleCount = 0;

		using var fingerprint = SHA256.Create();
		using var stream = File.OpenRead(filePath);
		stream.Position = metadata.DataOffset;

		while (bytesRemaining > 0)
		{
			var bytesToRead = (int)Math.Min(buffer.Length, bytesRemaining);
			var bytesRead = stream.Read(buffer, 0, bytesToRead);
			if (bytesRead == 0)
			{
				break;
			}

			fingerprint.TransformBlock(buffer, 0, bytesRead, null, 0);
			bytesRemaining -= bytesRead;

			var usableBytes = bytesRead - (bytesRead % 2);
			for (var index = 0; index < usableBytes; index += 2)
			{
				samples[sampleCount] = BitConverter.ToInt16(buffer, index);
				sampleCount++;
			}
		}

		fingerprint.TransformFinalBlock([], 0, 0);
		var hash = Convert.ToHexString(fingerprint.Hash ?? []).ToLowerInvariant()[..12];

		// A short read (or a trailing odd byte on the final chunk, trimmed above like the
		// pre-refactor code did) can leave sampleCount below the array's pre-sized capacity.
		if (sampleCount != samples.Length)
		{
			Array.Resize(ref samples, (int)sampleCount);
		}

		// AudioAnalysisBackend.AnalyzeWaveform uses the exact same strict-less-than 0.001
		// silence threshold and sign-tracking zero-crossing definition this method used to
		// compute inline; see that class and Native/MbIpp/AUDIT.md for the parity argument.
		var stats = AudioAnalysisBackend.AnalyzeWaveform(samples, 0.001f);
		var centroidHz = AudioAnalysisBackend.SpectralCentroidHz(samples, metadata.SampleRate);

		// stats.SilenceFraction is 0..1 (matching the native ABI's units); this method's public
		// contract is a 0..100 percentage, so convert here rather than changing that contract.
		var silencePercent = stats.SilenceFraction * 100.0;

		return new AudioPatternAnalysis(
			stats.Peak,
			stats.Rms,
			stats.RmsDb,
			silencePercent,
			stats.ZeroCrossingRate,
			centroidHz,
			ClassifyLoudness(stats.RmsDb),
			ClassifyBrightness(centroidHz),
			ClassifyDynamics(stats.Peak, stats.Rms),
			hash);
	}

	private static string ClassifyLoudness(double rmsDb)
	{
		if (double.IsNegativeInfinity(rmsDb))
		{
			return "Silent";
		}

		if (rmsDb >= -12)
		{
			return "Hot";
		}

		if (rmsDb >= -20)
		{
			return "Solid";
		}

		if (rmsDb >= -30)
		{
			return "Low";
		}

		return "VeryLow";
	}

	/// <summary>
	/// Classifies spectral brightness from the spectral centroid (Hz) of a representative window,
	/// replacing the previous zero-crossing-rate proxy with a real frequency-domain measurement
	/// (task requirement: see Native/MbIpp/AUDIT.md). The 1500 Hz / 4000 Hz band edges below are
	/// placeholder heuristics only - nobody has calibrated them against a labeled corpus of
	/// Kyle's own bounces yet. Treat "Bright"/"Mid"/"Dark" as provisional labels until that
	/// validation happens, the same way the old zero-crossing bands were never validated either.
	/// </summary>
	private static string ClassifyBrightness(double centroidHz)
	{
		if (centroidHz >= 4000)
		{
			return "Bright";
		}

		if (centroidHz >= 1500)
		{
			return "Mid";
		}

		return "Dark";
	}

	private static string ClassifyDynamics(double peak, double rms)
	{
		if (rms <= 0)
		{
			return "Silent";
		}

		var crest = peak / rms;
		if (crest >= 6)
		{
			return "Spiky";
		}

		if (crest >= 3)
		{
			return "Open";
		}

		return "Dense";
	}
}
