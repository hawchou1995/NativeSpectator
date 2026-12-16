using System;

namespace ForgeUI;

public readonly record struct HeldMagazine(bool Limited, int Clip, int Size)
{
	public static HeldMagazine Unlimited => default(HeldMagazine);

	public float Fraction
	{
		get
		{
			if (Limited)
			{
				if (Size <= 0)
				{
					if (Clip <= 0)
					{
						return 0f;
					}
					return 1f;
				}
				return Math.Clamp((float)Clip / (float)Size, 0f, 1f);
			}
			return 1f;
		}
	}

	public static HeldMagazine Of(in SlotFacts slot)
	{
		if (!slot.Infinite && slot.Clip >= 0)
		{
			return new HeldMagazine(Limited: true, slot.Clip, slot.ClipSize);
		}
		return Unlimited;
	}

	public static HeldMagazine Pick(ReadOnlySpan<SlotFacts> slots)
	{
		for (int i = 0; i < slots.Length; i++)
		{
			if (slots[i].Selected)
			{
				return Of(in slots[i]);
			}
		}
		return Unlimited;
	}
}
