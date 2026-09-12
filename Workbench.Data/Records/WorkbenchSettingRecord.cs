namespace Workbench.Data.Records;

/// <summary>Stores one named Workbench setting value.</summary>
/// <param name="Id">Stable setting key.</param>
/// <param name="Value">Serialized setting value.</param>
/// <param name="UpdatedAtUtc">Last update time in UTC.</param>
public sealed record WorkbenchSettingRecord(
	string Id,
	string Value,
	DateTimeOffset UpdatedAtUtc) : IEntityRecord;
