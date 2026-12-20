using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ForgeCore;
#if FORGECORE_EXTERNAL
using ChunkInfo = ForgeReplay.CompatChunks.ChunkInfo;
using ChunkLog = ForgeReplay.CompatChunks.ChunkLog;
using ChunkLogFormatException = ForgeReplay.CompatChunks.ChunkLogFormatException;
using ChunkReader = ForgeReplay.CompatChunks.ChunkReader;
using ChunkWriter = ForgeReplay.CompatChunks.ChunkWriter;
#endif

namespace ForgeReplay;

internal static class ReplayUpgrade
{
	private static readonly object Gate = new object();

	internal static void Upgrade(string path, uint version)
	{
		if ((version < 9 || version > 12) ? true : false)
		{
			throw new InvalidDataException("No converter is available for recording format " + version + ".");
		}
		lock (Gate)
		{
			string text = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
			try
			{
				DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(path);
				long length;
				using (FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
				{
					length = fileStream.Length;
					ChunkReader chunkReader;
					try
					{
						chunkReader = ChunkLog.Open(fileStream, version);
					}
					catch (ChunkLogFormatException ex) when (ex.FoundVersion == 13)
					{
						return;
					}
					if (chunkReader.HasInvalidChunk)
					{
						throw new InvalidDataException("A legacy chunk fails its checksum.");
					}
					if (chunkReader.Chunks.Count == 0 || chunkReader.Chunks[0].Type != 0)
					{
						throw new InvalidDataException("The old recording has no readable header.");
					}
					using FileStream fileStream2 = new FileStream(text, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
					ChunkWriter chunkWriter = ChunkLog.Create(fileStream2, 13u);
					foreach (ChunkInfo chunk in chunkReader.Chunks)
					{
						chunkWriter.Append(chunk.Type, chunk.StartMs, chunk.EndMs, Rewrite(chunkReader, chunk));
					}
					if (chunkReader.IsComplete)
					{
						chunkWriter.Finish();
					}
					else
					{
						fileStream.Position = chunkReader.ReadableBytes;
						fileStream.CopyTo(fileStream2);
						fileStream2.Flush(flushToDisk: true);
					}
					Verify(chunkReader, ChunkLog.Open(fileStream2, 13u));
				}
				if (new FileInfo(path).Length != length || File.GetLastWriteTimeUtc(path) != lastWriteTimeUtc)
				{
					throw new IOException("The recording changed during conversion.");
				}
				File.Move(text, path, overwrite: true);
			}
			finally
			{
				if (File.Exists(text))
				{
					File.Delete(text);
				}
			}
		}
	}

	private static bool Data(ChunkInfo chunk)
	{
		ushort type = chunk.Type;
		if ((uint)(type - 1) <= 1u)
		{
			return true;
		}
		return false;
	}

	private static byte[] Rewrite(ChunkReader old, ChunkInfo chunk)
	{
		ChunkReader old2 = old;
		byte[] body = old2.Read(chunk);
		if (body.Length != chunk.RawLength)
		{
			throw new InvalidDataException("A legacy chunk length disagrees with its index.");
		}
		if (!Data(chunk))
		{
			return body;
		}
		MemoryStream result = new MemoryStream();
		try
		{
			byte[] length = new byte[10];
			int copied = 0;
			SampleDecoder.EventSpans(body, body.Length, chunk.StartMs, delegate(int lengthAt, int end, Record record)
			{
				byte[] payload = record.Payload;
				int position = 0;
				byte[] array2;
				if (record.EventType == 98)
				{
					ulong num = Compact.ReadVar(payload, ref position);
					byte[] array = new byte[30];
					int position2 = 0;
					Compact.WriteVar(array, ref position2, ((num >> 2) & 1) + 1);
					Compact.WriteVar(array, ref position2, num >> 3);
					Compact.WriteVar(array, ref position2, num & 3);
					array2 = new byte[position2 + payload.Length - position];
					array.AsSpan(0, position2).CopyTo(array2);
					payload.AsSpan(position).CopyTo(array2.AsSpan(position2));
				}
				else if (old2.FormatVersion == 9 && record.EventType == 54)
				{
					array2 = AppendDefaults(payload, 2);
				}
				else
				{
					if (old2.FormatVersion >= 12 || record.EventType != 99 || !StartsModel(payload))
					{
						return;
					}
					array2 = AppendDefaults(payload, 1);
				}
				result.Write(body, copied, lengthAt - copied);
				int position3 = 0;
				Compact.WriteVar(length, ref position3, (ulong)array2.Length);
				result.Write(length, 0, position3);
				result.Write(array2);
				copied = end;
			});
			if (copied == 0)
			{
				return body;
			}
			result.Write(body, copied, body.Length - copied);
			return result.ToArray();
		}
		finally
		{
			if (result != null)
			{
				((IDisposable)result).Dispose();
			}
		}
	}

	private static bool StartsModel(byte[] payload)
	{
		int position = 0;
		Compact.ReadVar(payload, ref position);
		return Compact.ReadVar(payload, ref position) == 0;
	}

	private static byte[] AppendDefaults(byte[] payload, int count)
	{
		byte[] array = new byte[payload.Length + count];
		payload.CopyTo(array, 0);
		return array;
	}

	private static void Verify(ChunkReader old, ChunkReader current)
	{
		ChunkReader old2 = old;
		if (old2.IsComplete != current.IsComplete || current.HasInvalidChunk || old2.Chunks.Count != current.Chunks.Count)
		{
			throw new InvalidDataException("The converted recording has a different chunk table.");
		}
		SampleDecoder sampleDecoder = new SampleDecoder();
		SampleDecoder sampleDecoder2 = new SampleDecoder();
		List<Record> previousRecords = new List<Record>();
		int num = 0;
		foreach (ChunkInfo chunk3 in old2.Chunks)
		{
			ChunkInfo chunk2 = current.Chunks[num++];
			ushort type = chunk3.Type;
			uint startMs = chunk3.StartMs;
			uint endMs = chunk3.EndMs;
			ushort type2 = chunk2.Type;
			uint startMs2 = chunk2.StartMs;
			uint endMs2 = chunk2.EndMs;
			if (type != type2 || startMs != startMs2 || endMs != endMs2)
			{
				throw new InvalidDataException("The converted recording changed a chunk's type or time.");
			}
			byte[] array = old2.Read(chunk3);
			byte[] array2 = current.Read(chunk2);
			if (!Data(chunk3))
			{
				if (!array.AsSpan().SequenceEqual(array2))
				{
					throw new InvalidDataException("The converted recording changed a non-data chunk.");
				}
				if (chunk3.Type == 0)
				{
					ReplayHeader.Decode(array2);
				}
				if (chunk3.Type == 3)
				{
					RunSummary.Decode(array2);
				}
				continue;
			}
			previousRecords.Clear();
			sampleDecoder.Decode(array, chunk3.RawLength, chunk3.StartMs, chunk3.Type == 2, previousRecords.Add);
			int used = 0;
			sampleDecoder2.Decode(array2, chunk2.RawLength, chunk2.StartMs, chunk2.Type == 2, delegate(Record record)
			{
				if (used == previousRecords.Count || !Equivalent(old2.FormatVersion, previousRecords[used++], record))
				{
					throw new InvalidDataException("A converted record differs at " + record.TimeMs + " ms.");
				}
			});
			if (used == previousRecords.Count)
			{
				continue;
			}
			throw new InvalidDataException("The converted recording is missing records.");
		}
		Timeline timeline = new Timeline(old2, (ChunkInfo chunk) => Rewrite(old2, chunk));
		Timeline timeline2 = new Timeline(current);
		if (timeline.DurationMs != timeline2.DurationMs)
		{
			throw new InvalidDataException("The converted duration differs.");
		}
		List<Record> expected = new List<Record>();
		int mark = 0;
		long num2 = 0L;
		while (true)
		{
			uint num3 = (uint)Math.Min(num2 * 1000 / 60, timeline2.DurationMs);
			expected.Clear();
			mark = 0;
			timeline.Advance(num3, expected.Add, expected.Add);
			timeline2.Advance(num3, Match, Match);
			if (mark != expected.Count || !EqualStates(timeline.State, timeline2.State))
			{
				throw new InvalidDataException("The converted playback differs at " + num3 + " ms.");
			}
			if (num3 != timeline2.DurationMs)
			{
				num2++;
				continue;
			}
			break;
		}
		void Match(Record record)
		{
			if (mark == expected.Count || !SameRecord(expected[mark++], record))
			{
				throw new InvalidDataException("The converted playback differs at " + record.TimeMs + " ms.");
			}
		}
	}

	private static bool EqualStates(WorldState old, WorldState current)
	{
		if (old.Extras.Count != current.Extras.Count)
		{
			return false;
		}
		using Dictionary<StateKey, byte[]>.Enumerator enumerator2 = current.Extras.GetEnumerator();
		foreach (var (stateKey2, array2) in old.Extras)
		{
			enumerator2.MoveNext();
			if (stateKey2 != enumerator2.Current.Key || !array2.AsSpan().SequenceEqual(enumerator2.Current.Value))
			{
				return false;
			}
		}
		return true;
	}

	private static bool SameRecord(Record a, Record b)
	{
		if (a with
		{
			Payload = null
		} == b with
		{
			Payload = null
		})
		{
			return a.Payload.AsSpan().SequenceEqual(b.Payload);
		}
		return false;
	}

	private static bool Equivalent(uint version, Record previous, Record next)
	{
		if (previous with
		{
			Payload = null
		} != next with
		{
			Payload = null
		})
		{
			return false;
		}
		byte[] payload = previous.Payload;
		byte[] payload2 = next.Payload;
		if (payload == null || payload2 == null)
		{
			return payload == payload2;
		}
		if (next.EventType == 98)
		{
			int position = 0;
			ulong num = Compact.ReadVar(payload, ref position);
			PayloadReader payloadReader = new PayloadReader(payload2);
			ShownPoseRecord shownPoseRecord = ShownCodec.ReadPose(payloadReader);
			int position2 = 0;
			for (int i = 0; i < 3; i++)
			{
				Compact.ReadVar(payload2, ref position2);
			}
			if (payloadReader.AtEnd && (ulong)shownPoseRecord.Id == num / 8 && shownPoseRecord.Anchor == 1 + num / 4 % 2 && (ulong)shownPoseRecord.Track == num % 4)
			{
				return payload.AsSpan(position).SequenceEqual(payload2.AsSpan(position2));
			}
			return false;
		}
		if (payload.AsSpan().SequenceEqual(payload2))
		{
			return true;
		}
		if (version == 9 && next.EventType == 54)
		{
			PayloadReader payloadReader2 = new PayloadReader(payload);
			payloadReader2.U();
			payloadReader2.S();
			payloadReader2.S();
			if (payloadReader2.AtEnd)
			{
				return HasDefaults(payload, payload2, 2);
			}
			return false;
		}
		if (version < 12 && next.EventType == 99)
		{
			PayloadReader payloadReader3 = new PayloadReader(payload2);
			ShownModelRecord shownModelRecord = ShownCodec.ReadModel(payloadReader3);
			if (payloadReader3.AtEnd && shownModelRecord.Phase == 0 && shownModelRecord.Follows == -1)
			{
				return HasDefaults(payload, payload2, 1);
			}
			return false;
		}
		return false;
	}

	private static bool HasDefaults(byte[] old, byte[] current, int count)
	{
		if (current.Length == old.Length + count && old.AsSpan().SequenceEqual(current.AsSpan(0, old.Length)))
		{
			return current.Skip(old.Length).All((byte value) => value == 0);
		}
		return false;
	}
}
