namespace Workbench.Bounce;

public sealed record WaveMetadata(
	int ChannelCount,
	int SampleRate,
	int BitsPerSample,
	long DataOffset,
	long DataBytes,
	ushort FormatTag)
{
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
