using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using ForgeCore;

namespace ForgeUI;

public sealed class UITexts
{
	public const string Reference = "en";

	private static readonly Dictionary<string, string> Empty = new Dictionary<string, string>(StringComparer.Ordinal);

	private readonly string _owner;

	private readonly Func<IReadOnlyList<KeyValuePair<string, string>>> _files;

	private readonly Action<string> _error;

	private Dictionary<string, Dictionary<string, string>>? _tables;

	private Dictionary<string, string> _current = Empty;

	private Dictionary<string, string> _near = Empty;

	private Dictionary<string, string> _reference = Empty;

	private readonly OnceReporter _once;

	private int _builtFor = -1;

	public static string Language { get; private set; } = "en";

	public static int Version { get; private set; }

	public IReadOnlyCollection<string> Languages
	{
		get
		{
			IReadOnlyCollection<string> readOnlyCollection = _tables?.Keys;
			return (IReadOnlyCollection<string>)(((object)readOnlyCollection) ?? ((object)Array.Empty<string>()));
		}
	}

	internal static event Action? Changed;

	internal UITexts(string owner, Func<IReadOnlyList<KeyValuePair<string, string>>> files, Action<string> error)
	{
		_owner = owner;
		_files = files;
		_error = error;
		_once = new OnceReporter(error);
	}

	internal static bool SetLanguage(string code)
	{
		code = Normalize(code);
		if (code.Length == 0 || code == Language)
		{
			return false;
		}
		Language = code;
		Version++;
		UITexts.Changed?.Invoke();
		return true;
	}

	internal static string Normalize(string? code)
	{
		return (code ?? "").Trim().ToLowerInvariant();
	}

	internal static string? GameLanguageCode(string gameLanguage)
	{
		return gameLanguage switch
		{
			"English" => "en",
			"French" => "fr",
			"Italian" => "it",
			"German" => "de",
			"Spanish" => "es",
			"Russian" => "ru",
			"Portuguese_Brazil" => "pt-br",
			"Polish" => "pl",
			"Japanese" => "ja",
			"Korean" => "ko",
			"Chinese_Traditional" => "zh-hant",
			"Chinese_Simplified" => "zh",
			_ => null,
		};
	}

