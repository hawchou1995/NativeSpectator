using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using ForgeCore;
#if FORGECORE_EXTERNAL
using ChunkInfo = ForgeReplay.CompatChunks.ChunkInfo;
using ChunkReader = ForgeReplay.CompatChunks.ChunkReader;
#endif

namespace ForgeReplay;

internal sealed class Timeline
{
	private readonly ChunkReader _reader;

	private readonly Func<ChunkInfo, byte[]> _read;

	private readonly List<int> _data = new List<int>();

	private readonly SampleDecoder _decoder = new SampleDecoder();

	private int _next;

	private List<Record>? _records;

	private int _cursor;

	private readonly List<(int Block, Record Record)> _lasting = new List<(int, Record)>();

	private int _scanned;

	private const int CachedBlocks = 20;

	private readonly Dictionary<int, List<Record>> _blocks = new Dictionary<int, List<Record>>();

	private readonly List<int> _recent = new List<int>();

	private readonly Stack<List<Record>> _spare = new Stack<List<Record>>();

	private int _decodedTo = -1;

	internal const uint MaxStepMs = 250u;

	private int _indexed;

	internal WorldState State { get; } = new WorldState();

	internal ulong GoneData { get; private set; }

	internal uint DurationMs { get; private set; }

	internal bool Finished { get; private set; }

	internal uint PositionMs { get; private set; }

	internal Timeline(ChunkReader reader, Func<ChunkInfo, byte[]>? read = null)
	{
		_reader = reader;
		_read = read ?? new Func<ChunkInfo, byte[]>(reader.Read);
		IndexChunks();
		Seek(0u);
	}

	internal void Refresh()
	{
		_reader.Refresh();
		IndexChunks();
	}

	private void IndexChunks()
	{
		IReadOnlyList<ChunkInfo> chunks = _reader.Chunks;
		while (_indexed < chunks.Count)
		{
			ChunkInfo chunkInfo = chunks[_indexed];
			if (chunkInfo.Type == 3)
			{
				Finished = true;
			}
			if (chunkInfo.Type == 1 || chunkInfo.Type == 2)
			{
				_data.Add(_indexed);
				DurationMs = Math.Max(DurationMs, chunkInfo.EndMs);
			}
			_indexed++;
		}
		Finished |= _reader.IsComplete;
	}

	internal static bool IsStateEvent(ushort kind)
	{
		switch (kind)
		{
		case 20:
		case 21:
		case 22:
		case 25:
		case 27:
		case 32:
		case 34:
		case 42:
		case 43:
		case 44:
		case 48:
		case 58:
		case 59:
		case 60:
		case 61:
			return true;
		default:
			return false;
		}
	}

	internal void Seek(uint timeMs)
	{
		timeMs = Math.Min(timeMs, DurationMs);
		int num = 0;
		for (int i = 0; i < _data.Count; i++)
		{
			ChunkInfo chunkInfo = _reader.Chunks[_data[i]];
			if (chunkInfo.StartMs > timeMs)
			{
				break;
			}
			if (chunkInfo.Type == 2)
			{
				num = i;
			}
		}
		State.Clear();
		while (_scanned < num)
		{
			ChunkInfo arg = _reader.Chunks[_data[_scanned]];
			byte[] array = _read(arg);
			SampleDecoder.Events(array, array.Length, arg.StartMs, delegate(Record record)
			{
				if (Lasting(record.EventType))
				{
					_lasting.Add((_scanned, record));
				}
			});
			_scanned++;
		}
		foreach (var (num2, r) in _lasting)
		{
			if (num2 >= num)
			{
				break;
			}
			Apply(r, null);
		}
		_next = num;
		_records = null;
		_cursor = 0;
		PositionMs = ((_data.Count != 0) ? _reader.Chunks[_data[num]].StartMs : 0u);
		Advance(timeMs, null);
	}

	private static void Keep(Dictionary<StateKey, byte[]> table, StateKey id, byte[] payload)
	{
		if (EventKind.Ends(id.Kind, payload))
		{
			table.Remove(id);
		}
		else
		{
			table[id] = payload;
		}
	}

	private static bool Lasting(ushort kind)
	{
		if (kind == 2 || kind == 4 || kind == 26)
		{
			return true;
		}
		return false;
	}

	internal void AdoptLasting(Timeline read)
	{
		if (read._scanned > _scanned)
		{
			_lasting.Clear();
			_lasting.AddRange(read._lasting);
			_scanned = read._scanned;
		}
	}

