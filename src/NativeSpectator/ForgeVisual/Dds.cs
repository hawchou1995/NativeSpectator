using System;
using System.Collections.Generic;
using System.Linq;

namespace ForgeVisual;

public sealed class Dds
{
	public const int HeaderSize = 148;

	public const int MaxSide = 16384;

	private const uint Magic = 542327876u;

	private const uint FourCcDx10 = 808540228u;

	private const int Bc1 = 71;

	private const int Bc1Srgb = 72;

	private const int Bc3 = 77;

	private const int Bc3Srgb = 78;

	public int Width;

	public int Height;

	public int MipCount;

	public bool Alpha;

	public bool Srgb;

	public byte[] Data = Array.Empty<byte>();

	public static bool IsDds(byte[] head)
	{
		if (head.Length >= 4)
		{
			return BitConverter.ToUInt32(head, 0) == 542327876;
		}
		return false;
	}

	public static int Mips(int width, int height)
	{
		int num = 1;
		for (int num2 = Math.Max(width, height); num2 > 1; num2 >>= 1)
		{
			num++;
		}
		return num;
	}

	public static long BlockBytes(int width, int height, int mips, bool alpha)
	{
		long num = 0L;
		for (int i = 0; i < mips; i++)
		{
			num += (long)((Math.Max(1, width >> i) + 3) / 4) * (long)((Math.Max(1, height >> i) + 3) / 4) * (alpha ? 16 : 8);
		}
		return num;
	}

	public static byte[] Write(int width, int height, bool alpha, bool srgb, IReadOnlyList<byte[]> levels)
	{
		byte[] data = new byte[148 + ((IEnumerable<byte[]>)levels).Sum((Func<byte[], long>)((byte[] l) => l.Length))];
		U32(0, 542327876L);
		U32(4, 124L);
		U32(8, 659463L);
		U32(12, height);
		U32(16, width);
		U32(20, BlockBytes(width, height, 1, alpha));
		U32(28, levels.Count);
		U32(76, 32L);
		U32(80, 4L);
		U32(84, 808540228L);
		U32(108, 4198408L);
		U32(128, (!alpha) ? (srgb ? 72 : 71) : (srgb ? 78 : 77));
		U32(132, 3L);
		U32(140, 1L);
		int num = 148;
		foreach (byte[] level in levels)
		{
			level.CopyTo(data, num);
			num += level.Length;
		}
		return data;
		void U32(int at, long v)
		{
			BitConverter.TryWriteBytes(data.AsSpan(at), (uint)v);
		}
	}

	public static Dds? TryRead(byte[] data, bool linear, bool normal, out string failure)
	{
		byte[] data2 = data;
		failure = "";
		if (data2.Length < 148)
		{
			failure = "shorter than a DDS header";
			return null;
		}
		if (U32(0) != 542327876 || U32(4) != 124 || U32(76) != 32 || (U32(80) & 4) == 0 || U32(84) != 808540228)
		{
			failure = "not a DDS file with the DX10 header";
			return null;
		}
		if (U32(132) != 3 || U32(140) != 1 || U32(24) > 1)
		{
			failure = "not a single 2D texture";
			return null;
		}
		int num = (int)U32(128);
		if (((uint)(num - 71) > 1u && (uint)(num - 77) > 1u) || 1 == 0)
		{
			failure = $"DXGI format {num} is not BC1 or BC3";
			return null;
		}
		Dds dds = new Dds();
		dds.Width = (int)Math.Min(U32(16), 2147483647u);
		dds.Height = (int)Math.Min(U32(12), 2147483647u);
		dds.MipCount = (int)Math.Min(U32(28), 2147483647u);
		Dds dds2 = dds;
		bool alpha = (uint)(num - 77) <= 1u;
		dds2.Alpha = alpha;
		Dds dds3 = dds;
		bool srgb = ((num == 72 || num == 78) ? true : false);
		dds3.Srgb = srgb;
		dds.Data = data2;
		Dds dds4 = dds;
		int width = dds4.Width;
		srgb = ((width < 4 || width > 16384) ? true : false);
		alpha = srgb;
		if (!alpha)
		{
			int height = dds4.Height;
			bool flag = ((height < 4 || height > 16384) ? true : false);
			alpha = flag;
		}
		if (alpha || dds4.Width % 4 != 0 || dds4.Height % 4 != 0)
		{
			failure = $"{dds4.Width}x{dds4.Height}: sides must be multiples of 4 from 4 to {16384}";
		}
		else if (dds4.MipCount != Mips(dds4.Width, dds4.Height))
		{
			failure = $"{dds4.MipCount} mips, the full chain is {Mips(dds4.Width, dds4.Height)}";
		}
		else if (data2.Length - 148 != BlockBytes(dds4.Width, dds4.Height, dds4.MipCount, dds4.Alpha))
		{
			failure = $"{data2.Length - 148} bytes of blocks, {dds4.Width}x{dds4.Height} with mips needs {BlockBytes(dds4.Width, dds4.Height, dds4.MipCount, dds4.Alpha)}";
		}
		else if (dds4.Srgb == linear)
		{
			failure = (dds4.Srgb ? "sRGB" : "linear") + " data for " + (normal ? "a normal map" : (linear ? "a linear texture" : "a colour texture"));
		}
		else if (normal && !dds4.Alpha)
		{
			failure = "a normal map needs BC3 (x in alpha)";
		}
		if (failure.Length != 0)
		{
			return null;
		}
		return dds4;
		uint U32(int at)
		{
			return BitConverter.ToUInt32(data2, at);
		}
	}
}
