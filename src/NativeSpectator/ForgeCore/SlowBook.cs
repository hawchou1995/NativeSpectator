using System;
using System.Collections.Generic;

namespace ForgeCore;

internal sealed class SlowBook<TKey> where TKey : notnull
{
	private sealed class Entry
	{
		internal float Original;

		internal float Applied;

		internal readonly List<(int Id, float Factor)> Leases = new List<(int, float)>();
	}

	public const float Tolerance = 0.001f;

	private readonly Dictionary<TKey, Entry> _entries = new Dictionary<TKey, Entry>();

	private int _nextId;

	public int Count => _entries.Count;

	public bool Has(TKey key, int id)
	{
		if (!_entries.TryGetValue(key, out Entry value))
		{
			return false;
		}
		foreach (var lease in value.Leases)
		{
			if (lease.Id == id)
			{
				return true;
			}
		}
		return false;
	}

	public float Add(TKey key, float current, float factor, out int id)
	{
		if (!_entries.TryGetValue(key, out Entry value))
		{
			Dictionary<TKey, Entry> entries = _entries;
			Entry obj = new Entry
			{
				Original = current,
				Applied = current
			};
			value = obj;
			entries[key] = obj;
		}
		else
		{
			Sync(value, current);
		}
		id = ++_nextId;
		value.Leases.Add((id, Math.Clamp(factor, 0f, 1f)));
		return value.Applied = value.Original * Slowest(value);
	}

	public bool Refresh(TKey key, int id, float current, out float speed)
	{
		speed = current;
		if (!Has(key, id))
		{
			return false;
		}
		Entry entry = _entries[key];
		Sync(entry, current);
		speed = (entry.Applied = entry.Original * Slowest(entry));
		return true;
	}

	public bool Remove(TKey key, int id, float current, out float speed)
	{
		speed = current;
		if (!Has(key, id))
		{
			return false;
		}
		Entry entry = _entries[key];
		Sync(entry, current);
		entry.Leases.RemoveAll(((int Id, float Factor) l) => l.Id == id);
		if (entry.Leases.Count > 0)
		{
			speed = (entry.Applied = entry.Original * Slowest(entry));
			return true;
		}
		_entries.Remove(key);
		speed = entry.Original;
		if (Math.Abs(current - entry.Applied) <= 0.001f)
		{
			return Math.Abs(current - entry.Original) > 0.001f;
		}
		return false;
	}

	public bool RemoveAll(TKey key, float current, out float speed)
	{
		speed = current;
		if (!_entries.Remove(key, out Entry value))
		{
			return false;
		}
		speed = value.Original;
		if (Math.Abs(current - value.Applied) <= 0.001f)
		{
			return Math.Abs(current - value.Original) > 0.001f;
		}
		return false;
	}

	public void Clear()
	{
		_entries.Clear();
	}

	private static void Sync(Entry entry, float current)
	{
		if (Math.Abs(current - entry.Applied) > 0.001f)
		{
			entry.Original = current;
		}
	}

	private static float Slowest(Entry entry)
	{
		float num = 1f;
		foreach (var lease in entry.Leases)
		{
			num = Math.Min(num, lease.Factor);
		}
		return num;
	}
}
