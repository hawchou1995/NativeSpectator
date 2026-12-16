using System;

namespace ForgeCore;

public static class Compact
{
	public const int MaxVarBytes = 10;

	public const int QuaternionBytes = 6;

	private const int QuatBits = 15;

	private const int QuatMax = 32767;

	private const float QuatRange = 0.70710677f;

	public static ulong ZigZag(long value)
	{
		return (ulong)((value << 1) ^ (value >> 63));
	}

	public static long UnZigZag(ulong value)
	{
		return (long)((value >> 1) ^ (0L - (value & 1)));
	}

	public static void WriteVar(byte[] buffer, ref int position, ulong value)
	{
		while (value >= 128)
		{
			buffer[position++] = (byte)(value | 0x80);
			value >>= 7;
		}
		buffer[position++] = (byte)value;
	}

	public static ulong ReadVar(byte[] buffer, ref int position)
	{
		ulong num = 0uL;
		for (int i = 0; i < 64; i += 7)
		{
			if (position >= buffer.Length)
			{
				throw new FormatException("A variable-length integer runs past the end of the data.");
			}
			byte b = buffer[position++];
			if (i == 63 && b > 1)
			{
				throw new FormatException("A variable-length integer does not fit 64 bits.");
			}
			num |= (ulong)((long)(b & 0x7F) << i);
			if ((b & 0x80) == 0)
			{
				return num;
			}
		}
		throw new FormatException("A variable-length integer is longer than 10 bytes.");
	}

	public static void WriteVarSigned(byte[] buffer, ref int position, long value)
	{
		WriteVar(buffer, ref position, ZigZag(value));
	}

	public static long ReadVarSigned(byte[] buffer, ref int position)
	{
		return UnZigZag(ReadVar(buffer, ref position));
	}

	public static void WriteDelta(byte[] buffer, ref int position, long previous, long current)
	{
		WriteVarSigned(buffer, ref position, current - previous);
	}

	public static long ReadDelta(byte[] buffer, ref int position, long previous)
	{
		return previous + ReadVarSigned(buffer, ref position);
	}

	public static int Quantize(float value, float min, float step, int maxSteps)
	{
		if (step <= 0f)
		{
			throw new ArgumentOutOfRangeException("step", "A quantization step is positive.");
		}
		float num = MathF.Round((value - min) / step);
		if (float.IsNaN(num))
		{
			return 0;
		}
		if (!(num <= 0f))
		{
			if (!(num >= (float)maxSteps))
			{
				return (int)num;
			}
			return maxSteps;
		}
		return 0;
	}

	public static float Dequantize(int steps, float min, float step)
	{
		return min + (float)steps * step;
	}

	public static void WriteUInt16(byte[] buffer, ref int position, ushort value)
	{
		buffer[position++] = (byte)value;
		buffer[position++] = (byte)(value >> 8);
	}

	public static ushort ReadUInt16(byte[] buffer, ref int position)
	{
		if (position + 2 > buffer.Length)
		{
			throw new FormatException("A 16-bit value runs past the end of the data.");
		}
		ushort result = (ushort)(buffer[position] | (buffer[position + 1] << 8));
		position += 2;
		return result;
	}

	public static void WriteQuaternion(byte[] buffer, ref int position, float x, float y, float z, float w)
	{
		Span<float> span = stackalloc float[4] { x, y, z, w };
		float num = MathF.Sqrt(x * x + y * y + z * z + w * w);
		if (!(num > 0f))
		{
			throw new ArgumentException("A quaternion cannot be zero or not a number.");
		}
		int num2 = 0;
		for (int i = 1; i < 4; i++)
		{
			if (MathF.Abs(span[i]) > MathF.Abs(span[num2]))
			{
				num2 = i;
			}
		}
		float num3 = ((span[num2] < 0f) ? (-1f) : 1f);
		ulong num4 = (ulong)num2;
		int num5 = 2;
		for (int j = 0; j < 4; j++)
		{
			if (j != num2)
			{
				int num6 = Quantize(span[j] * num3 / num, -0.70710677f, 4.315969E-05f, 32767);
				num4 |= (ulong)((long)num6 << num5);
				num5 += 15;
			}
		}
		for (int k = 0; k < 6; k++)
		{
			buffer[position++] = (byte)(num4 >> 8 * k);
		}
	}

	public static void ReadQuaternion(byte[] buffer, ref int position, out float x, out float y, out float z, out float w)
	{
		if (position + 6 > buffer.Length)
		{
			throw new FormatException("A quaternion runs past the end of the data.");
		}
		ulong num = 0uL;
		for (int i = 0; i < 6; i++)
		{
			num |= (ulong)buffer[position++] << 8 * i;
		}
		int num2 = (int)(num & 3);
		Span<float> span = stackalloc float[4];
		int num3 = 2;
		float num4 = 0f;
		for (int j = 0; j < 4; j++)
		{
			if (j != num2)
			{
				int steps = (int)((num >> num3) & 0x7FFF);
				span[j] = Dequantize(steps, -0.70710677f, 4.315969E-05f);
				num4 += span[j] * span[j];
				num3 += 15;
			}
		}
		span[num2] = MathF.Sqrt(MathF.Max(0f, 1f - num4));
		x = span[0];
		y = span[1];
		z = span[2];
		w = span[3];
	}
}
