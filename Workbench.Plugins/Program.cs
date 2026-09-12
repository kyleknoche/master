namespace Workbench.Plugins;

using Workbench.Core.Plugins;

/// <summary>Command-line entry point for plugin scan and file-module operations.</summary>
public static class Program
{
	/// <summary>Dispatches scan, explicit-file scan, and module commands.</summary>
	/// <param name="args">Command-line arguments.</param>
	/// <returns>Process exit code.</returns>
	public static int Main(string[] args)
	{
		if (args.Length == 0)
		{
			PrintUsage();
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

		if (args[0].Equals("run-file", StringComparison.OrdinalIgnoreCase) && args.Length >= 4)
		{
			return RunFileModule(args[1], args[2], args[3], args.Skip(4));
		}

		PrintUsage();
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
			if (slot.Plugin is IStudioFileModule fileModule)
			{
				Console.WriteLine($"   File module parameters: {fileModule.Parameters.Count}");
				foreach (var parameter in fileModule.Parameters)
				{
					var automation = parameter.IsAutomatable ? parameter.AutomationMode.ToString() : "No";
					var range = string.IsNullOrWhiteSpace(parameter.MinValue) && string.IsNullOrWhiteSpace(parameter.MaxValue)
						? string.Empty
						: $" [{parameter.MinValue}..{parameter.MaxValue}]";
					Console.WriteLine($"      {parameter.Id} {parameter.Type} default={parameter.DefaultValue}{range} auto={automation}");
				}
			}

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

	private static int RunFileModule(string pluginDll, string inputFile, string outputFolder, IEnumerable<string> parameterArgs)
	{
		var report = new PluginRuntime().ScanAndMountFiles("run-file", [pluginDll]);
		var slot = report.Slots.FirstOrDefault(item => item.Plugin is IStudioFileModule);
		if (slot?.Plugin is not IStudioFileModule fileModule)
		{
			PrintReport(report);
			Console.Error.WriteLine("No IStudioFileModule was found in the supplied DLL.");
			return 1;
		}

		var parameters = ParseParameterValues(parameterArgs);
		var result = fileModule.Run(new StudioModuleRequest(inputFile, outputFolder, parameters));
		Console.WriteLine(result.Message);
		foreach (var output in result.Outputs)
		{
			Console.WriteLine($"{output.Kind}: {output.Path}");
			Console.WriteLine($"   {output.Description}");
		}

		foreach (var warning in result.Warnings)
		{
			Console.WriteLine($"WARNING: {warning}");
		}

		return result.Succeeded ? 0 : 1;
	}

	private static IReadOnlyDictionary<string, string> ParseParameterValues(IEnumerable<string> parameterArgs)
	{
		var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (var arg in parameterArgs)
		{
			var index = arg.IndexOf('=');
			if (index <= 0)
			{
				continue;
			}

			values[arg[..index]] = arg[(index + 1)..];
		}

		return values;
	}

	private static void PrintUsage()
	{
		Console.Error.WriteLine("Usage: dotnet Workbench.Plugins.dll scan <plugin-folder>");
		Console.Error.WriteLine("   or: dotnet Workbench.Plugins.dll scan-file <plugin-dll> [plugin-dll...]");
		Console.Error.WriteLine("   or: dotnet Workbench.Plugins.dll run-file <plugin-dll> <input-file> <output-folder> [param=value...]");
	}
}
