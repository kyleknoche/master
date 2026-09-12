using System.Globalization;
using System.Text;

namespace Workbench.Bounce;

/// <summary>Writes measured bounce data as comma-separated values (CSV).</summary>
public sealed class BounceCsvWriter
{
	/// <summary>Writes one CSV row per discovered audio file.</summary>
	/// <param name="report">Scan report to write.</param>
	/// <param name="cancellationToken">Token used to cancel writing.</param>
	/// <returns>Written CSV path.</returns>
	public async Task<string> WriteAsync(BounceTargetReport report, CancellationToken cancellationToken = default)
	{
		var csvPath = Path.Combine(report.TargetPath, "bounce-analysis.csv");
		var builder = new StringBuilder();

		builder.AppendLine("id,role,file_name,analyst_file_name,duration_seconds,sample_rate,channels,bits_per_sample,size_bytes,peak,rms,rms_db,silence_percent,zero_crossing_rate,loudness_band,brightness_band,dynamics_band,content_fingerprint,full_path");

		foreach (var file in report.AudioFiles)
		{
			builder.AppendCsv(file.Id);
			builder.AppendCsv(file.Role);
			builder.AppendCsv(file.FileName);
			builder.AppendCsv(file.AnalystFileName);
			builder.AppendCsv(file.Duration.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture));
			builder.AppendCsv(file.SampleRate.ToString(CultureInfo.InvariantCulture));
			builder.AppendCsv(file.ChannelCount.ToString(CultureInfo.InvariantCulture));
			builder.AppendCsv(file.BitsPerSample.ToString(CultureInfo.InvariantCulture));
			builder.AppendCsv(file.SizeBytes.ToString(CultureInfo.InvariantCulture));
			builder.AppendCsv(file.Analysis.Peak.ToString("0.######", CultureInfo.InvariantCulture));
			builder.AppendCsv(file.Analysis.Rms.ToString("0.######", CultureInfo.InvariantCulture));
			builder.AppendCsv(file.Analysis.RmsDb.ToString("0.###", CultureInfo.InvariantCulture));
			builder.AppendCsv(file.Analysis.SilencePercent.ToString("0.###", CultureInfo.InvariantCulture));
			builder.AppendCsv(file.Analysis.ZeroCrossingRate.ToString("0.######", CultureInfo.InvariantCulture));
			builder.AppendCsv(file.Analysis.LoudnessBand);
			builder.AppendCsv(file.Analysis.BrightnessBand);
			builder.AppendCsv(file.Analysis.DynamicsBand);
			builder.AppendCsv(file.Analysis.ContentFingerprint);
			builder.AppendCsv(file.FullPath, endLine: true);
		}

		await File.WriteAllTextAsync(csvPath, builder.ToString(), cancellationToken);
		return csvPath;
	}
}

file static class CsvBuilderExtensions
{
	public static void AppendCsv(this StringBuilder builder, string value, bool endLine = false)
	{
		if (builder.Length > 0 && builder[^1] != '\n')
		{
			builder.Append(',');
		}

		builder.Append('"');
		builder.Append(value.Replace("\"", "\"\"", StringComparison.Ordinal));
		builder.Append('"');

		if (endLine)
		{
			builder.AppendLine();
		}
	}
}
