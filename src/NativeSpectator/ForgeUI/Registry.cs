using System;
using System.Collections.Generic;
using System.Linq;

namespace ForgeUI;

internal sealed class Registry<T> where T : class
{
	private readonly SortedDictionary<string, T> _entries = new SortedDictionary<string, T>(StringComparer.Ordinal);

	internal IReadOnlyList<T> Ordered { get; private set; } = Array.Empty<T>();

	internal string? Add(string id, T entry)
	{
		string text = Validate(id);
		if (text != null)
		{
			return text;
		}
		if (_entries.ContainsKey(id))
		{
			return "the ID '" + id + "' is already registered";
		}
		_entries.Add(id, entry);
		Ordered = _entries.Values.ToArray();
		return null;
	}

	internal bool Remove(string id, T entry)
	{
		if (!Contains(id, entry))
		{
			return false;
		}
		_entries.Remove(id);
		Ordered = _entries.Values.ToArray();
		return true;
	}

	internal bool Contains(string id, T entry)
	{
		if (_entries.TryGetValue(id, out var value))
		{
			return value == entry;
		}
		return false;
	}

	internal int IndexOf(string id)
	{
		int num = 0;
		foreach (string key in _entries.Keys)
		{
			if (key == id)
			{
				return num;
			}
			num++;
		}
		return -1;
	}

	internal static string? Validate(string? id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return "the ID is empty";
		}
		if (id.Length > 128)
		{
			return "the ID '" + id + "' is longer than 128 characters";
		}
		foreach (char c in id)
		{
			if (char.IsWhiteSpace(c) || char.IsControl(c))
			{
				return "the ID '" + id + "' contains a space or a control character";
			}
		}
		return null;
	}
}
