namespace Workbench.Bounce;

/// <summary>Scans a folder tree for WAV files and produces measured bounce metadata.</summary>
public sealed class BounceTargetScanner
{
	private readonly WaveMetadataReader waveReader = new();
	private readonly AudioPatternAnalyzer patternAnalyzer = new();

	/// <summary>Scans the target folder recursively, skipping generated analyst output.</summary>
	/// <param name="targetPath">Folder to scan.</param>
	/// <returns>Discovered files and non-fatal warnings.</returns>
	public BounceTargetReport Scan(string targetPath)
	{
		var fullTargetPath = Path.GetFullPath(targetPath);
		var warnings = new List<string>();
		var files = new List<BounceAudioFile>();

		if (!Directory.Exists(fullTargetPath))
		{
			return new BounceTargetReport(fullTargetPath, DateTimeOffset.UtcNow, [], [$"Target folder does not exist: {fullTargetPath}"]);
		}

		foreach (var filePath in Directory.EnumerateFiles(fullTargetPath, "*.wav", SearchOption.AllDirectories)
			.Where(path => !IsGeneratedOutputPath(fullTargetPath, path))
			.OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
		{
			try
			{
				files.Add(CreateAudioFile(fullTargetPath, filePath));
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
			{
				warnings.Add($"{filePath}: {ex.Message}");
			}
		}

		if (files.Count == 0)
		{
			warnings.Add("No WAV files were found in the target folder.");
		}

		return new BounceTargetReport(fullTargetPath, DateTimeOffset.UtcNow, files, warnings);
	}

	private BounceAudioFile CreateAudioFile(string targetPath, string filePath)
	{
		var metadata = waveReader.Read(filePath);
		var analysis = patternAnalyzer.Analyze(filePath, metadata);
		var info = new FileInfo(filePath);
		var relativePath = Path.GetRelativePath(targetPath, filePath);
		var role = ClassifyRole(info.Name, analysis);

		return new BounceAudioFile(
			CreateStableId(relativePath),
			info.Name,
			filePath,
			info.Length,
			metadata.ChannelCount,
			metadata.SampleRate,
			metadata.BitsPerSample,
			metadata.Duration,
			role,
			info.LastWriteTimeUtc,
			analysis,
			CreateAnalystFileName(role, metadata, analysis, info.Name));
	}

	private static bool IsGeneratedOutputPath(string targetPath, string filePath)
	{
		var relativePath = Path.GetRelativePath(targetPath, filePath);
		return relativePath.StartsWith("mbpers-audio-analyst-renamed", StringComparison.OrdinalIgnoreCase);
	}

	private static string ClassifyRole(string fileName, AudioPatternAnalysis analysis)
	{
		var name = fileName.ToLowerInvariant();

		if (name.Contains("master"))
		{
			return "Master";
		}

		if (name.Contains("bass") || name.Contains("bas"))
		{
			return "Bass";
		}

		if (name.Contains("drm") || name.Contains("drum") || name.Contains("kit"))
		{
			return "Drums";
		}

		if (name.Contains("fx") || name.Contains("echo"))
		{
			return "Effects";
		}

		if (name.Contains("synth") || name.Contains("poly") || name.Contains("chord") || name.Contains("loop"))
		{
			return "Music";
		}

		if (analysis.BrightnessBand == "Bright" && analysis.DynamicsBand == "Spiky")
		{
			return "Percussive";
		}

		if (analysis.BrightnessBand == "Dark")
		{
			return "LowTone";
		}

		return "Audio";
	}

	private static string CreateAnalystFileName(string role, WaveMetadata metadata, AudioPatternAnalysis analysis, string originalFileName)
	{
		var duration = $"{(int)metadata.Duration.TotalMinutes:00}m{metadata.Duration.Seconds:00}s";
		var rms = double.IsNegativeInfinity(analysis.RmsDb) ? "silent" : $"{Math.Abs(analysis.RmsDb):00}db";
		var originalToken = CreateReadableToken(Path.GetFileNameWithoutExtension(originalFileName));
		return $"MBP_{role}_{analysis.LoudnessBand}_{analysis.BrightnessBand}_{analysis.DynamicsBand}_{duration}_{metadata.SampleRate / 1000}k_{rms}_{analysis.ContentFingerprint}_{originalToken}.wav";
	}

	private static string CreateReadableToken(string value)
	{
		var cleaned = new string(value
			.Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
			.ToArray());

		while (cleaned.Contains("--", StringComparison.Ordinal))
		{
			cleaned = cleaned.Replace("--", "-", StringComparison.Ordinal);
		}

		return cleaned.Trim('-');
	}

	private static string CreateStableId(string relativePath)
	{
		var chars = relativePath
			.ToLowerInvariant()
			.Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
			.ToArray();

		return string.Join(string.Empty, chars).Trim('-');
	}
}
