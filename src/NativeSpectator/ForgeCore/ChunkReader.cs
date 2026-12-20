using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

#if FORGECORE_EXTERNAL
namespace ForgeReplay.CompatChunks;
#else
namespace ForgeCore;
#endif

public sealed class ChunkReader
{
	private readonly Stream _stream;

	private readonly List<ChunkInfo> _chunks = new List<ChunkInfo>();

	public uint FormatVersion { get; }

	public bool IsComplete { get; private set; }

	public long ReadableBytes { get; private set; }

	public bool HasInvalidChunk { get; private set; }

	public IReadOnlyList<ChunkInfo> Chunks => _chunks;

	internal ChunkReader(Stream stream, uint expectedFormatVersion)
	{
		_stream = stream ?? throw new ArgumentNullException("stream");
		Span<byte> span = stackalloc byte[12];
		if (ReadAt(0L, span) != 12 || ChunkLog.GetU32(span, 0) != 1196180294)
		{
			throw new ChunkLogFormatException("This file is not a chunk log.");
		}
		ushort u = ChunkLog.GetU16(span, 4);
		if (u != 2)
		{
			throw new ChunkLogFormatException("The chunk container version is " + u + ", this library reads " + (ushort)2 + ".");
		}
		FormatVersion = ChunkLog.GetU32(span, 8);
		if (FormatVersion != expectedFormatVersion)
		{
			throw new ChunkLogFormatException("The format version is " + FormatVersion + ", expected " + expectedFormatVersion + ".", FormatVersion);
		}
		if (!TryReadIndex())
		{
			Scan(12L);
		}
	}

	public void Refresh()
	{
		if (!IsComplete && !HasInvalidChunk && _stream.Length > ReadableBytes)
		{
			Scan(ReadableBytes);
		}
	}

	public byte[] Read(ChunkInfo chunk)
	{
		byte[] array = new byte[28];
		if (ReadAt(chunk.Offset, array) != array.Length || ChunkLog.GetU32(array, 0) != 1263421507)
		{
			throw new InvalidDataException("There is no chunk at offset " + chunk.Offset + ".");
		}
		uint u = ChunkLog.GetU32(array, 20);
		if (chunk.Offset + 28 + u > _stream.Length)
		{
			throw new InvalidDataException("The chunk at offset " + chunk.Offset + " is cut off.");
		}
		int num = (int)u;
		byte[] array2 = new byte[num];
		if (ReadAt(chunk.Offset + 28, array2) != num)
		{
			throw new InvalidDataException("The chunk at offset " + chunk.Offset + " is cut off.");
		}
		if (ChunkLog.GetU32(array, 24) != ChunkLog.Crc32(array2, ChunkLog.Crc32(array.AsSpan(0, 24))))
		{
			throw new InvalidDataException("The chunk at offset " + chunk.Offset + " fails its checksum.");
		}
		uint u2 = ChunkLog.GetU32(array, 16);
		if (u2 > 67108864)
		{
			throw new InvalidDataException("The chunk at offset " + chunk.Offset + " claims " + u2 + " bytes, over the limit.");
		}
		int num2 = (int)u2;
		if (ChunkLog.GetU16(array, 6) == 0)
		{
			if (num2 != num)
			{
				throw new InvalidDataException("The stored chunk at offset " + chunk.Offset + " has two lengths.");
			}
			return array2;
		}
		byte[] array3 = new byte[num2];
		if (!BrotliDecoder.TryDecompress(array2, array3, out var bytesWritten) || bytesWritten != num2)
		{
			throw new InvalidDataException("The chunk at offset " + chunk.Offset + " does not decompress to its length.");
		}
		return array3;
	}

	private int ReadAt(long offset, Span<byte> buffer)
	{
		if (offset < 0 || offset > _stream.Length)
		{
			return 0;
		}
		_stream.Position = offset;
		int i;
		int num;
		for (i = 0; i < buffer.Length; i += num)
		{
			num = _stream.Read(buffer.Slice(i));
			if (num == 0)
			{
				break;
			}
		}
		return i;
	}

	private bool TryReadIndex()
	{
		long length = _stream.Length;
		if (length < 32)
		{
			return false;
		}
		byte[] array = new byte[20];
		if (ReadAt(length - 20, array) != array.Length || ChunkLog.GetU32(array, 0) != 1481196358)
		{
			return false;
		}
		long u = (long)ChunkLog.GetU64(array, 4);
		uint u2 = ChunkLog.GetU32(array, 12);
		long num = (long)u2 * 24L;
		if (u < 12 || u + num + 20 != length)
		{
			return false;
		}
		byte[] array2 = new byte[num];
		if (ReadAt(u, array2) != array2.Length)
		{
			return false;
		}
		if (ChunkLog.GetU32(array, 16) != ChunkLog.Crc32(array2, ChunkLog.Crc32(array.AsSpan(0, 16))))
		{
			return false;
		}
		for (int i = 0; i < u2; i++)
		{
			int num2 = i * 24;
			_chunks.Add(new ChunkInfo(ChunkLog.GetU16(array2, num2 + 8), ChunkLog.GetU32(array2, num2 + 12), ChunkLog.GetU32(array2, num2 + 16), (long)ChunkLog.GetU64(array2, num2), (int)ChunkLog.GetU32(array2, num2 + 20)));
		}
		IsComplete = true;
		ReadableBytes = length;
		return true;
	}

	private void Scan(long offset)
	{
		byte[] array = new byte[28];
		byte[] array2 = new byte[65536];
		long length = _stream.Length;
		while (offset + 28 <= length && ReadAt(offset, array) == array.Length && ChunkLog.GetU32(array, 0) == 1263421507)
		{
			uint u = ChunkLog.GetU32(array, 20);
			if (offset + 28 + u > length)
			{
				break;
			}
			uint num = ChunkLog.Crc32(array.AsSpan(0, 24));
			bool flag = false;
			_stream.Position = offset + 28;
			long num2 = u;
			while (num2 > 0 && !flag)
			{
				int num3 = _stream.Read(array2, 0, (int)Math.Min(num2, array2.Length));
				if (num3 == 0)
				{
					flag = true;
					continue;
				}
				num = ChunkLog.Crc32(array2.AsSpan(0, num3), num);
				num2 -= num3;
			}
			if (flag)
			{
				break;
			}
			if (ChunkLog.GetU32(array, 24) != num)
			{
				HasInvalidChunk = true;
				break;
			}
			_chunks.Add(new ChunkInfo(ChunkLog.GetU16(array, 4), ChunkLog.GetU32(array, 8), ChunkLog.GetU32(array, 12), offset, (int)ChunkLog.GetU32(array, 16)));
			offset += 28 + u;
		}
		ReadableBytes = offset;
	}
}
