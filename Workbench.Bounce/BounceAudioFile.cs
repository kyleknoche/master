namespace Workbench.Bounce;

/// <summary>Describes a bounced audio file and its measured metadata.</summary>
/// <param name="Id">Stable file identifier.</param>
/// <param name="FileName">File name without requiring callers to parse the path.</param>
/// <param name="FullPath">Full source path.</param>
/// <param name="SizeBytes">File size in bytes.</param>
/// <param name="ChannelCount">Number of audio channels.</param>
/// <param name="SampleRate">Samples per second.</param>
/// <param name="BitsPerSample">Bit depth per sample.</param>
/// <param name="Duration">Audio duration.</param>
/// <param name="Role">Catalog role assigned to the file.</param>
/// <param name="LastModifiedUtc">Last-write timestamp in UTC.</param>
/// <param name="Analysis">Measured audio pattern characteristics.</param>
/// <param name="AnalystFileName">Name of the analysis source or analyst file.</param>
public sealed record BounceAudioFile(
	string Id,
	string FileName,
	string FullPath,
	long SizeBytes,
	int ChannelCount,
	int SampleRate,
	int BitsPerSample,
	TimeSpan Duration,
	string Role,
	DateTimeOffset LastModifiedUtc,
	AudioPatternAnalysis Analysis,
	string AnalystFileName);
