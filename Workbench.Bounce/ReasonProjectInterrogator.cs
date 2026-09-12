using System.Text;
using System.Text.Json;

namespace Workbench.Bounce;

/// <summary>Collects transparent byte and string evidence from Reason project files.</summary>
public sealed class ReasonProjectInterrogator
{
	private static readonly string[] EvidenceTokens =
	[
		"Reason",
		"Factory Sound Bank",
		"Reason Patch Collection",
		"{AIN",
		"alLTHEWAY",
		"Subtractor",
		"Europa",
		"Monotone",
		"Grain",
		"Redrum",
		"Dr.REX",
		"Kong",
		"Radical Piano",
		"Thor",
		"Synth Bass",
		"Bomb Squad",
		"Bass",
		"VST",
		"Rack Extension",
		"Combinator",
		"CRM-3",
	];

	/// <summary>Interrogates a Reason file without claiming to decode proprietary rack data.</summary>
	/// <param name="reasonFilePath">Reason project path.</param>
	/// <param name="bounceTargetPath">Associated bounce target path.</param>
	/// <returns>Evidence report and explicit analysis limitations.</returns>
	public ReasonProjectReport Interrogate(string reasonFilePath, string bounceTargetPath)
	{
		var fullReasonPath = Path.GetFullPath(reasonFilePath);
		var fullBounceTarget = Path.GetFullPath(bounceTargetPath);
		if (!File.Exists(fullReasonPath))
		{
			return new ReasonProjectReport(
				DateTimeOffset.UtcNow,
				fullReasonPath,
				false,
				0,
				null,
				fullBounceTarget,
				string.Empty,
				string.Empty,
				[],
				[],
				[],
				ReadReasonPreferenceEvidence(),
				[$"Reason file does not exist: {fullReasonPath}"],
				["Attach a valid Reason source file to this bounce target."]);
		}

		var bytes = File.ReadAllBytes(fullReasonPath);
		var chunks = ScanChunks(bytes);
		var songEvidence = ExtractEvidence("reason-song", bytes);
		var preferenceEvidence = ReadReasonPreferenceEvidence();
		var opaqueRegions = FindOpaqueRegions(bytes, chunks);
		var programVersion = FindProgramVersion(bytes);
		var songFormat = songEvidence.FirstOrDefault(evidence => evidence.Text.Contains("Propellerheads Reason Song File", StringComparison.OrdinalIgnoreCase))?.Text ?? string.Empty;
		var info = new FileInfo(fullReasonPath);

		return new ReasonProjectReport(
			DateTimeOffset.UtcNow,
			fullReasonPath,
			true,
			info.Length,
			info.LastWriteTimeUtc,
			fullBounceTarget,
			programVersion,
			songFormat,
			chunks,
			opaqueRegions,
			songEvidence,
			preferenceEvidence,
			[
				"The Reason song wrapper is readable, but the rack/song body is proprietary packed data.",
				"Rendered WAV stems do not contain exact Reason or VST patch parameter settings.",
				"Exact synth settings need Reason-native export, saved patches, MIDI export, screenshots, or a deeper proprietary parser.",
			],
			[
				"Attach this Reason file to the Bounce Manager target.",
				"Catalog visible Reason preference/favorite device and patch evidence.",
				"Ask Reason to export MIDI, save device patches, or collect a missing-sounds report for exact project reconstruction.",
				"Package stems plus Reason evidence into a DLL feed for downstream analysis.",
			]);
	}

	/// <summary>Writes the report JSON and chunk map CSV.</summary>
	/// <param name="report">Report to write.</param>
	/// <param name="cancellationToken">Token used to cancel writing.</param>
	/// <returns>Paths of the report JSON and chunk CSV.</returns>
	public async Task<(string ReportPath, string ChunkCsvPath)> WriteAsync(ReasonProjectReport report, CancellationToken cancellationToken = default)
	{
		Directory.CreateDirectory(report.BounceTargetPath);
		var reportPath = Path.Combine(report.BounceTargetPath, "reason-interrogation-report.json");
		var chunkCsvPath = Path.Combine(report.BounceTargetPath, "reason-chunk-map.csv");
		var options = new JsonSerializerOptions { WriteIndented = true };

		await File.WriteAllTextAsync(reportPath, JsonSerializer.Serialize(report, options), cancellationToken);
		await File.WriteAllTextAsync(chunkCsvPath, CreateChunkCsv(report.Chunks), cancellationToken);
		return (reportPath, chunkCsvPath);
	}

