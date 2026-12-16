using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace ForgeCore;

public static class Png
{
	public static bool TrySize(IReadOnlyList<byte> bytes, out int width, out int height)
	{
		width = 0;
		height = 0;
		// PNG signature, 13-byte IHDR length and chunk type (original RVA data).
		ReadOnlySpan<byte> signature = stackalloc byte[]
		{
			0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a,
			0x00, 0x00, 0x00, 0x0d, 0x49, 0x48, 0x44, 0x52
		};
		if (bytes.Count < 24)
		{
			return false;
		}
		for (int i = 0; i < signature.Length; i++)
		{
			if (bytes[i] != signature[i])
			{
				return false;
			}
		}
		uint num = BigEndian(bytes, 16);
		uint num2 = BigEndian(bytes, 20);
		if (num == 0 || num2 == 0 || num > int.MaxValue || num2 > int.MaxValue)
		{
			return false;
		}
		width = (int)num;
		height = (int)num2;
		return true;
	}

	public static bool TryJpegSize(IReadOnlyList<byte> bytes, out int width, out int height)
	{
		width = 0;
		height = 0;
		if (bytes.Count < 4 || bytes[0] != byte.MaxValue || bytes[1] != 216)
		{
			return false;
		}
		int num = 2;
		while (num + 4 <= bytes.Count)
		{
			if (bytes[num] != byte.MaxValue)
			{
				return false;
			}
			byte b = bytes[num + 1];
			switch (b)
			{
			case byte.MaxValue:
				num++;
				continue;
			default:
				switch (b)
				{
				case 1:
					break;
				case 217:
				case 218:
					return false;
				default:
				{
					int num2 = (bytes[num + 2] << 8) | bytes[num + 3];
					if (num2 < 2)
					{
						return false;
					}
					if (b >= 192 && b <= 207 && b != 196 && b != 200 && b != 204)
					{
						if (num + 9 > bytes.Count)
						{
							return false;
						}
						height = (bytes[num + 5] << 8) | bytes[num + 6];
						width = (bytes[num + 7] << 8) | bytes[num + 8];
						if (width != 0)
						{
							return height != 0;
						}
						return false;
					}
					num += 2 + num2;
					continue;
				}
				}
				break;
			case 208:
			case 209:
			case 210:
			case 211:
			case 212:
			case 213:
			case 214:
			case 215:
			case 216:
				break;
			}
			num += 2;
		}
		return false;
	}

