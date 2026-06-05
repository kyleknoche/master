namespace Workbench.Data.Records;

public sealed record WorkbenchSettingRecord(
	string Id,
	string Value,
	DateTimeOffset UpdatedAtUtc) : IEntityRecord;
