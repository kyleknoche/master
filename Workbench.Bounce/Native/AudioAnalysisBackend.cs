namespace Workbench.Bounce.Native;

/// <summary>One-pass waveform statistics, backend-agnostic (native MBIPP or managed fallback).</summary>
/// <param name="Peak">Peak amplitude, normalized to [0,1].</param>
/// <param name="Rms">Root-mean-square level, normalized to [0,1].</param>
/// <param name="RmsDb">Root-mean-square level in decibels, or negative infinity when Rms is zero.</param>
/// <param name="SilenceFraction">Fraction of samples classified as silent (0..1).</param>
/// <param name="ZeroCrossingRate">Fraction of samples that are a sign-change from the previous non-zero sample (0..1).</param>
public sealed record WaveStatsResult(
	double Peak,
	double Rms,
	double RmsDb,
	double SilenceFraction,
	double ZeroCrossingRate);

/// <summary>
/// The backend seam between native MBIPP and a managed fallback. Callers (AudioPatternAnalyzer,
/// ReasonProjectInterrogator) go through this class and never need to know or care whether MBIPP,
/// the managed fallback, or - eventually - real Intel IPP behind MBIPP actually did the work.
/// Native availability is probed once and cached; any native failure at call time (the library
/// loaded but a specific call misbehaved) also falls back rather than throwing, since a working
/// managed path already exists and correctness here matters more than always preferring native.
/// </summary>
public static class AudioAnalysisBackend
{
	private static readonly bool NativeAvailable = ProbeNativeAvailability();

	/// <summary>True if the native MBIPP library loaded and responded on this process. Exposed for diagnostics/logging.</summary>
	public static bool IsNativeAvailable => NativeAvailable;

	private static bool ProbeNativeAvailability()
	{
		try
		{
			// Calling into the native library is what actually forces the DllImportResolver
			// and the OS loader to run; a bad build (missing exports, wrong architecture,
			// missing file) throws here, not at static-constructor time.
			var version = MbIpp.GetLibVersion();
			return !string.IsNullOrEmpty(version);
		}
		catch (DllNotFoundException)
		{
			return false;
		}
		catch (EntryPointNotFoundException)
		{
			return false;
		}
		catch (BadImageFormatException)
		{
			// Architecture mismatch (e.g. a Win32 mbipp.dll under a 64-bit process) - not a
			// "library missing" case, but still something the managed fallback should absorb
			// rather than crashing the whole scan.
			return false;
		}
	}

	/// <summary>
	/// Computes peak/rms/rmsDb/silence/zero-crossing over a full array of 16-bit samples,
	/// via native MBIPP if available, otherwise a managed implementation with identical
	/// semantics (same 0.001-style strict-less-than silence threshold, same sign-tracking
	/// zero-crossing definition as the original AudioPatternAnalyzer streaming loop).
	/// </summary>
	public static WaveStatsResult AnalyzeWaveform(short[] samples, float silenceThreshold)
	{
		if (samples.Length == 0)
		{
			// Matches the pre-refactor AudioPatternAnalyzer behavior for sampleCount == 0:
			// zeros and negative-infinity dB, not an error, since an empty/zero-data WAV is a
			// legitimate (if useless) input this tool already had to tolerate.
			return new WaveStatsResult(0, 0, double.NegativeInfinity, 0, 0);
		}

		if (NativeAvailable)
		{
			try
			{
				var status = MbIpp.mbippsAnalyzeWaveform_16s(samples, samples.Length, silenceThreshold, out var stats);
				if (status == MbIppStatus.NoErr)
				{
					return new WaveStatsResult(stats.Peak, stats.Rms, stats.RmsDb, stats.SilenceFraction, stats.ZeroCrossingRate);
				}
			}
			catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or AccessViolationException)
			{
				// Fall through to managed path below.
			}
		}

