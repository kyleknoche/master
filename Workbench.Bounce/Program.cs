namespace Workbench.Bounce;

/// <summary>Command-line entry point for bounce and Reason evidence workflows.</summary>
public static class Program
{
	/// <summary>Runs scan, analysis, or Reason interrogation based on command-line arguments.</summary>
	/// <param name="args">Command-line arguments.</param>
	/// <returns>Zero for success, one for scan warnings or missing Reason input, or two for invalid usage.</returns>
	public static async Task<int> Main(string[] args)
	{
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
}
