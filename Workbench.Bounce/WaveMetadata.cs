namespace Workbench.Bounce;

/// <summary>Describes the data layout of a Waveform Audio File Format (WAV) stream.</summary>
/// <param name="ChannelCount">Number of channels.</param>
/// <param name="SampleRate">Samples per second.</param>
/// <param name="BitsPerSample">Bit depth per sample.</param>
/// <param name="DataOffset">Byte offset of sample data.</param>
/// <param name="DataBytes">Number of sample-data bytes.</param>
/// <param name="FormatTag">WAV format tag.</param>
public sealed record WaveMetadata(
	int ChannelCount,
	int SampleRate,
	int BitsPerSample,
	long DataOffset,
	long DataBytes,
	ushort FormatTag)
{
	/// <summary>Calculates duration from sample-data bytes and format values.</summary>
	public TimeSpan Duration
	{
		get
		{
			var bytesPerSecond = SampleRate * ChannelCount * (BitsPerSample / 8.0);
			if (bytesPerSecond <= 0)
			{
				return TimeSpan.Zero;
			}

			return TimeSpan.FromSeconds(DataBytes / bytesPerSecond);
		}
	}
}
