using System;
using System.Text;

namespace ForgeCore;

public static class Fnv
{
	public const uint Offset32 = 2166136261u;

	public const uint Prime32 = 16777619u;

	public const ulong Offset64 = 14695981039346656037uL;

	public const ulong Prime64 = 1099511628211uL;

	public static uint Mix32(uint hash, byte value)
	{
		return (hash ^ value) * 16777619;
	}

	public static ulong Mix64(ulong hash, byte value)
	{
		return (hash ^ value) * 1099511628211L;
	}

	public static uint Mix32(uint hash, uint value)
	{
		for (int i = 0; i < 32; i += 8)
		{
			hash = Mix32(hash, (byte)(value >> i));
		}
		return hash;
	}

	public static uint Mix32(uint hash, int value)
	{
		return Mix32(hash, (uint)value);
	}

	public static uint Mix32(uint hash, ulong value)
	{
		for (int i = 0; i < 64; i += 8)
		{
			hash = Mix32(hash, (byte)(value >> i));
		}
		return hash;
	}

	public static ulong Mix64(ulong hash, ulong value)
	{
		for (int i = 0; i < 64; i += 8)
		{
			hash = Mix64(hash, (byte)(value >> i));
		}
		return hash;
	}

	public static ulong Mix64(ulong hash, long value)
	{
		return Mix64(hash, (ulong)value);
	}

	public static uint MixUtf8(uint hash, string text)
	{
		Span<byte> destination = stackalloc byte[4];
		foreach (Rune item in text.EnumerateRunes())
		{
			int num = item.EncodeToUtf8(destination);
			for (int i = 0; i < num; i++)
			{
				hash = Mix32(hash, destination[i]);
			}
		}
		return hash;
	}

	public static ulong MixUtf8(ulong hash, string text)
	{
		Span<byte> destination = stackalloc byte[4];
		foreach (Rune item in text.EnumerateRunes())
		{
			int num = item.EncodeToUtf8(destination);
			for (int i = 0; i < num; i++)
			{
				hash = Mix64(hash, destination[i]);
			}
		}
		return hash;
	}

	public static uint Hash32(ReadOnlySpan<byte> bytes)
	{
		uint num = 2166136261u;
		ReadOnlySpan<byte> readOnlySpan = bytes;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			byte value = readOnlySpan[i];
			num = Mix32(num, value);
		}
		return num;
	}

	public static ulong Hash64(ReadOnlySpan<byte> bytes)
	{
		ulong num = 14695981039346656037uL;
		ReadOnlySpan<byte> readOnlySpan = bytes;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			byte value = readOnlySpan[i];
			num = Mix64(num, value);
		}
		return num;
	}

	public static uint Hash32(string text)
	{
		return Hash32(Encoding.UTF8.GetBytes(text));
	}

	public static ulong Hash64(string text)
	{
		return Hash64(Encoding.UTF8.GetBytes(text));
	}
}
