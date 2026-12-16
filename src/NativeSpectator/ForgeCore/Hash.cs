using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ForgeCore;

public static class Hash
{
	public static string Sha256Hex(ReadOnlySpan<byte> bytes)
	{
		return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
	}

	public static string Sha256Hex(string text)
	{
		return Sha256Hex(Encoding.UTF8.GetBytes(text));
	}

	public static string Sha256Hex(Stream stream)
	{
		using SHA256 sHA = SHA256.Create();
		return Convert.ToHexString(sHA.ComputeHash(stream)).ToLowerInvariant();
	}
}
