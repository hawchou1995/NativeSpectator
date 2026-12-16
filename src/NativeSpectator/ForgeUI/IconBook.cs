using System;
using System.Collections.Generic;
using ForgeCore;

namespace ForgeUI;

internal sealed class IconBook<T> where T : class
{
	private readonly Func<string, T?> _load;

	private readonly Func<string, T?> _game;

	private readonly Action<string> _report;

	private readonly Dictionary<string, string> _owners = new Dictionary<string, string>(StringComparer.Ordinal);

	private readonly Dictionary<string, T> _icons = new Dictionary<string, T>(StringComparer.Ordinal);

	private readonly List<IconEntry> _entries = new List<IconEntry>();

	private readonly HashSet<string> _reported = new HashSet<string>(StringComparer.Ordinal);

	public IReadOnlyList<IconEntry> Entries => _entries;

	public IconBook(Func<string, T?> load, Func<string, T?> game, Action<string> report)
	{
		_load = load;
		_game = game;
		_report = report;
	}

	public bool ClaimPack(string pack, string owner)
	{
		string text = IconNames.CheckPack(pack);
		if (text != null)
		{
			return Fail("Icon pack not claimed by " + owner + ": " + text + ".");
		}
		if (_owners.TryGetValue(pack, out string value))
		{
			if (!(value == owner))
			{
				return Fail("Icon pack '" + pack + "' is already owned by " + value + "; " + owner + " cannot use it.");
			}
			return true;
		}
		_owners.Add(pack, owner);
		return true;
	}

	public bool Register(string owner, string pack, string item, string path)
	{
		string text = PackNames.CheckItem(item, "icon");
		if (text != null)
		{
			return Fail("Icon not registered in '" + pack + "': " + text + ".");
		}
		string text2 = IconNames.Join(pack, item);
		if (!_owners.TryGetValue(pack, out string value) || value != owner)
		{
			return Fail("Icon '" + text2 + "' not registered: " + owner + " does not own pack '" + pack + "'.");
		}
		if (_icons.ContainsKey(text2))
		{
			return Fail("Icon '" + text2 + "' is already registered.");
		}
		T val = _load(path);
		if (val == null)
		{
			return Fail("Icon '" + text2 + "' not registered: " + path + " could not be loaded.");
		}
		_icons.Add(text2, val);
		_entries.Add(new IconEntry(text2, pack, owner, path));
		return true;
	}

	public T? Find(string? name)
	{
		if (!PackNames.TrySplit(name, "icon", out string pack, out string item, out string why))
		{
			Fail("Icon not found: " + why + ".");
			return null;
		}
		if (string.Equals(pack, "Game", StringComparison.Ordinal))
		{
			if (!GameIcons.Has(item))
			{
				Fail("Icon '" + name + "' is not in the game icon catalog.");
				return null;
			}
			T val = _game(item);
			if (val == null)
			{
				Fail("Icon '" + name + "': the game has no loaded picture of that name.");
			}
			return val;
		}
		if (_icons.TryGetValue(name, out var value))
		{
			return value;
		}
		Fail(_owners.ContainsKey(pack) ? ("Icon '" + name + "' is not registered: pack '" + pack + "' has no such icon.") : ("Icon '" + name + "' is not registered: no pack '" + pack + "' is loaded (is the mod that owns it installed?)."));
		return null;
	}

	private bool Fail(string message)
	{
		if (_reported.Add(message))
		{
			_report(message);
		}
		return false;
	}
}
