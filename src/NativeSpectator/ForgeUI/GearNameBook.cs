using System;
using System.Collections.Generic;

namespace ForgeUI;

internal sealed class GearNameBook
{
	private readonly List<GearNameRule> _rules = new List<GearNameRule>();

	private readonly Dictionary<string, GearNameRule> _byFind = new Dictionary<string, GearNameRule>(StringComparer.Ordinal);

	private readonly Dictionary<string, GearNameRule> _byPacket = new Dictionary<string, GearNameRule>(StringComparer.Ordinal);

	private int _version = -1;

	internal bool IsEmpty => _rules.Count == 0;

	internal bool HasPackets => _byPacket.Count != 0;

	internal string? Add(object owner, string find, UITexts texts, string key, bool byPacket)
	{
		UITexts texts2 = texts;
		string key2 = key;
		if (string.IsNullOrEmpty(key2))
		{
			return "the language key is empty";
		}
		return Add(owner, find, () => texts2.Text(key2), byPacket);
	}

	internal string? Add(object owner, string find, Func<string> text, bool byPacket)
	{
		if (string.IsNullOrEmpty(find))
		{
			return "the text that stands for the gear is empty";
		}
		if (_byFind.TryGetValue(find, out GearNameRule value))
		{
			if (value.Owner != owner)
			{
				return "'" + find + "' is already registered by another mod";
			}
			_rules.Remove(value);
			_byPacket.Remove(find);
		}
		GearNameRule gearNameRule = new GearNameRule(owner, find, text, byPacket);
		if (value != null)
		{
			foreach (string item in value.Known)
			{
				if (item != find)
				{
					gearNameRule.AddKnown(item);
				}
			}
		}
		_rules.Add(gearNameRule);
		_byFind[find] = gearNameRule;
		if (byPacket)
		{
			_byPacket[find] = gearNameRule;
		}
		gearNameRule.Take();
		return null;
	}

	internal void Sync()
	{
		if (_version == UITexts.Version)
		{
			return;
		}
		_version = UITexts.Version;
		foreach (GearNameRule rule in _rules)
		{
			rule.Take();
		}
	}

	internal string Display(string? text)
	{
		if (string.IsNullOrEmpty(text) || _rules.Count == 0)
		{
			return text ?? "";
		}
		Sync();
		foreach (GearNameRule rule in _rules)
		{
			string shown = rule.Shown;
			if (shown.Length == 0 || text.Contains(shown, StringComparison.Ordinal))
			{
				continue;
			}
			IReadOnlyList<string> known = rule.Known;
			for (int i = 0; i < known.Count; i++)
			{
				if (known[i] != shown && text.Contains(known[i], StringComparison.Ordinal))
				{
					text = text.Replace(known[i], shown, StringComparison.Ordinal);
				}
			}
		}
		return text;
	}

	internal GearNameRule? ForPacket(string? packetName)
	{
		if (string.IsNullOrEmpty(packetName) || !_byPacket.TryGetValue(packetName, out GearNameRule value))
		{
			return null;
		}
		Sync();
		return value;
	}
}
