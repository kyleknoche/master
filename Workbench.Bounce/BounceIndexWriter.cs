using System.Text.Json;

namespace Workbench.Bounce;

/// <summary>Writes an indented JSON index for a bounce scan.</summary>
public sealed class BounceIndexWriter
{
	private readonly JsonSerializerOptions options = new()
	{
		WriteIndented = true,
	};

	/// <summary>Atomically writes the report as bounce-index.json.</summary>
	/// <param name="report">Scan report to serialize.</param>
	/// <param name="cancellationToken">Token used to cancel writing.</param>
	/// <returns>Written index path.</returns>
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
