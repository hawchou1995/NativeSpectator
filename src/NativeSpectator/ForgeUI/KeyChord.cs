using System;
using System.Text;

namespace ForgeUI;

public readonly struct KeyChord : IEquatable<KeyChord>
{
	private const string NoneText = "None";

	private readonly string? _key;

	public string Key => _key ?? "";

	public KeyMods Mods { get; }

	public static KeyChord None => default(KeyChord);

	public bool IsNone => Key.Length == 0;

	public KeyChord(string key, KeyMods mods = KeyMods.None)
	{
		_key = key ?? "";
		Mods = ((_key.Length != 0) ? (mods & ~KeyChords.ModOf(_key)) : KeyMods.None);
	}

	public override string ToString()
	{
		if (IsNone)
		{
			return "None";
		}
		StringBuilder stringBuilder = new StringBuilder();
		if ((Mods & KeyMods.Ctrl) != 0)
		{
			stringBuilder.Append("Ctrl+");
		}
		if ((Mods & KeyMods.Shift) != 0)
		{
			stringBuilder.Append("Shift+");
		}
		if ((Mods & KeyMods.Alt) != 0)
		{
			stringBuilder.Append("Alt+");
		}
		return stringBuilder.Append(Key).ToString();
	}

	public static bool TryParse(string? text, Func<string, string?> known, out KeyChord chord, out string? problem)
	{
		chord = None;
		problem = null;
		string text2 = (text ?? "").Trim();
		if (text2.Length == 0 || text2.Equals("None", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		string[] array = text2.Split('+');
		KeyMods keyMods = KeyMods.None;
		for (int i = 0; i < array.Length - 1; i++)
		{
			KeyMods keyMods2 = KeyChords.ParseMod(array[i].Trim());
			if (keyMods2 == KeyMods.None)
			{
				problem = "'" + array[i].Trim() + "' is not Ctrl, Shift or Alt";
				return false;
			}
			if ((keyMods & keyMods2) != 0)
			{
				problem = "'" + array[i].Trim() + "' is given twice";
				return false;
			}
			keyMods |= keyMods2;
		}
		string text3 = array[^1].Trim();
		if (text3.Length == 0)
		{
			problem = "no key after '+'";
			return false;
		}
		string text4 = known(text3);
		if (text4 == null)
		{
			problem = "'" + text3 + "' is not a key";
			return false;
		}
		chord = new KeyChord(text4, keyMods);
		return true;
	}

	public bool Equals(KeyChord other)
	{
		if (Mods == other.Mods)
		{
			return string.Equals(Key, other.Key, StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public override bool Equals(object? obj)
	{
		if (obj is KeyChord other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return (int)(StringComparer.OrdinalIgnoreCase.GetHashCode(Key) * 8 + Mods);
	}

	public static bool operator ==(KeyChord a, KeyChord b)
	{
		return a.Equals(b);
	}

	public static bool operator !=(KeyChord a, KeyChord b)
	{
		return !a.Equals(b);
	}
}