	public static bool TryDecode(byte[] bytes, int maxSide, out int width, out int height, out byte[] rgba)
	{
		rgba = Array.Empty<byte>();
		if (!TrySize(bytes, out width, out height) || width > maxSide || height > maxSide || bytes.Length < 33)
		{
			return false;
		}
		int num = bytes[24];
		int num2 = bytes[25];
		if (bytes[26] != 0 || bytes[27] != 0 || bytes[28] != 0)
		{
			return false;
		}
		int num3 = num2 switch
		{
			0 => 1,
			2 => 3,
			3 => 1,
			4 => 2,
			6 => 4,
			_ => 0,
		};
		bool flag = num3 == 0;
		if (!flag)
		{
			bool flag2;
			switch (num)
			{
			case 1:
			case 2:
			case 4:
			case 8:
			case 16:
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = !flag2;
		}
		bool flag3 = flag;
		if (!flag3)
		{
			bool flag2;
			switch (num2)
			{
			case 2:
			case 4:
			case 6:
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag3 = flag2 && num < 8;
		}
		if (flag3 || (num2 == 3 && num == 16))
		{
			return false;
		}
		byte[] palette = null;
		byte[] alpha = null;
		MemoryStream memoryStream = new MemoryStream();
		int num4;
		for (int j = 8; j + 12 <= bytes.Length; j += 12 + num4)
		{
			num4 = (int)Math.Min(BigEndian(bytes, j), 2147483647u);
			if (num4 > bytes.Length - j - 12)
			{
				return false;
			}
			switch (Encoding.ASCII.GetString(bytes, j + 4, 4))
			{
			case "PLTE":
				palette = bytes.AsSpan(j + 8, num4).ToArray();
				continue;
			case "tRNS":
				alpha = bytes.AsSpan(j + 8, num4).ToArray();
				continue;
			case "IDAT":
				memoryStream.Write(bytes, j + 8, num4);
				continue;
			default:
				continue;
			case "IEND":
				break;
			}
			break;
		}
		flag3 = num2 == 3 && palette == null;
		if (!flag3)
		{
			flag = ((num2 == 0 || num2 == 2) ? true : false);
			flag3 = flag && alpha != null;
		}
		if (flag3)
		{
			return false;
		}
		int num5 = num3 * num;
		int num6 = (width * num5 + 7) / 8;
		int num7 = Math.Max(1, num5 / 8);
		byte[] raw = new byte[(long)(num6 + 1) * (long)height];
		try
		{
			memoryStream.Position = 0L;
			using ZLibStream zLibStream = new ZLibStream(memoryStream, CompressionMode.Decompress);
			int num8 = 0;
			while (num8 < raw.Length)
			{
				int num9;
				if ((num9 = zLibStream.Read(raw, num8, raw.Length - num8)) == 0)
				{
					flag3 = false;
					goto IL_07ca;
				}
				num8 += num9;
			}
		}
		catch (InvalidDataException)
		{
			flag3 = false;
			goto IL_07ca;
		}
		for (int k = 0; k < height; k++)
		{
			int num10 = k * (num6 + 1) + 1;
			int num11 = num10 - num6 - 1;
			byte b = raw[num10 - 1];
			if (b > 4)
			{
				return false;
			}
			for (int l = 0; l < num6; l++)
			{
				int num12 = ((l >= num7) ? raw[num10 + l - num7] : 0);
				int num13 = ((k > 0) ? raw[num11 + l] : 0);
				int c = ((l >= num7 && k > 0) ? raw[num11 + l - num7] : 0);
				ref byte reference = ref raw[num10 + l];
				int num14 = reference;
				reference = (byte)(num14 + b switch
				{
					0 => 0,
					1 => (byte)num12,
					2 => (byte)num13,
					3 => (byte)(num12 + num13 >> 1),
					_ => Paeth(num12, num13, c),
				});
			}
		}
		byte[] px = new byte[(long)width * (long)height * 4];
		int shift = ((num != 16) ? 1 : 2);
		for (int m = 0; m < height; m++)
		{
			int num15 = m * (num6 + 1) + 1;
			for (int n = 0; n < width; n++)
			{
				int o = (m * width + n) * 4;
				if (num < 8)
				{
					int num16 = n * num;
					int num17 = (raw[num15 + num16 / 8] >> 8 - num - num16 % 8) & ((1 << num) - 1);
					if (num2 == 3)
					{
						Palette(num17);
						continue;
					}
					byte b2 = (byte)(num17 * 255 / ((1 << num) - 1));
					ref byte reference = ref px[o];
					ref byte reference2 = ref px[o + 1];
					ref byte reference3 = ref px[o + 2];
					ref byte reference4 = ref px[o + 3];
					byte b3 = b2;
					byte b4 = b2;
					byte b5 = b2;
					reference = b3;
					reference2 = b4;
					reference3 = b5;
					reference4 = byte.MaxValue;
					continue;
				}
				int p = num15 + n * num3 * shift;
				switch (num2)
				{
				case 0:
				{
					ref byte reference3 = ref px[o];
					ref byte reference2 = ref px[o + 1];
					ref byte reference = ref px[o + 2];
					ref byte reference8 = ref px[o + 3];
					byte b5 = S(0);
					byte b4 = S(0);
					byte b3 = S(0);
					reference3 = b5;
					reference2 = b4;
					reference = b3;
					reference8 = byte.MaxValue;
					break;
				}
				case 2:
				{
					ref byte reference = ref px[o];
					ref byte reference2 = ref px[o + 1];
					ref byte reference3 = ref px[o + 2];
					ref byte reference7 = ref px[o + 3];
					byte b3 = S(0);
					byte b4 = S(1);
					byte b5 = S(2);
					reference = b3;
					reference2 = b4;
					reference3 = b5;
					reference7 = byte.MaxValue;
					break;
				}
				case 3:
					Palette(raw[p]);
					break;
				case 4:
				{
					ref byte reference3 = ref px[o];
					ref byte reference2 = ref px[o + 1];
					ref byte reference = ref px[o + 2];
					ref byte reference6 = ref px[o + 3];
					byte b5 = S(0);
					byte b4 = S(0);
					byte b3 = S(0);
					byte b6 = S(1);
					reference3 = b5;
					reference2 = b4;
					reference = b3;
					reference6 = b6;
					break;
				}
				default:
				{
					ref byte reference = ref px[o];
					ref byte reference2 = ref px[o + 1];
					ref byte reference3 = ref px[o + 2];
					ref byte reference5 = ref px[o + 3];
					byte b6 = S(0);
					byte b3 = S(1);
					byte b4 = S(2);
					byte b5 = S(3);
					reference = b6;
					reference2 = b3;
					reference3 = b4;
					reference5 = b5;
					break;
				}
				}
				void Palette(int index)
				{
					if (index * 3 + 2 >= palette.Length)
					{
						index = 0;
					}
					ref byte reference9 = ref px[o];
					ref byte reference10 = ref px[o + 1];
					ref byte reference11 = ref px[o + 2];
					ref byte reference12 = ref px[o + 3];
					byte b7 = palette[index * 3];
					byte b8 = palette[index * 3 + 1];
					byte b9 = palette[index * 3 + 2];
					byte b10 = ((alpha != null && index < alpha.Length) ? alpha[index] : byte.MaxValue);
					reference9 = b7;
					reference10 = b8;
					reference11 = b9;
					reference12 = b10;
				}
				byte S(int i)
				{
					return raw[p + i * shift];
				}
			}
		}
		rgba = px;
		return true;
		IL_07ca:
		return flag3;
	}

	private static byte Paeth(int a, int b, int c)
	{
		int num = a + b - c;
		int num2 = Math.Abs(num - a);
		int num3 = Math.Abs(num - b);
		int num4 = Math.Abs(num - c);
		return (byte)((num2 <= num3 && num2 <= num4) ? a : ((num3 <= num4) ? b : c));
	}

	private static uint BigEndian(IReadOnlyList<byte> value, int offset)
	{
		return (uint)((value[offset] << 24) | (value[offset + 1] << 16) | (value[offset + 2] << 8) | value[offset + 3]);
	}
}