	private static IReadOnlyList<ReasonChunkRecord> ScanChunks(byte[] bytes)
	{
		var chunks = new List<ReasonChunkRecord>();
		for (var offset = 0; offset <= bytes.Length - 8; offset++)
		{
			if (!LooksLikeTag(bytes, offset))
			{
				continue;
			}

			var tag = Encoding.ASCII.GetString(bytes, offset, 4);
			if (!IsKnownReasonTag(tag))
			{
				continue;
			}

			var size = ReadBigEndianUInt32(bytes, offset + 4);
			var end = offset + 8L + size;
			if (size > bytes.Length || end > bytes.Length)
			{
				continue;
			}

			chunks.Add(new ReasonChunkRecord(offset, tag, size, end, DescribeTag(tag)));
		}

		return chunks;
	}

	private static IReadOnlyList<ReasonOpaqueRegion> FindOpaqueRegions(byte[] bytes, IReadOnlyList<ReasonChunkRecord> chunks)
	{
		var regions = new List<ReasonOpaqueRegion>();
		var sorted = chunks.OrderBy(chunk => chunk.Offset).ToList();

		for (var index = 0; index < sorted.Count - 1; index++)
		{
			var start = sorted[index].EndOffset;
			var end = sorted[index + 1].Offset;
			if (end - start < 1024 * 1024)
			{
				continue;
			}

			regions.Add(MeasureRegion(bytes, start, end));
		}

		if (sorted.Count > 0 && bytes.Length - sorted[^1].EndOffset > 1024 * 512)
		{
			regions.Add(MeasureRegion(bytes, sorted[^1].EndOffset, bytes.Length));
		}

		return regions;
	}

	private static ReasonOpaqueRegion MeasureRegion(byte[] bytes, long start, long end)
	{
		var length = end - start;
		var sampleLength = (int)Math.Min(length, 1024 * 1024);
		var counts = new int[256];
		var printable = 0;

		for (var index = 0; index < sampleLength; index++)
		{
			var value = bytes[start + index];
			counts[value]++;
			if (value is >= 32 and <= 126)
			{
				printable++;
			}
		}

		var entropy = 0.0;
		foreach (var count in counts)
		{
			if (count == 0)
			{
				continue;
			}

			var probability = count / (double)sampleLength;
			entropy -= probability * Math.Log2(probability);
		}

		var printableRatio = printable / (double)sampleLength;
		var interpretation = entropy > 7.3
			? "High entropy packed or compressed payload"
			: printableRatio < 0.35
			? "Binary proprietary payload"
			: "Mixed metadata and binary payload";

		return new ReasonOpaqueRegion(start, end, length, entropy, printableRatio, interpretation);
	}

