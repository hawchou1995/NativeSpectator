using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForgeUI;

internal sealed class KeyBindBook
{
	internal sealed class Entry
	{
		internal string FullId = "";

		internal string Mod = "";

		internal string Name = "";

		internal string NameKey = "";

		internal string GroupKey = "";

		internal string Context = "";

		internal KeyChord Default;

		internal KeyMode DefaultMode;

		internal KeyModes Allowed;

		internal KeyChord? Custom;

		internal KeyMode? CustomMode;

		internal float? CustomHold;

		internal float? CustomWindow;

		internal bool WithGame;

		internal KeyChord Effective => Custom ?? Default;

		internal KeyMode Mode => CustomMode ?? DefaultMode;
	}

	internal const string FileHeader = "# Forge key bindings: <mod>/<action> = <key> (for example Ctrl+Shift+G, Mouse3 or None), <mod>/<action>#mode = Press, Release, Tap, Hold or Double, <mod>/<action>#hold = long-press seconds (0.1 to 1), <mod>/<action>#double = double-press seconds (0.1 to 0.6), <mod>/<action>#game = Both (fires together with the game's button on that key). Only changes are listed.";

	private const string ModeSuffix = "#mode";

	private const string HoldSuffix = "#hold";

	private const string GameSuffix = "#game";

	private const string DoubleSuffix = "#double";

	private const string BothText = "Both";

	internal const float MinHold = 0.1f;

	internal const float MaxHold = 1f;

	internal const float MinWindow = 0.1f;

	internal const float MaxWindow = 0.6f;

	private static readonly float[] HoldSteps = new float[9] { 0.1f, 0.15f, 0.2f, 0.25f, 0.3f, 0.4f, 0.5f, 0.75f, 1f };

	private static readonly float[] WindowSteps = new float[8] { 0.1f, 0.15f, 0.2f, 0.25f, 0.3f, 0.4f, 0.5f, 0.6f };

	private readonly List<Entry> _entries = new List<Entry>();

	private readonly Dictionary<string, int> _index = new Dictionary<string, int>(StringComparer.Ordinal);

	private readonly SortedDictionary<string, string> _stored = new SortedDictionary<string, string>(StringComparer.Ordinal);

	private readonly Func<string, string?> _known;

	private readonly HashSet<string> _takesGameInput = new HashSet<string>(StringComparer.Ordinal);

	internal int Count => _entries.Count;

	internal Entry this[int index] => _entries[index];

	internal int Version { get; private set; }

	internal float DefaultHold { get; set; } = 0.25f;

	internal float DefaultWindow { get; set; } = 0.3f;

	internal KeyBindBook(Func<string, string?> known)
	{
		_known = known;
	}

	internal float HoldOf(int index)
	{
		return HoldOf(_entries[index]);
	}

	private float HoldOf(Entry entry)
	{
		return entry.CustomHold ?? DefaultHold;
	}

	internal float WindowOf(int index)
	{
		return _entries[index].CustomWindow ?? DefaultWindow;
	}

	internal float TimeOf(int index)
	{
		if (_entries[index].Mode != KeyMode.Double)
		{
			return HoldOf(index);
		}
		return WindowOf(index);
	}

	internal float TapWait(int index)
	{
		Entry entry = _entries[index];
		if (entry.Mode != KeyMode.Tap)
		{
			return 0f;
		}
		float num = 0f;
		for (int i = 0; i < _entries.Count; i++)
		{
			if (i != index && _entries[i].Mode == KeyMode.Double && _entries[i].Effective == entry.Effective && Overlap(entry.Context, _entries[i].Context))
			{
				num = Math.Max(num, WindowOf(i));
			}
		}
		return num;
	}

