using System;

namespace ForgeVisual;

public static class ColourSpace
{
	public const float EmissionPerUnit = 0.01f;

	public static float ToLinear(float c)
	{
		if (!(c <= 0.04045f))
		{
			return MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
		}
		return c / 12.92f;
	}

	public static float ToSrgb(float l)
	{
		if (!(l <= 0.0031308f))
		{
			return 1.055f * MathF.Pow(l, 5f / 12f) - 0.055f;
		}
		return l * 12.92f;
	}

	public static float Glow(float c, float gain, bool hdr)
	{
		if (!hdr)
		{
			return ToSrgb(ToLinear(c) * ToLinear(gain));
		}
		return ToLinear(c) * gain;
	}

	public static float[] Glow(float[] c, float gain, bool hdr)
	{
		return new float[3]
		{
			Glow(c[0], gain, hdr),
			Glow(c[1], gain, hdr),
			Glow(c[2], gain, hdr)
		};
	}

	public static (float[] Colour, float Gain) FromGlow(float r, float g, float b, bool hdr)
	{
		float[] array = ((!hdr) ? new float[3]
		{
			ToLinear(r),
			ToLinear(g),
			ToLinear(b)
		} : new float[3] { r, g, b });
		float num = Math.Max(array[0], Math.Max(array[1], array[2]));
		if (!(num > 0f))
		{
			return (Colour: new float[3], Gain: 0f);
		}
		return (Colour: new float[3]
		{
			ToSrgb(array[0] / num),
			ToSrgb(array[1] / num),
			ToSrgb(array[2] / num)
		}, Gain: hdr ? num : ToSrgb(num));
	}
}
