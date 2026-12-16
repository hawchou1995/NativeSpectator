using System;
using System.Collections.Generic;
using System.Globalization;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class HudLook
{
	private float _figureSpace = 0.55f;

	private readonly string?[] _figures = new string[1000];

	private readonly string?[] _times = new string[100];

	private readonly string?[] _percents = new string[101];

	public static readonly Color MediPack = Hex(12730415);

	public static readonly Color AmmoPack = Hex(5991214);

	public static readonly Color ToolPack = Hex(2389914);

	private readonly Dictionary<string, (Sprite? Sprite, float Since)> _sprites = new Dictionary<string, (Sprite, float)>(StringComparer.Ordinal);

	private Dictionary<float, HudLook>? _scaled;

	public float Scale { get; set; } = 1.2f;

	public UIKitFont Face { get; set; } = UIKitFont.Tech;

	public UIKitFont Prose { get; set; } = UIKitFont.Tech;

	public UIKitFont Label { get; set; } = UIKitFont.Tech;

	public UIKitFont Name { get; set; } = UIKitFont.Tech;

	public bool BoldFigures { get; set; } = true;

	public bool BoldText { get; set; } = true;

	public bool UpperNames { get; set; }

	public bool NamesInColour { get; set; }

	public bool NameDot { get; set; }

	public float FigureSpace
	{
		get
		{
			return _figureSpace;
		}
		set
		{
			if (value != _figureSpace)
			{
				_figureSpace = value;
				Array.Clear(_figures, 0, _figures.Length);
				Array.Clear(_times, 0, _times.Length);
				Array.Clear(_percents, 0, _percents.Length);
			}
		}
	}

	public float Meta { get; set; } = 14f;

	public float Body { get; set; } = 16f;

	public float Em { get; set; } = 20f;

	public float Big { get; set; } = 28f;

	public float Hero { get; set; } = 48f;

	public Color Text { get; set; } = Hex(15660021);

	public Color Dim { get; set; } = Hex(11056313);

	public Color Accent { get; set; } = Hex(16747069);

	public Color Ink { get; set; } = Hex(724753);

	public Color Objective { get; set; } = Hex(16747069);

	public Color Danger { get; set; } = Hex(16731458);

	public Color Warn { get; set; } = Hex(16765503);

	public Color Ok { get; set; } = Hex(4573562);

	public Color Infection { get; set; } = Hex(11854396);

	public Color Tool { get; set; } = Hex(5814752);

	public Color Scan { get; set; } = Hex(1944005);

	public Color ScanTrack { get; set; } = new Color(0.24313726f, 0.24313726f, 0.24313726f, 0.75f);

	public Color Plate { get; set; } = new Color(2f / 51f, 0.05490196f, 0.0627451f, 1f);

	public Color PlateLight { get; set; } = new Color(2f / 51f, 0.05490196f, 0.0627451f, 1f);

	public Color Line { get; set; } = new Color(14f / 15f, 81f / 85f, 49f / 51f, 0.2f);

	public Color CellBacking { get; set; } = new Color(14f / 15f, 81f / 85f, 49f / 51f, 0.07f);

	public Color CellLine { get; set; } = new Color(14f / 15f, 81f / 85f, 49f / 51f, 0.14f);

	public HudPanelStyle Panel { get; set; }

	public bool Brackets { get; set; } = true;

	public float Stripe { get; set; } = 5f;

	public float EdgeRule { get; set; }

	public HudBarStyle Bar { get; set; }

	public HudKeyStyle Keys { get; set; }

	public bool HazardAlarm { get; set; }

	public HudVitalsPlace VitalsAt { get; set; }

	public float MatesBottom { get; set; } = 120f;

	public float VitalsWidth { get; set; } = 255f;

	public float SlotWidth { get; set; } = 300f;

	public float HeldWidth { get; set; } = 300f;

	public float SubtitlesBottom { get; set; } = 120f;

	public float TimerTop { get; set; } = 112f;

	public float Outline { get; set; } = 0.3f;

	public Color OutlineColour { get; set; } = new Color(0f, 0f, 0f, 0.9f);

	public float TitleTracking { get; set; }

	public float NameTracking { get; set; }

	public float AlarmTracking { get; set; }

	public bool CornerShade { get; set; }

	public float ExtraWidth { get; set; } = 300f;

	public Color AmmoColour(float share)
	{
		if (!(share >= 0.6f))
		{
			if (!(share >= 0.3f))
			{
				return Danger;
			}
			return Warn;
		}
		return Ok;
	}

	public static Color PackColour(ResourcePackKind kind)
	{
		return kind switch
		{
			ResourcePackKind.Medi => MediPack,
			ResourcePackKind.Ammo => AmmoPack,
			ResourcePackKind.Tool => ToolPack,
			_ => Color.clear,
		};
	}

	public string Figure(int n)
	{
		if ((uint)n >= (uint)_figures.Length)
		{
			return Wrap(n.ToString());
		}
		ref string reference = ref _figures[n];
		return reference ?? (reference = Wrap(n.ToString()));
	}

	public string Times(int n)
	{
		if ((uint)n >= (uint)_times.Length)
		{
			return "×" + Figure(n);
		}
		ref string reference = ref _times[n];
		return reference ?? (reference = "×" + Figure(n));
	}

	public string Percent(int n)
	{
		n = Math.Clamp(n, 0, 100);
		ref string reference = ref _percents[n];
		return reference ?? (reference = Figure(n) + "%");
	}

	private string Wrap(string digits)
	{
		if (!(_figureSpace > 0f))
		{
			return digits;
		}
		return "<mspace=" + _figureSpace.ToString("0.###", CultureInfo.InvariantCulture) + "em>" + digits + "</mspace>";
	}

	internal Sprite? Sprite(string name)
	{
		float unscaledTime = Frame.UnscaledTime;
		if (_sprites.TryGetValue(name, out (Sprite, float) value))
		{
			if (value.Item1 != null && !value.Item1.WasCollected)
			{
				return value.Item1;
			}
			if (value.Item2 < 0f)
			{
				return null;
			}
			if (unscaledTime - value.Item2 > 30f)
			{
				_sprites[name] = (null, -1f);
				Plugin.Error("ui-hud-look-game-sprite-missing", "The game has no sprite '" + name + "'; the HUD draws that place without its picture.");
				return null;
			}
		}
		Sprite sprite = UIKit.GameSprite(name);
		_sprites[name] = (sprite, (value.Item1 == null && value.Item2 > 0f) ? value.Item2 : unscaledTime);
		return sprite;
	}

	internal static Color Hex(int rgb)
	{
		return new Color((float)((rgb >> 16) & 0xFF) / 255f, (float)((rgb >> 8) & 0xFF) / 255f, (float)(rgb & 0xFF) / 255f, 1f);
	}

	internal HudLook Scaled(float k)
	{
		if (k == 1f)
		{
			return this;
		}
		if (_scaled == null)
		{
			_scaled = new Dictionary<float, HudLook>();
		}
		if (_scaled.TryGetValue(k, out HudLook value))
		{
			return value;
		}
		value = (HudLook)MemberwiseClone();
		value._scaled = null;
		value.Scale = Scale * k;
		_scaled[k] = value;
		return value;
	}
}
