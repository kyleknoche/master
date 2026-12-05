using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using Workbench.Bounce.Native;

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

	// Embedded audio entries: 1024-byte header, then little-endian float32 PCM. The magic, the
	// channel byte at 12 and the big-endian sample rate at 13 were read off RealmSwitcher.reason;
	// the rest of the header (two id-like fields, then zero padding) is not decoded.
	private const int AudioHeaderLength = 1024;
	private const int AudioChannelsOffset = 12;
	private const int AudioSampleRateOffset = 13;
	private static readonly byte[] AudioMagic = [0x05, 0x13, 0xA9, 0x97];

	// REMB/BODY chunks smaller than this are song-info values, not packed payloads.
	private const long PackedPayloadMinimumBytes = 4096;
	private const int MaxIffDepth = 8;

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
				string.Empty,
				new Dictionary<string, string>(),
				[],
				[],
				[],
				[],
				[],
				ReadReasonPreferenceEvidence(),
				[$"Reason file does not exist: {fullReasonPath}"],
				["Attach a valid Reason source file to this bounce target."]);
		}

		string? containerError = null;
		if (X15Container.IsX15File(fullReasonPath))
		{
			try
			{
				return InterrogateX15(fullReasonPath, fullBounceTarget);
			}
			catch (InvalidDataException ex)
			{
				containerError = $"X15 container could not be read ({ex.Message}); fell back to a raw byte scan.";
			}
		}

		return InterrogateRaw(fullReasonPath, fullBounceTarget, containerError);
	}

	/// <summary>
	/// Reads a Reason 11-era file through its X15 block container: each directory entry is
	/// rebuilt from its own block list, so the song document and the embedded audio are read
	/// whole instead of as whatever bytes happen to sit next to each other in the file.
	/// </summary>
	private static ReasonProjectReport InterrogateX15(string fullReasonPath, string fullBounceTarget)
	{
		using var container = X15Container.Open(fullReasonPath);
		var entries = new List<ReasonContainerEntry>();
		var audioEntries = new List<ReasonAudioEntry>();
		var chunks = new List<ReasonChunkRecord>();
		var opaqueRegions = new List<ReasonOpaqueRegion>();
		var songEvidence = new List<ReasonStringEvidence>();
		var songInfo = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		var programVersion = string.Empty;

		foreach (var entry in container.Entries)
		{
			var contiguous = entry.Blocks.Zip(entry.Blocks.Skip(1)).All(pair => pair.Second == pair.First + 1);
			var head = container.ReadEntry(entry, AudioHeaderLength);

			if (IsSongDocument(head))
			{
				var song = container.ReadEntry(entry);
				chunks.AddRange(WalkIff(song, 0, song.Length, entry.Id, 0));
				foreach (var pair in ReadSongInfo(song))
				{
					songInfo[pair.Key] = pair.Value;
				}

				opaqueRegions.AddRange(chunks
					.Where(chunk => chunk.EntryId == entry.Id && chunk.Tag is "REMB" or "BODY" && chunk.DeclaredSize >= PackedPayloadMinimumBytes)
					.Select(chunk => MeasureRegion(song, chunk.Offset, chunk.EndOffset) with { EntryId = entry.Id }));
				songEvidence.AddRange(ExtractEvidence($"reason-song (entry {entry.Id})", song));
				programVersion = songInfo.GetValueOrDefault("PROGRAMVERSION") ?? FindProgramVersion(song);
				entries.Add(new ReasonContainerEntry(entry.Id, entry.ByteLength, entry.Blocks.Count, contiguous, "song-document", "IFF FORM X15S: song info, app version, and packed REMB/BODY rack and sequencer data"));
			}
			else if (TryReadAudioEntry(container, entry, head, out var audio))
			{
				audioEntries.Add(audio);
				entries.Add(new ReasonContainerEntry(entry.Id, entry.ByteLength, entry.Blocks.Count, contiguous, "audio", $"{audio.SampleRate} Hz float32 PCM, {audio.DurationSeconds:0.0} s"));
			}
			else
			{
				var sample = container.ReadEntry(entry, 1024 * 1024);
				opaqueRegions.Add(MeasureRegion(sample, 0, sample.Length) with { EntryId = entry.Id });
				entries.Add(new ReasonContainerEntry(entry.Id, entry.ByteLength, entry.Blocks.Count, contiguous, "unknown", "Unrecognized entry header"));
			}
		}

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
			$"X15 block container ({container.BlockSize / 1024} KB blocks, {container.BlockCount} blocks, {container.Entries.Count} entries)",
			songInfo,
			entries,
			audioEntries,
			chunks,
			opaqueRegions,
			songEvidence,
			ReadReasonPreferenceEvidence(),
			[
				"The X15 container, the song info pairs, and the embedded audio are decoded.",
				"The REMB and BODY payloads inside the song document are packed (compressed, encrypted, or both) and are not decoded; they hold the rack and sequencer data.",
				"Rendered WAV stems do not contain exact Reason or VST patch parameter settings.",
				"Exact synth settings need Reason-native export, saved patches, MIDI export, screenshots, or a deeper proprietary parser.",
			],
			[
				"Attach this Reason file to the Bounce Manager target.",
				"Export the embedded audio entries to WAV for listening and bounce analysis.",
				"Ask Reason to export MIDI, save device patches, or collect a missing-sounds report for exact project reconstruction.",
				"Package stems plus Reason evidence into a DLL feed for downstream analysis.",
			]);
	}

	/// <summary>Reads a file that is not an X15 container as one byte stream (the original interrogation path).</summary>
	private static ReasonProjectReport InterrogateRaw(string fullReasonPath, string fullBounceTarget, string? containerError)
	{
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
			"raw",
			new Dictionary<string, string>(),
			[],
			[],
			chunks,
			opaqueRegions,
			songEvidence,
			preferenceEvidence,
			[
				.. (containerError is null ? Array.Empty<string>() : [containerError]),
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

	private static bool IsSongDocument(byte[] head)
	{
		return head.Length >= 12 && head.AsSpan(0, 4).SequenceEqual("FORM"u8) && head.AsSpan(8, 4).SequenceEqual("X15S"u8);
	}

	private static bool TryReadAudioEntry(X15Container container, X15ContainerEntry entry, byte[] head, out ReasonAudioEntry audio)
	{
		audio = null!;
		if (head.Length < AudioHeaderLength || !head.AsSpan(0, AudioMagic.Length).SequenceEqual(AudioMagic))
		{
			return false;
		}

		var channels = (int)head[AudioChannelsOffset];
		var sampleRate = (int)ReadBigEndianUInt32(head, AudioSampleRateOffset);
		if (channels is < 1 or > 8 || sampleRate is < 8000 or > 384000)
		{
			return false;
		}

		var peak = 0.0;
		foreach (var segment in container.ReadEntrySegments(entry, AudioHeaderLength))
		{
			var span = segment.Span;
			for (var index = 0; index + 4 <= span.Length; index += 4)
			{
				var sample = Math.Abs(BinaryPrimitives.ReadSingleLittleEndian(span[index..]));
				if (sample > peak && float.IsFinite(sample))
				{
					peak = sample;
				}
			}
		}

		var frames = (entry.ByteLength - AudioHeaderLength) / 4 / channels;
		var note = peak < 0.001 ? "Near-silent (peak below -60 dBFS)" : string.Empty;
		audio = new ReasonAudioEntry(entry.Id, sampleRate, channels, frames, frames / (double)sampleRate, peak, note);
		return true;
	}

	/// <summary>
	/// Walks a proper IFF chunk tree (FORM/CAT/LIST containers with big-endian sizes and even
	/// padding) instead of scanning every byte for tag-shaped text. Offsets are relative to
	/// <paramref name="bytes"/>; REMB forms are recorded but not descended into because their
	/// content is a packed payload, not chunks.
	/// </summary>
	private static List<ReasonChunkRecord> WalkIff(byte[] bytes, long start, long end, uint entryId, int depth)
	{
		var chunks = new List<ReasonChunkRecord>();
		var offset = start;

		while (offset + 8 <= end && depth <= MaxIffDepth)
		{
			// IFF tags are any printable ASCII (Reason uses mixed case, e.g. AppV), unlike the
			// stricter LooksLikeTag filter the raw byte scan needs to keep false hits down.
			if (!bytes.AsSpan((int)offset, 4).ToArray().All(value => value is >= 32 and <= 126))
			{
				break;
			}

			var tag = Encoding.ASCII.GetString(bytes, (int)offset, 4);
			var size = (long)ReadBigEndianUInt32(bytes, (int)offset + 4);
			var chunkEnd = offset + 8 + size;
			if (chunkEnd > end)
			{
				break;
			}

			if (tag is "FORM" or "CAT " or "LIST" && size >= 4)
			{
				var type = Encoding.ASCII.GetString(bytes, (int)offset + 8, 4);
				chunks.Add(new ReasonChunkRecord(offset, type, size, chunkEnd, $"{tag.Trim()}: {DescribeTag(type, depth)}", entryId));
				if (type != "REMB")
				{
					chunks.AddRange(WalkIff(bytes, offset + 12, chunkEnd, entryId, depth + 1));
				}
			}
			else
			{
				chunks.Add(new ReasonChunkRecord(offset, tag, size, chunkEnd, DescribeTag(tag, depth), entryId));
			}

			offset = chunkEnd + (size & 1);
		}

		return chunks;
	}

	/// <summary>
	/// Reads the WWWI key/value forms in a song document: WWID holds the key
	/// (2-byte marker, 4 zero bytes, u32 length, ASCII), BODY holds the value (u32 length, ASCII).
	/// </summary>
	private static Dictionary<string, string> ReadSongInfo(byte[] song)
	{
		var pairs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		var forms = WalkIff(song, 0, song.Length, 0, 0).Where(chunk => chunk.Tag == "WWWI" && chunk.Note.StartsWith("FORM", StringComparison.Ordinal));

		foreach (var form in forms)
		{
			var children = WalkIff(song, form.Offset + 12, form.EndOffset, 0, 1);
			var keyChunk = children.FirstOrDefault(chunk => chunk.Tag == "WWID");
			var valueChunk = children.FirstOrDefault(chunk => chunk.Tag == "BODY");
			if (keyChunk is null)
			{
				continue;
			}

			var key = ReadLengthPrefixedText(song, keyChunk.Offset + 8 + 6, keyChunk.EndOffset);
			var value = valueChunk is null ? string.Empty : ReadLengthPrefixedText(song, valueChunk.Offset + 8, valueChunk.EndOffset);
			if (key.Length > 0)
			{
				pairs[key] = value;
			}
		}

		return pairs;
	}

	private static string ReadLengthPrefixedText(byte[] bytes, long offset, long end)
	{
		if (offset + 4 > end)
		{
			return string.Empty;
		}

		var length = ReadBigEndianUInt32(bytes, (int)offset);
		if (length > end - offset - 4)
		{
			return string.Empty;
		}

		return Encoding.Latin1.GetString(bytes, (int)offset + 4, (int)length).TrimEnd('\0');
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

			chunks.Add(new ReasonChunkRecord(offset, tag, size, end, DescribeTag(tag, 0)));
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
		var sampleStart = (int)start;
		var printable = 0;

		for (var index = 0; index < sampleLength; index++)
		{
			var value = bytes[sampleStart + index];
			if (value is >= 32 and <= 126)
			{
				printable++;
			}
		}

		// Routed through the same backend seam as AudioPatternAnalyzer (native MBIPP with a
		// managed fallback) so this classifier's entropy math has one implementation, not two
		// that could silently drift apart. EntropyBits reads exactly the same
		// [start, start + sampleLength) window this printable-byte loop above just read;
		// the printable-ratio logic itself is unrelated to entropy and stays untouched here.
		var entropy = AudioAnalysisBackend.EntropyBits(bytes, sampleStart, sampleLength);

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
		builder.AppendLine("entry_id,offset,tag,declared_size,end_offset,note");
		foreach (var chunk in chunks)
		{
			builder.AppendLine($"{chunk.EntryId},{chunk.Offset},\"{chunk.Tag}\",{chunk.DeclaredSize},{chunk.EndOffset},\"{chunk.Note}\"");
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

	private static string DescribeTag(string tag, int depth)
	{
		return tag switch
		{
			"FORM" => "IFF-style container",
			"CAT " => "IFF-style catalog",
			"X15S" => "Reason song document",
			"WWWI" => "Song info key/value pair",
			"WWID" => "Song info key",
			"BODY" when depth == 1 => "Packed song body (RS header, then packed rack/sequencer data)",
			"BODY" => "Chunk payload",
			"REMB" => "Packed payload (Reason Song File header, then packed data)",
			"ApVC" => "Reason app/version catalog",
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
