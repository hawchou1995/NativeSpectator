using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;

namespace ForgeVisual;

public sealed record WorldTextStyle
{
	public float FontSize { get; init; } = 3f;

	public Color Color { get; init; } = Color.white;

	public TextAlignmentOptions Alignment { get; init; } = TextAlignmentOptions.Bottom;

	public Vector2 Pivot { get; init; } = new Vector2(0.5f, 0f);

	public float LineSpacing { get; init; }

	public bool SceneDepth { get; init; }

	public static readonly WorldTextStyle Default = new WorldTextStyle();

	[CompilerGenerated]
	private WorldTextStyle(WorldTextStyle original)
	{
		FontSize = original.FontSize;
		Color = original.Color;
		Alignment = original.Alignment;
		Pivot = original.Pivot;
		LineSpacing = original.LineSpacing;
		SceneDepth = original.SceneDepth;
	}

	public WorldTextStyle()
	{
	}
}
