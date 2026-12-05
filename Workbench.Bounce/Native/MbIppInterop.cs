using System.Runtime.InteropServices;

namespace Workbench.Bounce.Native;

/// <summary>Status codes returned by the native MBIPP library, mirroring IppStatus style.</summary>
public enum MbIppStatus
{
	/// <summary>No error.</summary>
	NoErr = 0,

	/// <summary>A required pointer/array argument was null.</summary>
	NullPtrErr = -1,

	/// <summary>A length argument was zero, negative, or otherwise invalid for the operation.</summary>
	SizeErr = -2,

	/// <summary>An argument was out of its valid range (e.g. non-positive RMS for crest factor).</summary>
	BadArgErr = -3,
}

/// <summary>
/// One-pass waveform statistics as computed by <see cref="MbIpp.mbippsAnalyzeWaveform_16s"/>.
/// All fields are <see cref="float"/> so this struct has uniform 4-byte members and no
/// compiler-dependent padding to get wrong across the P/Invoke boundary - v0.1 mixed a
/// short with floats here, which was a real layout risk as well as a precision bug
/// (see AUDIT.md in Native/MbIpp).
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct MbIppWaveStats
{
	/// <summary>Peak amplitude, normalized to [0,1]. A true full-scale sample (-32768) reports exactly 1.0.</summary>
	public float Peak;

	/// <summary>Root-mean-square level, normalized to [0,1].</summary>
	public float Rms;

	/// <summary>Root-mean-square level in decibels, or negative infinity when Rms is zero.</summary>
	public float RmsDb;

	/// <summary>Fraction of samples classified as silent (0..1), using a strict less-than threshold.</summary>
	public float SilenceFraction;

	/// <summary>Fraction of samples that are a sign-change from the previous non-zero sample (0..1).</summary>
	public float ZeroCrossingRate;
}

/// <summary>
/// Raw P/Invoke bindings for the native MBIPP library (repo root: Native/MbIpp).
/// This is a thin, faithful boundary only - argument validation, chunking large files,
/// and the managed fallback all live in <see cref="AudioAnalysisBackend"/>, not here.
/// </summary>
public static class MbIpp
{
	private const string LibraryName = "mbipp";

	static MbIpp()
	{
		NativeLibrary.SetDllImportResolver(typeof(MbIpp).Assembly, ResolveMbIpp);
	}

	/// <summary>
	/// Explicit resolver so loading mbipp does not depend on it happening to already sit
	/// next to the running assembly (a "works on the dev's machine only" path). Tries, in
	/// order: the platform-default probe, the executable's own directory, and the repo-relative
	/// Native/MbIpp/dist folder (useful when running straight from bin/Debug during development
	/// without a publish/copy step having run yet).
	/// </summary>
	private static IntPtr ResolveMbIpp(string libraryName, System.Reflection.Assembly assembly, DllImportSearchPath? searchPath)
	{
		if (libraryName != LibraryName)
		{
			return IntPtr.Zero;
		}

		if (NativeLibrary.TryLoad(libraryName, assembly, searchPath, out var handle))
		{
			return handle;
		}

		var fileName = OperatingSystem.IsWindows() ? "mbipp.dll" : OperatingSystem.IsMacOS() ? "libmbipp.dylib" : "libmbipp.so";
		var baseDirectory = AppContext.BaseDirectory;

		var candidates = new[]
		{
			Path.Combine(baseDirectory, fileName),
			Path.Combine(baseDirectory, "..", "..", "..", "..", "Native", "MbIpp", "dist", fileName),
		};

		foreach (var candidate in candidates)
		{
			var fullPath = Path.GetFullPath(candidate);
			if (File.Exists(fullPath) && NativeLibrary.TryLoad(fullPath, out handle))
			{
				return handle;
			}
		}

		return IntPtr.Zero;
	}

	[DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
	private static extern IntPtr mbippGetLibVersion();

	/// <summary>Returns the native library's version/build string.</summary>
	public static string GetLibVersion() => Marshal.PtrToStringAnsi(mbippGetLibVersion()) ?? string.Empty;

	/// <summary>Peak amplitude, normalized to [0,1], over a 16-bit PCM buffer.</summary>
	[DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
	public static extern MbIppStatus mbippsMax_16s(short[] src, int len, out float pPeak);

	/// <summary>Root-mean-square level, normalized to [0,1] against full-scale 16-bit.</summary>
	[DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
	public static extern MbIppStatus mbippsRMS_16s(short[] src, int len, out float pRms);

	/// <summary>Fraction of samples (0..1) strictly below the given normalized amplitude threshold.</summary>
	[DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
	public static extern MbIppStatus mbippsSilenceFraction_16s(short[] src, int len, float threshold, out float pFraction);

	/// <summary>Sign-change rate (0..1) across consecutive non-zero samples.</summary>
	[DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
	public static extern MbIppStatus mbippsZeroCrossingRate_16s(short[] src, int len, out float pRate);

	/// <summary>Peak-to-RMS ratio. Both peak and rms are already normalized to [0,1]; rms must be greater than zero.</summary>
	[DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
	public static extern MbIppStatus mbippsCrestFactor_16s(float peak, float rms, out float pCrest);

	/// <summary>Computes peak/rms/rmsDb/silence/zero-crossing in a single native pass over the buffer.</summary>
	[DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
	public static extern MbIppStatus mbippsAnalyzeWaveform_16s(short[] src, int len, float silenceThreshold, out MbIppWaveStats stats);

	/// <summary>Shannon entropy (bits/byte, 0..8, log base 2) over a byte buffer's value histogram.</summary>
	[DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
	public static extern MbIppStatus mbippsEntropy_8u(byte[] src, int len, out double entropyBits);

	/// <summary>
	/// Forward FFT of len real samples (len must be a power of two). dstComplexInterleaved
	/// must be sized 2*len and receives interleaved (re,im) pairs.
	/// </summary>
	[DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
	public static extern MbIppStatus mbippsFFTFwd_R_32f(float[] src, int len, [Out] float[] dstComplexInterleaved);

	/// <summary>
	/// Magnitude of the first len/2+1 bins of a len-complex-bin interleaved spectrum
	/// (as produced by <see cref="mbippsFFTFwd_R_32f"/> with the same len). magnitudeOut
	/// must be sized len/2+1.
	/// </summary>
	[DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
	public static extern MbIppStatus mbippsMagnitude_32fc(float[] complexInterleaved, int len, [Out] float[] magnitudeOut);

	/// <summary>
	/// Spectral centroid in Hz from a magnitude spectrum with binCount bins (binCount = fftLen/2+1).
	/// This is what "brightness" is measured from now, instead of zero-crossing rate.
	/// </summary>
	[DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
	public static extern MbIppStatus mbippsSpectralCentroid_32f(float[] magnitude, int binCount, float sampleRate, out float centroidHz);
}
