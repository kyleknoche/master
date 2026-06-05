using System.Text.Json;

namespace Workbench.Bounce;

public sealed class BounceIndexWriter
{
	private readonly JsonSerializerOptions options = new()
	{
		WriteIndented = true,
	};

	public async Task<string> WriteAsync(BounceTargetReport report, CancellationToken cancellationToken = default)
	{
		var indexPath = Path.Combine(report.TargetPath, "bounce-index.json");
		var tempPath = $"{indexPath}.{Guid.NewGuid():N}.tmp";

		await using (var stream = File.Create(tempPath))
		{
			await JsonSerializer.SerializeAsync(stream, report, options, cancellationToken);
			await stream.FlushAsync(cancellationToken);
		}

		if (File.Exists(indexPath))
		{
			File.Replace(tempPath, indexPath, null);
		}
		else
		{
			File.Move(tempPath, indexPath);
		}

		return indexPath;
	}
}
