using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace ForgeCore;

public static class Store
{
	private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
	{
		WriteIndented = true,
		IncludeFields = true
	};

	private static readonly HashSet<string> Known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> Swept = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, (string ModId, string Text)> Pending = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);

	private static bool _writing;

	private static readonly object WriteGate = new object();

	internal static string Root { get; set; } = "";

	public static string PathOf(string modId)
	{
		if (string.IsNullOrWhiteSpace(modId) || modId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
		{
			throw new ArgumentException("A mod ID is a plugin GUID usable as a file name.", "modId");
		}
		if (Root.Length == 0)
		{
			throw new InvalidOperationException("The store folder is set when ForgeCore loads; a mod reads or writes its store after that.");
		}
		return Path.Combine(Root, modId + ".forge");
	}

	public static StoreRead<T> Read<T>(string modId)
	{
		return Read<T>(modId, PathOf(modId));
	}

	public static StoreRead<T> Read<T>(string modId, string path)
	{
		return Read<T>(modId, path, report: true);
	}

	internal static StoreRead<T> Read<T>(string modId, string path, bool report)
	{
		string text = null;
		lock (Pending)
		{
			if (Pending.TryGetValue(path, out (string, string) value))
			{
				text = value.Item2;
			}
		}
		if (text == null && !File.Exists(path))
		{
			return new StoreRead<T>(StoreStatus.Missing, default(T), path);
		}
		try
		{
			T val = JsonSerializer.Deserialize<T>(text ?? File.ReadAllText(path), Json);
			if (val == null)
			{
				throw new JsonException("empty");
			}
			lock (Pending)
			{
				Known.Add(path);
			}
			return new StoreRead<T>(StoreStatus.Read, val, path);
		}
		catch (Exception ex) when (((ex is JsonException || ex is IOException || ex is NotSupportedException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			lock (Pending)
			{
				Known.Remove(path);
			}
			if (report)
			{
				Log.For(modId).Error("core-store-file-cannot-be-read-left", "Store file " + path + " cannot be read; it is left as it is: " + ex);
			}
			return new StoreRead<T>(StoreStatus.Corrupt, default(T), path + ": " + ex);
		}
	}

	public static void WriteText(string path, string text)
	{
		WriteBytes(path, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text));
	}

	public static void WriteBytes(string path, byte[] bytes)
	{
		string directoryName = Path.GetDirectoryName(Path.GetFullPath(path));
		Directory.CreateDirectory(directoryName);
		string text = "." + Path.GetFileName(path) + ".";
		Sweep(path, directoryName, text);
		string text2 = Path.Combine(directoryName, text + Guid.NewGuid().ToString("N") + ".tmp");
		try
		{
			using (FileStream fileStream = new FileStream(text2, FileMode.CreateNew, FileAccess.Write))
			{
				fileStream.Write(bytes, 0, bytes.Length);
				fileStream.Flush(flushToDisk: true);
			}
			int num = 0;
			bool flag = default(bool);
			int num2 = default(int);
			while (true)
			{
				try
				{
					File.Move(text2, path, overwrite: true);
					break;
				}
				catch (IOException ex) when (((Func<bool>)delegate
				{
					// Could not convert BlockContainer to single expression
					flag = num < 9;
					if (flag)
					{
						num2 = ex.HResult & 0xFFFF;
						flag = ((num2 == 5 || (uint)(num2 - 32) <= 1u) ? true : false);
					}
					return flag;
				}).Invoke())
				{
					Thread.Sleep(50);
				}
				catch (UnauthorizedAccessException) when (num < 9)
				{
					Thread.Sleep(50);
				}
				num++;
			}
		}
		catch
		{
			try
			{
				File.Delete(text2);
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
			throw;
		}
	}

	private static void Sweep(string path, string folder, string prefix)
	{
		lock (Swept)
		{
			if (!Swept.Add(path))
			{
				return;
			}
		}
		using Process process = Process.GetCurrentProcess();
		DateTime dateTime = process.StartTime.ToUniversalTime();
		foreach (string item in Directory.EnumerateFiles(folder, prefix + "*.tmp"))
		{
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(item);
			if (!fileNameWithoutExtension.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !Guid.TryParseExact(fileNameWithoutExtension.AsSpan(prefix.Length), "N", out var _))
			{
				continue;
			}
			try
			{
				if (File.GetLastWriteTimeUtc(item) < dateTime)
				{
					File.Delete(item);
				}
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
		}
	}

	public static bool Write<T>(string modId, T value)
	{
		return Write(modId, PathOf(modId), value);
	}

	public static bool Write<T>(string modId, string path, T value)
	{
		bool result;
		try
		{
			bool flag;
			lock (Pending)
			{
				flag = Known.Contains(path);
			}
			if (!flag && File.Exists(path))
			{
				try
				{
					if (JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) == null)
					{
						throw new JsonException("empty");
					}
				}
				catch (JsonException ex)
				{
					Log.For(modId).ErrorOnce("core-store-file-damaged-not-overwritten", "Store file " + path + " is damaged; not overwritten: " + ex);
					result = false;
					goto end_IL_0000;
				}
			}
			string text = JsonSerializer.Serialize(value, Json);
			if (text == "null")
			{
				throw new JsonException("empty");
			}
			lock (Pending)
			{
				Known.Add(path);
				Pending[path] = (modId, text);
				if (!_writing)
				{
					_writing = true;
					goto end_IL_00bb;
				}
				result = true;
				goto end_IL_0000;
				end_IL_00bb:;
			}
			ThreadPool.QueueUserWorkItem(delegate
			{
				WritePending();
			});
			result = true;
			end_IL_0000:;
		}
		catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException || ex2 is NotSupportedException || ex2 is JsonException || ex2 is ArgumentException) ? 1 : 0) != 0)
		{
			Log.For(modId).ErrorOnce("core-store-file-could-not-be-written", "Store file " + path + " could not be written: " + ex2);
			result = false;
		}
		return result;
	}

	public static void Flush()
	{
		while (WriteNext())
		{
		}
	}

	private static void WritePending()
	{
		while (true)
		{
			lock (Pending)
			{
				if (Pending.Count == 0)
				{
					_writing = false;
					break;
				}
			}
			WriteNext();
		}
	}

	private static bool WriteNext()
	{
		lock (WriteGate)
		{
			(string, string) value;
			string text;
			lock (Pending)
			{
				using Dictionary<string, (string, string)>.Enumerator enumerator = Pending.GetEnumerator();
				if (!enumerator.MoveNext())
				{
					return false;
				}
				string key = enumerator.Current.Key;
				value = enumerator.Current.Value;
				text = key;
			}
			try
			{
				WriteText(text, value.Item2);
			}
			catch (Exception ex)
			{
				try
				{
					Log.For(value.Item1).ErrorOnce("core-store-file-could-not-be-written", "Store file " + text + " could not be written: " + ex);
				}
				catch
				{
				}
			}
			lock (Pending)
			{
				if (Pending.TryGetValue(text, out (string, string) value2) && (object)value2.Item2 == value.Item2)
				{
					Pending.Remove(text);
				}
			}
			return true;
		}
	}
}
