using System.Text;

namespace Workbench.Bounce;

/// <summary>Reads RIFF/WAVE format and data-chunk metadata.</summary>
public sealed class WaveMetadataReader
{
	/// <summary>Reads WAV metadata from a file.</summary>
	/// <param name="filePath">WAV file path.</param>
	/// <returns>Format and data layout metadata.</returns>
	/// <exception cref="InvalidDataException">Thrown when the file is not a valid WAV or lacks required chunks.</exception>
	public WaveMetadata Read(string filePath)
	{
		using var stream = File.OpenRead(filePath);
		using var reader = new BinaryReader(stream, Encoding.ASCII, leaveOpen: false);

		var riff = ReadAscii(reader, 4);
		reader.ReadUInt32();
		var wave = ReadAscii(reader, 4);

		if (riff != "RIFF" || wave != "WAVE")
		{
			throw new InvalidDataException("File is not a RIFF/WAVE file.");
		}

		int? channels = null;
		int? sampleRate = null;
		int? bitsPerSample = null;
		ushort? formatTag = null;
		long? dataOffset = null;
		long? dataBytes = null;

		while (stream.Position + 8 <= stream.Length)
		{
			var chunkId = ReadAscii(reader, 4);
			var chunkSize = reader.ReadUInt32();
			var chunkStart = stream.Position;

			if (chunkId == "fmt ")
			{
				formatTag = reader.ReadUInt16();
				channels = reader.ReadUInt16();
				sampleRate = (int)reader.ReadUInt32();
				reader.ReadUInt32();
				reader.ReadUInt16();
				bitsPerSample = reader.ReadUInt16();
			}
			else if (chunkId == "data")
			{
				dataOffset = stream.Position;
				dataBytes = chunkSize;
			}

			stream.Position = chunkStart + chunkSize + (chunkSize % 2);
		}

		if (channels is null || sampleRate is null || bitsPerSample is null || dataOffset is null || dataBytes is null || formatTag is null)
		{
			throw new InvalidDataException("WAV file is missing fmt or data metadata.");
		}

		return new WaveMetadata(channels.Value, sampleRate.Value, bitsPerSample.Value, dataOffset.Value, dataBytes.Value, formatTag.Value);
	}

	private static string ReadAscii(BinaryReader reader, int byteCount)
	{
		return Encoding.ASCII.GetString(reader.ReadBytes(byteCount));
	}
}
