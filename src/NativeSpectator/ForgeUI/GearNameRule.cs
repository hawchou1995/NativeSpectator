using System;
using System.Collections.Generic;

namespace ForgeUI;

internal sealed class GearNameRule
{
	private readonly Func<string> _text;

	private readonly List<string> _known = new List<string>();

	internal object Owner { get; }

	internal string Find { get; }

	internal bool ByPacket { get; }

	internal string Shown { get; private set; } = "";

	internal IReadOnlyList<string> Known => _known;

	internal GearNameRule(object owner, string find, Func<string> text, bool byPacket)
	{
		Owner = owner;
		Find = find;
		_text = text;
		ByPacket = byPacket;
		_known.Add(find);
	}

	internal void AddKnown(string text)
	{
		_known.Add(text);
	}

	internal void Take()
	{
		string text2 = (Shown = _text());
		if (text2.Length != 0 && !_known.Contains(text2))
		{
			_known.Add(text2);
		}
	}
}
