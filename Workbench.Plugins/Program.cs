namespace Workbench.Plugins;

public static class Program
{
	public static int Main(string[] args)
	{
		if (args.Length == 0)
		{
			Console.Error.WriteLine("Usage: dotnet Workbench.Plugins.dll scan <plugin-folder>");
			return 2;
		}

		if (args[0].Equals("scan", StringComparison.OrdinalIgnoreCase) && args.Length >= 2)
		{
			return RunScan(args[1]);
		}

		if (args[0].Equals("scan-file", StringComparison.OrdinalIgnoreCase) && args.Length >= 2)
		{
			return RunScanFile(args.Skip(1).ToArray());
		}

		Console.Error.WriteLine("Usage: dotnet Workbench.Plugins.dll scan <plugin-folder>");
		Console.Error.WriteLine("   or: dotnet Workbench.Plugins.dll scan-file <plugin-dll> [plugin-dll...]");
		return 2;
	}

	private static int RunScan(string pluginFolder)
	{
		var report = new PluginRuntime().ScanAndMount(pluginFolder);
		return PrintReport(report);
	}

	private static int RunScanFile(IReadOnlyList<string> dllPaths)
	{
		var report = new PluginRuntime().ScanAndMountFiles("explicit-file-scan", dllPaths);
		return PrintReport(report);
	}

	private static int PrintReport(PluginLoadReport report)
	{
		Console.WriteLine($"Source folder: {report.SourceFolder}");
		Console.WriteLine($"Mounted slots: {report.Slots.Count}");

		foreach (var slot in report.Slots)
		{
			Console.WriteLine($"{slot.SlotNumber:00} {slot.State} {slot.DeviceId} {slot.DisplayName}");
			Console.WriteLine($"   DLL: {slot.SourceAssemblyPath}");
			Console.WriteLine($"   Route: {slot.RouteKind}:{slot.RouteKey}");
			if (!string.IsNullOrWhiteSpace(slot.ErrorMessage))
			{
				Console.WriteLine($"   Error: {slot.ErrorMessage}");
			}
		}

		foreach (var error in report.Errors)
		{
			Console.WriteLine($"ERROR {error.State}: {error.SourceAssemblyPath} - {error.Message}");
		}

		return report.Errors.Count == 0 ? 0 : 1;
	}
}
