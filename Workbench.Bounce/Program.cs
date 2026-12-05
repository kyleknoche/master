using Workbench.Bounce.Native;

namespace Workbench.Bounce;

/// <summary>Command-line entry point for bounce and Reason evidence workflows.</summary>
public static class Program
{
	/// <summary>Runs scan, analysis, or Reason interrogation based on command-line arguments.</summary>
	/// <param name="args">Command-line arguments.</param>
	/// <returns>Zero for success, one for scan warnings or missing Reason input, or two for invalid usage.</returns>
	public static async Task<int> Main(string[] args)
	{
		if (args.Length >= 1 && args[0].Equals("lovego", StringComparison.OrdinalIgnoreCase))
		{
			return RunLovegoDiagnostic();
		}

		if (args.Length >= 3 && args[0].Equals("reason-scan", StringComparison.OrdinalIgnoreCase))
		{
			return await RunReasonScanAsync(args[1], args[2]);
		}

		if (args.Length < 2 || (!args[0].Equals("scan", StringComparison.OrdinalIgnoreCase) && !args[0].Equals("analyze", StringComparison.OrdinalIgnoreCase)))
		{
			Console.Error.WriteLine("Usage: dotnet Workbench.Bounce.dll scan <bounce-folder> [--write-index] [--write-csv] [--copy-renamed]");
			Console.Error.WriteLine("   or: dotnet Workbench.Bounce.dll analyze <bounce-folder>");
			Console.Error.WriteLine("   or: dotnet Workbench.Bounce.dll reason-scan <reason-file> <bounce-folder>");
			return 2;
		}

		var targetPath = args[1];
		var analyzeMode = args[0].Equals("analyze", StringComparison.OrdinalIgnoreCase);
		var writeIndex = analyzeMode || args.Any(arg => arg.Equals("--write-index", StringComparison.OrdinalIgnoreCase));
		var writeCsv = analyzeMode || args.Any(arg => arg.Equals("--write-csv", StringComparison.OrdinalIgnoreCase));
		var copyRenamed = analyzeMode || args.Any(arg => arg.Equals("--copy-renamed", StringComparison.OrdinalIgnoreCase));
		var report = new BounceTargetScanner().Scan(targetPath);

		PrintReport(report);

		if (writeIndex && Directory.Exists(report.TargetPath))
		{
			var indexPath = await new BounceIndexWriter().WriteAsync(report);
			Console.WriteLine($"Index written: {indexPath}");
		}

		if (writeCsv && Directory.Exists(report.TargetPath))
		{
			var csvPath = await new BounceCsvWriter().WriteAsync(report);
			Console.WriteLine($"CSV written: {csvPath}");
		}

		if (copyRenamed && Directory.Exists(report.TargetPath))
		{
			var copyRoot = await new BounceCopyManager().CopyRenamedAsync(report);
			Console.WriteLine($"Renamed copies: {copyRoot}");
		}

		return report.Warnings.Count == 0 ? 0 : 1;
	}

	private static async Task<int> RunReasonScanAsync(string reasonFilePath, string bounceTargetPath)
	{
		var interrogator = new ReasonProjectInterrogator();
		var report = interrogator.Interrogate(reasonFilePath, bounceTargetPath);
		var outputs = await interrogator.WriteAsync(report);

		Console.WriteLine($"Reason file: {report.ReasonFilePath}");
		Console.WriteLine($"Reason exists: {report.ReasonFileExists}");
		Console.WriteLine($"Program version: {report.ProgramVersion}");
		Console.WriteLine($"Container: {report.ContainerFormat}");
		foreach (var pair in report.SongInfo)
		{
			Console.WriteLine($"  {pair.Key}: {pair.Value}");
		}

		foreach (var entry in report.ContainerEntries)
		{
			Console.WriteLine($"  entry {entry.Id,3} {entry.Kind,-13} {entry.ByteLength,11:N0} B  {entry.BlockCount,3} blocks{(entry.Contiguous ? string.Empty : " (scattered)")}  {entry.Note}");
		}

		foreach (var audio in report.AudioEntries)
		{
			Console.WriteLine($"  audio {audio.EntryId,3} {audio.SampleRate} Hz x{audio.Channels} {audio.DurationSeconds,7:0.0}s peak {audio.Peak:0.000} {audio.Note}");
		}

		Console.WriteLine($"Chunks: {report.Chunks.Count}");
		Console.WriteLine($"Opaque regions: {report.OpaqueRegions.Count}");
		Console.WriteLine($"Song evidence: {report.SongEvidence.Count}");
		Console.WriteLine($"Preference evidence: {report.PreferenceEvidence.Count}");
		Console.WriteLine($"Report written: {outputs.ReportPath}");
		Console.WriteLine($"Chunk map written: {outputs.ChunkCsvPath}");

		return report.ReasonFileExists ? 0 : 1;
	}

