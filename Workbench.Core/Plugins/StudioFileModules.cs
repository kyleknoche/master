namespace Workbench.Core.Plugins;

/// <summary>Contract for a plugin that processes files in the studio workflow.</summary>
public interface IStudioFileModule : IMBSPlugin
{
	/// <summary>Gets parameter definitions exposed by the module.</summary>
	IReadOnlyList<StudioModuleParameter> Parameters { get; }

	/// <summary>Runs the module for one request.</summary>
	/// <param name="request">Input, output, and parameter request.</param>
	/// <param name="cancellationToken">Token used to cancel processing.</param>
	/// <returns>Processing result and produced outputs.</returns>
	StudioModuleResult Run(StudioModuleRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Classifies a studio file module's primary purpose.</summary>
public enum StudioFileModuleKind
{
	/// <summary>Transforms an input.</summary>
	Processor,
	/// <summary>Measures or inspects an input.</summary>
	Analyzer,
	/// <summary>Compares or pairs inputs.</summary>
	Matcher,
	/// <summary>Produces a plan or recommendation.</summary>
	Planner,
	/// <summary>Connects to an external provider.</summary>
	Provider
}

/// <summary>Describes the value type of a module parameter.</summary>
public enum StudioModuleParameterType
{
	/// <summary>Floating-point number.</summary>
	Number,
	/// <summary>Whole number.</summary>
	Integer,
	/// <summary>True or false.</summary>
	Boolean,
	/// <summary>Value selected from choices.</summary>
	Choice,
	/// <summary>Free-form text.</summary>
	Text,
	/// <summary>Filesystem path.</summary>
	FilePath,
	/// <summary>Time in milliseconds.</summary>
	TimeMilliseconds,
	/// <summary>Level in decibels.</summary>
	Decibels,
	/// <summary>Percentage value.</summary>
	Percent,
	/// <summary>Frequency in hertz.</summary>
	FrequencyHz,
	/// <summary>Pitch offset in semitones.</summary>
	Semitones
}

/// <summary>Describes how a module parameter can be automated.</summary>
public enum StudioAutomationMode
{
	/// <summary>Parameter is not automated.</summary>
	None,
	/// <summary>One static automation value.</summary>
	Static,
	/// <summary>Value varies per file.</summary>
	PerFile,
	/// <summary>Value changes along a timeline.</summary>
	Timeline,
	/// <summary>Value follows an automation envelope.</summary>
	Envelope
}

/// <summary>Describes one parameter exposed by a studio module.</summary>
/// <param name="Id">Stable parameter key.</param>
/// <param name="DisplayName">Human-readable name.</param>
/// <param name="Type">Parameter value type.</param>
/// <param name="DefaultValue">Serialized default value.</param>
/// <param name="MinValue">Optional serialized lower bound.</param>
/// <param name="MaxValue">Optional serialized upper bound.</param>
/// <param name="Unit">Display unit.</param>
/// <param name="IsAutomatable">Whether automation is supported.</param>
/// <param name="AutomationMode">Supported automation mode.</param>
/// <param name="Options">Choice options, when applicable.</param>
/// <param name="Description">Human-readable description.</param>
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

/// <summary>Requests one module execution.</summary>
/// <param name="InputFilePath">Input file path.</param>
/// <param name="OutputFolder">Destination folder.</param>
/// <param name="ParameterValues">Serialized values keyed by parameter identifier.</param>
public sealed record StudioModuleRequest(
	string InputFilePath,
	string OutputFolder,
	IReadOnlyDictionary<string, string> ParameterValues);

/// <summary>Describes one output produced by a module.</summary>
/// <param name="Path">Output path.</param>
/// <param name="Kind">Logical output kind.</param>
/// <param name="Description">Human-readable description.</param>
public sealed record StudioModuleOutput(
	string Path,
	string Kind,
	string Description);

/// <summary>Reports the result of a module execution.</summary>
/// <param name="Succeeded">Whether execution succeeded.</param>
/// <param name="Message">Primary result message.</param>
/// <param name="Outputs">Produced outputs.</param>
/// <param name="Metadata">Additional result metadata.</param>
/// <param name="Warnings">Non-fatal warnings.</param>
public sealed record StudioModuleResult(
	bool Succeeded,
	string Message,
	IReadOnlyList<StudioModuleOutput> Outputs,
	IReadOnlyDictionary<string, string> Metadata,
	IReadOnlyList<string> Warnings);
