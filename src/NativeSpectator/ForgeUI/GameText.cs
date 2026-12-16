using System;
using System.Collections.Generic;
using System.Globalization;
using GameData;
using Localization;

namespace ForgeUI;

public static class GameText
{
	private readonly record struct Reference(uint Id, Localization.Language Primary);

	public const string ReferencePrefix = "forge:text:";

	private const int ParsedCapacity = 2048;

	private static readonly object ParsedGate = new object();

	private static readonly Dictionary<string, (bool Valid, Reference Reference)> Parsed = new Dictionary<string, (bool, Reference)>(StringComparer.Ordinal);

	public static bool IsReference(string? text)
	{
		return text?.StartsWith("forge:text:", StringComparison.Ordinal) ?? false;
	}

	public static bool TryRender(string literal, Localization.Language language, out string rendered)
	{
		bool empty;
		Exception error;
		return TryRender(literal, language, allowEmpty: false, out rendered, out empty, out error);
	}

	public static bool TryRender(string literal, Localization.Language language, out string rendered, out Exception? error)
	{
		bool empty;
		return TryRender(literal, language, allowEmpty: false, out rendered, out empty, out error);
	}

	public static bool TryRenderOptional(string literal, Localization.Language language, out string rendered, out bool empty, out Exception? error)
	{
		return TryRender(literal, language, allowEmpty: true, out rendered, out empty, out error);
	}

	public static bool TryColumn(uint id, Localization.Language language, out string text, out Exception? error)
	{
		text = "";
		error = null;
		try
		{
			TextDataBlock block = GameDataBlockBase<TextDataBlock>.GetBlock(id);
			if (block == null || block.WasCollected)
			{
				return false;
			}
			text = Column(block, language) ?? "";
			return true;
		}
		catch (Exception ex)
		{
			error = ex;
			return false;
		}
	}

	public static string Read(LocalizedText? text)
	{
		object obj;
		if ((object)text != null)
		{
			if (text.Id != 0)
			{
				return Read(text.Id);
			}
			obj = text.UntranslatedText;
			if (obj == null)
			{
				return "";
			}
		}
		else
		{
			obj = "";
		}
		return (string)obj;
	}

	public static string Read(uint id)
	{
		return Text.Get(id) ?? "";
	}

	public static LocalizedText Localized(string rendered, uint id = 0u)
	{
		string text = "allocate";
		try
		{
			LocalizedText localizedText = new LocalizedText();
			text = "write-text";
			localizedText.UntranslatedText = rendered;
			text = "write-ids";
			localizedText.Id = id;
			localizedText.OldId = 0u;
			text = "readback";
			if (localizedText.UntranslatedText != rendered || localizedText.Id != id || localizedText.OldId != 0)
			{
				throw new InvalidOperationException("The native localized literal did not retain its text and translation ids.");
			}
			return localizedText;
		}
		catch (Exception innerException)
		{
			throw new InvalidOperationException("LocalizedText " + text, innerException);
		}
	}

	private static bool TryRender(string literal, Localization.Language language, bool allowEmpty, out string rendered, out bool empty, out Exception? error)
	{
		empty = false;
		error = null;
		rendered = literal;
		if (!IsReference(literal))
		{
			return true;
		}
		rendered = "";
		if (!TryParsed(literal, out var reference, out var primary))
		{
			return false;
		}
		try
		{
			TextDataBlock block = GameDataBlockBase<TextDataBlock>.GetBlock(reference.Id);
			if (block == null || block.WasCollected)
			{
				return false;
			}
			string text = Column(block, language);
			if (string.IsNullOrEmpty(text))
			{
				text = Column(block, primary);
			}
			if (string.IsNullOrEmpty(text))
			{
				empty = true;
				return allowEmpty;
			}
			rendered = text;
			return true;
		}
		catch (Exception ex)
		{
			error = ex;
			return false;
		}
	}

	private static bool TryParsed(string literal, out Reference reference, out Localization.Language primary)
	{
		lock (ParsedGate)
		{
			if (!Parsed.TryGetValue(literal, out (bool, Reference) value))
			{
				Reference parsed;
				bool item = TryParse(literal, out parsed);
				if (Parsed.Count >= 2048)
				{
					Parsed.Clear();
				}
				value = (Parsed[literal] = (item, parsed));
			}
			reference = value.Item2;
			primary = reference.Primary;
			return value.Item1;
		}
	}

	private static bool TryParse(string literal, out Reference parsed)
	{
		parsed = default(Reference);
		ReadOnlySpan<char> span = literal.AsSpan("forge:text:".Length);
		if (span.IndexOf(':') >= 0)
		{
			return false;
		}
		int num = span.IndexOf('@');
		if (num <= 0 || num == span.Length - 1)
		{
			return false;
		}
		if (!uint.TryParse(span.Slice(0, num), NumberStyles.None, CultureInfo.InvariantCulture, out var result) || result == 0)
		{
			return false;
		}
		int num2 = num + 1;
		string value = span.Slice(num2, span.Length - num2).ToString();
		if (Array.IndexOf(Enum.GetNames<Localization.Language>(), value) < 0 || !Enum.TryParse<Localization.Language>(value, ignoreCase: false, out var result2))
		{
			return false;
		}
		parsed = new Reference(result, result2);
		return true;
	}

	private static string? Column(TextDataBlock block, Localization.Language language)
	{
		return language switch
		{
			Localization.Language.English => block.English,
			Localization.Language.French => block.French?.Translation,
			Localization.Language.Italian => block.Italian?.Translation,
			Localization.Language.German => block.German?.Translation,
			Localization.Language.Spanish => block.Spanish?.Translation,
			Localization.Language.Russian => block.Russian?.Translation,
			Localization.Language.Portuguese_Brazil => block.Portuguese_Brazil?.Translation,
			Localization.Language.Polish => block.Polish?.Translation,
			Localization.Language.Japanese => block.Japanese?.Translation,
			Localization.Language.Korean => block.Korean?.Translation,
			Localization.Language.Chinese_Traditional => block.Chinese_Traditional?.Translation,
			Localization.Language.Chinese_Simplified => block.Chinese_Simplified?.Translation,
			_ => null,
		};
	}
}