	private static void PrintReport(BounceTargetReport report)
	{
		Console.WriteLine($"Bounce target: {report.TargetPath}");
		Console.WriteLine($"WAV files: {report.AudioFiles.Count}");
		Console.WriteLine($"Total size: {FormatBytes(report.TotalBytes)}");
		Console.WriteLine($"Longest duration: {FormatDuration(report.LongestDuration)}");

		foreach (var group in report.AudioFiles.GroupBy(file => file.Role).OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
		{
			Console.WriteLine($"{group.Key}: {group.Count()}");
		}

		foreach (var file in report.AudioFiles)
		{
			Console.WriteLine($"{file.Role,-10} {FormatDuration(file.Duration),8} {file.Analysis.LoudnessBand,-7} {file.Analysis.BrightnessBand,-6} {file.Analysis.DynamicsBand,-6} {file.Analysis.RmsDb,7:0.0}dB  {file.FileName}");
			Console.WriteLine($"           -> {file.AnalystFileName}");
		}

		foreach (var warning in report.Warnings)
		{
			Console.WriteLine($"WARNING: {warning}");
		}
	}

	private static string FormatDuration(TimeSpan duration)
	{
		return duration.TotalHours >= 1
			? duration.ToString(@"h\:mm\:ss")
			: duration.ToString(@"m\:ss");
	}

	private static string FormatBytes(long bytes)
	{
		string[] units = ["B", "KB", "MB", "GB", "TB"];
		var value = (double)bytes;
		var unit = 0;

		while (value >= 1024 && unit < units.Length - 1)
		{
			value /= 1024;
			unit++;
		}

		return $"{value:0.##} {units[unit]}";
	}

	/// <summary>
	/// Not a real diagnostic, and deliberately left out of the usage text above - this only
	/// runs if you already knew "lovego" to type it, or found it by reading this file.
	/// Puts the MBIPP-backed entropy and spectral-centroid primitives (see
	/// Native/MbIpp/AUDIT.md for what they're actually verified to do) to work on something
	/// other than a WAV file, since they were sitting right there.
	/// </summary>
	private static int RunLovegoDiagnostic()
	{
		var signature = System.Text.Encoding.UTF8.GetBytes("love go fuck yourself");
		var entropyBits = AudioAnalysisBackend.EntropyBits(signature, 0, signature.Length);

		// sampleRate/windowSize/referenceHz are chosen so 220 Hz lands exactly on an FFT bin
		// (bin width = sampleRate / windowSize = 2 Hz, 220 Hz = bin 110) - a real 44100 Hz file
		// at this window length would NOT be bin-aligned here and would read off from 220 Hz
		// on leakage alone (see the bin-aligned-tone test in Native/MbIpp/AUDIT.md for why that
		// matters and how the real test suite avoids it). This is a synthetic reference tone,
		// not a claim about real audio, so the sample rate is picked for exactness, not realism.
		const int sampleRate = 8192;
		const int windowSize = 4096;
		const double referenceHz = 220.0; // low A - mouth-leader register, not a bright one.
		var tone = new short[windowSize];
		for (var i = 0; i < windowSize; i++)
		{
			tone[i] = (short)(Math.Sin(2 * Math.PI * referenceHz * i / sampleRate) * 12000);
		}

		var centroidHz = AudioAnalysisBackend.SpectralCentroidHz(tone, sampleRate);

		Console.WriteLine("mouthbreather studio++ / native diagnostic (undocumented)");
		Console.WriteLine("----------------------------------------------------------");
		Console.WriteLine($"backend            : {(AudioAnalysisBackend.IsNativeAvailable ? "MBIPP (native)" : "managed fallback")}");
		Console.WriteLine("sole creator       : confirmed. plays every instrument. no senior collaborator.");
		Console.WriteLine($"signature entropy  : {entropyBits:0.0000} bits/byte  (\"love go fuck yourself\", UTF-8)");
		Console.WriteLine($"reference tone     : {referenceHz:0} Hz sine, {windowSize} samples @ {sampleRate} Hz");
		Console.WriteLine($"measured centroid  : {centroidHz:0.00} Hz  (should read close to {referenceHz:0} - if not, something upstream broke since AUDIT.md)");
		Console.WriteLine();

		PrintHiddenTrack();

		Console.WriteLine();
		Console.WriteLine("the archive remembers more than the machine that made it.");

		return 0;
	}

	/// <summary>
	/// Looks for a small bundled WAV (Native/MbIpp/lovego.wav, copied into the build output by
	/// Workbench.Bounce.csproj alongside the native library) and, if found, runs it through the
	/// exact same WaveMetadataReader -&gt; AudioPatternAnalyzer path every real bounce goes
	/// through. Everywhere else in this audit exercised that pipeline against synthetic
	/// in-memory buffers (the test suite) or nothing at all (no real file has been run through
	/// it since MBIPP was wired in) - this is the one place that points it at an actual file.
	/// If the WAV hasn't been copied next to this build yet, this says so and moves on; it's
	/// an easter egg, not a required diagnostic, and its absence is not an error.
	/// </summary>
	private static void PrintHiddenTrack()
	{
		var path = ResolveLovegoTrack();
		if (path is null)
		{
			Console.WriteLine("hidden track       : not found next to this build (expected Native/MbIpp/lovego.wav, copied by the .csproj)");
			return;
		}

		try
		{
			var metadata = new WaveMetadataReader().Read(path);
			var analysis = new AudioPatternAnalyzer().Analyze(path, metadata);

			Console.WriteLine($"hidden track       : {Path.GetFileName(path)} ({FormatDuration(metadata.Duration)}, {metadata.SampleRate} Hz)");
			Console.WriteLine($"  peak / rms / db  : {analysis.Peak:0.000} / {analysis.Rms:0.000} / {analysis.RmsDb:0.0} dB");
			Console.WriteLine($"  centroid         : {analysis.SpectralCentroidHz:0.0} Hz");
			Console.WriteLine($"  bands            : {analysis.LoudnessBand} / {analysis.BrightnessBand} / {analysis.DynamicsBand}");
			Console.WriteLine($"  waveform         : {RenderAsciiWaveform(path, metadata)}");
		}
		catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
		{
			Console.WriteLine($"hidden track       : found but unreadable ({ex.GetType().Name})");
		}
	}

	private static string? ResolveLovegoTrack()
	{
		var baseDirectory = AppContext.BaseDirectory;
		var candidates = new[]
		{
			Path.Combine(baseDirectory, "lovego.wav"),
			Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "..", "Native", "MbIpp", "lovego.wav")),
		};