	private List<Record> Decode(int index)
	{
		if (_blocks.TryGetValue(index, out List<Record> value))
		{
			Touch(index);
			return value;
		}
		if (_reader.Chunks[_data[index]].Type != 2 && _decodedTo != index - 1)
		{
			int i = index - 1;
			while (i > 0 && _reader.Chunks[_data[i]].Type != 2)
			{
				i--;
			}
			for (; i < index; i++)
			{
				List<Record> records = DecodeBlock(i);
				if (_blocks.ContainsKey(i))
				{
					Recycle(records);
				}
				else
				{
					Store(i, records);
				}
			}
		}
		List<Record> list = DecodeBlock(index);
		Store(index, list);
		return list;
	}

	private List<Record> DecodeBlock(int index)
	{
		ChunkInfo arg = _reader.Chunks[_data[index]];
		List<Record> list = ((_spare.Count > 0) ? _spare.Pop() : new List<Record>());
		byte[] array = _read(arg);
		_decoder.Decode(array, array.Length, arg.StartMs, arg.Type == 2, list.Add);
		_decodedTo = index;
		return list;
	}

	private void Touch(int index)
	{
		_recent.Remove(index);
		_recent.Add(index);
	}

	private void Store(int index, List<Record> records)
	{
		_blocks[index] = records;
		_recent.Add(index);
		int num = 0;
		while (_blocks.Count > 20 && num < _recent.Count - 1)
		{
			List<Record> list = _blocks[_recent[num]];
			if (list == _records)
			{
				num++;
				continue;
			}
			_blocks.Remove(_recent[num]);
			_recent.RemoveAt(num);
			Recycle(list);
		}
	}

	private void Recycle(List<Record> records)
	{
		records.Clear();
		_spare.Push(records);
	}

	private void Note(int index, List<Record> records)
	{
		if (index != _scanned)
		{
			return;
		}
		foreach (Record record in records)
		{
			if (record.Kind == RecordKind.Event && Lasting(record.EventType))
			{
				_lasting.Add((index, record));
			}
		}
		_scanned++;
	}

	internal void Advance(uint timeMs, Action<Record>? onEvent, Action<Record>? onSample = null)
	{
		timeMs = Math.Min(timeMs, DurationMs);
		while (true)
		{
			if (_records == null || _cursor >= _records.Count)
			{
				if (_next >= _data.Count || (_reader.Chunks[_data[_next]].StartMs > timeMs && _records != null))
				{
					break;
				}
				List<Record> records = Decode(_next);
				Note(_next, records);
				_records = records;
				_cursor = 0;
				_next++;
				continue;
			}
			Record sample = _records[_cursor];
			if (sample.TimeMs > timeMs)
			{
				break;
			}
			_cursor++;
			Apply(sample, onEvent);
			if (sample.Kind == RecordKind.Sample)
			{
				FindNext(in sample);
				onSample?.Invoke(sample);
			}
		}
		PositionMs = Math.Max(PositionMs, timeMs);
	}

	private void FindNext(in Record sample)
	{
		ref Pose reference = ref State.Poses[sample.Entity];
		reference.HasNext = false;
		uint num = sample.TimeMs + 250;
		if (!Scan(_records, _cursor, sample.Entity, num, ref reference) && _next < _data.Count && _reader.Chunks[_data[_next]].StartMs <= num)
		{
			Scan(Decode(_next), 0, sample.Entity, num, ref reference);
		}
	}

	private static bool Scan(List<Record> records, int from, int entity, uint until, ref Pose pose)
	{
		Span<Record> span = CollectionsMarshal.AsSpan(records);
		for (int i = from; i < span.Length; i++)
		{
			ref Record reference = ref span[i];
			if (reference.TimeMs > until)
			{
				return true;
			}
			if (reference.Kind == RecordKind.Sample)
			{
				if (reference.Entity == entity)
				{
					pose.NextMs = reference.TimeMs;
					pose.NextX = reference.X;
					pose.NextY = reference.Y;
					pose.NextZ = reference.Z;
					pose.NextQx = reference.Qx;
					pose.NextQy = reference.Qy;
					pose.NextQz = reference.Qz;
					pose.NextQw = reference.Qw;
					pose.HasNext = reference.TimeMs > pose.TimeMs;
					return true;
				}
			}
			else if (reference.EventType == 2 && (int)PayloadReader.Over(reference.Payload).U() == entity)
			{
				return true;
			}
		}
		return false;
	}

