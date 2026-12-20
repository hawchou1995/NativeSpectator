using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ForgeCore;
#if FORGECORE_EXTERNAL
using ChunkInfo = ForgeReplay.CompatChunks.ChunkInfo;
using ChunkLog = ForgeReplay.CompatChunks.ChunkLog;
using ChunkLogFormatException = ForgeReplay.CompatChunks.ChunkLogFormatException;
using ChunkReader = ForgeReplay.CompatChunks.ChunkReader;
#endif

namespace ForgeReplay;

internal static class ReplayLibrary
{
	internal const int Keep = 20;

	internal const string StarredFolder = "starred";

	private static readonly Dictionary<string, (long Length, DateTime Written, ReplayEntry Entry)> Known = new Dictionary<string, (long, DateTime, ReplayEntry)>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, Task<ReplayEntry>> Conversions = new Dictionary<string, Task<ReplayEntry>>(StringComparer.OrdinalIgnoreCase);

	private static int _conversionRevision;

	internal static Action<string, string>? ConversionFailed;

	internal static int ConversionRevision => Volatile.Read(ref _conversionRevision);

	internal static List<ReplayEntry> List(string folder, bool waitForConversion = false)
	{
		List<ReplayEntry> source = (from e in Scan(folder, starred: false, waitForConversion).Concat(Scan(Path.Combine(folder, "starred"), starred: true, waitForConversion))
			orderby e.Start descending
			select e).ToList();
		int recent = 0;
		return source.Where((ReplayEntry e) => e.Starred || ++recent <= 20).ToList();
	}

