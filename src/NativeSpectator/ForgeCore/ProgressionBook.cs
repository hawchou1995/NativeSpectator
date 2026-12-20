using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ForgeCore;

internal static class ProgressionBook
{
	internal sealed class Counts
	{
		public int main;

		public int secondary;

		public int third;

		public int allClear;

		public int noBooster;
	}

	internal sealed class File
	{
		public string schemaVersion = "1.0.0";

		public uint rundownId;

		public string rundownName = "";

		public Dictionary<string, Counts> expeditions = new Dictionary<string, Counts>(StringComparer.Ordinal);

		internal bool CanSave = true;
	}

	internal const string Version = "1.0.0";

	private const string ModId = "HawChow.NativeSpectator.Core";

	private static readonly Dictionary<uint, File> Loaded = new Dictionary<uint, File>();

	internal static string PathOf(uint rundownId)
	{
		return Path.Combine(Store.Root, "Progression", rundownId.ToString(CultureInfo.InvariantCulture) + ".forge");
	}

	internal static File For(uint rundownId)
	{
		if (Loaded.TryGetValue(rundownId, out File value))
		{
			return value;
		}
		string path = PathOf(rundownId);
		StoreRead<File> storeRead = Store.Read<File>("HawChow.NativeSpectator.Core", path, report: false);
		File value2 = storeRead.Value;
		string text;
		if (value2 == null)
		{
			text = storeRead.Detail;
		}
		else if (value2.schemaVersion != "1.0.0")
		{
			text = "format version " + value2.schemaVersion;
		}
		else
		{
			File file = value2;
			text = ((file.expeditions != null && !file.expeditions.ContainsValue(null)) ? null : "missing expedition counts");
		}
		string text2 = text;
		if (text2 == null)
		{
			return Loaded[rundownId] = storeRead.Value;
		}
		bool canSave = storeRead.Status == StoreStatus.Missing || MoveAside(path, text2);
		return Loaded[rundownId] = new File
		{
			rundownId = rundownId,
			CanSave = canSave
		};
	}

	private static bool MoveAside(string path, string why)
	{
		string text = path + ".damaged-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
		try
		{
			System.IO.File.Move(path, text);
			Log.For("HawChow.NativeSpectator.Core").Error("core-progression-file-unreadable", "Progression file " + path + " cannot be read (" + why + "); it was moved to " + text + " and this Rundown starts with no progress.");
			return true;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			Log.For("HawChow.NativeSpectator.Core").Error("core-progression-file-unreadable", "Progression file " + path + " cannot be read (" + why + ") and could not be moved aside (" + ex.Message + "); this Rundown shows no progress and none is saved this session.");
			return false;
		}
	}

	internal static ExpeditionProgress Get(uint rundownId, string key)
	{
		if (!For(rundownId).expeditions.TryGetValue(key, out Counts value))
		{
			return default(ExpeditionProgress);
		}
		return new ExpeditionProgress(value.main, value.secondary, value.third, value.allClear, value.noBooster);
	}

	internal static void Record(ExpeditionClear clear, string key, string rundownName)
	{
		File file = For(clear.RundownId);
		if (file.CanSave)
		{
			file.rundownName = rundownName;
			if (!file.expeditions.TryGetValue(key, out Counts value))
			{
				value = (file.expeditions[key] = new Counts());
			}
			if (clear.Main)
			{
				value.main++;
			}
			if (clear.Secondary)
			{
				value.secondary++;
			}
			if (clear.Third)
			{
				value.third++;
			}
			if (clear.AllClear)
			{
				value.allClear++;
			}
			if (clear.NoBooster)
			{
				value.noBooster++;
			}
			Store.Write("HawChow.NativeSpectator.Core", PathOf(clear.RundownId), file);
		}
	}

	internal static void Reset(uint rundownId)
	{
		File file = For(rundownId);
		if (file.CanSave)
		{
			file.expeditions.Clear();
			Store.Write("HawChow.NativeSpectator.Core", PathOf(rundownId), file);
		}
	}

	internal static IEnumerable<KeyValuePair<string, Counts>> Expeditions(uint rundownId)
	{
		return For(rundownId).expeditions;
	}

	internal static void Forget()
	{
		Loaded.Clear();
	}
}