		return AnalyzeWaveformManaged(samples, silenceThreshold);
	}

	/// <summary>
	/// Managed reference implementation, kept deliberately independent of the native code path
	/// (not just "call native twice") so it remains a real fallback and a real parity check.
	/// This is the same algorithm AudioPatternAnalyzer used before MBIPP existed.
	/// </summary>
	private static WaveStatsResult AnalyzeWaveformManaged(short[] samples, float silenceThreshold)
	{
		double peak = 0;
		double squareSum = 0;
		long silentCount = 0;
		long zeroCrossings = 0;
		var previousSign = 0;

		foreach (var sample in samples)
		{
			var normalized = sample / 32768.0;
			var absolute = Math.Abs(normalized);
			var sign = sample > 0 ? 1 : sample < 0 ? -1 : 0;

			if (absolute > peak)
			{
				peak = absolute;
			}

			if (absolute < silenceThreshold)
			{
				silentCount++;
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
		}

		var rms = Math.Sqrt(squareSum / samples.Length);
		var rmsDb = rms <= 0 ? double.NegativeInfinity : 20 * Math.Log10(rms);
		var silencePercent = silentCount / (double)samples.Length;
		var zeroCrossingRate = zeroCrossings / (double)samples.Length;

		return new WaveStatsResult(peak, rms, rmsDb, silencePercent, zeroCrossingRate);
	}

	/// <summary>
	/// Spectral centroid (Hz) of a representative window of the given samples, via native FFT
	/// if available, otherwise a managed radix-2 FFT with the same algorithm. windowSize is
	/// clamped down to the largest power of two that fits the available samples (minimum 64);
	/// the window is taken from the middle of the buffer as a simple representative slice -
	/// this is a single-window measurement, not a whole-track framed/averaged spectral
	/// analysis. See AUDIT.md for why that's a known, explicitly-flagged simplification.
	/// </summary>
	public static double SpectralCentroidHz(short[] samples, int sampleRate, int windowSize = 65536)
	{
		var n = LargestPowerOfTwoAtMost(Math.Min(windowSize, samples.Length));
		if (n < 64 || sampleRate <= 0)
		{
			return 0.0;
		}

		var start = (samples.Length - n) / 2;
		var window = new float[n];
		for (var i = 0; i < n; i++)
		{
			window[i] = samples[start + i] / 32768.0f;
		}

		if (NativeAvailable)
		{
			try
			{
				var complex = new float[n * 2];
				var status = MbIpp.mbippsFFTFwd_R_32f(window, n, complex);
				if (status == MbIppStatus.NoErr)
				{
					var magnitude = new float[n / 2 + 1];
					status = MbIpp.mbippsMagnitude_32fc(complex, n, magnitude);
					if (status == MbIppStatus.NoErr)
					{
						status = MbIpp.mbippsSpectralCentroid_32f(magnitude, magnitude.Length, sampleRate, out var centroid);
						if (status == MbIppStatus.NoErr)
						{
							return centroid;
						}
					}
				}
			}
			catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or AccessViolationException)
			{
				// Fall through to managed path below.
			}
		}

		return SpectralCentroidManaged(window, sampleRate);
	}

	private static double SpectralCentroidManaged(float[] window, int sampleRate)
	{
		var n = window.Length;
		var re = new double[n];
		var im = new double[n];
		Array.Copy(window, re, n);

		FftInPlaceManaged(re, im);

		var bins = n / 2 + 1;
		double weightedSum = 0;
		double magSum = 0;
		for (var i = 0; i < bins; i++)
		{
			var magnitude = Math.Sqrt(re[i] * re[i] + im[i] * im[i]);
			var freq = (double)i * sampleRate / n;
			weightedSum += freq * magnitude;
			magSum += magnitude;
		}

		return magSum > 0 ? weightedSum / magSum : 0.0;
	}

	/// <summary>Managed radix-2 Cooley-Tukey FFT, same algorithm as mbipp_fft.c's fftInPlace, for use when the native library is unavailable.</summary>
	private static void FftInPlaceManaged(double[] re, double[] im)
	{
		var n = re.Length;

		for (int i = 1, j = 0; i < n; i++)
		{
			var bit = n >> 1;
			for (; (j & bit) != 0; bit >>= 1)
			{
				j ^= bit;
			}

			j ^= bit;
			if (i < j)
			{
				(re[i], re[j]) = (re[j], re[i]);
				(im[i], im[j]) = (im[j], im[i]);
			}
		}

		for (var len = 2; len <= n; len <<= 1)
		{
			var angle = -2.0 * Math.PI / len;
			var wRe = Math.Cos(angle);
			var wIm = Math.Sin(angle);
			var half = len / 2;

			for (var i = 0; i < n; i += len)
			{
				double curRe = 1.0;
				double curIm = 0.0;

				for (var k = 0; k < half; k++)
				{
					var uRe = re[i + k];
					var uIm = im[i + k];
					var vRe = re[i + k + half] * curRe - im[i + k + half] * curIm;
					var vIm = re[i + k + half] * curIm + im[i + k + half] * curRe;

					re[i + k] = uRe + vRe;
					im[i + k] = uIm + vIm;
					re[i + k + half] = uRe - vRe;
					im[i + k + half] = uIm - vIm;

					var nextRe = curRe * wRe - curIm * wIm;
					var nextIm = curRe * wIm + curIm * wRe;
					curRe = nextRe;
					curIm = nextIm;
				}
			}
		}
	}

	private static int LargestPowerOfTwoAtMost(int value)
	{
		if (value < 1)
		{
			return 0;
		}

		var power = 1;
		while (power * 2 <= value)
		{
			power *= 2;
		}

		return power;
	}

	/// <summary>
	/// Shannon entropy (bits/byte, 0..8) over a byte buffer's value histogram, via native MBIPP
	/// if available, otherwise the same histogram/log2 computation ReasonProjectInterrogator
	/// used before MBIPP existed.
	/// </summary>
	public static double EntropyBits(byte[] buffer, int offset, int count)
	{
		if (count <= 0)
		{
			return 0.0;
		}

		if (NativeAvailable)
		{
			try
			{
				byte[] segment;
				if (offset == 0 && count == buffer.Length)
				{
					segment = buffer;
				}
				else
				{
					segment = new byte[count];
					Array.Copy(buffer, offset, segment, 0, count);
				}

				var status = MbIpp.mbippsEntropy_8u(segment, count, out var entropy);
				if (status == MbIppStatus.NoErr)
				{
					return entropy;
				}
			}
			catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or AccessViolationException)
			{
				// Fall through to managed path below.
			}
		}

		var counts = new int[256];
		for (var i = 0; i < count; i++)
		{
			counts[buffer[offset + i]]++;
		}

		var entropyBits = 0.0;
		foreach (var histCount in counts)
		{
			if (histCount == 0)
			{
				continue;
			}

			var probability = histCount / (double)count;
			entropyBits -= probability * Math.Log2(probability);
		}

		return entropyBits;
	}
}
