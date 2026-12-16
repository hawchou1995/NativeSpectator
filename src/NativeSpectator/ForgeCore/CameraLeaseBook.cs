using System;
using System.Collections.Generic;

namespace ForgeCore;

internal sealed class CameraLeaseBook
{
	internal sealed class Entry
	{
		internal readonly string Owner;

		internal float Lift;

		internal float NearClip = float.NaN;

		internal Entry(string owner)
		{
			Owner = owner;
		}
	}

	private readonly List<Entry> _held = new List<Entry>();

	internal int Count => _held.Count;

	internal Entry? Owner
	{
		get
		{
			if (_held.Count != 0)
			{
				List<Entry> held = _held;
				return held[held.Count - 1];
			}
			return null;
		}
	}

	internal float Lift => Owner?.Lift ?? 0f;

	internal float NearClip => Owner?.NearClip ?? float.NaN;

	internal Entry Take(string owner)
	{
		if (string.IsNullOrWhiteSpace(owner))
		{
			throw new ArgumentException("Name the mod (its plugin GUID).", "owner");
		}
		Entry entry = new Entry(owner);
		_held.Add(entry);
		return entry;
	}

	internal bool Holds(Entry entry)
	{
		return _held.Contains(entry);
	}

	internal bool Owns(Entry entry)
	{
		if (_held.Count != 0)
		{
			List<Entry> held = _held;
			return held[held.Count - 1] == entry;
		}
		return false;
	}

	internal bool Release(Entry entry)
	{
		return _held.Remove(entry);
	}

	internal int ReleaseAll()
	{
		int count = _held.Count;
		_held.Clear();
		return count;
	}
}
