using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeAudio;

internal sealed class PointSoundPool
{
	private sealed class Entry
	{
		internal CellSoundPlayer Player;

		internal Vector3 Position;

		internal long Used;
	}

	internal const int Capacity = 32;

	internal const float ReuseRadius = 1f;

	private readonly List<Entry> _entries = new List<Entry>();

	private CellSoundPlayer? _global;

	private long _clock;

	internal int Count => _entries.Count;

	internal uint Play(uint sound, Vector3 position)
	{
		Entry entry = Nearest(position);
		if (entry != null)
		{
			entry.Position = position;
		}
		else
		{
			if (_entries.Count >= 32)
			{
				Entry entry2 = _entries[0];
				foreach (Entry entry3 in _entries)
				{
					if (entry3.Used < entry2.Used)
					{
						entry2 = entry3;
					}
				}
				_entries.Remove(entry2);
				entry2.Player.Recycle();
			}
			entry = new Entry
			{
				Player = new CellSoundPlayer(position),
				Position = position
			};
			_entries.Add(entry);
		}
		entry.Used = ++_clock;
		return entry.Player.Post(sound, position);
	}

	internal uint PlayGlobal(uint sound)
	{
		return (_global ?? (_global = new CellSoundPlayer(default(Vector3)))).Post(sound);
	}

	internal int Stop(uint sound)
	{
		foreach (Entry entry in _entries)
		{
			entry.Player.Post(sound, entry.Position);
		}
		if (_global != null)
		{
			_global.Post(sound);
		}
		return _entries.Count + ((_global != null) ? 1 : 0);
	}

	internal void Clear()
	{
		List<Exception> list = null;
		foreach (Entry entry in _entries)
		{
			try
			{
				entry.Player.Recycle();
			}
			catch (Exception item)
			{
				(list ?? (list = new List<Exception>())).Add(item);
			}
		}
		_entries.Clear();
		if (_global != null)
		{
			try
			{
				_global.Recycle();
			}
			catch (Exception item2)
			{
				(list ?? (list = new List<Exception>())).Add(item2);
			}
			_global = null;
		}
		if (list != null)
		{
			throw new AggregateException("point-sound-cleanup-failed", list);
		}
	}

	private Entry? Nearest(Vector3 position)
	{
		Entry result = null;
		float num = 1f;
		foreach (Entry entry in _entries)
		{
			float num2 = Vec.SqrLength(entry.Position - position);
			if (!(num2 > num))
			{
				result = entry;
				num = num2;
			}
		}
		return result;
	}
}
