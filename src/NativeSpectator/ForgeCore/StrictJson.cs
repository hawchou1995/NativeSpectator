using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ForgeCore;

public static class StrictJson
{
	public static string BlockName(JsonObject data, string id)
	{
		ArgumentNullException.ThrowIfNull(data, "data");
		if (!(data["name"] is JsonValue jsonValue) || !jsonValue.TryGetValue<string>(out string value) || string.IsNullOrWhiteSpace(value) || value.Length > 256)
		{
			throw new InvalidDataException("Block " + id + " has no readable name (1-256 characters).");
		}
		return value;
	}

	public static void OnlyKnown(JsonElement value, string prefix, string[] known, string[]? alsoAllowed = null, string? owner = null)
	{
		if (value.ValueKind != JsonValueKind.Object)
		{
			throw new StrictJsonException(prefix.TrimEnd('.'), "must be an object.");
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (JsonProperty item in value.EnumerateObject())
		{
			if (Array.IndexOf(known, item.Name) < 0 && (alsoAllowed == null || Array.IndexOf(alsoAllowed, item.Name) < 0))
			{
				throw new StrictJsonException(prefix + item.Name, "unknown field" + ((owner == null) ? "" : (" for " + owner)) + " (known: " + string.Join(", ", known) + ").");
			}
			if (!hashSet.Add(item.Name))
			{
				throw new StrictJsonException(prefix + item.Name, "duplicate field.");
			}
		}
	}

	public static string? FirstUnknownOrRepeated(JsonElement value, string[] known)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (JsonProperty item in value.EnumerateObject())
		{
			if (Array.IndexOf(known, item.Name) < 0 || !hashSet.Add(item.Name))
			{
				return item.Name;
			}
		}
		return null;
	}

