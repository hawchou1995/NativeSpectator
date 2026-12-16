using UnityEngine;

namespace ForgeUI;

public sealed class ChatLook
{
	public float TextPx { get; set; } = 18f;

	public float InputPx { get; set; } = 19f;

	public UIKitFont Font { get; set; } = UIKitFont.Tech;

	public Color Text { get; set; } = UIKitColors.Faded(UIKitColors.Cockpit, 0.88f);

	public Color Alert { get; set; } = UIKitColors.Orange;

	public Color Input { get; set; } = UIKitColors.Bright;

	public Color Caret { get; set; } = UIKitColors.Cockpit;

	public int IdleLines { get; set; } = 3;

	public float IdleSeconds { get; set; } = 10f;

	public float IdleOpacity { get; set; } = 0.85f;

	public float Stripe { get; set; }
}
