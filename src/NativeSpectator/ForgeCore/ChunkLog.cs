using System;
using System.IO;

#if FORGECORE_EXTERNAL
namespace ForgeReplay.CompatChunks;
#else
namespace ForgeCore;
#endif

public static class ChunkLog
{
	internal const uint FileMagic = 1196180294u;

	internal const uint ChunkMagic = 1263421507u;

	internal const uint IndexMagic = 1481196358u;

	internal const ushort ContainerVersion = 2;

	internal const int BrotliQuality = 5;

	internal const int BrotliWindow = 22;

	internal const int MaxRawBytes = 67108864;

	internal const int StartBytes = 12;

	internal const int ChunkHeaderBytes = 28;

	internal const int IndexEntryBytes = 24;

	internal const int TrailerBytes = 20;

	private static readonly uint[] Table = MakeTable();

	public static ChunkWriter Create(Stream stream, uint formatVersion)
	{
		return new ChunkWriter(stream, formatVersion);
	}

	public static ChunkReader Open(Stream stream, uint expectedFormatVersion)
	{
		return new ChunkReader(stream, expectedFormatVersion);
	}

	internal static uint Crc32(ReadOnlySpan<byte> data, uint crc = 0u)
	{
		crc = ~crc;
		ReadOnlySpan<byte> readOnlySpan = data;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			byte b = readOnlySpan[i];
			crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
		}
		return ~crc;
	}

	private static uint[] MakeTable()
	{
		uint[] array = new uint[256];
		for (uint num = 0u; num < 256; num++)
		{
			uint num2 = num;
			for (int i = 0; i < 8; i++)
			{
				num2 = (((num2 & (true ? 1u : 0u)) != 0) ? (0xEDB88320u ^ (num2 >> 1)) : (num2 >> 1));
			}
			array[num] = num2;
		}
		return array;
	}

	internal static void PutU32(Span<byte> s, int at, uint v)
	{
		for (int i = 0; i < 4; i++)
		{
			s[at + i] = (byte)(v >> 8 * i);
		}
	}

	internal static void PutU64(Span<byte> s, int at, ulong v)
	{
		for (int i = 0; i < 8; i++)
		{
			s[at + i] = (byte)(v >> 8 * i);
		}
	}

	internal static void PutU16(Span<byte> s, int at, ushort v)
	{
		s[at] = (byte)v;
		s[at + 1] = (byte)(v >> 8);
	}

	internal static uint GetU32(ReadOnlySpan<byte> s, int at)
	{
		uint num = 0u;
		for (int i = 0; i < 4; i++)
		{
			num |= (uint)(s[at + i] << 8 * i);
		}
		return num;
	}

	internal static ulong GetU64(ReadOnlySpan<byte> s, int at)
	{
		ulong num = 0uL;
		for (int i = 0; i < 8; i++)
		{
			num |= (ulong)s[at + i] << 8 * i;
		}
		return num;
	}

	internal static ushort GetU16(ReadOnlySpan<byte> s, int at)
	{
		return (ushort)(s[at] | (s[at + 1] << 8));
	}
}
