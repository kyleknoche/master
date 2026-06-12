namespace Workbench.Core.Plugins;

public interface IStudioFileModule : IMBSPlugin
{
	IReadOnlyList<StudioModuleParameter> Parameters { get; }

	StudioModuleResult Run(StudioModuleRequest request, CancellationToken cancellationToken = default);
}

public enum StudioFileModuleKind
{
	Processor,
	Analyzer,
	Matcher,
	Planner,
	Provider
}

public enum StudioModuleParameterType
{
	Number,
	Integer,
	Boolean,
	Choice,
	Text,
	FilePath,
	TimeMilliseconds,
	Decibels,
	Percent,
	FrequencyHz,
	Semitones
}

public enum StudioAutomationMode
{
	None,
	Static,
	PerFile,
	Timeline,
	Envelope
}

public sealed record StudioModuleParameter(
	string Id,
	string DisplayName,
	StudioModuleParameterType Type,
	string DefaultValue,
	string? MinValue,
	string? MaxValue,
	string Unit,
	bool IsAutomatable,
	StudioAutomationMode AutomationMode,
	IReadOnlyList<string> Options,
	string Description);

public sealed record StudioModuleRequest(
	string InputFilePath,
	string OutputFolder,
	IReadOnlyDictionary<string, string> ParameterValues);

public sealed record StudioModuleOutput(
	string Path,
	string Kind,
	string Description);

public sealed record StudioModuleResult(
	bool Succeeded,
	string Message,
	IReadOnlyList<StudioModuleOutput> Outputs,
	IReadOnlyDictionary<string, string> Metadata,
	IReadOnlyList<string> Warnings);
