using System;
using System.IO;

namespace ForgeReplay;

internal static class ReplayShelf
{
	internal static string? Star(ReplayEntry entry, bool starred, string folder, string? recording)
	{
		if (entry.Starred == starred)
		{
			return entry.Path;
		}
		if (recording != null && string.Equals(Path.GetFullPath(recording), Path.GetFullPath(entry.Path), StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		string obj = (starred ? Path.Combine(folder, "starred") : folder);
		Directory.CreateDirectory(obj);
		string text = Path.Combine(obj, Path.GetFileName(entry.Path));
		File.Move(entry.Path, text);
		string text2 = StatsExport.PathOf(entry.Path);
		if (File.Exists(text2))
		{
			try
			{
				File.Move(text2, StatsExport.PathOf(text), overwrite: true);
			}
			catch
			{
				File.Move(text, entry.Path);
				throw;
			}
		}
		return text;
	}
}
