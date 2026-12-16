using System;
using System.Collections.Generic;

namespace ForgeVisual;

internal sealed class NameTable<T> where T : class
{
	private readonly Dictionary<string, T> _byName = new Dictionary<string, T>(StringComparer.Ordinal);

	private readonly List<string> _names = new List<string>();

	internal int Count => _byName.Count;

	internal IReadOnlyList<string> Names => _names;

	internal string? Add(string name, T value)
	{
		if (!VisualNames.TrySplit(name, out string _, out string _, out string why))
		{
			return why;
		}
		if (_byName.ContainsKey(name))
		{
			return "'" + name + "' is already registered";
		}
		_byName.Add(name, value);
		_names.Add(name);
		return null;
	}

	internal bool TryGet(string? name, out T value)
	{
		value = null;
		if (name != null)
		{
			return _byName.TryGetValue(name, out value);
		}
		return false;
	}

	internal bool Remove(string name)
	{
		if (!_byName.Remove(name))
		{
			return false;
		}
		_names.Remove(name);
		return true;
	}
}
