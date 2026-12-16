using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public static class UIKitSprites
{
	private static Sprite? _pixel;

	private static Sprite? _outline;

	private static Sprite? _fade;

	private static Sprite? _slant;

	private static readonly Dictionary<ArrowDirection, Sprite> Arrows = new Dictionary<ArrowDirection, Sprite>();

	private static readonly Dictionary<ArrowDirection, Sprite> Glyphs = new Dictionary<ArrowDirection, Sprite>();

	private static readonly Sprite?[] DiscPies = new Sprite[49];

	private static readonly Sprite?[] RingPies = new Sprite[49];

	private static Sprite? _glowBand;

	private static Sprite? _glowRing;

	private static Sprite? _glowBlob;

	private static Sprite? _chamfer;

	private static Sprite? _chamferLine;

	private static Sprite? _skew;

	private static Sprite? _softBox;

	private static Sprite? _softRing;

	private static Sprite? _shade;

	private static Sprite? _infinity;

	private static Sprite? _cornerBand;

	private static Sprite? _gear;

	private static Sprite? _tick;

	private static Sprite? _hatch;

	public static Sprite Pixel => _pixel ?? (_pixel = NativeUi.Build("ForgeUI.Pixel", 4, 4, 4f, (int _, int _) => 1f));

	public static Sprite Outline => _outline ?? (_outline = NativeUi.Build("ForgeUI.Outline", 32, 32, 32f, (int x, int y) => (x >= 1 && y >= 1 && x <= 30 && y <= 30) ? 0f : 1f));

	public static Sprite Fade => _fade ?? (_fade = NativeUi.Build("ForgeUI.Fade", 64, 4, 64f, (int x, int _) => (float)x / 63f));

	public static Sprite Slant => _slant ?? (_slant = BuildSlant());

	public static Sprite GlowBand => _glowBand ?? (_glowBand = NativeUi.Build("ForgeUI.GlowBand", 4, 64, 4f, (int _, int y) => ScreenPatterns.GlowBand((float)y / 63f)));

	public static Sprite GlowRing => _glowRing ?? (_glowRing = NativeUi.Build("ForgeUI.GlowRing", 128, 128, 128f, (int x, int y) => ScreenPatterns.GlowRing((float)x / 127f, (float)y / 127f)));

	public static Sprite GlowBlob => _glowBlob ?? (_glowBlob = NativeUi.Build("ForgeUI.GlowBlob", 64, 64, 64f, (int x, int y) => ScreenPatterns.GlowBlob((float)x / 63f, (float)y / 63f)));

	internal static Sprite Shade => _shade ?? (_shade = NativeUi.Build("ForgeUI.Shade", 128, 128, 128f, delegate(int x, int y)
	{
		float num = ((float)x + 0.5f) / 64f - 1f;
		float num2 = ((float)y + 0.5f) / 64f - 1f;
		return Math.Clamp(1f - MathF.Sqrt(num * num + num2 * num2) / 0.72f, 0f, 1f);
	}));

	public static Sprite Infinity => _infinity ?? (_infinity = NativeUi.Build("ForgeUI.Infinity", 96, 48, 48f, (int x, int y) => ShapePatterns.Infinity((float)x + 0.5f, (float)y + 0.5f)));

	public static Sprite CornerBand => _cornerBand ?? (_cornerBand = NativeUi.Build("ForgeUI.CornerBand", 32, 32, 32f, delegate(int x, int y)
	{
		float num = ((float)x + 0.5f + (32f - ((float)y + 0.5f))) / 1.4142135f;
		return Math.Clamp(num - 11.313708f + 0.5f, 0f, 1f) * Math.Clamp(22.627417f - num + 0.5f, 0f, 1f);
	}));

	internal static Sprite Hatch => _hatch ?? (_hatch = NativeUi.BuildTile("ForgeUI.Hatch", 16, (int x, int y) => (((x - y) % 16 + 16) % 16 >= 6) ? 0f : 1f));

	public static Sprite Gear => _gear ?? (_gear = NativeUi.Build("ForgeUI.Gear", 64, 64, 64f, delegate(int x, int y)
	{
		float num = ((float)x + 0.5f) / 64f - 0.5f;
		float num2 = ((float)y + 0.5f) / 64f - 0.5f;
		float num3 = MathF.Sqrt(num * num + num2 * num2);
		return Math.Clamp((((MathF.Cos(MathF.Atan2(num2, num) * 8f) > 0.3f) ? 0.48f : 0.38f) - num3) * 64f + 0.5f, 0f, 1f) * Math.Clamp((num3 - 0.17f) * 64f + 0.5f, 0f, 1f);
	}));

	public static Sprite Tick => _tick ?? (_tick = NativeUi.Build("ForgeUI.Tick", 48, 48, 48f, delegate(int x, int y)
	{
		Vector2 p = new Vector2(((float)x + 0.5f) / 4f, ((float)y + 0.5f) / 4f);
		float num = Math.Min(Segment(p, new Vector2(1.5f, 6.5f), new Vector2(4.5f, 3.2f)), Segment(p, new Vector2(4.5f, 3.2f), new Vector2(10.5f, 9.5f)));
		return Math.Clamp((1f - num) * 4f + 0.5f, 0f, 1f);
	}));

	internal static Sprite Chamfer => _chamfer ?? (_chamfer = NativeUi.BuildSliced("ForgeUI.Chamfer", 64, 16f, new Vector4(16f, 16f, 16f, 16f), ShapePatterns.ChamferFill));

	internal static Sprite ChamferLine => _chamferLine ?? (_chamferLine = NativeUi.BuildSliced("ForgeUI.ChamferLine", 64, 16f, new Vector4(16f, 16f, 16f, 16f), ShapePatterns.ChamferLine));

	internal static Sprite Skew => _skew ?? (_skew = NativeUi.BuildSliced("ForgeUI.Skew", 64, 16f, new Vector4(16f, 0f, 16f, 0f), ShapePatterns.SkewFill));

	internal static Sprite SoftBox => _softBox ?? (_softBox = NativeUi.BuildSliced("ForgeUI.SoftBox", 64, 14f, new Vector4(28f, 28f, 28f, 28f), ShapePatterns.GlowFill));

	internal static Sprite SoftRing => _softRing ?? (_softRing = NativeUi.BuildSliced("ForgeUI.SoftRing", 64, 14f, new Vector4(28f, 28f, 28f, 28f), ShapePatterns.GlowRing));

	private static float Segment(Vector2 p, Vector2 a, Vector2 b)
	{
		Vector2 vector = b - a;
		float num = Math.Clamp(Vector2.Dot(p - a, vector) / vector.sqrMagnitude, 0f, 1f);
		return (p - (a + vector * num)).magnitude;
	}

	private static Sprite BuildSlant()
	{
		Texture2D texture2D = new Texture2D(32, 16, TextureFormat.RGBA32, mipChain: false)
		{
			name = "ForgeUI.Slant",
			wrapMode = TextureWrapMode.Clamp,
			hideFlags = HideFlags.HideAndDontSave
		};
		Color32[] array = new Color32[512];
		for (int i = 0; i < 16; i++)
		{
			int num = (int)Math.Round(8f * (1f - (float)i / 15f));
			for (int j = 0; j < 32; j++)
			{
				array[i * 32 + j] = ((j >= num && j < num + 24) ? new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue) : new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, 0));
			}
		}
		Il2CppArrays.Upload(texture2D, array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		Sprite sprite = Sprite.Create(texture2D, new Rect(0f, 0f, 32f, 16f), new Vector2(0.5f, 0.5f), 1f);
		sprite.name = "ForgeUI.Slant";
		sprite.hideFlags = HideFlags.HideAndDontSave;
		return sprite;
	}

	public static Sprite ArrowGlyph(ArrowDirection direction)
	{
		if (Glyphs.TryGetValue(direction, out Sprite value))
		{
			return value;
		}
		value = NativeUi.Build("ForgeUI.ArrowGlyph" + direction, 64, 64, 64f, delegate(int x, int y)
		{
			int num = 0;
			for (int i = 0; i < 4; i++)
			{
				for (int j = 0; j < 4; j++)
				{
					float num2 = ((float)x + ((float)j + 0.5f) / 4f) * 0.1875f;
					float num3 = ((float)y + ((float)i + 0.5f) / 4f) * 0.1875f;
					(float item, float item2) = direction switch
					{
						ArrowDirection.Up => (num2, num3),
						ArrowDirection.Down => (num2, 12f - num3),
						ArrowDirection.Left => (num3, 12f - num2),
						_ => (num3, num2),
					};
					bool num4 = item >= 4.4f && item <= 7.6f && item2 >= 0.8f && item2 <= 6.5f;
					bool flag = item2 >= 5.6f && item2 <= 11.2f && Math.Abs(item - 6f) <= (11.2f - item2) / 5.6f * 5.2f;
					if (num4 || flag)
					{
						num++;
					}
				}
			}
			return (float)num / 16f;
		});
		Glyphs[direction] = value;
		return value;
	}

	public static Sprite Pie(int step, bool ring = false)
	{
		step = Math.Clamp(step, 1, 48);
		ref Sprite reference = ref (ring ? RingPies : DiscPies)[step];
		return reference ?? (reference = BuildPie(step, ring));
	}

	public static bool WarmPies(int count, bool ring = false)
	{
		Sprite[] array = (ring ? RingPies : DiscPies);
		for (int i = 1; i <= 48; i++)
		{
			if (!(array[i] != null))
			{
				if (count-- <= 0)
				{
					return false;
				}
				array[i] = BuildPie(i, ring);
			}
		}
		return true;
	}

	private static Sprite BuildPie(int step, bool ring)
	{
		float filled = (float)step / 48f * ((float)Math.PI * 2f);
		return NativeUi.Build("ForgeUI." + (ring ? "Ring" : "Disc") + step, 48, 48, 48f, delegate(int x, int y)
		{
			int num = 0;
			for (int i = 0; i < 3; i++)
			{
				for (int j = 0; j < 3; j++)
				{
					float num2 = ((float)x + ((float)j + 0.5f) / 3f) / 48f - 0.5f;
					float num3 = ((float)y + ((float)i + 0.5f) / 3f) / 48f - 0.5f;
					float num4 = MathF.Sqrt(num2 * num2 + num3 * num3);
					if (!(num4 > 0.5f) && (!ring || !(num4 < 0.36f)))
					{
						float num5 = MathF.Atan2(num2, num3);
						if (num5 < 0f)
						{
							num5 += (float)Math.PI * 2f;
						}
						if (num5 <= filled)
						{
							num++;
						}
					}
				}
			}
			return (float)num / 9f;
		});
	}

	public static Sprite Arrow(ArrowDirection direction)
	{
		if (Arrows.TryGetValue(direction, out Sprite value))
		{
			return value;
		}
		Vector2[] points = direction switch
		{
			ArrowDirection.Up => new Vector2[3]
			{
				new Vector2(6f, 11f),
				new Vector2(11f, 2f),
				new Vector2(1f, 2f)
			},
			ArrowDirection.Down => new Vector2[3]
			{
				new Vector2(1f, 10f),
				new Vector2(11f, 10f),
				new Vector2(6f, 1f)
			},
			ArrowDirection.Left => new Vector2[3]
			{
				new Vector2(1f, 6f),
				new Vector2(10f, 11f),
				new Vector2(10f, 1f)
			},
			_ => new Vector2[3]
			{
				new Vector2(2f, 11f),
				new Vector2(11f, 6f),
				new Vector2(2f, 1f)
			},
		};
		value = NativeUi.Build("ForgeUI.Arrow" + direction, 48, 48, 48f, (int x, int y) => NativeUi.Triangle(new Vector2(((float)x + 0.5f) / 4f, ((float)y + 0.5f) / 4f), points) * 4f + 0.5f);
		Arrows[direction] = value;
		return value;
	}
}
