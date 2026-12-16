using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ForgeCore;

internal sealed class Fingerprint
{
	private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

	public const long SmallFileBytes = 1048576L;

	public int Count { get; private set; }

	public Fingerprint Add(string label, string? value)
	{
		return Write('s', label, value);
	}

	public Fingerprint Add(string label, long value)
	{
		return Write('i', label, value.ToString(CultureInfo.InvariantCulture));
	}

	public Fingerprint Add(string label, ulong value)
	{
		return Write('u', label, value.ToString(CultureInfo.InvariantCulture));
	}

	public Fingerprint Add(string label, bool value)
	{
		return Write('b', label, value ? "1" : "0");
	}

	public Fingerprint Add(string label, double value, int decimals)
	{
		if (double.IsNaN(value) || double.IsInfinity(value))
		{
			return Write('d', label, value.ToString(CultureInfo.InvariantCulture));
		}
		double num = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
		if (num == 0.0)
		{
			num = 0.0;
		}
		return Write('d', label, num.ToString("F" + decimals, CultureInfo.InvariantCulture));
	}

	public Fingerprint Add(string label, Fingerprint inner)
	{
		return Write('f', label, inner.Hex());
	}

	public static string OfFolder(string folder)
	{
		string folder2 = folder;
		string[] array = (from file in Directory.GetFiles(folder2, "*", SearchOption.AllDirectories)
			select Path.GetRelativePath(folder2, file).Replace('\\', '/')).ToArray();
		Array.Sort(array, (IComparer<string>?)StringComparer.Ordinal);
		Fingerprint fingerprint = new Fingerprint();
		string[] array2 = array;
		foreach (string text in array2)
		{
			string text2 = Path.Combine(folder2, text);
			long length = new FileInfo(text2).Length;
			fingerprint.Add(text, length);
			if (length <= 1048576)
			{
				fingerprint.Add(text + "#content", Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(text2))));
			}
		}
		return fingerprint.Hex();
	}

	private Fingerprint Write(char tag, string label, string? value)
	{
		_hash.AppendData(new byte[1] { (byte)tag });
		Append(label);
		if (value == null)
		{
			_hash.AppendData(BitConverter.GetBytes(-1));
		}
		else
		{
			Append(value);
		}
		Count++;
		return this;
	}

	private void Append(string text)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(text);
		_hash.AppendData(BitConverter.GetBytes(bytes.Length));
		_hash.AppendData(bytes);
	}

	public string Hex()
	{
		byte[] currentHash = _hash.GetCurrentHash();
		StringBuilder stringBuilder = new StringBuilder(32);
		for (int i = 0; i < 16; i++)
		{
			stringBuilder.Append(currentHash[i].ToString("x2", CultureInfo.InvariantCulture));
		}
		return stringBuilder.ToString();
	}
}