	private static IReadOnlyList<ReasonStringEvidence> ReadReasonPreferenceEvidence()
	{
		var evidence = new List<ReasonStringEvidence>();
		var roots = new[]
		{
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Propellerhead Software", "Reason"),
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Propellerhead Software", "Reason"),
		};

		foreach (var root in roots)
		{
			if (!Directory.Exists(root))
			{
				continue;
			}

			foreach (var filePath in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
			{
				var info = new FileInfo(filePath);
				if (info.Length > 10 * 1024 * 1024)
				{
					continue;
				}

				try
				{
					evidence.AddRange(ExtractEvidence(filePath, File.ReadAllBytes(filePath)));
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
			}
		}

		return evidence
			.GroupBy(item => $"{item.Source}|{item.Offset}|{item.Text}", StringComparer.OrdinalIgnoreCase)
			.Select(group => group.First())
			.Take(400)
			.ToList();
	}

	private static IReadOnlyList<ReasonStringEvidence> ExtractEvidence(string source, byte[] bytes)
	{
		return ExtractAsciiStrings(source, bytes, 4)
			.Where(item => EvidenceTokens.Any(token => item.Text.Contains(token, StringComparison.OrdinalIgnoreCase)))
			.ToList();
	}

	private static IReadOnlyList<ReasonStringEvidence> ExtractAsciiStrings(string source, byte[] bytes, int minimumLength)
	{
		var evidence = new List<ReasonStringEvidence>();
		var start = -1;

		for (var index = 0; index < bytes.Length; index++)
		{
			var value = bytes[index];
			var printable = value is >= 32 and <= 126;
			if (printable && start < 0)
			{
				start = index;
			}

			if ((!printable || index == bytes.Length - 1) && start >= 0)
			{
				var end = printable && index == bytes.Length - 1 ? index + 1 : index;
				if (end - start >= minimumLength)
				{
					var text = Encoding.Latin1.GetString(bytes, start, end - start);
					evidence.Add(new ReasonStringEvidence(source, start, text.Length > 300 ? text[..300] : text));
				}

				start = -1;
			}
		}

		return evidence;
	}

	private static string? FindEvidenceValue(IReadOnlyList<ReasonStringEvidence> evidence, string prefix)
	{
		return evidence
			.Select(item => item.Text)
			.FirstOrDefault(text => text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
	}

	private static string FindProgramVersion(byte[] bytes)
	{
		var versionMatch = System.Text.RegularExpressions.Regex.Match(
			Encoding.Latin1.GetString(bytes),
			@"\d+\.\d+\.\d+");
		if (versionMatch.Success)
		{
			return versionMatch.Value;
		}

		var allStrings = ExtractAsciiStrings("reason-song", bytes, 2);
		for (var index = 0; index < allStrings.Count - 1; index++)
		{
			if (allStrings[index].Text.Equals("PROGRAMVERSION", StringComparison.OrdinalIgnoreCase))
			{
				return allStrings[index + 1].Text;
			}
		}

		return allStrings
			.Select(item => item.Text)
			.FirstOrDefault(text => text.Count(ch => ch == '.') >= 2 && text.All(ch => char.IsDigit(ch) || ch == '.')) ?? string.Empty;
	}

	private static string CreateChunkCsv(IReadOnlyList<ReasonChunkRecord> chunks)
	{
		var builder = new StringBuilder();
		builder.AppendLine("offset,tag,declared_size,end_offset,note");
		foreach (var chunk in chunks)
		{
			builder.AppendLine($"{chunk.Offset},\"{chunk.Tag}\",{chunk.DeclaredSize},{chunk.EndOffset},\"{chunk.Note}\"");
		}

		return builder.ToString();
	}

	private static bool LooksLikeTag(byte[] bytes, int offset)
	{
		for (var index = 0; index < 4; index++)
		{
			var value = bytes[offset + index];
			if (value is not ((>= 65 and <= 90) or (>= 48 and <= 57) or 32 or 95))
			{
				return false;
			}
		}

		return true;
	}

	private static bool IsKnownReasonTag(string tag)
	{
		return tag is "FORM" or "CAT " or "BODY" or "WWID" or "X15S" or "PREM" or "REMB" or "ApVC" or "AppV";
	}

	private static string DescribeTag(string tag)
	{
		return tag switch
		{
			"FORM" => "IFF-style container",
			"CAT " => "IFF-style catalog",
			"BODY" => "Chunk payload",
			"WWID" => "Reason wrapper identity field",
			"AppV" => "Reason app/version block",
			_ => "Reason wrapper tag",
		};
	}

	private static uint ReadBigEndianUInt32(byte[] bytes, int offset)
	{
		return ((uint)bytes[offset] << 24) |
		       ((uint)bytes[offset + 1] << 16) |
		       ((uint)bytes[offset + 2] << 8) |
		       bytes[offset + 3];
	}
}