	private void Apply(Record r, Action<Record>? onEvent)
	{
		if (r.Kind == RecordKind.Sample)
		{
			ref Pose reference = ref State.Poses[r.Entity];
			reference.TimeMs = r.TimeMs;
			reference.X = r.X;
			reference.Y = r.Y;
			reference.Z = r.Z;
			reference.Qx = r.Qx;
			reference.Qy = r.Qy;
			reference.Qz = r.Qz;
			reference.Qw = r.Qw;
			reference.State = r.State;
			reference.Present = true;
			return;
		}
		byte[] payload = r.Payload;
		switch (r.EventType)
		{
		case 98:
		{
			PoseTrackId poseTrackId = ShownCodec.ReadPoseIdentity(PayloadReader.Over(payload));
			Keep(State.Extras, poseTrackId.State, payload);
			onEvent?.Invoke(r);
			return;
		}
		case 1:
		{
			PayloadReader payloadReader6 = PayloadReader.Over(payload);
			int key2 = (int)payloadReader6.U();
			ulong item4 = payloadReader6.U();
			ulong item5 = payloadReader6.U();
			payloadReader6.Pos();
			bool num6 = !State.Enemies.ContainsKey(key2);
			State.Enemies[key2] = (item4, item5, (float)payloadReader6.U() / 10f);
			if (num6)
			{
				onEvent?.Invoke(r);
			}
			return;
		}
		case 2:
		{
			int num3 = (int)PayloadReader.Over(payload).U();
			GoneData = (State.Enemies.TryGetValue(num3, out (ulong, ulong, float) value) ? value.Item1 : 0);
			onEvent?.Invoke(r);
			State.Enemies.Remove(num3);
			State.Extras.Remove((Kind: (ushort)69, Key: (ulong)num3));
			State.Extras.Remove((Kind: (ushort)71, Key: (ulong)num3));
			State.Extras.Remove((Kind: (ushort)92, Key: (ulong)num3));
			State.Poses[num3] = default(Pose);
			State.EnemyLocomotion[num3] = 0;
			State.LimbsGone[num3] = 0uL;
			return;
		}
		case 4:
		{
			PayloadReader payloadReader2 = PayloadReader.Over(payload);
			int num2 = (int)payloadReader2.U();
			if ((uint)num2 < 4096u)
			{
				State.LimbsGone[num2] |= WorldState.LimbBit(payloadReader2.U());
			}
			onEvent?.Invoke(r);
			return;
		}
		case 26:
		{
			PayloadReader payloadReader5 = PayloadReader.Over(payload);
			uint itemId = (uint)payloadReader5.U();
			(float X, float Y, float Z) tuple = payloadReader5.Pos();
			float item = tuple.X;
			float item2 = tuple.Y;
			float item3 = tuple.Z;
			uint mode = (uint)payloadReader5.U();
			ulong key = payloadReader5.U();
			State.ItemSpawns.Add(new ItemSpawned(r.TimeMs, itemId, item, item2, item3, mode, key, payloadReader5.U() == 1));
			onEvent?.Invoke(r);
			return;
		}
		case 51:
		{
			PayloadReader payloadReader7 = PayloadReader.Over(payload);
			int num7 = (int)payloadReader7.U();
			if ((uint)num7 < 4096u)
			{
				State.EnemyLocomotion[num7] = (byte)payloadReader7.U();
			}
			onEvent?.Invoke(r);
			return;
		}
		case 10:
			State.PlayerStatus[(int)PayloadReader.Over(payload).U() & 3] = payload;
			onEvent?.Invoke(r);
			return;
		case 55:
		{
			PayloadReader payloadReader4 = PayloadReader.Over(payload);
			int num5 = (int)payloadReader4.U() & 3;
			State.PlayerKits[num5] = PlayerKit.Read(payloadReader4);
			onEvent?.Invoke(r);
			return;
		}
		case 54:
		{
			PayloadReader payloadReader3 = PayloadReader.Over(payload);
			int num4 = (int)payloadReader3.U() & 3;
			State.PlayerForward[num4] = (float)payloadReader3.S() * 0.05f;
			State.PlayerRight[num4] = (float)payloadReader3.S() * 0.05f;
			State.PlayerCrouch[num4] = (float)payloadReader3.U() * 0.05f;
			State.PlayerAimPitch[num4] = (float)payloadReader3.S() * 0.05f;
			return;
		}
		case 45:
		{
			PayloadReader payloadReader = PayloadReader.Over(payload);
			int num = (int)payloadReader.U();
			if (num <= 3 && payloadReader.U() != 1)
			{
				State.Poses[num] = default(Pose);
				State.PlayerForward[num] = 0f;
				State.PlayerRight[num] = 0f;
			}
			break;
		}
		}
		if (IsStateEvent(r.EventType))
		{
			Keep(State.Objects, (Kind: r.EventType, Key: PayloadReader.Over(payload).U()), payload);
		}
		else if (EventKind.IsExtraState(r.EventType))
		{
			Keep(State.Extras, (Kind: r.EventType, Key: PayloadReader.Over(payload).U()), payload);
		}
		onEvent?.Invoke(r);
	}
}
