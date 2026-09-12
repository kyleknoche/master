using System.Security.Cryptography;

namespace Workbench.Bounce;

/// <summary>Analyzes 16-bit PCM waveform samples and classifies their audible characteristics.</summary>
public sealed class AudioPatternAnalyzer
{
	/// <summary>Reads sample data and calculates amplitude, silence, crossing, and fingerprint values.</summary>
	/// <param name="filePath">WAV file path.</param>
	/// <param name="metadata">Previously read WAV metadata.</param>
	/// <returns>Measured analysis, or an unsupported result for non-PCM/non-16-bit input.</returns>
	public AudioPatternAnalysis Analyze(string filePath, WaveMetadata metadata)
	{
		if (metadata.FormatTag != 1 || metadata.BitsPerSample != 16)
		{
			return new AudioPatternAnalysis(0, 0, double.NegativeInfinity, 0, 0, "Unsupported", "Unknown", "Unknown", "unsupported");
		}

		const int bufferSize = 1024 * 1024;
		var buffer = new byte[bufferSize];
		var bytesRemaining = metadata.DataBytes;
		long sampleCount = 0;
		long silentSampleCount = 0;
		long zeroCrossings = 0;
		long previousSign = 0;
		double peak = 0;
		double squareSum = 0;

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
				var sample = BitConverter.ToInt16(buffer, index);
				var normalized = sample / 32768.0;
				var absolute = Math.Abs(normalized);
				var sign = sample > 0 ? 1 : sample < 0 ? -1 : 0;

				if (absolute > peak)
				{
					peak = absolute;
				}

				if (absolute < 0.001)
				{
					silentSampleCount++;
				}

				if (previousSign != 0 && sign != 0 && sign != previousSign)
				{
					zeroCrossings++;
				}

				if (sign != 0)
				{
					previousSign = sign;
				}

				squareSum += normalized * normalized;
				sampleCount++;
			}
		}

		fingerprint.TransformFinalBlock([], 0, 0);

		var rms = sampleCount == 0 ? 0 : Math.Sqrt(squareSum / sampleCount);
		var rmsDb = rms <= 0 ? double.NegativeInfinity : 20 * Math.Log10(rms);
		var silencePercent = sampleCount == 0 ? 0 : silentSampleCount * 100.0 / sampleCount;
		var zeroCrossingRate = sampleCount == 0 ? 0 : zeroCrossings / (double)sampleCount;
		var hash = Convert.ToHexString(fingerprint.Hash ?? []).ToLowerInvariant()[..12];

		return new AudioPatternAnalysis(
			peak,
			rms,
			rmsDb,
			silencePercent,
			zeroCrossingRate,
			ClassifyLoudness(rmsDb),
			ClassifyBrightness(zeroCrossingRate),
			ClassifyDynamics(peak, rms),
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

	private static string ClassifyBrightness(double zeroCrossingRate)
	{
		if (zeroCrossingRate >= 0.18)
		{
			return "Bright";
		}

		if (zeroCrossingRate >= 0.08)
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
