using Workbench.Data.Records;

namespace Workbench.Data;

/// <summary>Command-line smoke-test entry point for Workbench.Data.</summary>
public static class Program
{
	/// <summary>Runs the JSON repository smoke test.</summary>
	/// <param name="args">Optional storage-root argument.</param>
	/// <returns>Zero on success or two for invalid usage.</returns>
	public static async Task<int> Main(string[] args)
	{
		if (args.Length == 0 || args[0].Equals("smoke", StringComparison.OrdinalIgnoreCase))
		{
			return await RunSmokeAsync(args.Skip(1).ToArray());
		}

		Console.Error.WriteLine("Usage: dotnet Workbench.Data.dll smoke [storage-root]");
		return 2;
	}

	private static async Task<int> RunSmokeAsync(IReadOnlyList<string> args)
	{
		var root = args.Count > 0
			? Path.GetFullPath(args[0])
			: Path.Combine(Path.GetTempPath(), "MouthbreatherStudio.DataSmoke");

		var store = new JsonFileStore(root);
		var settings = new JsonRepository<WorkbenchSettingRecord>(store, "settings.json");
		var record = new WorkbenchSettingRecord("smoke.setting", "alive", DateTimeOffset.UtcNow);

		await settings.SaveAsync(record);
		var loaded = await settings.GetByIdAsync(record.Id);

		if (loaded is null || loaded.Value != "alive")
		{
			Console.Error.WriteLine("Data smoke failed: saved record could not be loaded.");
			return 1;
		}

		Console.WriteLine("Workbench.Data smoke passed.");
		Console.WriteLine($"Storage root: {root}");
		Console.WriteLine($"Settings file: {store.GetFilePath("settings.json")}");
		return 0;
	}
}