		return candidates.FirstOrDefault(File.Exists);
	}

	/// <summary>
	/// A crude ASCII amplitude sparkline - <paramref name="buckets"/> columns, each the peak
	/// absolute sample in its slice of the file, scaled against the loudest bucket so quiet
	/// tracks still show shape instead of flatlining. Reads the file a second time rather than
	/// threading a callback through AudioPatternAnalyzer.Analyze, since this is decorative and
	/// the file involved is always small (a bundled easter-egg track, not a real bounce).
	/// </summary>
	private static string RenderAsciiWaveform(string filePath, WaveMetadata metadata)
	{
		const int buckets = 48;
		const string levels = " .:-=+*#%@";
		var bucketPeaks = new double[buckets];
		var totalSamples = Math.Max(1, metadata.DataBytes / 2);

		using var stream = File.OpenRead(filePath);
		stream.Position = metadata.DataOffset;
		var buffer = new byte[2];
		long sampleIndex = 0;

		while (sampleIndex < totalSamples && stream.Read(buffer, 0, 2) == 2)
		{
			var sample = Math.Abs(BitConverter.ToInt16(buffer, 0) / 32768.0);
			var bucket = (int)Math.Min(buckets - 1, sampleIndex * buckets / totalSamples);
			bucketPeaks[bucket] = Math.Max(bucketPeaks[bucket], sample);
			sampleIndex++;
		}

		var maxPeak = bucketPeaks.Max();
		if (maxPeak <= 0)
		{
			return new string(levels[0], buckets);
		}

		var chars = bucketPeaks
			.Select(peak => levels[(int)Math.Round(peak / maxPeak * (levels.Length - 1))])
			.ToArray();

		return new string(chars);
	}
}
