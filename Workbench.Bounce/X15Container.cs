using System.Buffers.Binary;
using System.Text;

namespace Workbench.Bounce;

/// <summary>
/// Reads the block container that wraps Reason 11-era song files (magic <c>X15_FILE</c>).
/// The file is a small filesystem: a header, then fixed-size blocks, with a directory in
/// block 0 listing each stored entry and the (not necessarily contiguous) blocks it occupies.
/// </summary>
/// <remarks>
/// Layout as reverse-engineered from RealmSwitcher.reason (Reason 11.3.9), all integers big-endian:
/// <list type="bullet">
/// <item>0x00: 8-byte magic <c>X15_FILE</c>; 0x08: u32 block size; 0x0C: u32 length of the rest of the header.
/// Blocks start right after the header (0x10 + that length).</item>
/// <item>Directory block preamble: 12 bytes, not decoded.</item>
/// <item>Directory entries: <c>u32 id | u64 byteLength | u64 blockCount | u64 blockIndex[blockCount]</c>,
/// separated by <c>C0 CA C0 1A</c> and terminated by <c>C0 CA C0 1A B0 BA FE 77</c>.</item>
/// </list>
/// The remaining header fields (one appears to point at a backup directory block) are not decoded.
/// </remarks>
public sealed class X15Container : IDisposable
{
	/// <summary>Magic bytes at the start of an X15 container.</summary>
	public static ReadOnlySpan<byte> Magic => "X15_FILE"u8;

	private const uint EntrySeparator = 0xC0CAC01A;
	private const uint DirectoryTerminator = 0xB0BAFE77;
	private const int DirectoryPreambleLength = 12;
	private const int EntryHeaderLength = 20;

	private readonly FileStream stream;

	private X15Container(FileStream stream, int blockSize, long dataOffset, long blockCount, IReadOnlyList<X15ContainerEntry> entries)
	{
		this.stream = stream;
		BlockSize = blockSize;
		DataOffset = dataOffset;
		BlockCount = blockCount;
		Entries = entries;
	}

	/// <summary>Size of every data block in bytes.</summary>
	public int BlockSize { get; }

	/// <summary>File offset of block 0.</summary>
	public long DataOffset { get; }

	/// <summary>Number of whole blocks in the file.</summary>
	public long BlockCount { get; }

	/// <summary>Entries listed in the directory, in directory order.</summary>
	public IReadOnlyList<X15ContainerEntry> Entries { get; }

	/// <summary>Returns whether a file starts with the X15 container magic.</summary>
	/// <param name="filePath">File to check.</param>
	/// <returns>True when the file is an X15 container.</returns>
	public static bool IsX15File(string filePath)
	{
		using var file = File.OpenRead(filePath);
		Span<byte> head = stackalloc byte[8];
		return file.Read(head) == head.Length && head.SequenceEqual(Magic);
	}

	/// <summary>Opens an X15 container and reads its directory.</summary>
	/// <param name="filePath">Container file path.</param>
	/// <returns>The opened container; dispose it to release the file.</returns>
	/// <exception cref="InvalidDataException">The header or directory is not a valid X15 layout.</exception>
	public static X15Container Open(string filePath)
	{
		var file = File.OpenRead(filePath);
		try
		{
			var header = new byte[16];
			file.ReadExactly(header);
			if (!header.AsSpan(0, 8).SequenceEqual(Magic))
			{
				throw new InvalidDataException("Missing X15_FILE magic.");
			}

			var blockSize = (int)BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(8));
			var dataOffset = 16L + BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(12));
			if (blockSize <= 0 || dataOffset > file.Length)
			{
				throw new InvalidDataException($"Implausible X15 header: block size {blockSize}, data offset {dataOffset}.");
			}

			var blockCount = (file.Length - dataOffset) / blockSize;
			var directory = new byte[blockSize];
			file.Position = dataOffset;
			file.ReadExactly(directory, 0, (int)Math.Min(blockSize, file.Length - dataOffset));

