namespace Workbench.Bounce;

public sealed record ReasonProjectReport(
	DateTimeOffset CreatedAtUtc,
	string ReasonFilePath,
	bool ReasonFileExists,
	long ReasonFileSizeBytes,
	DateTimeOffset? ReasonFileLastWriteUtc,
	string BounceTargetPath,
	string ProgramVersion,
	string SongFormatText,
	IReadOnlyList<ReasonChunkRecord> Chunks,
	IReadOnlyList<ReasonOpaqueRegion> OpaqueRegions,
	IReadOnlyList<ReasonStringEvidence> SongEvidence,
	IReadOnlyList<ReasonStringEvidence> PreferenceEvidence,
	IReadOnlyList<string> Limits,
	IReadOnlyList<string> NextSteps);
