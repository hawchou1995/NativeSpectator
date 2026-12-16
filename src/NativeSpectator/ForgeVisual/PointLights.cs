using FX_EffectSystem;
using UnityEngine;

namespace ForgeVisual;

public static class PointLights
{
	public const int Capacity = 32;

	private const float HoldFadeIn = 0.04f;

	private const float HoldGrace = 0.06f;

	private const float HoldFadeOut = 0.12f;

	private static readonly FX_PointLight?[] Lights = new FX_PointLight[32];

	private static readonly Vector3[] Positions = new Vector3[32];

	private static readonly float[] Born = new float[32];

	private static readonly float[] Seen = new float[32];

	private static readonly float[] Life = new float[32];

	private static readonly float[] Ends = new float[32];

	private static readonly float[] Peak = new float[32];

	private static readonly float[] Strength = new float[32];

	private static readonly float[] Flicker = new float[32];

	private static readonly float[] Blink = new float[32];

	private static readonly bool[] Used = new bool[32];

	private static readonly bool[] Held = new bool[32];

	private static readonly bool[] Steady = new bool[32];

	private static readonly bool[] Pinned = new bool[32];

	private static readonly int[] Generation = new int[32];

	private static int _live;

	public static void Flash(Vector3 position, in PointLightSpec spec, float now, float strength = 1f, float delay = 0f)
	{
		if (Plugin.FlashLights.Value)
		{
			int num = Allocate(in spec, now);
			if (num >= 0)
			{
				bool[] held = Held;
				bool flag;
				Steady[num] = (flag = (Pinned[num] = false));
				held[num] = flag;
				Positions[num] = position;
				Born[num] = now + delay;
				Life[num] = Mathf.Max(0.02f, spec.Life);
				Ends[num] = Born[num] + Life[num];
				Strength[num] = strength;
			}
		}
	}

	public static PointLightResult Place(Vector3 position, in PointLightSpec spec, float seconds, float now)
	{
		int num = Allocate(in spec, now);
		if (num < 0)
		{
			return PointLightResult.Full;
		}
		Held[num] = false;
		Steady[num] = (Pinned[num] = true);
		Positions[num] = position;
		Born[num] = now;
		Life[num] = seconds;
		Ends[num] = now + seconds;
		Strength[num] = 1f;
		return PointLightResult.Placed;
	}

	public static void Hold(ref int handle, Vector3 position, in PointLightSpec spec, float now, float strength = 1f)
	{
		int num = Resolve(handle);
		if (num < 0 || !Held[num])
		{
			num = Allocate(in spec, now);
			if (num < 0)
			{
				handle = 0;
				return;
			}
			Held[num] = (Pinned[num] = true);
			Steady[num] = false;
			Born[num] = now;
			handle = ((Generation[num] & 0x7FFFFF) << 8) | (num + 1);
		}
		else
		{
			FX_PointLight? obj = Lights[num];
			obj.SetColor(spec.Color);
			obj.SetRange(spec.Range);
			Peak[num] = spec.Intensity;
		}
		Positions[num] = position;
		Seen[num] = now;
		Strength[num] = strength;
	}

	public static void Release(ref int handle)
	{
		int num = Resolve(handle);
		if (num >= 0 && Held[num])
		{
			Seen[num] = Mathf.Min(Seen[num], Time.time - 0.06f);
		}
		handle = 0;
	}

	public static void Tick(float now)
	{
		if (_live == 0)
		{
			return;
		}
		for (int i = 0; i < 32; i++)
		{
			FX_PointLight fX_PointLight = Lights[i];
			if ((object)fX_PointLight == null)
			{
				continue;
			}
			if (fX_PointLight == null || !fX_PointLight.m_isInUse)
			{
				Forget(i);
				continue;
			}
			float num;
			if (Steady[i])
			{
				if (now >= Ends[i])
				{
					Free(i);
					continue;
				}
				num = 1f;
			}
			else if (Held[i])
			{
				float num2 = now - Seen[i];
				num = Mathf.Clamp01((now - Born[i]) / 0.04f) * ((num2 <= 0.06f) ? 1f : (1f - Mathf.Clamp01((num2 - 0.06f) / 0.12f)));
				if (num2 > 0.17999999f)
				{
					Free(i);
					continue;
				}
			}
			else
			{
				float num3 = now - Born[i];
				if (num3 >= Life[i])
				{
					Free(i);
					continue;
				}
				float num4 = ((num3 < 0f) ? 0f : (1f - num3 / Life[i]));
				num = ((num3 < 0f) ? 0f : (num4 * num4));
			}
			float num5 = ((Flicker[i] == 0f) ? 1f : (1f - Flicker[i] * Mathf.PerlinNoise(now * 14f, (float)i * 3.7f)));
			fX_PointLight.m_intensity = Peak[i] * Strength[i] * num * num5 * LightSlots.Blink(now - Born[i], Blink[i]);
			fX_PointLight.m_position = Positions[i];
			fX_PointLight.UpdateData();
			fX_PointLight.UpdateTransform();
		}
	}

	public static void Clear()
	{
		for (int i = 0; i < 32; i++)
		{
			if ((object)Lights[i] != null)
			{
				Free(i);
			}
		}
	}

	private static int Resolve(int handle)
	{
		if (handle == 0)
		{
			return -1;
		}
		int num = (handle & 0xFF) - 1;
		if (num < 0 || num >= 32 || (object)Lights[num] == null || (Generation[num] & 0x7FFFFF) != handle >> 8)
		{
			return -1;
		}
		return num;
	}

	private static int Allocate(in PointLightSpec spec, float now)
	{
		int num = LightSlots.Pick(Used, Pinned, Ends, now);
		if (num < 0)
		{
			return -1;
		}
		FX_PointLight fX_PointLight = Lights[num];
		if ((object)fX_PointLight == null || fX_PointLight == null || !fX_PointLight.m_isInUse)
		{
			Forget(num);
			if (!FX_Manager.TryAllocateFXLight(out var light, important: false) || light == null)
			{
				return -1;
			}
			fX_PointLight = (Lights[num] = light);
			_live++;
			Used[num] = true;
		}
		Generation[num]++;
		fX_PointLight.SetColor(spec.Color);
		fX_PointLight.SetRange(spec.Range);
		fX_PointLight.m_intensity = 0f;
		Peak[num] = spec.Intensity;
		Flicker[num] = spec.Flicker;
		Blink[num] = spec.Blink;
		return num;
	}

	private static void Forget(int slot)
	{
		if ((object)Lights[slot] != null)
		{
			_live--;
		}
		Lights[slot] = null;
		Used[slot] = Held[slot] = Steady[slot] = Pinned[slot] = false;
		Generation[slot]++;
	}

	private static void Free(int slot)
	{
		FX_PointLight fX_PointLight = Lights[slot];
		Forget(slot);
		if ((object)fX_PointLight != null && !(fX_PointLight == null) && fX_PointLight.m_isInUse)
		{
			fX_PointLight.m_intensity = 0f;
			fX_PointLight.UpdateData();
			FX_Manager.DeallocateFXLight(fX_PointLight);
		}
	}
}
