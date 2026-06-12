using System.Collections.ObjectModel;

namespace MouthbreatherStudio.Wpf.Workspaces.Catalog;

public enum CatalogItemKind
{
    Project,
    Folder,
    AudioFile,
    JsonFile,
    Module,
    ModuleRun,
    Output,
    Automation,
    Relationship
}

public enum CatalogItemState
{
    Ready,
    Loaded,
    Running,
    Completed,
    Failed,
    Missing,
    Stale,
    Disabled,
    Invalid,
    Unmapped,
    Archived
}

public enum OmlMembershipState
{
    None,
    Linked,
    Visible,
    Unmapped,
    Broken,
    Validated
}

public enum CatalogBottomTab
{
    Activity,
    Validation,
    RunLog
}

public abstract class CatalogItem
{
    public required string Id { get; init; }
    public required string Name { get; set; }
    public required CatalogItemKind Kind { get; init; }
    public CatalogItemState State { get; set; }
    public string? Description { get; set; }
    public string? SourceOrOwner { get; set; }
    public string? Path { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset ModifiedAt { get; set; }
    public OmlMembershipState OmlState { get; set; }
    public ObservableCollection<string> Tags { get; } = [];
    public ObservableCollection<CatalogItem> Children { get; } = [];
}

public sealed class ProjectCatalogItem : CatalogItem
{
    public string ProjectPath { get; init; } = @"D:\Studio++\Projects\Night Drive";
}

public sealed class CatalogFolderItem : CatalogItem;

public sealed class AudioFileCatalogItem : CatalogItem
{
    public string Role { get; init; } = "Source Audio";
    public string Format { get; init; } = "WAV";
    public long SizeBytes { get; init; }
    public AudioMetadata Metadata { get; init; } = new();
}

public sealed class JsonFileCatalogItem : CatalogItem
{
    public string Schema { get; init; } = "Report";
}

public sealed class ModuleCatalogItem : CatalogItem
{
    public string DisplayName { get; init; } = string.Empty;
    public string Version { get; init; } = "1.0.0";
    public string Contract { get; init; } = "IStudioFileModule";
    public string Platform { get; init; } = "x64";
    public string Runtime { get; init; } = ".NET";
    public ModuleCapabilities Capabilities { get; init; } = new();
    public ObservableCollection<ModuleParameterDefinition> Parameters { get; } = [];
}

public sealed class ModuleRunCatalogItem : CatalogItem
{
    public required string ModuleId { get; init; }
    public required string ModuleName { get; init; }
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string TriggeredBy { get; init; } = "Manual";
    public ObservableCollection<CatalogReference> Inputs { get; } = [];
    public ObservableCollection<CatalogReference> Outputs { get; } = [];
    public ObservableCollection<ModuleParameterValue> Parameters { get; } = [];
    public ObservableCollection<RunLogEntry> LogEntries { get; } = [];
}

public sealed class OutputCatalogItem : CatalogItem
{
    public ProvenanceRecord Provenance { get; init; } = new();
    public AudioMetadata? AudioMetadata { get; init; }
}

public sealed class AutomationCatalogItem : CatalogItem
{
    public ObservableCollection<ModuleParameterValue> Values { get; } = [];
}

public sealed class RelationshipCatalogItem : CatalogItem
{
    public required string SourceItemId { get; init; }
    public required string Predicate { get; init; }
    public required string TargetItemId { get; init; }
    public string RelationshipState { get; set; } = "Active";
    public double Confidence { get; set; }
    public string? OriginatingRunId { get; init; }
}

public sealed class AudioMetadata
{
    public TimeSpan Duration { get; init; }
    public int SampleRate { get; init; }
    public int BitDepth { get; init; }
    public int ChannelCount { get; init; }
    public string? ChannelLayout { get; init; }
    public decimal? TempoBpm { get; init; }
    public string? MusicalKey { get; init; }
    public double? IntegratedLufs { get; init; }
    public double? PeakDbtp { get; init; }
}

public sealed class ModuleCapabilities
{
    public IReadOnlyList<string> AcceptedInputTypes { get; init; } = [];
    public IReadOnlyList<string> ProducedOutputTypes { get; init; } = [];
    public bool SupportsBatch { get; init; }
    public bool SupportsAutomation { get; init; }
    public bool SupportsOml { get; init; }
    public int InputChannelCount { get; init; }
    public int OutputChannelCount { get; init; }
}

public abstract class ModuleParameterDefinition
{
    public required string Key { get; init; }
    public required string DisplayName { get; init; }
    public string? Unit { get; init; }
    public string? Description { get; init; }
    public bool IsAutomatable { get; init; }
}

public sealed class NumericParameterDefinition : ModuleParameterDefinition
{
    public double Minimum { get; init; }
    public double Maximum { get; init; }
    public double DefaultValue { get; init; }
}

public sealed class EnumParameterDefinition : ModuleParameterDefinition
{
    public IReadOnlyList<string> Values { get; init; } = [];
    public string DefaultValue { get; init; } = string.Empty;
}

public sealed class BooleanParameterDefinition : ModuleParameterDefinition
{
    public bool DefaultValue { get; init; }
}

public sealed class TextParameterDefinition : ModuleParameterDefinition
{
    public string DefaultValue { get; init; } = string.Empty;
}

public sealed record ModuleParameterValue(string Key, string DisplayName, string Value, string? Unit = null);
public sealed record CatalogReference(string Id, string Name, CatalogItemKind Kind);
public sealed record ProvenanceRecord(string? SourceItemId = null, string? SourceItemName = null, string? ModuleId = null, string? ModuleName = null, string? RunId = null, DateTimeOffset CreatedAt = default, string? CreatedBy = null);
public sealed record RunLogEntry(DateTimeOffset Time, string Level, string Source, string Message);
public sealed record ActivityEntry(DateTimeOffset Time, string Level, string Source, string Message);
public sealed record ValidationEntry(string ItemName, string Severity, string Message, string RecommendedAction);
