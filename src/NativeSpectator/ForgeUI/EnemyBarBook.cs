using System;

namespace ForgeUI;

internal sealed class EnemyBarBook
{
	public struct Bar
	{
		public long Key;

		public bool Used;

		public float Fraction;

		public MeterTrail Trail;

		public float LastHit;

		public float LastDrop;

		public bool InSight;

		public float NextSight;
	}

	public const int Capacity = 12;

	public const float FlashSeconds = 0.12f;

	public const float FadeSeconds = 0.4f;

	public readonly Bar[] Bars = new Bar[12];

	public int Find(long key)
	{
		for (int i = 0; i < 12; i++)
		{
			if (Bars[i].Used && Bars[i].Key == key)
			{
				return i;
			}
		}
		return -1;
	}

	public int Hit(long key, float now, float before, float after, float max, int limit, out long evictedKey)
	{
		evictedKey = 0L;
		limit = Math.Clamp(limit, 1, 12);
		float num = Math.Max(0f, before - after);
		int num2 = Find(key);
		if (num2 < 0)
		{
			for (int i = 0; i < limit; i++)
			{
				if (num2 >= 0)
				{
					break;
				}
				if (!Bars[i].Used)
				{
					num2 = i;
				}
			}
			if (num2 < 0)
			{
				num2 = 0;
				for (int j = 1; j < limit; j++)
				{
					if (Bars[j].LastHit < Bars[num2].LastHit)
					{
						num2 = j;
					}
				}
				evictedKey = Bars[num2].Key;
			}
			float num3 = ((max > 0f) ? Ease.Clamp01(before / max) : 0f);
			Bars[num2] = new Bar
			{
				Key = key,
				Used = true,
				Fraction = num3,
				LastDrop = float.NegativeInfinity,
				InSight = true,
				NextSight = now + 0.1f
			};
			Bars[num2].Trail.Reset(num3);
		}
		ref Bar reference = ref Bars[num2];
		reference.Fraction = ((max > 0f) ? Ease.Clamp01(after / max) : 0f);
		reference.LastHit = now;
		if (num > 0f)
		{
			reference.LastDrop = now;
		}
		return num2;
	}

	public void Sync(int slot, float fraction)
	{
		if (Bars[slot].Used)
		{
			Bars[slot].Fraction = Ease.Clamp01(fraction);
		}
	}

	public void Remove(long key)
	{
		int num = Find(key);
		if (num >= 0)
		{
			Bars[num] = default(Bar);
		}
	}

	public void Tick(float now, float dt, float linger)
	{
		for (int i = 0; i < 12; i++)
		{
			ref Bar reference = ref Bars[i];
			if (reference.Used)
			{
				if (now - reference.LastHit > linger + 0.4f)
				{
					reference = default(Bar);
				}
				else
				{
					reference.Trail.Update(reference.Fraction, dt);
				}
			}
		}
	}

	public static float Alpha(in Bar bar, float now, float linger)
	{
		float num = now - bar.LastHit - linger;
		if (!(num <= 0f))
		{
			return Math.Max(0f, 1f - num / 0.4f);
		}
		return 1f;
	}

	public static bool Flashing(in Bar bar, float now)
	{
		return now - bar.LastDrop < 0.12f;
	}

	public void Clear()
	{
		Array.Clear(Bars);
	}

	public int DueSight(float now, int[] due, int max, ref int cursor, float every)
	{
		int num = 0;
		int num2 = cursor;
		for (int i = 0; i < 12; i++)
		{
			if (num >= max)
			{
				break;
			}
			int num3 = (num2 + i) % 12;
			if (Bars[num3].Used && !(now < Bars[num3].NextSight))
			{
				Bars[num3].NextSight = now + every;
				due[num++] = num3;
				cursor = (num3 + 1) % 12;
			}
		}
		return num;
	}
}
