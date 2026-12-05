namespace Workbench.Bounce;

/// <summary>Describes an audio clip embedded in a Reason file's X15 container.</summary>
/// <param name="EntryId">Container entry id holding the clip.</param>
/// <param name="SampleRate">Sample rate in hertz, read from the clip header.</param>
/// <param name="Channels">Channel count from the clip header (inferred field; mono in every clip seen so far).</param>
/// <param name="SampleFrames">Number of sample frames after the header.</param>
/// <param name="DurationSeconds">Clip duration in seconds.</param>
/// <param name="Peak">Absolute peak sample value (1.0 is full scale).</param>
/// <param name="Note">Human-readable interpretation note.</param>
public sealed record ReasonAudioEntry(
	uint EntryId,
	int SampleRate,
	int Channels,
	long SampleFrames,
	double DurationSeconds,
	double Peak,
	string Note);