			var entries = ReadDirectory(directory, blockSize, blockCount);
			return new X15Container(file, blockSize, dataOffset, blockCount, entries);
		}
		catch
		{
			file.Dispose();
			throw;
		}
	}

	/// <summary>Reads an entry's bytes by following its block list.</summary>
	/// <param name="entry">Entry to read.</param>
	/// <param name="maxBytes">Optional cap on how many leading bytes to return.</param>
	/// <returns>The entry's bytes, truncated to its declared length (or <paramref name="maxBytes"/>).</returns>
	public byte[] ReadEntry(X15ContainerEntry entry, long? maxBytes = null)
	{
		var length = Math.Min(entry.ByteLength, maxBytes ?? long.MaxValue);
		var buffer = new byte[length];
		var written = 0L;

		foreach (var block in entry.Blocks)
		{
			if (written >= length)
			{
				break;
			}

			var count = (int)Math.Min(BlockSize, length - written);
			stream.Position = DataOffset + block * BlockSize;
			stream.ReadExactly(buffer, (int)written, count);
			written += count;
		}

		return buffer;
	}

	/// <summary>Streams an entry's bytes in block-sized pieces without loading the whole entry.</summary>
	/// <param name="entry">Entry to read.</param>
	/// <param name="startOffset">Entry-relative offset to start from.</param>
	/// <returns>Successive byte segments, in entry order.</returns>
	public IEnumerable<ReadOnlyMemory<byte>> ReadEntrySegments(X15ContainerEntry entry, long startOffset = 0)
	{
		var buffer = new byte[BlockSize];
		var position = 0L;

		foreach (var block in entry.Blocks)
		{
			var count = (int)Math.Min(BlockSize, entry.ByteLength - position);
			if (count <= 0)
			{
				yield break;
			}

			if (position + count > startOffset)
			{
				stream.Position = DataOffset + block * BlockSize;
				stream.ReadExactly(buffer, 0, count);
				var skip = (int)Math.Max(0, startOffset - position);
				yield return buffer.AsMemory(skip, count - skip);
			}

			position += count;
		}
	}

	/// <inheritdoc />
	public void Dispose()
	{
		stream.Dispose();
	}

	private static List<X15ContainerEntry> ReadDirectory(byte[] directory, int blockSize, long blockCount)
	{
		var entries = new List<X15ContainerEntry>();
		var offset = DirectoryPreambleLength;

		while (offset + EntryHeaderLength <= directory.Length)
		{
			var span = directory.AsSpan(offset);
			var id = BinaryPrimitives.ReadUInt32BigEndian(span);
			var byteLength = (long)BinaryPrimitives.ReadUInt64BigEndian(span[4..]);
			var count = (long)BinaryPrimitives.ReadUInt64BigEndian(span[12..]);
			var listEnd = offset + EntryHeaderLength + count * 8;
			if (count < 0 || listEnd + 4 > directory.Length || count * blockSize < byteLength)
			{
				throw new InvalidDataException($"Directory entry at 0x{offset:X} is malformed (id {id}, {count} blocks, {byteLength} bytes).");
			}

			var blocks = new long[count];
			for (var index = 0; index < count; index++)
			{
				blocks[index] = (long)BinaryPrimitives.ReadUInt64BigEndian(span[(EntryHeaderLength + index * 8)..]);
				if (blocks[index] <= 0 || blocks[index] >= blockCount)
				{
					throw new InvalidDataException($"Directory entry {id} points at block {blocks[index]}, outside 1..{blockCount - 1}.");
				}
			}

			entries.Add(new X15ContainerEntry(id, byteLength, blocks));
			offset = (int)listEnd;

			if (BinaryPrimitives.ReadUInt32BigEndian(directory.AsSpan(offset)) != EntrySeparator)
			{
				throw new InvalidDataException($"Expected entry separator at directory offset 0x{offset:X}.");
			}

			offset += 4;
			if (offset + 4 <= directory.Length && BinaryPrimitives.ReadUInt32BigEndian(directory.AsSpan(offset)) == DirectoryTerminator)
			{
				return entries;
			}
		}

		throw new InvalidDataException("X15 directory has no terminator.");
	}
}

/// <summary>One entry in an X15 container directory.</summary>
/// <param name="Id">Entry id as stored in the directory (ids can have gaps).</param>
/// <param name="ByteLength">Entry length in bytes.</param>
/// <param name="Blocks">Block indexes holding the entry, in order.</param>
public sealed record X15ContainerEntry(
	uint Id,
	long ByteLength,
	IReadOnlyList<long> Blocks);
