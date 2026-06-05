using Workbench.Core.Plugins;

namespace Generated.CovenPlugins;

public sealed class SmokeGeneratedPluginPlugin : IMBSPlugin
{
	public MBSPluginManifest Manifest { get; } = new(
		"smoke.generated.plugin",
		"Smoke Generated Plugin",
		"A tiny generated IMBSPlugin used by the command-line smoke test.",
		"1.0.0",
		"smoke.generated.plugin",
		"Module",
		"Generated",
		500);
}