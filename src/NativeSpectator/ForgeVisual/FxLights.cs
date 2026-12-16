using System;
using UnityEngine;

namespace ForgeVisual;

internal static class FxLights
{
	private const int IndexBits = 3;

	public const int Max = 8;

	private const float HoldGrace = 0.25f;

	private static readonly float[] Until = new float[8];

	private static readonly int[] Generation = new int[8];

	private static int Take(float now, float until)
	{
		for (int i = 0; i < 8; i++)
		{
			if (Until[i] <= now)
			{
				Until[i] = until;
				return Token(i, ++Generation[i]);
			}
		}
		return -1;
	}

	private static int Token(int index, int generation)
	{
		return ((generation & 0xFFFFFFF) << 3) | index;
	}

	internal static PointLightSpec Coloured(in PointLightSpec spec, Color colour, float reach)
	{
		float num = Mathf.Max(colour.r * 0.299f + colour.g * 0.587f + colour.b * 0.114f, 0.05f);
		Color color = new Color(colour.r / num, colour.g / num, colour.b / num, 1f);
		return new PointLightSpec(spec.Color * color, spec.Range * reach, spec.Intensity, spec.Life, spec.Flicker);
	}

	internal static void Flash(in PointLightSpec spec, float delay, Vector3 position, Color colour, float reach, float now)
	{
		if (Take(now, now + delay + spec.Life) >= 0)
		{
			PointLightSpec spec2 = Coloured(in spec, colour, reach);
			PointLights.Flash(position, in spec2, now, 1f, delay);
		}
	}

	internal static void Hold(in PointLightSpec spec, ref int place, ref int handle, Vector3 position, Color colour, float reach, float now)
	{
		int num = place & 7;
		if (place >= 0 && Until[num] > now && Token(num, Generation[num]) == place)
		{
			Until[num] = now + 0.25f;
		}
		else if ((place = Take(now, now + 0.25f)) < 0)
		{
			return;
		}
		PointLightSpec spec2 = Coloured(in spec, colour, reach);
		PointLights.Hold(ref handle, position, in spec2, now);
	}

	internal static void Clear()
	{
		Array.Clear(Until, 0, 8);
	}
}
