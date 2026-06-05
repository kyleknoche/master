namespace Workbench.Build;

public sealed record CovenBuildResult(
	bool Succeeded,
	int ExitCode,
	CovenBuildPlan Plan,
	string? CompiledDllPath,
	IReadOnlyList<string> Diagnostics);
