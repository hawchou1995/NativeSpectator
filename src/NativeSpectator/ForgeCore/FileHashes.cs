using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ForgeCore;

public static class FileHashes
{
	private static readonly object Gate = new object();

	private static Dictionary<string, (string Key, string Hash)>? _known;

	internal static string? CacheFile { get; set; }

	public static string Sha256Hex(string path)
	{
		FileInfo fileInfo = new FileInfo(path);
		string text = Key(fileInfo);
		lock (Gate)
		{
			if (_known == null)
			{
				_known = Read();
			}
			if (_known.TryGetValue(fileInfo.FullName, out (string, string) value) && value.Item1 == text)
			{
				return value.Item2;
			}
		}
		string text2;
		using (FileStream stream = fileInfo.OpenRead())
		{
			text2 = Hash.Sha256Hex(stream);
		}
		fileInfo.Refresh();
		if (Key(fileInfo) == text)
		{
			lock (Gate)
			{
				_known[fileInfo.FullName] = (text, text2);
				Write();
			}
		}
		return text2;
	}

	private static string Key(FileInfo info)
	{
		return info.Length + "\t" + info.LastWriteTimeUtc.Ticks + "\t" + info.CreationTimeUtc.Ticks;
	}

	private static Dictionary<string, (string Key, string Hash)> Read()
	{
		Dictionary<string, (string, string)> dictionary = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);
		try
		{
			if (CacheFile == null || !File.Exists(CacheFile))
			{
				return dictionary;
			}
			string[] array = File.ReadAllLines(CacheFile);
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split('\t');
				if (array2.Length != 5 || array2[0].Length == 0 || !long.TryParse(array2[1], out var result) || !long.TryParse(array2[2], out result) || !long.TryParse(array2[3], out result) || array2[4].Length != 64 || !LowerHex(array2[4]))
				{
					dictionary.Clear();
					return dictionary;
				}
				dictionary[array2[0]] = (array2[1] + "\t" + array2[2] + "\t" + array2[3], array2[4]);
			}
		}
		catch (Exception)
		{
			dictionary.Clear();
		}
		return dictionary;
	}

	private static bool LowerHex(string text)
	{
		for (int i = 0; i < text.Length; i++)
		{
			bool flag;
			switch (text[i])
			{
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
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (!flag)
			{
				return false;
			}
		}
		return true;
	}

	private static void Write()
	{
		if (CacheFile == null)
		{
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (var (value, tuple2) in _known)
		{
			stringBuilder.Append(value).Append('\t').Append(tuple2.Item1)
				.Append('\t')
				.Append(tuple2.Item2)
				.Append('\n');
		}
		try
		{
			Store.WriteText(CacheFile, stringBuilder.ToString());
		}
		catch (Exception)
		{
		}
	}
}
