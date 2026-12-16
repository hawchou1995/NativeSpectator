using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace ForgeVisual;

public sealed class ProceduralCatalog
{
	public const string Format = "forge-fx-programs";

	public const string Version = "1.0.0";

	public const int MaxParams = 8;

	public const int MaxColours = 4;

	public static readonly string[] TransformNames = new string[4] { "scale", "rotation", "spin", "intensity" };

	public IReadOnlyList<ProceduralProgram> Programs { get; }

	public IReadOnlyList<ProceduralParam> Transform { get; }

	private ProceduralCatalog(ProceduralProgram[] programs, ProceduralParam[] transform)
	{
		Programs = programs;
		Transform = transform;
	}

	public ProceduralProgram? Find(string name)
	{
		foreach (ProceduralProgram program in Programs)
		{
			if (program.Name == name)
			{
				return program;
			}
		}
		return null;
	}

	public static ProceduralCatalog Parse(string json)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(json);
		JsonElement rootElement = jsonDocument.RootElement;
		if (Text(rootElement, "format", "catalogue") != "forge-fx-programs")
		{
			throw new FormatException("the catalogue's format is not forge-fx-programs");
		}
		if (!rootElement.TryGetProperty("version", out var value) || value.ValueKind != JsonValueKind.String || value.GetString() != "1.0.0")
		{
			throw new FormatException("the catalogue's version is not 1.0.0; regenerate it from the current Data/fx-programs.json");
		}
		JsonElement e = Get(rootElement, "limits", "catalogue");
		if (Number(e, "params", "limits") != 8f || Number(e, "colours", "limits") != 4f)
		{
			throw new FormatException("the catalogue's limits are not " + 8 + " numbers and " + 4 + " colours");
		}
		ProceduralParam[] array = Params(Get(rootElement, "transform", "catalogue"), "transform", TransformNames.Length);
		for (int i = 0; i < TransformNames.Length; i++)
		{
			if (array[i].Name != TransformNames[i])
			{
				throw new FormatException("transform entry " + i + " is not " + TransformNames[i]);
			}
		}
		JsonElement jsonElement = Get(rootElement, "programs", "catalogue");
		if (jsonElement.ValueKind != JsonValueKind.Array || jsonElement.GetArrayLength() == 0)
		{
			throw new FormatException("the catalogue lists no programs");
		}
		List<ProceduralProgram> list = new List<ProceduralProgram>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (JsonElement item in jsonElement.EnumerateArray())
		{
			string text = Text(item, "name", "program " + list.Count);
			if (!Identifier(text))
			{
				throw new FormatException("program name '" + text + "' is not a letter followed by letters and digits");
			}
			if (!hashSet.Add(text))
			{
				throw new FormatException("program '" + text + "' is listed twice");
			}
			string text2 = "program " + text;
			ProceduralParam[] parameters = Params(Get(item, "params", text2), text2, 8);
			JsonElement jsonElement2 = Get(item, "colours", text2);
			if (jsonElement2.ValueKind != JsonValueKind.Array || jsonElement2.GetArrayLength() == 0 || jsonElement2.GetArrayLength() > 4)
			{
				throw new FormatException(text2 + " has " + ((jsonElement2.ValueKind == JsonValueKind.Array) ? jsonElement2.GetArrayLength() : 0) + " colours; 1 to " + 4 + " are allowed");
			}
			List<ProceduralColour> list2 = new List<ProceduralColour>();
			foreach (JsonElement item2 in jsonElement2.EnumerateArray())
			{
				string text3 = Text(item2, "name", text2 + " colour " + list2.Count);
				list2.Add(new ProceduralColour(list2.Count, text3, Label(item2, text2 + " colour " + text3), Colour(Text(item2, "default", text2 + " colour " + text3), text2 + " colour " + text3)));
			}
			list.Add(new ProceduralProgram(list.Count, text, Label(item, text2), parameters, list2.ToArray()));
		}
		return new ProceduralCatalog(list.ToArray(), array);
	}

	private static ProceduralParam[] Params(JsonElement list, string where, int max)
	{
		if (list.ValueKind != JsonValueKind.Array || list.GetArrayLength() > max)
		{
			throw new FormatException(where + " has " + ((list.ValueKind == JsonValueKind.Array) ? list.GetArrayLength() : 0) + " numbers; at most " + max + " are allowed");
		}
		List<ProceduralParam> list2 = new List<ProceduralParam>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (JsonElement item in list.EnumerateArray())
		{
			string text = Text(item, "name", where + " number " + list2.Count);
			string text2 = where + " number " + text;
			if (!Identifier(text) || !hashSet.Add(text))
			{
				throw new FormatException(text2 + " is not a unique name of letters and digits");
			}
			float num = Number(item, "min", text2);
			float num2 = Number(item, "max", text2);
			float num3 = Number(item, "step", text2);
			float num4 = Number(item, "default", text2);
			if (!(num < num2))
			{
				throw new FormatException(text2 + ": min is not below max");
			}
			if (num3 < 0f || num3 > num2 - num)
			{
				throw new FormatException(text2 + ": the step is outside 0 to the range");
			}
			if (num4 < num || num4 > num2)
			{
				throw new FormatException(text2 + ": the default is outside the range");
			}
			list2.Add(new ProceduralParam(list2.Count, text, Label(item, text2), Text(item, "unit", text2), num, num2, num3, num4));
		}
		return list2.ToArray();
	}

	private static bool Identifier(string name)
	{
		if (name.Length == 0 || !Letter(name[0]))
		{
			return false;
		}
		foreach (char c2 in name)
		{
			bool flag = !Letter(c2);
			if (flag)
			{
				bool flag2 = ((c2 < '0' || c2 > '9') ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				return false;
			}
		}
		return true;
		static bool Letter(char c)
		{
			switch (c)
			{
			case 'A':
			case 'B':
			case 'C':
			case 'D':
			case 'E':
			case 'F':
			case 'G':
			case 'H':
			case 'I':
			case 'J':
			case 'K':
			case 'L':
			case 'M':
			case 'N':
			case 'O':
			case 'P':
			case 'Q':
			case 'R':
			case 'S':
			case 'T':
			case 'U':
			case 'V':
			case 'W':
			case 'X':
			case 'Y':
			case 'Z':
			case 'a':
			case 'b':
			case 'c':
			case 'd':
			case 'e':
			case 'f':
			case 'g':
			case 'h':
			case 'i':
			case 'j':
			case 'k':
			case 'l':
			case 'm':
			case 'n':
			case 'o':
			case 'p':
			case 'q':
			case 'r':
			case 's':
			case 't':
			case 'u':
			case 'v':
			case 'w':
			case 'x':
			case 'y':
			case 'z':
				return true;
			default:
				return false;
			}
		}
	}

	private static ProceduralLabel Label(JsonElement e, string where)
	{
		JsonElement e2 = Get(e, "label", where);
		return new ProceduralLabel(Text(e2, "en", where + " label"), Text(e2, "zh", where + " label"));
	}

	internal static float[] Colour(string hex, string where)
	{
		if ((hex.Length != 7 && hex.Length != 9) || hex[0] != '#' || !uint.TryParse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result))
		{
			throw new FormatException(where + ": '" + hex + "' is not #RRGGBB or #RRGGBBAA");
		}
		if (hex.Length == 7)
		{
			result = (result << 8) | 0xFFu;
		}
		return new float[4]
		{
			(float)((result >> 24) & 0xFFu) / 255f,
			(float)((result >> 16) & 0xFFu) / 255f,
			(float)((result >> 8) & 0xFFu) / 255f,
			(float)(result & 0xFFu) / 255f
		};
	}

	private static JsonElement Get(JsonElement e, string name, string where)
	{
		if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var value))
		{
			throw new FormatException(where + " has no " + name);
		}
		return value;
	}

	private static string Text(JsonElement e, string name, string where)
	{
		JsonElement jsonElement = Get(e, name, where);
		if (jsonElement.ValueKind == JsonValueKind.String)
		{
			string @string = jsonElement.GetString();
			if (@string != null && @string.Length > 0)
			{
				return @string;
			}
		}
		throw new FormatException(where + ": " + name + " is not a text");
	}

	private static float Number(JsonElement e, string name, string where)
	{
		JsonElement jsonElement = Get(e, name, where);
		if (jsonElement.ValueKind != JsonValueKind.Number || !float.IsFinite(jsonElement.GetSingle()))
		{
			throw new FormatException(where + ": " + name + " is not a number");
		}
		return jsonElement.GetSingle();
	}
}
