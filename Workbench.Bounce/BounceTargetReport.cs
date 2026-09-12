namespace Workbench.Bounce;

/// <summary>Contains audio files and warnings found during one bounce-target scan.</summary>
/// <param name="TargetPath">Scanned folder or target path.</param>
/// <param name="ScannedAtUtc">Scan timestamp.</param>
/// <param name="AudioFiles">Discovered audio files.</param>
/// <param name="Warnings">Non-fatal scan warnings.</param>
public sealed record BounceTargetReport(
	string TargetPath,
	DateTimeOffset ScannedAtUtc,
	IReadOnlyList<BounceAudioFile> AudioFiles,
	IReadOnlyList<string> Warnings)
{
	/// <summary>Gets the sum of discovered file sizes in bytes.</summary>
	public long TotalBytes => AudioFiles.Sum(file => file.SizeBytes);

	/// <summary>Gets the longest discovered audio duration.</summary>
	public TimeSpan LongestDuration => AudioFiles.Count == 0
		? TimeSpan.Zero
		: AudioFiles.Max(file => file.Duration);
}
