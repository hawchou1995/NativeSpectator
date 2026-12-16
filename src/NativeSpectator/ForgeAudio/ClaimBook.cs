using System;
using System.Collections.Generic;

namespace ForgeAudio;

internal sealed class ClaimBook<T> where T : class
{
	internal sealed class Entry
	{
		internal readonly T Owner;

		internal readonly int Kinds;

		internal readonly int Priority;

		internal readonly long Order;

		internal IntPtr[] Pointers = Array.Empty<IntPtr>();

		internal bool Live;

		internal Entry(T owner, int kinds, int priority, long order)
		{
			Owner = owner;
			Kinds = kinds;
			Priority = priority;
			Order = order;
		}
	}

	private readonly Dictionary<IntPtr, List<Entry>> _byPointer = new Dictionary<IntPtr, List<Entry>>();

	private readonly List<Entry> _live = new List<Entry>();

	private long _order;

	internal int Count => _live.Count;

	internal Entry Add(T owner, IntPtr[] pointers, int kinds, int priority)
	{
		Entry entry = new Entry(owner, kinds, priority, ++_order)
		{
			Live = true
		};
		_live.Add(entry);
		Index(entry, pointers);
		return entry;
	}

	internal void Reset(Entry entry, IntPtr[] pointers)
	{
		if (entry.Live)
		{
			Unindex(entry);
			Index(entry, pointers);
		}
	}

	internal bool Remove(Entry entry)
	{
		if (!entry.Live)
		{
			return false;
		}
		entry.Live = false;
		Unindex(entry);
		_live.Remove(entry);
		return true;
	}

	internal void Clear()
	{
		foreach (Entry item in _live)
		{
			item.Live = false;
			item.Pointers = Array.Empty<IntPtr>();
		}
		_live.Clear();
		_byPointer.Clear();
	}

	internal T? Find(IntPtr pointer, int kind)
	{
		if (_live.Count == 0 || pointer == IntPtr.Zero || !_byPointer.TryGetValue(pointer, out List<Entry> value))
		{
			return null;
		}
		for (int i = 0; i < value.Count; i++)
		{
			if ((value[i].Kinds & kind) != 0)
			{
				return value[i].Owner;
			}
		}
		return null;
	}

	private void Index(Entry entry, IntPtr[] pointers)
	{
		entry.Pointers = pointers;
		foreach (IntPtr intPtr in pointers)
		{
			if (intPtr == IntPtr.Zero)
			{
				continue;
			}
			if (!_byPointer.TryGetValue(intPtr, out List<Entry> value))
			{
				value = (_byPointer[intPtr] = new List<Entry>(1));
			}
			if (!value.Contains(entry))
			{
				int j;
				for (j = 0; j < value.Count && (value[j].Priority > entry.Priority || (value[j].Priority == entry.Priority && value[j].Order > entry.Order)); j++)
				{
				}
				value.Insert(j, entry);
			}
		}
	}

	private void Unindex(Entry entry)
	{
		IntPtr[] pointers = entry.Pointers;
		foreach (IntPtr key in pointers)
		{
			if (_byPointer.TryGetValue(key, out List<Entry> value))
			{
				value.Remove(entry);
				if (value.Count == 0)
				{
					_byPointer.Remove(key);
				}
			}
		}
		entry.Pointers = Array.Empty<IntPtr>();
	}
}
