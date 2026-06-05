namespace Workbench.Bounce;

public sealed class BounceCopyManager
{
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