	public static void UniqueMembers(JsonElement value, string prefix = "")
	{
		if (value.ValueKind == JsonValueKind.Object)
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			{
				foreach (JsonProperty item in value.EnumerateObject())
				{
					if (!hashSet.Add(item.Name))
					{
						throw new StrictJsonException(prefix + item.Name, "duplicate field.");
					}
					UniqueMembers(item.Value, prefix + item.Name + ".");
				}
				return;
			}
		}
		if (value.ValueKind != JsonValueKind.Array)
		{
			return;
		}
		foreach (JsonElement item2 in value.EnumerateArray())
		{
			UniqueMembers(item2, prefix);
		}
	}

	public static JsonElement Object(JsonElement value, string prefix, string field)
	{
		if (!value.TryGetProperty(field, out var value2) || value2.ValueKind != JsonValueKind.Object)
		{
			throw new StrictJsonException(prefix + field, "is required and must be an object.");
		}
		return value2;
	}

	public static bool Finite(JsonElement value, out double number)
	{
		number = 0.0;
		if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out number))
		{
			return double.IsFinite(number);
		}
		return false;
	}

	public static double Number(JsonElement value, string prefix, string field, double? fallback, double min, double max)
	{
		if (!value.TryGetProperty(field, out var value2))
		{
			return fallback ?? throw new StrictJsonException(prefix + field, "is required.");
		}
		if (!Finite(value2, out var number))
		{
			throw new StrictJsonException(prefix + field, "must be a finite number.");
		}
		return InRange(number, prefix + field, min, max);
	}

	public static double Integer(JsonElement value, string prefix, string field, double? fallback, double min, double max)
	{
		if (!value.TryGetProperty(field, out var value2))
		{
			return fallback ?? throw new StrictJsonException(prefix + field, "is required.");
		}
		if (!Finite(value2, out var number))
		{
			throw new StrictJsonException(prefix + field, "must be a finite number.");
		}
		if (Math.Floor(number) != number)
		{
			throw new StrictJsonException(prefix + field, "must be a whole number.");
		}
		return InRange(number, prefix + field, min, max);
	}

	public static string String(JsonElement value, string prefix, string field, string? fallback)
	{
		if (!value.TryGetProperty(field, out var value2))
		{
			return fallback ?? throw new StrictJsonException(prefix + field, "is required.");
		}
		if (value2.ValueKind != JsonValueKind.String)
		{
			throw new StrictJsonException(prefix + field, "must be a string.");
		}
		string @string = value2.GetString();
		if (!string.IsNullOrWhiteSpace(@string))
		{
			return @string;
		}
		throw new StrictJsonException(prefix + field, "must not be empty.");
	}

	public static bool Bool(JsonElement value, string prefix, string field, bool? fallback)
	{
		if (!value.TryGetProperty(field, out var value2))
		{
			return fallback ?? throw new StrictJsonException(prefix + field, "is required.");
		}
		JsonValueKind valueKind = value2.ValueKind;
		if ((uint)((int)valueKind - 5) <= (uint)JsonValueKind.Object)
		{
			return value2.GetBoolean();
		}
		throw new StrictJsonException(prefix + field, "must be true or false.");
	}

	public static T Enum<T>(JsonElement value, string prefix, string field) where T : struct, Enum
	{
		string text = string.Join(", ", System.Enum.GetNames(typeof(T)));
		if (!value.TryGetProperty(field, out var value2) || value2.ValueKind != JsonValueKind.String)
		{
			throw new StrictJsonException(prefix + field, "is required: one of " + text + ".");
		}
		string @string = value2.GetString();
		if (!System.Enum.TryParse<T>(@string, ignoreCase: false, out var result) || !System.Enum.IsDefined(typeof(T), result) || @string != result.ToString())
		{
			throw new StrictJsonException(prefix + field, "'" + @string + "' is not one of " + text + ".");
		}
		return result;
	}

	public static (uint? Id, string? Name) Reference(JsonElement value, string prefix, string field)
	{
		if (!value.TryGetProperty(field, out var value2))
		{
			throw new StrictJsonException(prefix + field, "is required (a persistentID number or a block name).");
		}
		if (value2.ValueKind == JsonValueKind.Number && value2.TryGetUInt32(out var value3))
		{
			return (Id: value3, Name: null);
		}
		if (value2.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(value2.GetString()))
		{
			return (Id: null, Name: value2.GetString());
		}
		throw new StrictJsonException(prefix + field, "must be a persistentID number or a block name.");
	}

	public static bool NamespacedId(string id, int minSegments, bool strict)
	{
		int num = 1;
		int num2 = 0;
		foreach (char c in id)
		{
			bool flag;
			switch (c)
			{
			case '.':
				if (num2 == 0)
				{
					return false;
				}
				num++;
				num2 = 0;
				continue;
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
			case '6':
			case '7':
			case '8':
			case '9':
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
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			flag = flag || (!strict && c >= 'A' && c <= 'Z');
			if (!flag)
			{
				bool flag2 = num2 > 0 || !strict;
				if (flag2)
				{
					bool flag3 = ((c == '-' || c == '_') ? true : false);
					flag2 = flag3;
				}
				flag = flag2;
			}
			if (!flag)
			{
				return false;
			}
			num2++;
		}
		if (num2 > 0)
		{
			return num >= minSegments;
		}
		return false;
	}

	private static double InRange(double number, string field, double min, double max)
	{
		if (!(number >= min) || !(number <= max))
		{
			throw new StrictJsonException(field, number.ToString(CultureInfo.InvariantCulture) + " is outside " + min.ToString(CultureInfo.InvariantCulture) + ".." + max.ToString(CultureInfo.InvariantCulture) + ".");
		}
		return number;
	}

	public static string Canonical(JsonElement value)
	{
		StringBuilder stringBuilder = new StringBuilder();
		Write(stringBuilder, value);
		return stringBuilder.ToString();
	}

	private static void Write(StringBuilder text, JsonElement value)
	{
		switch (value.ValueKind)
		{
		case JsonValueKind.Object:
		{
			List<JsonProperty> list = new List<JsonProperty>();
			foreach (JsonProperty item in value.EnumerateObject())
			{
				list.Add(item);
			}
			list.Sort((JsonProperty a, JsonProperty b) => string.CompareOrdinal(a.Name, b.Name));
			text.Append('{');
			for (int i = 0; i < list.Count; i++)
			{
				if (i > 0)
				{
					text.Append(',');
				}
				text.Append(JsonSerializer.Serialize(list[i].Name)).Append(':');
				Write(text, list[i].Value);
			}
			text.Append('}');
			break;
		}
		case JsonValueKind.Array:
		{
			text.Append('[');
			int num = 0;
			foreach (JsonElement item2 in value.EnumerateArray())
			{
				if (num++ > 0)
				{
					text.Append(',');
				}
				Write(text, item2);
			}
			text.Append(']');
			break;
		}
		case JsonValueKind.Number:
			text.Append(CanonicalNumber(value.GetRawText()));
			break;
		case JsonValueKind.String:
			text.Append(JsonSerializer.Serialize(value.GetString()));
			break;
		default:
			text.Append(value.GetRawText());
			break;
		}
	}

	private static string CanonicalNumber(string raw)
	{
		int num = raw.IndexOfAny(new char[2] { 'e', 'E' });
		string text = ((num < 0) ? raw : raw.Substring(0, num));
		BigInteger bigInteger;
		if (num >= 0)
		{
			int num2 = num + 1;
			bigInteger = BigInteger.Parse(raw.Substring(num2, raw.Length - num2), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
		}
		else
		{
			bigInteger = BigInteger.Zero;
		}
		BigInteger bigInteger2 = bigInteger;
		int num3 = text.IndexOf('.');
		if (num3 >= 0)
		{
			bigInteger2 -= (BigInteger)(text.Length - num3 - 1);
		}
		bool flag = text[0] == '-';
		string text2 = text.Replace(".", "").TrimStart('-', '0');
		if (text2.Length == 0)
		{
			return "0";
		}
		string text3 = text2.TrimEnd('0');
		bigInteger2 += (BigInteger)(text2.Length - text3.Length);
		return (flag ? "-" : "") + text3 + (bigInteger2.IsZero ? "" : ("e" + bigInteger2.ToString(CultureInfo.InvariantCulture)));
	}
}
