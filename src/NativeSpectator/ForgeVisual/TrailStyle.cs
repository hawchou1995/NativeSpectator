using System;
using UnityEngine;

namespace ForgeVisual;

public sealed class TrailStyle
{
	public int RibbonPoints { get; set; }

	public float RibbonStep { get; set; } = 1f / 60f;

	public float RibbonWidth { get; set; } = 0.09f;

	public float RibbonTaper { get; set; } = 1f;

	public Color RibbonHead { get; set; } = Color.white;

	public Color RibbonTail { get; set; } = new Color(1f, 1f, 1f, 0f);

	public FxBlend RibbonBlend { get; set; }

	public SpriteSheet? Flame { get; set; }

	public float FlameFps { get; set; } = 30f;

	public float FlameSize { get; set; } = 0.55f;

	public float FlameAspect { get; set; } = 2.2f;

	public float FlameGrowth { get; set; } = 1.3f;

	public Color FlameColour { get; set; } = new Color(1f, 0.85f, 0.6f, 1f);

	public SpriteSheet? Glow { get; set; }

	public float GlowSize { get; set; } = 0.9f;

	public Color GlowColour { get; set; } = new Color(1f, 0.6f, 0.25f, 0.7f);

	public float HeadBack { get; set; } = 0.25f;

	public float Flicker { get; set; } = 0.15f;

	public TrailPuff[] Puffs { get; set; } = Array.Empty<TrailPuff>();

}