	internal static ReplayEntry? Find(string folder, string path, bool waitForConversion = false)
	{
		path = Path.GetFullPath(path);
		folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
		string directoryName = Path.GetDirectoryName(path);
		bool flag = string.Equals(directoryName, Path.Combine(folder, "starred"), StringComparison.OrdinalIgnoreCase);
		if (!flag && !string.Equals(directoryName, folder, StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		if (!string.Equals(Path.GetExtension(path), ".frpl", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
		{
			return null;
		}
		return One(path, flag, waitForConversion);
	}

	internal static int Prune(string folder, long limitBytes = 0L)
	{
		if (!Directory.Exists(folder))
		{
			return 0;
		}
		List<string> list = Directory.GetFiles(folder, "*.frpl").OrderByDescending<string, string>((string f) => Path.GetFileName(f), StringComparer.Ordinal).ToList();
		long num = TotalBytes(folder);
		int num2 = 0;
		int num3 = list.Count - 1;
		while (num3 >= 1 && (num3 >= 20 || (limitBytes > 0 && num > limitBytes)))
		{
			num -= new FileInfo(list[num3]).Length;
			Delete(list[num3]);
			num2++;
			num3--;
		}
		return num2;
	}

	internal static long TotalBytes(string folder)
	{
		long num = 0L;
		string[] array = new string[2]
		{
			folder,
			Path.Combine(folder, "starred")
		};
		foreach (string path in array)
		{
			if (Directory.Exists(path))
			{
				string[] files = Directory.GetFiles(path, "*.frpl");
				foreach (string fileName in files)
				{
					num += new FileInfo(fileName).Length;
				}
			}
		}
		return num;
	}

	internal static void Delete(string path)
	{
		File.Delete(path);
		string path2 = StatsExport.PathOf(path);
		if (File.Exists(path2))
		{
			File.Delete(path2);
		}
		lock (Known)
		{
			Known.Remove(path);
		}
	}

	private static IEnumerable<ReplayEntry> Scan(string folder, bool starred, bool waitForConversion)
	{
		if (!Directory.Exists(folder))
		{
			yield break;
		}
		string[] files = Directory.GetFiles(folder, "*.frpl");
		foreach (string path in files)
		{
			ReplayEntry replayEntry;
			try
			{
				replayEntry = One(path, starred, waitForConversion);
			}
			catch (FileNotFoundException)
			{
				continue;
			}
			yield return replayEntry;
		}
	}

	internal static ReplayEntry One(string path, bool starred, bool waitForConversion = false)
	{
		FileInfo fileInfo = new FileInfo(path);
		Task<ReplayEntry> value2;
		lock (Known)
		{
			if (Known.TryGetValue(path, out (long, DateTime, ReplayEntry) value) && fileInfo.Exists && value.Item1 == fileInfo.Length && value.Item2 == fileInfo.LastWriteTimeUtc)
			{
				return value.Item3;
			}
			Conversions.TryGetValue(path, out value2);
		}
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
		int num = fileNameWithoutExtension.IndexOf('_');
		string level = ((num < 0) ? fileNameWithoutExtension : fileNameWithoutExtension.Substring(num + 1));
		DateTime.TryParseExact((num < 0) ? fileNameWithoutExtension : fileNameWithoutExtension.Substring(0, num), "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result);
		ReplayEntry placeholder = new ReplayEntry(path, starred, result, level, 0u, Outcome.Unknown, Complete: false, null, null);
		if (value2 != null)
		{
			return Result(placeholder, value2, waitForConversion);
		}
		ReplayEntry replayEntry;
		try
		{
			replayEntry = Read(placeholder);
		}
		catch (ChunkLogFormatException ex) when (ex.FoundVersion.HasValue)
		{
			lock (Known)
			{
				if (!Conversions.TryGetValue(path, out value2))
				{
					uint version = ex.FoundVersion.Value;
					value2 = Task.Run(() => Convert(placeholder, version));
					Conversions[path] = value2;
					value2.ContinueWith((Task<ReplayEntry> _) => Interlocked.Increment(ref _conversionRevision), TaskScheduler.Default);
				}
			}
			return Result(placeholder, value2, waitForConversion);
		}
		lock (Known)
		{
			if (fileInfo.Exists)
			{
				Known[path] = (fileInfo.Length, fileInfo.LastWriteTimeUtc, replayEntry);
			}
		}
		return replayEntry;
	}

	private static ReplayEntry Result(ReplayEntry entry, Task<ReplayEntry> conversion, bool wait)
	{
		if (wait || conversion.IsCompleted)
		{
			return conversion.GetAwaiter().GetResult();
		}
		return entry with
		{
			Converting = true
		};
	}

	private static ReplayEntry Convert(ReplayEntry entry, uint version)
	{
		FileInfo fileInfo = new FileInfo(entry.Path);
		ReplayEntry replayEntry;
		try
		{
			ReplayUpgrade.Upgrade(entry.Path, version);
			replayEntry = Read(entry);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is FormatException || ex is OverflowException || ex is InvalidDataException || ex is ChunkLogFormatException || ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException) ? 1 : 0) != 0)
		{
			replayEntry = entry with
			{
				Refusal = ex.Message,
				ConversionError = ex.Message
			};
			ConversionFailed?.Invoke("replay-conversion-failed", entry.Path + ": " + ex.Message);
		}
		lock (Known)
		{
			fileInfo.Refresh();
			if (fileInfo.Exists)
			{
				Known[entry.Path] = (fileInfo.Length, fileInfo.LastWriteTimeUtc, replayEntry);
			}
			Conversions.Remove(entry.Path);
			return replayEntry;
		}
	}

	private static ReplayEntry Read(ReplayEntry entry)
	{
		string path = entry.Path;
		try
		{
			using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			ChunkReader chunkReader = ChunkLog.Open(stream, 13u);
			ReplayHeader replayHeader = null;
			Outcome outcome = Outcome.Unknown;
			uint num = 0u;
			RunSummary runSummary = null;
			foreach (ChunkInfo chunk in chunkReader.Chunks)
			{
				if (chunk.Type == 0 && replayHeader == null)
				{
					replayHeader = ReplayHeader.Decode(chunkReader.Read(chunk));
				}
				else if (chunk.Type == 3)
				{
					runSummary = RunSummary.Decode(chunkReader.Read(chunk));
					outcome = runSummary.Outcome;
				}
				else
				{
					num = Math.Max(num, chunk.EndMs);
				}
			}
			return entry with
			{
				DurationMs = num,
				Outcome = outcome,
				Complete = chunkReader.IsComplete,
				Header = replayHeader,
				Refusal = ((replayHeader == null) ? "The recording has no header." : null),
				Summary = runSummary
			};
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is FormatException || ex is OverflowException || ex is InvalidDataException || ex is ChunkLogFormatException { FoundVersion: null }) ? 1 : 0) != 0)
		{
			return entry with
			{
				Refusal = "The recording cannot be read: " + ex.Message
			};
		}
	}
}
