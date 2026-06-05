namespace Workbench.Bounce;

public sealed record BounceTargetReport(
	string TargetPath,
	DateTimeOffset ScannedAtUtc,
	IReadOnlyList<BounceAudioFile> AudioFiles,
	IReadOnlyList<string> Warnings)
{
	public long TotalBytes => AudioFiles.Sum(file => file.SizeBytes);

	public TimeSpan LongestDuration => AudioFiles.Count == 0
		? TimeSpan.Zero
		: AudioFiles.Max(file => file.Duration);
}
