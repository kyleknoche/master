namespace Workbench.Bounce;

/// <summary>Summarizes filesystem and byte-level evidence collected from a Reason project.</summary>
/// <param name="CreatedAtUtc">Report creation timestamp.</param>
/// <param name="ReasonFilePath">Inspected Reason file path.</param>
/// <param name="ReasonFileExists">Whether the file existed at inspection time.</param>
/// <param name="ReasonFileSizeBytes">File size in bytes.</param>
/// <param name="ReasonFileLastWriteUtc">Last-write time, when available.</param>
/// <param name="BounceTargetPath">Associated bounce target path.</param>
/// <param name="ProgramVersion">Program version text.</param>
/// <param name="SongFormatText">Detected song-format text.</param>
/// <param name="ContainerFormat">Outer file format: X15 block container, or raw for files read as one byte stream.</param>
/// <param name="SongInfo">Song info key/value pairs (tempo, length, signature, refills, version) from the song document.</param>
/// <param name="ContainerEntries">Entries listed in the X15 container directory.</param>
/// <param name="AudioEntries">Audio clips embedded in the X15 container.</param>
/// <param name="Chunks">Recognized chunks.</param>
/// <param name="OpaqueRegions">Regions without a decoded semantic structure.</param>
/// <param name="SongEvidence">Song-related string evidence.</param>
/// <param name="PreferenceEvidence">Preference-related string evidence.</param>
/// <param name="Limits">Known analysis limitations.</param>
/// <param name="NextSteps">Suggested investigation steps.</param>
public sealed record ReasonProjectReport(
	DateTimeOffset CreatedAtUtc,
	string ReasonFilePath,
	bool ReasonFileExists,
	long ReasonFileSizeBytes,
	DateTimeOffset? ReasonFileLastWriteUtc,
	string BounceTargetPath,
	string ProgramVersion,
	string SongFormatText,
	string ContainerFormat,
	IReadOnlyDictionary<string, string> SongInfo,
	IReadOnlyList<ReasonContainerEntry> ContainerEntries,
	IReadOnlyList<ReasonAudioEntry> AudioEntries,
	IReadOnlyList<ReasonChunkRecord> Chunks,
	IReadOnlyList<ReasonOpaqueRegion> OpaqueRegions,
	IReadOnlyList<ReasonStringEvidence> SongEvidence,
	IReadOnlyList<ReasonStringEvidence> PreferenceEvidence,
	IReadOnlyList<string> Limits,
	IReadOnlyList<string> NextSteps);
