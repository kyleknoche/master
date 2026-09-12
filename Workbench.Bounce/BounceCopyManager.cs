namespace Workbench.Bounce;

/// <summary>Copies scanned audio files into a normalized analyst-output folder.</summary>
public sealed class BounceCopyManager
{
	/// <summary>Copies each file using its generated analyst filename.</summary>
	/// <param name="report">Scan report containing source files.</param>
	/// <param name="cancellationToken">Token used to cancel copying.</param>
	/// <returns>Output folder path.</returns>
	public async Task<string> CopyRenamedAsync(BounceTargetReport report, CancellationToken cancellationToken = default)
	{
		var copyRoot = Path.Combine(report.TargetPath, "mbpers-audio-analyst-renamed");
		Directory.CreateDirectory(copyRoot);

		foreach (var file in report.AudioFiles)
		{
			var destinationPath = Path.Combine(copyRoot, file.AnalystFileName);
			await CopyFileAsync(file.FullPath, destinationPath, cancellationToken);
			File.SetLastWriteTimeUtc(destinationPath, file.LastModifiedUtc.UtcDateTime);
		}

		return copyRoot;
	}

	private static async Task CopyFileAsync(string sourcePath, string destinationPath, CancellationToken cancellationToken)
	{
		await using var source = File.Open(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read);
		await using var destination = File.Open(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
		await source.CopyToAsync(destination, cancellationToken);
	}
}
