namespace Workbench.Core.Plugins;

/// <summary>
/// Contract implemented by Mouthbreather Studio++ plugins.
/// </summary>
public interface IMBSPlugin
{
	/// <summary>
	/// Gets stable plugin metadata used by the host shell.
	/// </summary>
	MBSPluginManifest Manifest { get; }
}
