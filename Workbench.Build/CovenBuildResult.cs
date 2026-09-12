namespace Workbench.Build;

/// <summary>Reports the result of a generated artifact build.</summary>
/// <param name="Succeeded">Whether build and DLL discovery succeeded.</param>
/// <param name="ExitCode">Process exit code.</param>
/// <param name="Plan">Plan used by the build.</param>
/// <param name="CompiledDllPath">Located DLL path, when successful.</param>
/// <param name="Diagnostics">Compiler and build diagnostics.</param>
public sealed record CovenBuildResult(
	bool Succeeded,
	int ExitCode,
	CovenBuildPlan Plan,
	string? CompiledDllPath,
	IReadOnlyList<string> Diagnostics);
