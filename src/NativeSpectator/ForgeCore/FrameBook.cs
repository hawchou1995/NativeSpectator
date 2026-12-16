using System;
using System.Collections.Generic;

namespace ForgeCore;

internal sealed class FrameBook
{
	private sealed class Entry
	{
		internal readonly string ModId;

		internal readonly Action Callback;

		internal bool Reported;

		internal Entry(string modId, Action callback)
		{
			ModId = modId;
			Callback = callback;
		}
	}

	private readonly string _kind;

	private readonly List<Entry> _entries = new List<Entry>();

	internal int Count => _entries.Count;

	internal FrameBook(string kind)
	{
		_kind = kind;
	}

	internal void Add(string modId, Action callback)
	{
		if (string.IsNullOrWhiteSpace(modId))
		{
			throw new ArgumentException("Name the mod (its plugin GUID).", "modId");
		}
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_entries.Add(new Entry(modId, callback));
	}

	internal void Run()
	{
		int count = _entries.Count;
		for (int i = 0; i < count; i++)
		{
			Entry entry = _entries[i];
			try
			{
				entry.Callback();
			}
			catch (Exception ex)
			{
				if (!entry.Reported)
				{
					entry.Reported = true;
					Log.For(entry.ModId).ErrorOnce("core-callback-failed", entry.ModId + " " + _kind + " callback failed: " + ex);
				}
			}
		}
	}
}
