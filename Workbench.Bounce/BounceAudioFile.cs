namespace Workbench.Bounce;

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
