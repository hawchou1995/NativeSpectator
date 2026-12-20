using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

#if FORGECORE_EXTERNAL
namespace ForgeReplay.CompatChunks;
#else
namespace ForgeCore;
#endif

public sealed class ChunkWriter
{
	private readonly Stream _stream;

	private readonly List<ChunkInfo> _index = new List<ChunkInfo>();

	private byte[] _scratch = Array.Empty<byte>();

	private readonly byte[] _header = new byte[28];

	private long _end;

	private bool _finished;

	public long Length => _end;

	internal ChunkWriter(Stream stream, uint formatVersion)
	{
		_stream = stream ?? throw new ArgumentNullException("stream");
		Span<byte> span = stackalloc byte[12];
		ChunkLog.PutU32(span, 0, 1196180294u);
		ChunkLog.PutU16(span, 4, 2);
		ChunkLog.PutU16(span, 6, 0);
		ChunkLog.PutU32(span, 8, formatVersion);
		_stream.Write(span);
		_stream.Flush();
		_end = 12L;
	}

	private void Flush()
	{
		if (_stream is FileStream fileStream)
		{
			fileStream.Flush(flushToDisk: true);
		}
		else
		{
			_stream.Flush();
		}
	}

	public void Append(ushort type, uint startMs, uint endMs, ReadOnlySpan<byte> data)
	{
		if (_finished)
		{
			throw new InvalidOperationException("The log is finished.");
		}
		if (endMs < startMs)
		{
			throw new ArgumentException("A chunk's end is not before its start.");
		}
		int maxCompressedLength = BrotliEncoder.GetMaxCompressedLength(data.Length);
		if (_scratch.Length < maxCompressedLength)
		{
			_scratch = new byte[maxCompressedLength];
		}
		int bytesWritten;
		bool flag = BrotliEncoder.TryCompress(data, _scratch, out bytesWritten, 5, 22) && bytesWritten < data.Length;
		ReadOnlySpan<byte> readOnlySpan = (flag ? new ReadOnlySpan<byte>(_scratch, 0, bytesWritten) : data);
		ChunkLog.PutU32(_header, 0, 1263421507u);
		ChunkLog.PutU16(_header, 4, type);
		ChunkLog.PutU16(_header, 6, flag ? ((ushort)1) : ((ushort)0));
		ChunkLog.PutU32(_header, 8, startMs);
		ChunkLog.PutU32(_header, 12, endMs);
		ChunkLog.PutU32(_header, 16, (uint)data.Length);
		ChunkLog.PutU32(_header, 20, (uint)readOnlySpan.Length);
		ChunkLog.PutU32(_header, 24, ChunkLog.Crc32(readOnlySpan, ChunkLog.Crc32(_header.AsSpan(0, 24))));
		_stream.Write(_header);
		_stream.Write(readOnlySpan);
		Flush();
		_index.Add(new ChunkInfo(type, startMs, endMs, _end, data.Length));
		_end += 28 + readOnlySpan.Length;
	}

	public void Finish()
	{
		if (!_finished)
		{
			long end = _end;
			byte[] array = new byte[_index.Count * 24];
			for (int i = 0; i < _index.Count; i++)
			{
				ChunkInfo chunkInfo = _index[i];
				int num = i * 24;
				ChunkLog.PutU64(array, num, (ulong)chunkInfo.Offset);
				ChunkLog.PutU16(array, num + 8, chunkInfo.Type);
				ChunkLog.PutU16(array, num + 10, 0);
				ChunkLog.PutU32(array, num + 12, chunkInfo.StartMs);
				ChunkLog.PutU32(array, num + 16, chunkInfo.EndMs);
				ChunkLog.PutU32(array, num + 20, (uint)chunkInfo.RawLength);
			}
			byte[] array2 = new byte[20];
			ChunkLog.PutU32(array2, 0, 1481196358u);
			ChunkLog.PutU64(array2, 4, (ulong)end);
			ChunkLog.PutU32(array2, 12, (uint)_index.Count);
			ChunkLog.PutU32(array2, 16, ChunkLog.Crc32(array, ChunkLog.Crc32(array2.AsSpan(0, 16))));
			_stream.Write(array);
			_stream.Write(array2);
			Flush();
			_finished = true;
		}
	}
}