	public string Text(string key)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		if (_builtFor != Version)
		{
			Build();
		}
		if (_current.TryGetValue(key, out string value))
		{
			return value;
		}
		if (Fallback(key, out value))
		{
			return value;
		}
		_once.Report(key, (_owner, key, Language, "en"), ((string o, string k, string l, string r) s) => s.o + ": '" + s.k + "' has no text in " + s.l + " or " + s.r + "; showing nothing.");
		return "";
	}

	public string Text(string key, params object?[] args)
	{
		string text = Text(key);
		if (args == null || args.Length == 0)
		{
			return text;
		}
		try
		{
			return string.Format(CultureInfo.InvariantCulture, text, args);
		}
		catch (FormatException)
		{
			_once.Report("\u0001" + key, (_owner, key, Language, args.Length, text), ((string o, string k, string l, int n, string t) s) => s.o + ": '" + s.k + "' (" + s.l + ") does not fit " + s.n + " argument(s): " + s.t);
			return text;
		}
	}

	public bool TryText(string key, out string text)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		if (_builtFor != Version)
		{
			Build();
		}
		if (_current.TryGetValue(key, out text))
		{
			return true;
		}
		return Fallback(key, out text);
	}

	private bool Fallback(string key, out string text)
	{
		if (_near.TryGetValue(key, out text))
		{
			_once.Report(key, (_owner, key, Language), ((string o, string k, string l) s) => s.o + ": '" + s.k + "' has no " + s.l + " text; showing the " + Relative(s.l) + " text.");
			return true;
		}
		if (!_reference.TryGetValue(key, out text))
		{
			return false;
		}
		_once.Report(key, (_owner, key, Language, "en"), ((string o, string k, string l, string r) s) => s.o + ": '" + s.k + "' has no " + s.l + " text; showing the " + s.r + " text.");
		return true;
	}

	internal static string Relative(string code)
	{
		int num = code.IndexOf('-');
		if (num <= 0)
		{
			return "";
		}
		return code.Substring(0, num);
	}

	private void Build()
	{
		if (_tables == null)
		{
			Load();
		}
		_builtFor = Version;
		_once.Reset();
		_reference = (_tables.TryGetValue("en", out Dictionary<string, string> value) ? value : Empty);
		string text = Relative(Language);
		_near = ((text.Length > 0 && text != "en" && _tables.TryGetValue(text, out Dictionary<string, string> value2)) ? value2 : Empty);
		if (_tables.TryGetValue(Language, out Dictionary<string, string> value3))
		{
			_current = value3;
		}
		else if (_near.Count > 0)
		{
			_current = _near;
			_near = Empty;
		}
		else
		{
			_current = _reference;
		}
	}

	private void Load()
	{
		_tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
		IReadOnlyList<KeyValuePair<string, string>> readOnlyList;
		try
		{
			readOnlyList = _files();
		}
		catch (Exception ex)
		{
			_error(_owner + ": language files could not be read: " + ex);
			return;
		}
		foreach (KeyValuePair<string, string> item in readOnlyList)
		{
			item.Deconstruct(out var key, out var value);
			string text = key;
			string contents = value;
			string text2 = Normalize(Path.GetFileNameWithoutExtension(text));
			if (text2.Length != 0)
			{
				Dictionary<string, string> dictionary = Parse(text, contents);
				if (dictionary != null)
				{
					_tables[text2] = dictionary;
				}
			}
		}
		Check();
	}

	private Dictionary<string, string>? Parse(string file, string contents)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		try
		{
			Utf8JsonReader utf8JsonReader = new Utf8JsonReader(Encoding.UTF8.GetBytes(contents.TrimStart('\ufeff')), new JsonReaderOptions
			{
				CommentHandling = JsonCommentHandling.Skip,
				AllowTrailingCommas = true
			});
			if (!utf8JsonReader.Read() || utf8JsonReader.TokenType != JsonTokenType.StartObject)
			{
				throw new JsonException("the file must be one JSON object of key → text");
			}
			while (utf8JsonReader.Read() && utf8JsonReader.TokenType != JsonTokenType.EndObject)
			{
				string @string = utf8JsonReader.GetString();
				if (!utf8JsonReader.Read() || utf8JsonReader.TokenType != JsonTokenType.String)
				{
					throw new JsonException("'" + @string + "' must be a text (a JSON string)");
				}
				string string2 = utf8JsonReader.GetString();
				if (!dictionary.TryAdd(@string, string2))
				{
					_error(_owner + " " + file + ": '" + @string + "' appears more than once; the first text is used.");
				}
			}
			if (utf8JsonReader.TokenType != JsonTokenType.EndObject)
			{
				throw new JsonException("the object is not closed");
			}
			return dictionary;
		}
		catch (Exception ex) when (((ex is JsonException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			_error(_owner + " " + file + ": not a valid language file, so it is not used: " + ex);
			return null;
		}
	}

	private void Check()
	{
		Dictionary<string, Dictionary<string, string>> tables = _tables;
		if (tables.Count == 0)
		{
			return;
		}
		if (!tables.TryGetValue("en", out var value))
		{
			_error(_owner + ": no en.forge, the language every other falls back to; a missing text shows its key.");
			return;
		}
		foreach (KeyValuePair<string, Dictionary<string, string>> item in tables)
		{
			item.Deconstruct(out var key, out var value2);
			string text = key;
			Dictionary<string, string> dictionary = value2;
			if (text == "en")
			{
				continue;
			}
			List<string> list = new List<string>();
			List<string> list2 = new List<string>();
			foreach (string key2 in value.Keys)
			{
				if (!dictionary.ContainsKey(key2))
				{
					list.Add(key2);
				}
			}
			foreach (KeyValuePair<string, string> item2 in dictionary)
			{
				item2.Deconstruct(out key, out var value3);
				string text2 = key;
				string text3 = value3;
				if (!value.TryGetValue(text2, out var value4))
				{
					list2.Add(text2);
					continue;
				}
				long num = Placeholders(text3);
				long num2 = Placeholders(value4);
				if (num != num2)
				{
					_error(_owner + " " + text + ".forge: '" + text2 + "' has placeholders " + Describe(num) + " but en.forge has " + Describe(num2) + ".");
				}
			}
			if (list.Count > 0)
			{
				_error(_owner + " " + text + ".forge: missing " + list.Count + " text(s) that en.forge has: " + string.Join(", ", list) + ".");
			}
			if (list2.Count > 0)
			{
				_error(_owner + " " + text + ".forge: " + list2.Count + " text(s) that en.forge does not have: " + string.Join(", ", list2) + ".");
			}
		}
	}

	internal static long Placeholders(string text)
	{
		long num = 0L;
		for (int i = 0; i < text.Length; i++)
		{
			if (text[i] != '{')
			{
				continue;
			}
			if (i + 1 < text.Length && text[i + 1] == '{')
			{
				i++;
				continue;
			}
			int num2 = i + 1;
			int num3 = 0;
			while (num2 < text.Length && char.IsDigit(text[num2]) && num3 < 63)
			{
				num3 = num3 * 10 + (text[num2++] - 48);
			}
			if (num2 > i + 1 && num2 < text.Length && (text[num2] == '}' || text[num2] == ':' || text[num2] == ','))
			{
				num |= 1L << num3;
			}
			i = num2 - 1;
		}
		return num;
	}

	private static string Describe(long placeholders)
	{
		if (placeholders == 0L)
		{
			return "none";
		}
		List<string> list = new List<string>();
		for (int i = 0; i < 64; i++)
		{
			if ((placeholders & (1L << i)) != 0L)
			{
				list.Add("{" + i + "}");
			}
		}
		return string.Join(" ", list);
	}
}
