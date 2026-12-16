using UnityEngine;

namespace ForgeUI;

public struct ScreenEffectSpec
{
	public float Strength;

	public Color Colour;

	public float Seconds;

	public float FadeIn;

	public float FadeOut;

	public int Priority;

	public float Rate;

	public ScreenEffectSpec()
	{
		Strength = 1f;
		Colour = Color.white;
		Seconds = 0.3f;
		FadeIn = 0f;
		FadeOut = 0.25f;
		Priority = 0;
		Rate = 1.2f;
	}
}