	private static bool TryParseWindow(string text, out float seconds)
	{
		if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out seconds) && seconds >= 0.1f)
		{
			return seconds <= 0.6f;
		}
		return false;
	}

	private static bool TryParseHold(string text, out float seconds)
	{
		if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out seconds) && seconds >= 0.1f)
		{
			return seconds <= 1f;
		}
		return false;
	}

	internal void Load(string text, List<string> problems)
	{
		_stored.Clear();
		string[] array = (text ?? "").Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i].Trim();
			if (text2.Length == 0 || text2[0] == '#')
			{
				continue;
			}
			int num = text2.IndexOf('=');
			if (num <= 0)
			{
				problems.Add("line " + (i + 1) + " has no '='");
				continue;
			}
			string text3 = text2.Substring(0, num).Trim();
			int num2 = text3.IndexOf('#');
			string text4 = ((num2 < 0) ? "" : text3.Substring(num2));
			var (text5, part) = ModIds.Split((num2 < 0) ? text3 : text3.Substring(0, num2));
			if (text5.Length == 0 || ModIds.Problem(text5, "mod ID") != null || ModIds.Problem(part, "action name") != null || (text4.Length > 0 && text4 != "#mode" && text4 != "#hold" && text4 != "#game" && text4 != "#double"))
			{
				problems.Add("line " + (i + 1) + ": '" + text3 + "' is not <mod>/<action>, or that with #mode, #hold, #double or #game");
				continue;
			}
			string text6 = text2.Substring(num + 1).Trim();
			float seconds;
			switch (text4)
			{
			case "#mode":
			{
				if (!KeyModeSet.TryParse(text6, out var _))
				{
					problems.Add(text3 + ": '" + text6 + "' is not Press, Release, Tap, Hold or Double");
					continue;
				}
				break;
			}
			case "#hold":
				if (!TryParseHold(text6, out seconds))
				{
					string[] obj = new string[7]
					{
						text3,
						": '",
						text6,
						"' is not a number of seconds from ",
						0.1f.ToString(CultureInfo.InvariantCulture),
						" to ",
						null
					};
					seconds = 1f;
					obj[6] = seconds.ToString(CultureInfo.InvariantCulture);
					problems.Add(string.Concat(obj));
					continue;
				}
				break;
			case "#double":
				if (!TryParseWindow(text6, out seconds))
				{
					string[] obj2 = new string[7]
					{
						text3,
						": '",
						text6,
						"' is not a number of seconds from ",
						0.1f.ToString(CultureInfo.InvariantCulture),
						" to ",
						null
					};
					seconds = 0.6f;
					obj2[6] = seconds.ToString(CultureInfo.InvariantCulture);
					problems.Add(string.Concat(obj2));
					continue;
				}
				break;
			case "#game":
				if (text6 != "Both")
				{
					problems.Add(text3 + ": '" + text6 + "' is not Both");
					continue;
				}
				break;
			default:
			{
				if (!KeyChord.TryParse(text6, _known, out KeyChord _, out string problem))
				{
					problems.Add(text3 + ": " + problem);
					continue;
				}
				break;
			}
			}
			if (_stored.ContainsKey(text3))
			{
				problems.Add(text3 + " is listed twice; the last one is used");
			}
			_stored[text3] = text6;
		}
		foreach (Entry entry in _entries)
		{
			Apply(entry);
		}
		Version++;
	}

	internal string Save()
	{
		StringBuilder stringBuilder = new StringBuilder("# Forge key bindings: <mod>/<action> = <key> (for example Ctrl+Shift+G, Mouse3 or None), <mod>/<action>#mode = Press, Release, Tap, Hold or Double, <mod>/<action>#hold = long-press seconds (0.1 to 1), <mod>/<action>#double = double-press seconds (0.1 to 0.6), <mod>/<action>#game = Both (fires together with the game's button on that key). Only changes are listed.").Append('\n');
		foreach (var (value, value2) in _stored)
		{
			stringBuilder.Append(value).Append(" = ").Append(value2)
				.Append('\n');
		}
		return stringBuilder.ToString();
	}

	internal int Register(string mod, string name, string nameKey, string groupKey, string defaultKey, KeyMode mode, KeyModes allowed, string context, out string? problem)
	{
		problem = ModIds.Problem(mod, "mod ID") ?? ModIds.Problem(name, "action name");
		if (problem != null)
		{
			return -1;
		}
		string text = ModIds.Join(mod, name);
		if (_index.ContainsKey(text))
		{
			problem = "the action '" + text + "' is already registered";
			return -1;
		}
		if (string.IsNullOrWhiteSpace(nameKey))
		{
			problem = "the action '" + text + "' has no name key";
			return -1;
		}
		if (!KeyChord.TryParse(defaultKey, _known, out KeyChord chord, out string problem2))
		{
			problem = "the default key of '" + text + "' is wrong: " + problem2;
			return -1;
		}
		if (!Enum.IsDefined(typeof(KeyMode), mode))
		{
			problem = "the default mode of '" + text + "' is not a trigger mode";
			return -1;
		}
		allowed &= KeyModes.All;
		if (!KeyModeSet.Allows(allowed, mode))
		{
			problem = "the default mode " + mode.ToString() + " of '" + text + "' is not among its allowed modes";
			return -1;
		}
		Entry entry = new Entry
		{
			FullId = text,
			Mod = mod,
			Name = name,
			NameKey = nameKey,
			GroupKey = (groupKey ?? ""),
			Context = (context ?? ""),
			Default = chord,
			DefaultMode = mode,
			Allowed = allowed
		};
		Apply(entry);
		_index.Add(text, _entries.Count);
		_entries.Add(entry);
		Version++;
		return _entries.Count - 1;
	}

	private void Apply(Entry entry)
	{
		entry.Custom = null;
		entry.CustomMode = null;
		if (_stored.TryGetValue(entry.FullId, out string value) && KeyChord.TryParse(value, _known, out KeyChord chord, out string _) && chord != entry.Default)
		{
			entry.Custom = chord;
		}
		if (_stored.TryGetValue(entry.FullId + "#mode", out string value2) && KeyModeSet.TryParse(value2, out var mode) && mode != entry.DefaultMode && KeyModeSet.Allows(entry.Allowed, mode))
		{
			entry.CustomMode = mode;
		}
		entry.CustomHold = ((_stored.TryGetValue(entry.FullId + "#hold", out string value3) && TryParseHold(value3, out var seconds)) ? new float?(seconds) : null);
		entry.CustomWindow = ((_stored.TryGetValue(entry.FullId + "#double", out string value4) && TryParseWindow(value4, out var seconds2)) ? new float?(seconds2) : null);
		entry.WithGame = _stored.ContainsKey(entry.FullId + "#game");
	}

	internal int IndexOf(string fullId)
	{
		if (!_index.TryGetValue(fullId, out var value))
		{
			return -1;
		}
		return value;
	}

	internal void Set(int index, KeyChord chord)
	{
		Entry entry = _entries[index];
		if (chord == entry.Default)
		{
			entry.Custom = null;
			_stored.Remove(entry.FullId);
		}
		else
		{
			entry.Custom = chord;
			_stored[entry.FullId] = chord.ToString();
		}
		Version++;
	}

	internal bool SetMode(int index, KeyMode mode)
	{
		Entry entry = _entries[index];
		if (!KeyModeSet.Allows(entry.Allowed, mode))
		{
			return false;
		}
		if (mode == entry.DefaultMode)
		{
			entry.CustomMode = null;
			_stored.Remove(entry.FullId + "#mode");
		}
		else
		{
			entry.CustomMode = mode;
			_stored[entry.FullId + "#mode"] = mode.ToString();
		}
		Version++;
		return true;
	}

	internal void SetHold(int index, float seconds)
	{
		Entry entry = _entries[index];
		seconds = Math.Clamp(seconds, 0.1f, 1f);
		if (Math.Abs(seconds - DefaultHold) < 0.001f)
		{
			entry.CustomHold = null;
			_stored.Remove(entry.FullId + "#hold");
		}
		else
		{
			entry.CustomHold = seconds;
			_stored[entry.FullId + "#hold"] = seconds.ToString("0.###", CultureInfo.InvariantCulture);
		}
		Version++;
	}

	internal void SetWindow(int index, float seconds)
	{
		Entry entry = _entries[index];
		seconds = Math.Clamp(seconds, 0.1f, 0.6f);
		if (Math.Abs(seconds - DefaultWindow) < 0.001f)
		{
			entry.CustomWindow = null;
			_stored.Remove(entry.FullId + "#double");
		}
		else
		{
			entry.CustomWindow = seconds;
			_stored[entry.FullId + "#double"] = seconds.ToString("0.###", CultureInfo.InvariantCulture);
		}
		Version++;
	}

	internal float NextWindow(int index)
	{
		float num = WindowOf(index);
		float[] windowSteps = WindowSteps;
		foreach (float num2 in windowSteps)
		{
			if (num2 > num + 0.001f)
			{
				return num2;
			}
		}
		return WindowSteps[0];
	}

	internal float NextHold(int index)
	{
		float num = HoldOf(index);
		float[] holdSteps = HoldSteps;
		foreach (float num2 in holdSteps)
		{
			if (num2 > num + 0.001f)
			{
				return num2;
			}
		}
		return HoldSteps[0];
	}

	internal void SetWithGame(int index, bool withGame)
	{
		Entry entry = _entries[index];
		entry.WithGame = withGame;
		if (withGame)
		{
			_stored[entry.FullId + "#game"] = "Both";
		}
		else
		{
			_stored.Remove(entry.FullId + "#game");
		}
		Version++;
	}

	internal void Reset(int index)
	{
		Set(index, _entries[index].Default);
		SetMode(index, _entries[index].DefaultMode);
		SetHold(index, DefaultHold);
		SetWindow(index, DefaultWindow);
		SetWithGame(index, withGame: false);
	}

	internal void ResetAll()
	{
		foreach (Entry entry in _entries)
		{
			entry.Custom = null;
			entry.CustomMode = null;
			entry.CustomHold = null;
			entry.CustomWindow = null;
			entry.WithGame = false;
			_stored.Remove(entry.FullId);
			_stored.Remove(entry.FullId + "#mode");
			_stored.Remove(entry.FullId + "#hold");
			_stored.Remove(entry.FullId + "#double");
			_stored.Remove(entry.FullId + "#game");
		}
		Version++;
	}

	internal static bool Overlap(string a, string b)
	{
		if (a.Length != 0 && b.Length != 0)
		{
			return string.Equals(a, b, StringComparison.Ordinal);
		}
		return true;
	}

	private bool Split(Entry a, Entry b)
	{
		if ((a.Mode == KeyMode.Double && b.Mode == KeyMode.Tap) || (a.Mode == KeyMode.Tap && b.Mode == KeyMode.Double))
		{
			return true;
		}
		if (a.Mode == KeyMode.Hold && b.Mode == KeyMode.Tap)
		{
			Entry entry = b;
			b = a;
			a = entry;
		}
		if (a.Mode == KeyMode.Tap && b.Mode == KeyMode.Hold)
		{
			return HoldOf(a) <= HoldOf(b);
		}
		return false;
	}

	internal int Conflicts(int index, List<int> into)
	{
		into.Clear();
		Entry entry = _entries[index];
		KeyChord effective = entry.Effective;
		if (effective.IsNone)
		{
			return 0;
		}
		for (int i = 0; i < _entries.Count; i++)
		{
			if (i != index)
			{
				Entry entry2 = _entries[i];
				if (entry2.Effective == effective && Overlap(entry.Context, entry2.Context) && !Split(entry, entry2))
				{
					into.Add(i);
				}
			}
		}
		return into.Count;
	}

	internal void TakeGameInput(string context)
	{
		if (!string.IsNullOrEmpty(context) && _takesGameInput.Add(context))
		{
			Version++;
		}
	}

	private bool TakesGameInput(Entry entry)
	{
		if (entry.Context.Length > 0)
		{
			return _takesGameInput.Contains(entry.Context);
		}
		return false;
	}

	internal bool HandsBack(int index)
	{
		if (!_entries[index].WithGame)
		{
			return CanHandBack(index);
		}
		return false;
	}

	internal bool CanHandBack(int index)
	{
		Entry entry = _entries[index];
		KeyChord effective = entry.Effective;
		if (effective.IsNone || !KeyModeSet.HandsBack(entry.Mode) || TakesGameInput(entry))
		{
			return false;
		}
		for (int i = 0; i < _entries.Count; i++)
		{
			if (i != index && string.Equals(_entries[i].Effective.Key, effective.Key, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
		}
		return true;
	}

	internal int GameConflicts(int index, IReadOnlyList<(string Action, string Key, bool Button)> game, List<string> into)
	{
		into.Clear();
		KeyChord effective = _entries[index].Effective;
		if (effective.IsNone || TakesGameInput(_entries[index]))
		{
			return 0;
		}
		bool flag = HandsBack(index);
		foreach (var (item, a, flag2) in game)
		{
			if (string.Equals(a, effective.Key, StringComparison.OrdinalIgnoreCase) && !(flag && flag2) && !into.Contains(item))
			{
				into.Add(item);
			}
		}
		return into.Count;
	}
}
