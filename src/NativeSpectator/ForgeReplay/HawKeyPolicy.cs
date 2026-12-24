using System;
using System.IO;

namespace ForgeReplay;

// Key binding files and global mirroring helpers shared by the integrated and compat builds.
internal static class HawKeyPolicy
{
	internal const string GlobalKeysFile = "NativeSpectator.keys.cfg";

	internal static string ChooseKeysPath(string? hawRoot, string legacyPath)
	{
		if (string.IsNullOrEmpty(hawRoot))
		{
			return legacyPath;
		}
		return Path.Combine(hawRoot!, GlobalKeysFile);
	}

	// Migration only copies when the global file is absent and the old per-profile file exists.
	// The old file is never modified or deleted.
	internal static bool ShouldMigrate(string newPath, string oldPath)
	{
		return !string.IsNullOrEmpty(newPath) && !string.IsNullOrEmpty(oldPath)
			&& !string.Equals(Path.GetFullPath(newPath), Path.GetFullPath(oldPath), StringComparison.OrdinalIgnoreCase)
			&& !File.Exists(newPath) && File.Exists(oldPath);
	}

	internal static string ChineseLabel(string nameKey, string fallback, Func<string, string> lookup)
	{
		switch (nameKey)
		{
		case "keys.confirm":
			return "确认";
		case "keys.cancel":
			return "取消";
		}
		try
		{
			string text = lookup(nameKey);
			if (!string.IsNullOrEmpty(text) && HasChinese(text))
			{
				return text;
			}
		}
		catch
		{
		}
		return string.IsNullOrEmpty(fallback) ? nameKey : fallback;
	}

	internal static bool HasChinese(string text)
	{
		foreach (char c in text)
		{
			if ((c >= '\u4e00' && c <= '\u9fff') || (c >= '\u3400' && c <= '\u4dbf'))
			{
				return true;
			}
		}
		return false;
	}
}
