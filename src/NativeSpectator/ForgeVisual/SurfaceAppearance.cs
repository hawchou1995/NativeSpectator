using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace ForgeVisual;

public sealed record SurfaceAppearance(float[]? Tint, float[]? GlowColor, float GlowBrightness, bool? Invisible = null, IReadOnlyList<SurfaceSlot>? Slots = null)
{
	public bool ShadowOnly => Invisible == true;

	public bool Empty
	{
		get
		{
			if (Tint == null)
			{
				return GlowColor == null;
			}
			return false;
		}
	}

	public const int MaximumSlots = 64;

	public static SurfaceAppearance? Over(SurfaceAppearance? outer, SurfaceAppearance? inner)
	{
		if (!(outer == null))
		{
			if (!(inner == null))
			{
				return new SurfaceAppearance(outer.Tint ?? inner.Tint, outer.GlowColor ?? inner.GlowColor, (outer.GlowColor != null) ? outer.GlowBrightness : inner.GlowBrightness, outer.Invisible ?? inner.Invisible, outer.Slots ?? inner.Slots);
			}
			return outer;
		}
		return inner;
	}

	public SurfaceAppearance ForSlot(int index)
	{
		if (Slots != null)
		{
			foreach (SurfaceSlot slot in Slots)
			{
				if (slot.Index == index)
				{
					return new SurfaceAppearance(slot.Tint ?? Tint, slot.GlowColor ?? GlowColor, (slot.GlowColor != null) ? slot.GlowBrightness : GlowBrightness, slot.Invisible ?? Invisible);
				}
			}
		}
		if (Slots != null)
		{
			return new SurfaceAppearance(Tint, GlowColor, GlowBrightness, Invisible);
		}
		return this;
	}

	public string Key()
	{
		StringBuilder stringBuilder = new StringBuilder(64);
		Append(stringBuilder, Tint, GlowColor, GlowBrightness, Invisible);
		if (Slots != null)
		{
			foreach (SurfaceSlot slot in Slots)
			{
				stringBuilder.Append('|').Append(slot.Index.ToString(CultureInfo.InvariantCulture)).Append(':');
				Append(stringBuilder, slot.Tint, slot.GlowColor, slot.GlowBrightness, slot.Invisible);
			}
		}
		return stringBuilder.ToString();
	}

	private static void Append(StringBuilder text, float[]? tint, float[]? glow, float brightness, bool? invisible)
	{
		StringBuilder text2 = text;
		Colour(tint);
		text2.Append('/');
		Colour(glow);
		if (glow != null)
		{
			text2.Append('x').Append(brightness.ToString("R", CultureInfo.InvariantCulture));
		}
		text2.Append('/').Append((!invisible.HasValue) ? "-" : (invisible.Value ? "i" : "s"));
		void Colour(float[]? value)
		{
			if (value == null)
			{
				text2.Append('-');
			}
			else
			{
				foreach (float num in value)
				{
					text2.Append(num.ToString("R", CultureInfo.InvariantCulture)).Append(',');
				}
			}
		}
	}

	[CompilerGenerated]
	private SurfaceAppearance(SurfaceAppearance original)
	{
		Tint = original.Tint;
		GlowColor = original.GlowColor;
		GlowBrightness = original.GlowBrightness;
		Invisible = original.Invisible;
		Slots = original.Slots;
	}
}
